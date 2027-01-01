// Standalone exercise of the real station and the data consumed by the purchase
// buttons. Artificial cash and completed introductory runs only prepare the
// fixtures. Never use the unlimited profile or write a player save.
using System;
using System.Globalization;
using System.IO;
using Snowlift;
using static Snowlift.StationSimulation;
using static Snowlift.UpgradeAxis;

static class Debits
{
    static readonly Balance balance = new Balance();
    static int buys, quotes, shortfalls, maximums, reloads, gains, stale, work;
    static long paid;
    static string step;

    static void Check(bool ok,string reason)
    {
        if(!ok) throw new InvalidOperationException(step+" : "+reason);
    }

    static StationSimulation Fund(StationSimulation game,long cents)
    {
        var copy=game.Export();
        copy.coinsCents=cents;
        return Restore(copy,balance);
    }

    static StationSimulation Reload(StationSimulation game)
    {
        long cash=game.CoinsCents, spent=game.SpentCents;
        var copy=game.Export();
        var same=Restore(copy,balance);
        Check(!same.Unlimited && same.CoinsCents==cash && same.SpentCents==spent &&
            same.LastCommand==game.LastCommand && same.Tick==game.Tick, "Reprise du grand livre");
        reloads++;
        return same;
    }

    static void Refuse(StationSimulation game,Offer q)
    {
        long cash=game.CoinsCents, spent=game.SpentCents;
        int n=game.Level(q.Facility,q.Axis,q.Unit);
        Check(game.Request(q)>0,"Commande de contrôle absente");
        game.Step(StepSeconds);
        Check(!game.LastAccepted && game.LastReason!="" && game.CoinsCents==cash &&
            game.SpentCents==spent && game.Level(q.Facility,q.Axis,q.Unit)==n,"Refus non atomique");
    }

    static void Display(StationSimulation s,Offer q)
    {
        int i=HudRowInfo.Index(s,q.Facility,q.Axis,q.Unit);
        string label;
        if(i>=0 || Balance.IsBusAxis(q.Axis))
        {
            var row=Balance.IsBusAxis(q.Axis) ? new HudRowInfo(s,q.Axis) :
                new HudRowInfo(s,q.Facility,i,q.Axis==Fare);
            Check(row.PriceCents==q.PriceCents && row.Available==q.CanBuy &&
                row.Unit==q.Unit && row.Axis==q.Axis && row.Level==q.Level,"Ligne incorrecte");
            label=row.Price;
        }
        else
        {
            var info=new HudServiceInfo(s,q.Facility,q.Axis,q.Unit);
            Check(info.Available==q.CanBuy,"Disponibilité incorrecte");
            label=info.Cost;
        }
        string number=label.Replace("\u202f","").Replace(',','.');
        Check(decimal.TryParse(number,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,
            out var parsed) && parsed*100==q.PriceCents,"Prix affiché « "+label+" » contre "+q.PriceCents+" centimes");
        quotes++;
    }

    static void Threshold(StationSimulation game,Offer full)
    {
        var s=Fund(game,full.PriceCents-1);
        var q=s.Offer(full.Facility,full.Axis,full.Unit);
        Check(!q.CanBuy && q.MissingCents==1 && q.PriceCents==full.PriceCents,"Manque un centime");
        Display(s,q);
        Refuse(s,q);
        s=Fund(game,full.PriceCents);
        q=s.Offer(full.Facility,full.Axis,full.Unit);
        Check(q.CanBuy && q.MissingCents==0,"Solde exact refusé");
        s.Request(q);
        s.Step(StepSeconds);
        Check(s.LastAccepted && s.CoinsCents==0,"Solde exact non consommé");
        shortfalls++;
    }

    static void Upgrade(ref StationSimulation s, Facility f, UpgradeAxis a, int u=0)
    {
        int cap=Balance.MaxLevel(f,a);
        if(cap<=0 || f==Facility.Season) return;
        int start=s.Level(f,a,u);
        long sum=0;
        int previous=0;
        for(int n=start;n<cap;n++)
        {
            step=$"{f}/{a}/{u} au niveau {n}";
            var q=s.Offer(f,a,u);
            Check(q.CanBuy && q.Level==n && q.Target==n+1,"Offre refusée "+q.Reason);
            Check(q.PriceCents>0 && q.PriceCents==balance.PriceCents(f,a,n),"Prix hors barème");
            Display(s,q);
            bool probe=n==start || n+1==cap;
            if(probe) Threshold(s,q);
            int fare=s.FareCents(f,u);
            int preview=a==Fare ? s.PreviewFareCents(f,a,u,n+1) : 0;
            long cash=s.CoinsCents, spent=s.SpentCents;
            Check(s.Request(q)>0,"Achat manquant");
            if(probe) Check(s.Request(q)>0,"Second clic manquant");
            s.Step(StepSeconds);
            if(probe)
            {
                Check(!s.LastAccepted && s.LastReason=="Offre périmée","Double clic accepté");
                stale++;
            }
            else Check(s.LastAccepted,"Transaction refusée "+s.LastReason);
            Check(s.Level(f,a,u)==q.Target && s.CoinsCents==cash-q.PriceCents &&
                  s.SpentCents==spent+q.PriceCents,"Débit différent de l'affichage");
            if(a==Fare)
            {
                Check(q.PriceCents>previous,"Prix non croissant");
                Check(preview>fare && s.FareCents(f,u)==preview,"Gain annoncé incorrect");
                previous=q.PriceCents;
                gains++;
            }
            if(s.ActiveLevel(f,a,u)<q.Target)
            {
                if(probe)
                {
                    s=Reload(s);
                    Check(s.Level(f,a,u)==q.Target,"Chantier perdu");
                    work++;
                }
                for(int t=0;t<Balance.Hz*10 && s.ActiveLevel(f,a,u)<q.Target;t++) s.Step(StepSeconds);
                Check(s.ActiveLevel(f,a,u)==q.Target && s.SpentCents==spent+q.PriceCents &&
                    s.CoinsCents==cash-q.PriceCents,"Chantier non livré ou double débit");
            }
            sum=checked(sum+q.PriceCents);
            paid=checked(paid+q.PriceCents);
            buys++;
        }
        step=$"{f}/{a}/{u} maximum";
        if(a==Fare)
            Check(sum==Balance.TotalCents(f,a,start,cap) && sum==Balance.RangeCostCents(f,a,start,cap),"Cumul incorrect");
        s=Reload(s);
        var end=s.Offer(f,a,u);
        Check(!end.CanBuy && end.Level==cap && end.Target==cap && end.PriceCents==0,"Plafond franchi");
        Refuse(s,end);
        Check(balance.PriceCents(f,a,-1)==0 && balance.PriceCents(f,a,int.MaxValue)==0,"Indices hors limites");
        maximums++;
    }

    static StationSimulation SecondSeason()
    {
        var s=NewProfile(false);
        s.ArrivalsEnabled=false;
        var state=s.Export();
        state.coinsCents=1000000;
        state.seasonRuns[0]=state.runs[0]=42;
        state.seasonRuns[1]=state.runs[1]=8;
        s=Restore(state,balance);
        foreach(var f in new[]{Facility.Parking,Facility.Tickets,Facility.Rental})
        {
            var q=s.Offer(f,Fare,f==Facility.Tickets ? StationLayout.GateIndex(0) : 0);
            Check(q.CanBuy,"Préparation de saison");
            s.Request(q);
            s.Step(StepSeconds);
        }
        s.Request(s.Offer(Facility.Season));
        s.Step(StepSeconds);
        Check(s.Season==2,"Saison 2 indisponible");
        for(int t=0;t<400*Balance.Hz && s.Occupied>0;t++) s.Step(StepSeconds);
        Check(s.Occupied==0 && s.Visitors.Count==0 && !s.ArrivalsEnabled,"Arrivées actives");
        return Fund(s,1000000000000L);
    }

    static void Invalid(StationSave data)
    {
        try { Restore(data,balance); }
        catch(InvalidDataException) { return; }
        throw new InvalidOperationException("Sauvegarde incohérente acceptée");
    }

    static void Edges()
    {
        step="Garde-fous";
        var s=NewProfile(false);
        s.ArrivalsEnabled=false;
        var f=Facility.Turquoise;
        Refuse(s,s.Offer(f,Primary));
        Refuse(s,s.Offer(f,Fare,-1));
        Refuse(s,s.Offer(Facility.Tickets,Fare,StationLayout.GateCount));
        Refuse(s,s.Offer(Facility.Sorbiers,CabinFare));
        Refuse(s,Reload(s).Offer(f,Fare));
        var order=s.Prepare(s.Offer(f,Fare),42);
        Check(s.Submit(order)>0 && s.Submit(order)==0,"Identifiant en double");
        long cash=s.CoinsCents;
        s.CancelGesture(42);
        s.Step(StepSeconds);
        Check(!s.Pending && s.CoinsCents==cash && s.SpentCents==0,"Geste annulé facturé");
        var save=s.Export();
        int price=s.Offer(f,Fare).PriceCents;
        save.spentCents=long.MaxValue-price+1;
        var full=Restore(save,balance);
        Check(!full.Offer(f,Fare).CanBuy,"Dépassement du cumul des dépenses");
        Refuse(full,full.Offer(f,Fare));
        save.spentCents=long.MaxValue-price;
        full=Restore(save,balance);
        full.Request(full.Offer(f,Fare));
        full.Step(StepSeconds);
        Check(full.LastAccepted && full.SpentCents==long.MaxValue &&
            full.CoinsCents==cash-price,"Dernier débit représentable");
        full=Reload(full);
        Refuse(full,full.Offer(f,Fare));

        // Two independent buttons can each be affordable when the touch
        // begins, while their combined spend would overdraw the wallet.
        var simultaneous=Fund(s,Math.Max(price,s.Offer(Facility.Parking,Fare).PriceCents));
        var first=simultaneous.Offer(f,Fare);
        var second=simultaneous.Offer(Facility.Parking,Fare);
        Check(first.CanBuy && second.CanBuy,"Précondition du double achat");
        simultaneous.Request(first);
        simultaneous.Request(second);
        simultaneous.Step(StepSeconds);
        Check(!simultaneous.LastAccepted && simultaneous.SpentCents==first.PriceCents &&
            simultaneous.Level(f,Fare)==2 && simultaneous.Level(Facility.Parking,Fare)==1,
            "Deux postes ont consommé le même solde");
        save=s.Export();
        save.version++;
        Invalid(save);
        save=s.Export();
        save.increments[StationSave.AxisWidth+(int)f]=Balance.UpgradeLimit;
        Invalid(save);
        save=s.Export();
        save.activityRanks[0]=-1;
        Invalid(save);
        save=s.Export();
        save.levels[(int)f]=save.active[(int)f]=2;
        Invalid(save);
    }

    static void Main()
    {
        Edges();
        for (int i=0;i<4;i++)
        {
            var pack=Snowpack.NewSeason()[i];
            pack.runs=Snowpack.Limit;
            pack.speed=2;
            pack.bay=1;
            pack.Begin();
            pack.travel=Snowpack.Span(i);
            pack.turn=1;
            Check(pack.Valid(i,true),"Demi-tour sur la piste "+i);
            pack.turn=0;
            pack.pass=1;
            pack.route=1;
            Check(pack.Valid(i,true),"Retour sur la piste "+i);
            pack.travel-=.001f;
            Check(!pack.Valid(i,true),"Retour prématuré sur la piste "+i);
            pack.travel=float.NaN;
            Check(!pack.Valid(i,true),"Distance invalide sur la piste "+i);
        }
        step="Préparation de saison";
        var s=SecondSeason();
        long before=s.CoinsCents, spent=s.SpentCents;
        foreach(var f in new[]{Facility.Blue,Facility.Red,Facility.Black}) Upgrade(ref s,f,Primary);
        foreach(var f in new[]{Facility.Turquoise,Facility.Orange,Facility.Violet}) Upgrade(ref s,f,Fare);
        foreach(Facility f in Enum.GetValues(typeof(Facility)))
        foreach(UpgradeAxis a in Enum.GetValues(typeof(UpgradeAxis)))
        {
            if(Balance.IsBusAxis(a) || Balance.IsLift(f) && a==Fare ||
                Balance.IsTrail(f) && a==Primary || Balance.IsGrooming(a) && f!=Facility.School) continue;
            int units=f==Facility.Tickets && (a==Speed || a==Fare) ? StationLayout.GateCount : 1;
            for(int u=0;u<units;u++) Upgrade(ref s,f,a,u);
        }
        foreach(var a in new[]{BusStop,SchoolBus,Shuttle,BusRate}) Upgrade(ref s,Facility.Parking,a);
        Check(s.SpentCents-spent==paid && before-s.CoinsCents==paid,"Cumul de la station");
        Check(gains==23*(Balance.UpgradeLimit-1),"Niveaux de revenus incomplets");
        Console.WriteLine($"OK {buys} achats payants, {gains} gains positifs, {quotes} prix, {shortfalls} soldes à -1 centime puis exacts, {stale} doubles clics, {maximums} plafonds, {reloads} reprises dont {work} en chantier, {paid} centimes débités.");
    }
}
