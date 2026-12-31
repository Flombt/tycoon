using System;
using System.IO;
using MobileTycoon;
using UnityEditor;
using UnityEngine;

public static class TycoonChecks
{
    [MenuItem("Mobile Tycoon/Vérifier le socle")]
    public static void Run()
    {
        var config = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Tycoon/Config/Site.json");
        var site = SiteDefinition.Read(config.text);
        var game = new TycoonSession(site);
        int facility = Array.FindIndex(site.facilities, f => f.initialLevel > 0);
        int capacity = game.Capacity(facility);
        long revenue = 0;
        int visits = 0;
        game.Changed += e =>
        {
            if (e.Kind != SiteEventKind.Served) return;
            visits++;
            revenue += e.Cents;
        };
        for (int i = 0; i < 80 * TycoonSession.Hz; i++)
        {
            game.Step();
            Ensure(game.Waiting(facility) <= capacity, "File au-delà de sa capacité.");
        }
        Ensure(visits == game.Served && site.startingCents + revenue == game.Balance,
            "Les paiements et le portefeuille divergent.");

        var offer = game.Quote(facility, UpgradeKind.Capacity);
        if (offer.Available)
        {
            long balance = game.Balance;
            Ensure(game.Buy(offer) && !game.Buy(offer) && game.Balance == balance - offer.Cost,
                "Un achat répété a été débité plusieurs fois.");
        }

        string path = Path.Combine(Path.GetTempPath(), "TycoonChecks-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var archive = new SiteArchive(path);
            _ = archive.Load(site);
            game.MarkTime(10000);
            archive.Save(game);
            var reloaded = archive.Load(site);
            Ensure(reloaded.Tick == game.Tick && reloaded.Balance == game.Balance &&
                reloaded.Visitors.Count == game.Visitors.Count && reloaded.Building(facility) == game.Building(facility),
                "La reprise diffère de la partie enregistrée.");
            for (int i = 0; i < 300; i++)
            {
                game.Step();
                reloaded.Step();
                Ensure(game.Balance == reloaded.Balance && game.Served == reloaded.Served &&
                    game.Visitors.Count == reloaded.Visitors.Count &&
                    game.Level(facility, UpgradeKind.Capacity) == reloaded.Level(facility, UpgradeKind.Capacity),
                    "La simulation diverge après reprise.");
                for (int v = 0; v < game.Visitors.Count; v++)
                    Ensure(game.Visitors[v].id == reloaded.Visitors[v].id &&
                        game.Visitors[v].phase == reloaded.Visitors[v].phase &&
                        Vector3.Distance(game.Visitors[v].position, reloaded.Visitors[v].position) < .0001f,
                        "Un visiteur change d'identité, de phase ou de trajet après reprise.");
            }
            long before = reloaded.Balance;
            long credit = reloaded.CreditAbsence(10060);
            long expected = (long)((decimal)revenue * Math.Min(60, site.offlineLimitSeconds) * TycoonSession.Hz / (2 * reloaded.Tick));
            Ensure(credit == expected && reloaded.Balance == before + credit && reloaded.CreditAbsence(10060) == 0 &&
                reloaded.CreditAbsence(9999) == 0, "L'absence est créditée plusieurs fois.");
            archive.Save(reloaded);
            File.WriteAllText(Path.Combine(path, "site-b.sav"), "revision interrompue");
            var recovered = archive.Load(site);
            Ensure(archive.Recovered && recovered.Tick < reloaded.Tick, "La copie précédente n'a pas été restaurée.");
        }
        finally
        {
            if (Directory.Exists(path)) Directory.Delete(path, true);
        }
        Debug.Log($"Socle vérifié · {visits} paiements · file, achat, reprise, absence, secours.");
    }

    static void Ensure(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
