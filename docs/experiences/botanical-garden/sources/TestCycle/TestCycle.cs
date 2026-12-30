using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using MobileTycoon.Park;

static class TestCycle
{
    static readonly JsonSerializerOptions Fields = new()
        { IncludeFields = true, IgnoreReadOnlyProperties = true, IgnoreReadOnlyFields = true };
    static void Check(bool valid, string message)
    {
        if (!valid) throw new InvalidOperationException(message);
    }

    static ParkSession Reload(ParkSession p) =>
        new(p.Site, JsonSerializer.Deserialize<ParkState>(JsonSerializer.Serialize(p.State, Fields), Fields));

    static void Compare(ParkSession p, ParkSession r, int index)
    {
        var a = p.State.facilities[index];
        var b = r.State.facilities[index];
        Check(p.Tick == r.Tick && p.Coins == r.Coins && p.State.earned == r.State.earned
            && p.State.served == r.State.served && a.served == b.served && a.level == b.level
            && a.finishAt == b.finishAt && a.draining == b.draining && a.runUntil == b.runUntil
            && a.boardAt == b.boardAt && p.Active(index) == r.Active(index)
            && p.Reserved(index) == r.Reserved(index) && p.Waiting(index) == r.Waiting(index),
            $"Divergence des compteurs au pas {p.Tick}");
        static object[] Occupants(ParkSession s, int i) => s.Visitors.Where(v => v.goal == i || v.next == i)
            .Select(v => (object)(v.id, v.ticket, v.phase, v.slot, v.level, v.since, v.until, v.goal, v.next, v.fare, v.along)).ToArray();
        Check(Occupants(p,index).SequenceEqual(Occupants(r,index)), $"Rang ou place au pas {p.Tick}");
        Check(JsonSerializer.Serialize(p.State.wallet, Fields) == JsonSerializer.Serialize(r.State.wallet, Fields),
            $"Portefeuille au pas {p.Tick}");
    }

    static object Roses(ParkSpec site)
    {
        int i = Array.FindIndex(site.facilities, f => f.id == "roseraie");
        var p = new ParkSession(site);
        var seed = p.State.seed;
        long open = p.Tick;
        Visitor client = null;
        while (p.Tick < open + 60 * ParkSession.Hz && client == null)
        {
            p.Step();
            client = p.Visitors.FirstOrDefault(v => v.goal == i && v.phase == Phase.Ride && v.since == p.Tick);
        }
        Check(client != null, "Aucune nouvelle visite dans la première minute");
        long entered = p.Tick, due = client.until;
        var before = p.Now(i);
        var quote = p.Quote(Upgrade.Level, i);
        long coins = p.Coins;
        Check(!p.Unlimited && quote.Cost == 25 && p.Buy(quote) && !p.Buy(quote)
              && p.Coins == coins - quote.Cost, "Débit non unique");
        long remaining = p.Coins, worksDue = p.State.facilities[i].finishAt;
        while (p.Tick < worksDue) p.Step();
        Check(p.State.facilities[i].draining && client.phase == Phase.Ride && client.level == 1,
              "Le chantier a interrompu le visiteur");
        int occupied = p.Active(i), reserved = p.Reserved(i);
        var reload = Reload(p);
        Compare(p, reload, i);
        long opened = -1;
        int sold = 0, restoredSales = 0;
        void Observe(ParkEvent e, ParkSession session, ref int count)
        {
            if (e.Index != i || e.Visitor != client.id || e.Kind != ParkEventKind.Sale) return;
            Check(session.Tick == due && e.Coins == before.Fare, "Mauvais pas ou tarif de vente");
            count++;
        }
        p.Changed += e => Observe(e,p,ref sold);
        reload.Changed += e => Observe(e,reload,ref restoredSales);
        // Attendre la vidange du niveau précédent et le premier usager du suivant.
        long next = -1;
        while (p.Tick < entered + 90 * ParkSession.Hz)
        {
            p.Step();
            reload.Step();
            Compare(p,reload,i);
            if (opened < 0 && p.State.facilities[i].level == 2) opened = p.Tick;
            if (p.Visitors.Any(v => v.goal == i && v.level == 2 && v.phase == Phase.Ride))
            {
                next = p.Tick;
                break;
            }
        }
        var after = p.Now(i);
        var levels = site.facilities[i].levels;
        Check(sold == 1 && restoredSales == 1 && opened > due && next >= opened &&
            before.Slots == 3 && after.Slots == 4 && after.PerMinute > before.PerMinute
            && levels[0].headway == 6 && levels[1].headway == 4.5f, "Niveau ou vente après reprise");
        return new {seed, open, visitor = client.id, entered, due, coins, cost = quote.Cost, remaining,
            reloadTick = worksDue, occupied, reserved, sold, restoredSales, opened, next,
            before = new {before.Slots, before.PerMinute, before.Fare, levels[0].headway, levels[0].seconds},
            after = new {after.Slots, after.PerMinute, after.Fare, levels[1].headway, levels[1].seconds}};
    }

    static object Workshop(ParkSpec site, bool full, bool chantier = false)
    {
        int i = Array.FindIndex(site.facilities, f => f.id == "atelier");
        var spec = site.facilities[i];
        var state = new ParkSession(site).State;
        // État synthétique en mémoire. Chaque participant parcourt son véritable accès.
        state.visitors.Clear();
        state.cars.Clear();
        state.zones = spec.zone + 1;
        state.nextCarAt = long.MaxValue / 2;
        state.facilities[i].level = 1;
        int capacity = spec.levels[0].slots;
        int count = full ? capacity : 2;
        for (int j=0; j<count; j++)
            state.visitors.Add(new Visitor {id = ++state.nextVisitor, phase=Phase.Access, goal=i,
                slot=j, level=1, epoch=state.zones, from=spec.door, to=spec.door, paid=true});
        var p = new ParkSession(site, state);
        long started = -1;
        p.Changed += e => { if (e.Index == i && e.Kind == ParkEventKind.Started) started = p.Tick; };
        ParkSession restored = null;
        long resumed = -1;
        for (int step=0; step<30*ParkSession.Hz && started < 0; step++)
        {
            p.Step();
            if (restored != null)
            {
                restored.Step();
                Compare(p,restored,i);
            }
            else if (!full && state.visitors.Count(v => v.phase == Phase.Seated && v.goal == i) == count)
            {
                // Fin des travaux injectée neuf pas après la dernière installation.
                if (chantier) state.facilities[i].finishAt = p.Tick + 9;
                for (int elapsed=0; elapsed<30; elapsed++) p.Step();
                Check(started < 0 && state.facilities[i].draining == chantier, "Départ prématuré");
                resumed = p.Tick;
                restored = Reload(p);
                Compare(p,restored,i);
            }
        }
        long seated = state.facilities[i].boardAt;
        Check(started > 0 && seated > 0 && started-seated == (full ? 0 : 2*ParkSession.Hz)
            && p.Visitors.Count(v=>v.goal==i && v.phase==Phase.Ride)==count, "Départ collectif incorrect");
        return new {capacity, count, seated, started, resumed, chantier, waitTicks=started-seated};
    }

    static void Main(string[] args)
    {
        var site = JsonSerializer.Deserialize<ParkSpec>(File.ReadAllText(args[0]), Fields);
        Check(site.id == "botanical-garden", "Mauvais jardin");
        var result = new {site.id, hz=ParkSession.Hz, roses=Roses(site),
                          partial=Workshop(site,false), full=Workshop(site,true), drain=Workshop(site,false,true)};
        var json = JsonSerializer.Serialize(result, new JsonSerializerOptions {WriteIndented=true});
        File.WriteAllText(args[1],json);
        Console.WriteLine(json);
    }
}
