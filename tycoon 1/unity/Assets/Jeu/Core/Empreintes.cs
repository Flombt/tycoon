// Contrôle de fidélité, joué par Tests (.NET) et par l'épreuve du jeu compilé (Mono).
// Les mêmes parties que Tests/empreintes.js : si une seule décimale d'un seul champ diffère du web, l'empreinte change.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Usine
{
    public static class Empreintes
    {
        const int Hz = FactorySession.Hz;
        static uint h;
        static void Add(string t) { foreach (char c in t) h = (h ^ c) * 16777619; }
        static string Bits(double v) => BitConverter.DoubleToInt64Bits(v == 0 ? 0 : v).ToString("x16");
        static void Put(object o)
        {
            switch (o)
            {
                case JsonObject m: Add("{"); foreach (string k in m.Keys.OrderBy(k => k, StringComparer.Ordinal)) { Add(k); Put(m[k]); } Add("}"); break;
                case List<object> l: Add("["); foreach (var v in l) Put(v); Add("]"); break;
                case double d: Add(Bits(d)); break;
                case bool b: Add(b ? "true" : "false"); break;
                case string s: Add("\"" + s); break;
                default: Add("null"); break;
            }
        }
        static string Mark(FactorySession g)
        {
            h = 2166136261; Put(Json.Parse(g.Serialize())); uint state = h;
            h = 2166136261;
            void Place(Placement p) { Add(Bits(p.x)); Add(Bits(p.z)); Add(Bits(p.dx)); Add(Bits(p.dz)); }
            foreach (var c in g.state.cars) Place(g.PlaceCar(c, .37));
            foreach (var v in g.state.clients) Place(g.PlaceClient(v, .37));
            return $"{state:x8} {h:x8} {g.Coins} {g.state.cars.Count} {g.state.clients.Count}";
        }
        static void Play(FactorySession g, int minutes)
        {
            void Buy_(Buy k, int i) => g.Purchase(g.Offer(k, i));
            for (int s = 0; s < minutes * 60; s++)
            {
                Run(g, 1); Buy_(Buy.Zone, g.state.zones); Buy_(Buy.Parking, 0);
                for (int i = 0; i < g.n; i++) { Buy_(Buy.Level, i); Buy_(Buy.Speed, i); Buy_(Buy.Fare, i); }
            }
        }
        static void Run(FactorySession g, int s) { for (int i = s * Hz; i > 0; i--) g.Step(); }

        public static void Run(Action<string> write)
        {
            var site = Site.Create();
            var a = new FactorySession(site, null);
            for (int m = 0; m <= 30; m += 2) { write($"neuve {m} {Mark(a)}"); Run(a, 120); }
            var b = new FactorySession(site, null, unlimited: true);
            for (int m = 1; m <= 8; m++) { Play(b, 1); if (m == 5) b.state.wallet.queue = 50; write($"achats {m} {Mark(b)}"); }
            b = new FactorySession(site, FactoryState.Read(b.Serialize()), unlimited: true); Run(b, 120); write($"reprise {Mark(b)}");
            b.StartSeason(); write($"saison {Mark(b)}");
            Play(b, 3); write($"saison 3 {Mark(b)}");
            var c = FactorySession.Complete(site); write($"complete {Mark(c)}");
            Run(c, 600); write($"complete 10 {Mark(c)}");
        }
    }
}
