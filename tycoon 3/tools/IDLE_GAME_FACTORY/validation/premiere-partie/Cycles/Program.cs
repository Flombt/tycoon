using System;
using System.IO;
using System.Text.Json;
using MobileTycoon.Park;

if (args.Length != 1) throw new ArgumentException("Indiquer le chemin de Fabrique/Site.json");
var spec = JsonSerializer.Deserialize<ParkSpec>(File.ReadAllText(args[0]), new JsonSerializerOptions { IncludeFields = true });
spec.warmSeconds = 0;
int ride = Array.FindIndex(spec.facilities, f => f.batch && f.role == "activity" && f.levels[0].slots >= 3);
if (ride < 0 || !spec.facilities[ride].batch) throw new Exception("Choisir un Site.json avec un manège collectif de trois places ou plus au premier niveau");
int slotCount = spec.facilities[ride].levels[0].slots;
int gate = Array.FindIndex(spec.facilities, f => f.role == "entrance");

static void Need(bool condition, string label)
{
    if (!condition) throw new Exception(label);
}

Visitor Person(int index, int slot, Phase phase, long since)
{
    int door = spec.facilities[index].door;
    return new Visitor
    {
        id = slot + 1, goal = index, slot = slot, phase = phase, since = since,
        along = phase == Phase.Access ? 10000 : 0, epoch = 1, level = 1,
        from = door, to = door, paid = index != gate, wants = 1
    };
}

ParkState Prepare(long tick, params Visitor[] guests)
{
    var state = new ParkSession(spec).State;
    state.tick = tick;
    state.nextCarAt = long.MaxValue;
    state.facilities[ride].level = 1;
    state.visitors.AddRange(guests);
    state.nextVisitor = guests.Length;
    return state;
}

var old = Prepare(200, Person(ride, 0, Phase.Seated, 190));
old.facilities[ride].boardAt = 170;
var quiet = new ParkSession(spec, old);
for (int tick = 201; tick < 250; tick++)
{
    quiet.Step();
    Need(old.facilities[ride].runUntil == 0, "Départ prématuré après reprise");
}
quiet.Step();
Need(quiet.Visitors[0].phase == Phase.Ride && quiet.Visitors[0].since == 250, "Départ différent de 60 ticks après l'assise");
Console.WriteLine("OK délai partiel exact et reprise d’un ancien embarquement");

if (spec.facilities[ride].levels.Length > 1)
{
    var works = Prepare(200, Person(ride, 0, Phase.Seated, 190));
    works.facilities[ride].finishAt = 210;
    var activeWorks = new ParkSession(spec, works);
    while (activeWorks.Tick < 220)
    {
        activeWorks.Step();
        Need(works.facilities[ride].runUntil == 0, "Fin de chantier : départ partiel anticipé");
    }
    Need(works.facilities[ride].draining, "Le chantier devrait attendre la fin du service");

    var fields = new JsonSerializerOptions { IncludeFields = true };
    var copy = JsonSerializer.Deserialize<ParkState>(JsonSerializer.SerializeToUtf8Bytes(works, fields), fields);
    var restored = new ParkSession(spec, copy);
    while (activeWorks.Tick < 249)
    {
        activeWorks.Step();
        restored.Step();
        Need(works.facilities[ride].runUntil == 0 && copy.facilities[ride].runUntil == 0,
            "Le délai partiel se termine trop tôt, avec ou sans reprise");
    }
    activeWorks.Step();
    restored.Step();
    Need(activeWorks.Visitors[0].phase == Phase.Ride && activeWorks.Visitors[0].since == 250 &&
         restored.Visitors[0].phase == Phase.Ride && restored.Visitors[0].since == 250,
         "Le chantier ou le rechargement modifie le départ partiel");
    Need(activeWorks.Building(ride) && restored.Building(ride), "Le niveau a changé pendant le service");
    Need(works.facilities[ride].runUntil == old.facilities[ride].runUntil &&
         copy.facilities[ride].runUntil == old.facilities[ride].runUntil,
         "Durée du dernier tour modifiée par les travaux ou la reprise");
    Console.WriteLine("OK chantier en attente et délai partiel identique après reprise");
}


var joined = Prepare(259, Person(ride, 0, Phase.Seated, 200), Person(ride, 1, Phase.Access, 259));
var reset = new ParkSession(spec, joined);
reset.Step();
Need(joined.facilities[ride].boardAt == 260 && joined.facilities[ride].runUntil == 0, "Le nouvel arrivé ne reporte pas le départ");
for (int tick = 261; tick < 320; tick++)
{
    reset.Step();
    Need(joined.facilities[ride].runUntil == 0, "Le délai d’inactivité reporté est trop court");
}
reset.Step();
Need(reset.Visitors[0].since == 320 && reset.Visitors[1].since == 320, "Départ non groupé");
Console.WriteLine("OK nouvel arrivé au dernier tick et départ commun reporté");

var full = new Visitor[slotCount];
for (int s = 0; s < full.Length; s++)
    full[s] = Person(ride, s, s == full.Length - 1 ? Phase.Access : Phase.Seated, 200);
var ready = Prepare(200, full);
var filled = new ParkSession(spec, ready);
filled.Step();
Need(ready.facilities[ride].runUntil > 201, "Plein resté à quai");
foreach (var guest in filled.Visitors)
    Need(guest.phase == Phase.Ride && guest.since == 201, "Pas de départ au dernier siège");
Console.WriteLine("OK plein parti le tick du dernier siège");

var counter = new ParkSession(spec, Prepare(200, Person(gate, 0, Phase.Access, 200)));
counter.Step();
Need(counter.Visitors[0].phase == Phase.Ride && counter.Visitors[0].until > 201 && !counter.IsCyclicRide(gate), "Rythme individuel du guichet modifié");
Console.WriteLine("OK service individuel au guichet");

var late = Person(ride, 1, Phase.Queue, 220);
late.slot = -1;
late.ticket = 1;
var almost = Prepare(258, Person(ride, 0, Phase.Seated, 200), late);
almost.ticket = 1;
var boarding = new ParkSession(spec, almost);
boarding.Step();
Need(late.phase == Phase.Queue, "Admission trop tardive");
boarding.Step();
Need(boarding.Visitors[0].phase == Phase.Ride && boarding.Visitors[0].since == 260, "Départ bloqué par le client en attente");
Console.WriteLine("OK arrivée trop tardive gardée en file, départ à deux secondes");

// Une file pleine remplit le manège, même quand les places du fond sont loin de l'entrée.
foreach (int level in new[] { 1, spec.facilities[ride].levels.Length })
{
    int inLine = Math.Min(spec.facilities[ride].levels[level - 1].slots, new ParkSession(spec).Preview(ride, level, 1, 1).Queue);
    var crowd = new Visitor[inLine];
    for (int n = 0; n < inLine; n++)
    {
        crowd[n] = Person(ride, n, Phase.Queue, 200);
        crowd[n].slot = -1;
        crowd[n].ticket = n + 1;
    }
    var line = Prepare(200, crowd);
    line.ticket = inLine;
    line.facilities[ride].level = level;
    var packed = new ParkSession(spec, line);
    for (int n = 0; n < 60 * ParkSession.Hz && line.facilities[ride].runUntil == 0; n++) packed.Step();
    Need(line.facilities[ride].runUntil != 0, "Le manège ne part jamais");
    Need(packed.Active(ride) == inLine, $"Niveau {level} : départ avec {packed.Active(ride)} personnes alors que {inLine} attendaient");
}
Console.WriteLine("OK file pleine embarquée en un seul départ");

// La file construite n'a que deux places pour trois sièges ou plus.
spec.facilities[ride].levels[0].queue = 2;
var shortQueue = Prepare(200, Person(ride, 0, Phase.Queue, 200), Person(ride, 1, Phase.Queue, 200));
foreach (var guest in shortQueue.visitors) { guest.slot = -1; guest.ticket = ++shortQueue.ticket; }
var partial = new ParkSession(spec, shortQueue) { ArrivalsClosed = true };
Need(partial.QueuePlaces(ride) == 2, "File témoin plus courte que prévu");
long lastSeat = 0;
for (int n = 0; n < 60 * ParkSession.Hz && shortQueue.facilities[ride].runUntil == 0; n++)
{
    partial.Step();
    foreach (var guest in partial.Visitors)
        if (guest.phase == Phase.Seated) lastSeat = Math.Max(lastSeat, guest.since);
}
Need(lastSeat > 0 && shortQueue.facilities[ride].runUntil > partial.Tick &&
     partial.Tick - lastSeat == 2 * ParkSession.Hz && partial.Active(ride) == 2,
     "Le dernier siège disponible dans la file doit être servi, avec le délai du départ partiel");
Console.WriteLine("OK file limitée à deux personnes et départ partiel");
