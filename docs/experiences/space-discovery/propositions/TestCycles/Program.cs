// Two adjacent risks: timing of the final seat, and paying twice on a reload.
// Isolated logical states on the real exported paths. No Unity or player data.
using MobileTycoon.Park;
using System.Text.Json;
using System.Security.Cryptography;

var json = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true, IgnoreReadOnlyFields = true };
var source = File.ReadAllBytes(args.Single());
var site = JsonSerializer.Deserialize<ParkSpec>(source, json);
int i = Array.FindIndex(site.facilities, f => f.id == "orbite");
var spec = site.facilities[i];
const int hz = ParkSession.Hz;
var errors = new List<string>();
Console.WriteLine($"Site SHA256 {Convert.ToHexString(SHA256.HashData(source))}");
void Check(bool ok, string error) { if (!ok) errors.Add(error); }

void Test(string name, int level, int seats, int boardingTick, bool works, int queue)
{
    const int origin = 300;
    var state = new ParkState {
        site = site.id, tick = origin, coins = site.startingCoins, nextCarAt = 999999,
        nextVisitor = seats + queue, ticket = seats + queue,
        facilities = Array.ConvertAll(site.facilities, x => new FacilityState { id=x.id, level=x.openLevel })
    };
    state.facilities[i].level = level;
    var p = new ParkSession(site,state);
    int slots = p.Slots(i);
    int fare = p.Now(i).Fare;
    Check(slots == (level == 1 ? 4 : 6), name + " capacity");
    // All but the last passenger are seated at relative tick zero.
    // Reconstruct the exported path as ParkSession.Set does.
    var pos = spec.levels[level-1].places[seats-1];
    var start = new P3(spec.queue[0],0,spec.queue[1]);
    var path = Line.Of(pos.access, spec.Origin, start, Line.Of(pos.ride, spec.Origin).At(0));
    float remaining = (boardingTick - .5f) * site.walkSpeed / hz;
    if (path.Length < remaining) throw new Exception("Test requires a longer access");
    for (int id=1; id<=seats+queue; ++id)
        state.visitors.Add(new Visitor {
            id=id, ticket=id, epoch=1, goal=i, paid=true, wants=1,
            from=site.facilities[p.Gate].leave, to=spec.door, since=origin,
            level=level, slot=id>seats ? -1 : id-1, fare=fare,
            phase=id>seats ? Phase.Queue : id==seats ? Phase.Access : Phase.Seated,
            along=id>seats ? (id-seats-1)*ParkSession.Pitch : id==seats ? path.Length-remaining : 0
        });
    p = new ParkSession(site,state);
    long before = p.Coins;
    var quote = p.Quote(Upgrade.Level, i);
    var sales = new HashSet<int>();
    long debit=0, income=0, departure=-1, last=-1, opened=-1;
    int purchases=0;
    p.Changed += e => {
        if (e.Index != i) return;
        if (e.Kind == ParkEventKind.Purchased) purchases++;
        if (e.Kind == ParkEventKind.Started && departure<0) departure = p.Tick-origin;
        if (e.Kind == ParkEventKind.Opened) opened = p.Tick-origin;
        if (e.Kind == ParkEventKind.Sale) {
            Check(sales.Add(e.Visitor) && e.Coins == fare, name+" duplicate or incorrect sale");
            income += e.Coins;
        }
    };
    if (works) {
        debit = quote.Cost;
        Check(quote.Available && p.Buy(quote) && !p.Buy(quote) && p.Coins==before-debit && p.Building(i),
              name+" double tap");
    }
    long due = works ? state.facilities[i].finishAt-origin : -1;
    int expected = boardingTick + (seats==slots ? 0 : 2*hz);
    int snapshot = boardingTick + 5;
    string Key(ParkSession g) => JsonSerializer.Serialize(new {
        g.Tick, g.Coins, g.State.earned, g.State.served, facility=g.State.facilities[i],
        active=g.Active(i), waiting=g.Waiting(i), reserved=g.Reserved(i),
        people=g.Visitors.Select(v=>new {v.id,v.ticket,v.goal,v.phase,v.level,v.slot,v.since,v.until,v.next,v.along,v.fare})
    },json);
    ParkSession resumed=null;
    for (int t=1;t<=expected+20*hz;t++) {
        p.Step();
        if (last<0 && p.Visitors[seats-1].phase!=Phase.Access) last=t;
        if (t==snapshot) {
            var bytes=JsonSerializer.SerializeToUtf8Bytes(p.State,json);
            resumed=new ParkSession(site,JsonSerializer.Deserialize<ParkState>(bytes,json));
            if (works) Check(resumed.Building(i) && !resumed.Buy(quote),name+" double spend on reload");
            Check(resumed.Waiting(i)==queue && resumed.Reserved(i)==queue,name+" queue after reload");
        }
        else resumed?.Step();
        if (resumed!=null && Key(p)!=Key(resumed)) {
            errors.Add(name+" reload mismatch at "+t);
            break;
        }
        if (p.Visitors.Count!=seats+queue) { errors.Add(name+" visitor count"); break; }
        if (sales.Count==seats && (!works || opened>=0)) break;
    }
    Check(last==boardingTick && departure==expected,name+" departure "+departure+" expected "+expected);
    Check(sales.SetEquals(Enumerable.Range(1,seats)) && income==seats*fare,name+" receipts");
    Check(p.Coins==before-debit+income && purchases==(works?1:0),name+" cash");
    if (works) Check(opened>departure && p.Slots(i)==6 && !p.Building(i),name+" extension");
    Console.WriteLine(JsonSerializer.Serialize(new {
        name,level,seats,slots,queue,last,departure,expected,due,snapshot,opened,
        before,debit,income,after=p.Coins,capacity=p.Slots(i),purchases
    }));
}

Test("partial-reset",1,2,45,false,0);
Test("full-upgrade",1,4,45,true,2);
Test("full-six",2,6,45,false,0);
Test("late-boarding",1,1,120,false,0);
Test("late-boarding-upgrade",1,1,120,true,0);
Console.WriteLine(JsonSerializer.Serialize(new {errors}));
return errors.Count==0 ? 0 : 1;
