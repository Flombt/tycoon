using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using MobileTycoon.Park;

class Maree
{
    static JsonSerializerOptions json = new() { IncludeFields = true, IgnoreReadOnlyProperties = true, IgnoreReadOnlyFields = true };
    static void Check(bool ok, string why) { if (!ok) { Console.Error.WriteLine(why); Environment.Exit(1); } }
    static string Etat(ParkSession p, int i) =>
        $"{p.Tick} {p.Coins} {p.State.served} {p.State.facilities[i].runUntil} {p.Reserved(i)} {p.Active(i)} " +
        string.Join(",", p.Visitors.OrderBy(v=>v.id).Select(v=>$"{v.id}/{v.goal}/{v.slot}/{v.phase}/{v.paid}/{v.next}"));

    static void Main(string[] args)
    {
        var site = JsonSerializer.Deserialize<ParkSpec>(File.ReadAllText(args[0]), json);
        int i = Array.FindIndex(site.facilities, f => f.id == "vagues");
        Check(i >= 0, "Bassin absent");
        var p = new ParkSession(site);
        int g = p.Gate;
        var offer = p.Quote(Upgrade.Speed,g);
        long coins = p.Coins;
        float before = p.Preview(g,1,1,1).PerMinute;
        Check(offer.Cost == 3 && p.Buy(offer) && !p.Buy(offer) && coins-p.Coins==3, "Double débit");
        float after = p.Preview(g,1,p.State.facilities[g].speed,1).PerMinute;
        Check(after>before, "Débit inchangé");
        Console.WriteLine($"Guichet {before:F1} -> {after:F1}/min, coût {offer.Cost}, solde {coins} -> {p.Coins}");
        ParkSession twin = null;
        long start = p.Tick, restore = 0, last = -1, first = -1;
        int previous = 0, cycles = 0;
        var lot = p.State.facilities[i];
        for (int step=0; step<180*ParkSession.Hz; step++)
        {
            long old=lot.runUntil;
            p.Step();
            if (twin != null)
            {
                twin.Step();
                Check(Etat(p,i)==Etat(twin,i), $"Divergence à {p.Tick}");
            }
            if (p.State.facilities[g].served > 0 && first < 0) first=p.Tick-start;
            int boarded=p.Visitors.Count(v=>v.goal==i && (v.phase==Phase.Seated || v.phase==Phase.Ride));
            Check(boarded<=p.Slots(i), "Dépassement");
            if (boarded>previous) last=p.Tick;
            if (lot.runUntil>p.Tick && old==0)
            {
                Console.WriteLine($"Départ {p.Tick-start}, groupe {boarded}/{p.Slots(i)}, attente {p.Tick-last} pas");
                Check(boarded==p.Slots(i) ? p.Tick==last : p.Tick-last==60, "Délai de départ");
                cycles++;
            }
            previous=boarded;
            if (twin==null && lot.runUntil>p.Tick)
            {
                restore=p.Tick;
                string copy=JsonSerializer.Serialize(p.State, json);
                twin=new ParkSession(site,JsonSerializer.Deserialize<ParkState>(copy,json));
                Check(Etat(p,i)==Etat(twin,i),"Reprise");
            }
            if (p.Tick-start==1800) Console.WriteLine($"60 s, premier billet au pas {first}, billets {p.State.facilities[g].served}, solde {p.Coins}");
        }
        Check(first>0 && first<=1800 && cycles>=2 && restore>0,"Cycle manquant");
        Console.WriteLine($"Reprise au pas {restore-start}, {p.Tick-restore} pas identiques pour les champs testés");
        var works = new ParkSession(site);
        Check(works.Buy(works.Quote(Upgrade.Speed,works.Gate)), "Vente initiale");
        long init = works.Tick;
        for(int t=1;t<=1671;t++)
        {
            works.Step();
            if(t==1506) Check(works.Buy(works.Quote(Upgrade.Level,i)),"Chantier");
            var fac=works.State.facilities[i];
            if(t==1611 || t==1641 || t==1671)
                Console.WriteLine($"Travaux au pas {t}, assis depuis {fac.boardAt-init}, fin chantier {fac.finishAt-init}, tour en cours {fac.runUntil>works.Tick}");
            Check((fac.runUntil>works.Tick)==(t==1671),"Travaux, départ à contretemps");
        }
        while (works.Tick-init<3000 && works.State.facilities[i].level<2) works.Step();
        Check(works.State.facilities[i].level==2,"Chantier bloqué");
        Console.WriteLine($"Niveau 2 au pas {works.Tick-init}");
        // Deux places en cours d'accès, sur une copie d'état indépendante.
        var raw = new ParkSession(site).State;
        raw.visitors.Clear();
        raw.cars.Clear();
        raw.nextCarAt = raw.tick + 500;
        foreach (int slot in new[] {0, 1})
            raw.visitors.Add(new Visitor { id=++raw.nextVisitor, phase=Phase.Access, goal=i,
                level=1, slot=slot, epoch=1, paid=true, dressed=true });
        var duo = new ParkSession(site,raw);
        duo.AvantSiege(raw.visitors[0],1);
        duo.AvantSiege(raw.visitors[1],46);
        long origin = duo.Tick+1;
        for (int t=0; t<=105; t++)
        {
            duo.Step();
            Check(raw.visitors[0].phase==(t==105?Phase.Ride:Phase.Seated), "Premier siège");
            Check(raw.visitors[1].phase==(t==105?Phase.Ride:t<45?Phase.Access:Phase.Seated), "Second siège");
            Check(raw.facilities[i].boardAt==origin+(t<45?0:45), "Horloge du dernier siège");
            if (t==0 || t==45 || t==60 || t==105)
                Console.WriteLine($"Duo {raw.visitors[0].id}/{raw.visitors[1].id} pas {t}, {raw.visitors[0].phase}/{raw.visitors[1].phase}");
        }
        // Cas limite à un seul baigneur, sur une configuration séparée.
        var solo = JsonSerializer.Deserialize<ParkSpec>(File.ReadAllText(args[0]), json);
        var pool = solo.facilities[i].levels[0];
        pool.slots = 1;
        pool.places = pool.places.Take(1).ToArray();
        var one = new ParkSession(solo);
        long zero = one.Tick;
        while (one.Tick-zero < 3600 && one.State.facilities[i].runUntil==0) one.Step();
        Check(one.State.facilities[i].runUntil>one.Tick && one.State.facilities[i].boardAt==one.Tick,"Départ plein tardif");
        Console.WriteLine($"Capacité témoin 1, départ immédiat au pas {one.Tick-zero}");
    }
}

// Accès aux longueurs du moteur, uniquement dans l'assemblage du banc.
namespace MobileTycoon.Park
{
    public sealed partial class ParkSession
    {
        internal void AvantSiege(Visitor v, int steps)
        {
            v.along = Set(v.goal, v.level).Access[v.slot].Length - step*(steps-.5f);
            if (v.along < 0) throw new InvalidDataException("Accès trop court pour ce témoin");
        }
    }
}
