using System;
using System.Collections.Generic;
using MobileTycoon;
using UnityEngine;

namespace MobileTycoon.Park
{
    // The public of a stand: the same people as in the park, drawn in the same calls.
    // Nobody is ever a statue. Seats fill up as the park does, people walk in through the
    // door, follow the leading vehicle with their eyes, stand up, clap, wave, then leave.
    public sealed partial class ParkCrowd
    {
        // x, floor height, z and heading of each seat; door and foot of the aisle when people walk in.
        internal sealed class StandSpec { public int ride; public Vector4[] seats; public Vector3 door, foot; public float aisle; public bool path; }

        sealed class Fan
        {
            public Vector3 seat, at;
            public float yaw, turn, seed, size, walk, length, head, phase, oldPhase, blend = 1, rise;
            public int outfit, clip, old, prop;
            public bool wanted, inside;
            public Vector3 wasAt;           // how this person stood half a second ago
            public float wasPhase, wasHead;
            public int wasClip = -1;
            public bool moved;
        }

        sealed class Stand { public StandSpec spec; public Fan[] fans; public bool open, settled, running; public float cheer, next, sampled = -1; public int count, seen, alive; }

        const float FansPerVisitor = .55f, FullStand = .86f, FanPace = 1.7f, Dip = .25f;
        readonly Dictionary<int, Stand> stands = new Dictionary<int, Stand>();
        int supporters;

        internal void Audience(int key, StandSpec spec)
        {
            if (spec == null || spec.seats == null || spec.seats.Length == 0) { stands.Remove(key); return; }
            var stand = stands[key] = new Stand { spec = spec, fans = new Fan[spec.seats.Length] };
            for (int i = 0; i < stand.fans.Length; i++)
            {
                var s = spec.seats[i];
                float seed = Fraction((key * 7 + i + 1) * .61803f), other = Fraction(seed * 57.31f);
                var fan = stand.fans[i] = new Fan { seat = new Vector3(s.x, s.y, s.z), yaw = s.w, seed = seed, size = .93f + .12f * other };
                // One in three carries something: a flag, a giant hand or pompoms.
                fan.prop = supporters > 0 && i % 3 == 1 ? 1 + i / 3 % supporters : 0;
                fan.outfit = fan.prop > 0 ? town + park + (employee >= 0 ? 1 : 0) + fan.prop - 1 : (i * 7 + key * 3) % Math.Max(1, town);
                fan.length = spec.path ? Path(stand, fan, float.MaxValue, out _, out _) : 1;
            }
        }

        internal void Open(int key, bool open) { if (stands.TryGetValue(key, out var stand)) stand.open = open; }

        static float Fraction(float x) => x - Mathf.Floor(x);

        // Door, foot of the aisle, its row, then along the row.
        static float Path(Stand stand, Fan fan, float travelled, out Vector3 at, out Vector3 way)
        {
            var s = stand.spec;
            float left = travelled, total = 0;
            var from = s.door;
            at = from; way = Vector3.back;
            for (int leg = 0; leg < 4; leg++)
            {
                var to = leg == 0 ? new Vector3(s.door.x, 0, s.foot.z) : leg == 1 ? s.foot : leg == 2 ? new Vector3(s.aisle, fan.seat.y, fan.seat.z) : fan.seat;
                float d = Vector3.Distance(from, to);
                if (d < .01f) continue;
                total += d;
                if (left >= 0) { at = Vector3.Lerp(from, to, Mathf.Clamp01(left / d)); way = to - from; }
                left -= d;
                from = to;
            }
            return total;
        }

        int seatedPublic, seatedMoving;
        internal int Fans => seatedPublic;
        // Measured, not assumed: only those whose pose, head or place really changed over the last half second of the player's clock.
        internal int FansMoving => seatedMoving;

        // Every open stand, in the scenery or in a building, whose public does not move.
        internal int FrozenStands
        {
            get
            {
                int n = 0;
                foreach (var stand in stands.Values) if (stand.open && stand.seen >= 3 && stand.alive < Mathf.Max(1, stand.seen / 5)) n++;
                return n;
            }
        }

        static bool Stirred(Fan f)
        {
            float beat = Mathf.Abs(f.phase - f.wasPhase);
            bool moved = f.wasClip >= 0 && (f.clip != f.wasClip || Mathf.Min(beat, 1 - beat) > .02f || Mathf.Abs(f.head - f.wasHead) > 1.5f || (f.at - f.wasAt).sqrMagnitude > .0004f);
            f.wasPhase = f.phase; f.wasHead = f.head; f.wasClip = f.clip; f.wasAt = f.at;
            return moved;
        }

        void Applaud(float time, float delta, bool reduced)
        {
            seatedPublic = seatedMoving = 0;
            if (captured == null) return;
            foreach (var pair in stands)
            {
                var stand = pair.Value;
                if (!stand.open) { stand.settled = false; continue; }
                int visitors = 0, ride = stand.spec.ride;
                foreach (var guest in captured.Visitors)
                    if (guest.paid && !guest.leaving) visitors++;
                int seats = Mathf.FloorToInt(stand.fans.Length * FullStand);
                int want = Mathf.Min(seats, Mathf.RoundToInt(visitors * FansPerVisitor));
                if (!stand.settled)
                {
                    // A saved park comes back with its public already seated. A new one opens empty.
                    stand.settled = true;
                    stand.count = want;
                    for (int i = 0; i < stand.fans.Length; i++) { var f = stand.fans[Spread(i, stand.fans.Length)]; f.wanted = f.inside = i < want; f.walk = f.wanted ? f.length : 0; f.clip = f.old = Find("tribune"); f.blend = 1; f.rise = 0; }
                }
                else if (time >= stand.next && Mathf.Abs(want - stand.count) > (stand.count == 0 || want == 0 ? 0 : 1))
                {
                    stand.next = time + .7f + .9f * Fraction(time * 3.7f);
                    int i = stand.count < want ? stand.count++ : --stand.count;
                    var f = stand.fans[Spread(i, stand.fans.Length)];
                    f.wanted = i < stand.count;
                    f.inside = true;
                }
                bool running = ride >= 0 && captured.State.facilities[ride].runUntil > captured.Tick;
                if (stand.running && !running) stand.cheer = time + 5;       // the finish line
                stand.running = running;
                bool chase = Leader(ride, out var focus);
                float ola = Mathf.Repeat(time, 47) * 5.5f - 12, clock = Time.unscaledTime;
                bool sample = clock >= stand.sampled + .5f;
                if (sample) stand.sampled = clock;
                stand.seen = stand.alive = 0;
                foreach (var f in stand.fans)
                {
                    if (!f.inside) continue;
                    float goal = f.wanted ? f.length : 0;
                    if (stand.spec.path) f.walk = Mathf.MoveTowards(f.walk, goal, delta * FanPace); else f.walk = Mathf.MoveTowards(f.walk, goal, delta * 2.5f);
                    if (!f.wanted && f.walk <= 0) { f.inside = false; continue; }
                    bool walking = stand.spec.path && f.walk < f.length - .02f;
                    string act = "marche";
                    if (walking) { Path(stand, f, f.walk, out f.at, out var way); f.turn = Mathf.LerpAngle(f.turn, Yaw(f.wanted ? way : -way, f.turn), 1 - Mathf.Exp(-9 * delta)); }
                    else
                    {
                        f.at = f.seat;
                        f.turn = Mathf.LerpAngle(f.turn, f.yaw, 1 - Mathf.Exp(-7 * delta));
                        act = reduced ? "tribune" : Mood(f, stand, time, ola);
                    }
                    bool up = act != "tribune" && act != "agite";
                    f.rise = Mathf.MoveTowards(f.rise, up ? 1 : 0, delta * 4.5f);
                    int clip = clips.TryGetValue(act, out int found) ? found : Find(act == "tribune" || act == "agite" ? "assis" : act == "marche" ? "marche" : "joie");
                    if (clip != f.clip) { f.old = f.clip; f.oldPhase = f.phase; f.blend = 0; f.clip = clip; }
                    f.blend = Mathf.Min(1, f.blend + delta * 5);
                    float beat = tempo[f.clip];
                    f.phase = Mathf.Repeat(f.phase + (beat == 0 ? FanPace * delta / Stride : beat * delta * (reduced ? .5f : .85f + .3f * f.seed)), 1);
                    // The head follows the leader, each with its own small delay.
                    float look = 0;
                    if (!walking && chase) look = Mathf.Clamp(Mathf.DeltaAngle(f.turn, Yaw(focus - f.at, f.turn)), -62, 62);
                    else if (!walking) look = 34 * Mathf.Sin(time * (.35f + .3f * f.seed) + f.seed * 40);
                    f.head = Mathf.Lerp(f.head, reduced ? look * .4f : look, 1 - Mathf.Exp(-(2.5f + 4 * f.seed) * delta));
                    float hop = act == "acclame" ? .09f * Mathf.Abs(Mathf.Sin(f.phase * Mathf.PI * 2)) : 0;
                    float shown = stand.spec.path ? Mathf.Clamp01(f.walk * 2) : Mathf.SmoothStep(0, 1, f.walk);
                    var at = f.at + Vector3.up * (hop - Dip * f.size * (1 - f.rise));
                    places[f.outfit].Add(Matrix4x4.TRS(at, Quaternion.Euler(0, f.turn, 0), Vector3.one * (f.size * shown)));
                    var state = State(f.clip, f.phase, f.old, f.oldPhase, f.blend);
                    state.w = f.head * Mathf.Deg2Rad;
                    states[f.outfit].Add(state);
                    seatedPublic++;
                    if (sample) f.moved = Stirred(f);
                    stand.seen++;
                    if (f.moved) { stand.alive++; seatedMoving++; }
                }
            }
        }

        // Seated most of the time. Each has their own rhythm, a wave runs along the rows, a finish lifts nearly everybody.
        static string Mood(Fan f, Stand stand, float time, float ola)
        {
            float wave = Mathf.Abs(f.seat.x - stand.spec.seats[0].x - ola);
            if (wave < 1.1f) return "acclame";
            float mine = Fraction(f.seed * 91.7f);
            if (time < stand.cheer - 1.6f * mine) return mine < .55f ? "acclame" : mine < .9f ? "applaudit" : "agite";
            float u = Mathf.Repeat(time + f.seed * 60, 13 + 11 * mine);
            if (f.prop == 1) return u < 6.5f ? "agite" : u < 8.2f && stand.running ? "acclame" : "tribune";
            if (f.prop > 1) return u < 3.4f ? "acclame" : u < 5.5f ? "agite" : "tribune";
            if (u < 2.8f) return mine < .62f ? "applaudit" : "acclame";
            return "tribune";
        }

        // Seats fill here and there. The step shares no divisor with the number of seats, so that every seat is met exactly once.
        static int Spread(int i, int n)
        {
            int step = n > 12 ? 7 : 1;
            while (Divisor(step, n) > 1) step++;
            return i * step % n;
        }
        static int Divisor(int a, int b) { while (b != 0) (a, b) = (b, a % b); return a; }

        int leading = -1;
        bool Leader(int ride, out Vector3 at)
        {
            at = default;
            if (ride < 0) return false;
            if (leading >= 0 && actors.TryGetValue(leading, out var kept) && kept.seen == tick && kept.prop != null && kept.pace > 1e-4f) { at = kept.to; return true; }
            leading = -1;
            var all = captured.Visitors;
            for (int i = 0; i < all.Count; i++)
                if (all[i].goal == ride && all[i].phase == Phase.Ride && actors.TryGetValue(all[i].id, out var a)) { leading = all[i].id; at = a.to; return true; }
            return false;
        }
    }
}
