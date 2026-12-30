using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using MobileTycoon.Mechanics;

Console.OutputEncoding = Encoding.UTF8;
bool measure = args.Contains("--minute", StringComparer.Ordinal);
string[] selected = args.Where(a => a != "--minute").Distinct(StringComparer.Ordinal).ToArray();
if (selected.Any(a => !TransportPrototype.Modes.Contains(a)))
{
    Console.Error.WriteLine("Choisir marina, ferroviaire ou aeroport. Sans nom, contrôler les trois. Ajouter --minute pour comparer les achats.");
    return 2;
}

IEnumerable<string> modes = selected.Length == 0 ? TransportPrototype.Modes : selected;
int failures = 0;
foreach (string mode in modes)
{
    foreach (var check in TransportChecks.Run(mode))
    {
        Console.WriteLine($"{mode} {check.Id} {(check.Passed ? "OK" : "ÉCHEC")} · {check.Evidence}");
        if (!check.Passed) failures++;
    }
    if (measure)
    {
        var baseline = FirstMinute(mode);
        var capacity = FirstMinute(mode, TransportUpgrade.Capacity);
        var cadence = FirstMinute(mode, TransportUpgrade.Cadence);
        Console.WriteLine($"{mode} · témoin {baseline.completed}, capacité {capacity.completed}, cadence {cadence.completed} services en 60 s");
        Console.WriteLine($"Demande × secondes en attente · témoin {baseline.queueSeconds:F0}, capacité {capacity.queueSeconds:F0}, cadence {cadence.queueSeconds:F0}");
        if (baseline.firstSale == 0 || !capacity.purchased || !cadence.purchased ||
            !Progress(baseline, capacity) || !Progress(baseline, cadence))
        {
            Console.Error.WriteLine($"{mode} · Premier achat indisponible ou dépourvu d’effet sur le débit ou l’attente.");
            failures++;
        }
    }
}
return failures == 0 ? 0 : 1;

static bool Progress((int completed, double queueSeconds, int firstSale, bool purchased) baseline,
    (int completed, double queueSeconds, int firstSale, bool purchased) upgraded) =>
    upgraded.completed > baseline.completed || upgraded.queueSeconds < baseline.queueSeconds;

static (int completed, double queueSeconds, int firstSale, bool purchased) FirstMinute(string mode, TransportUpgrade? upgrade = null)
{
    var run = TransportPrototype.Create(mode);
    int queueTicks = 0, firstSale = 0;
    bool purchased = false;
    for (int i = 0; i < 60 * TransportPrototype.TicksPerSecond; i++)
    {
        run.Step();
        queueTicks += run.Waiting;
        if (firstSale != 0 || run.Completed == 0) continue;
        firstSale = run.Tick;
        if (upgrade.HasValue) purchased = run.Buy(upgrade.Value);
    }
    return (run.Completed, queueTicks / (double)TransportPrototype.TicksPerSecond, firstSale, purchased);
}
