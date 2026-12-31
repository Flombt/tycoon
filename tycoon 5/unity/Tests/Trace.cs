// Empreintes de l'état complet, à comparer ligne à ligne avec Tests/trace.js (sh Tests/comparer.sh).
using System;
using System.Collections.Generic;

namespace Orbitri.Tests
{
    static class Trace
    {
        static void Mark(string name, Session g) => Console.WriteLine($"{name} {g.State.Tick} {g.State.Coins} {g.State.Seed} {Store.Crc(g.State.Text())}");

        public static int Run()
        {
            var S = Site.Main;
            var p = new Plan(S);
            Console.WriteLine("plan " + Store.Crc(string.Join(" ", new List<double>(p.In.L) { p.Out.Length, p.Scan, p.Wreck, p.Line[0].S, p.Line[0].Yaw, p.Line[6].S, p.Line[6].U, p.Line[6].Yaw }.ConvertAll(Js.Text))));

            var g = new Session(S);
            Mark("neuve", g);
            Console.WriteLine(g.State.Text());
            g.State.Coins = 1000000000;
            long seed = 5;
            for (int k = 0; k < 400; k++)       // une usine poussée jusqu'au bout, une épave et la main du joueur
            {
                var b = g.Best;
                if (b.Count == 0) break;
                g.Buy(b[(int)((seed = seed * 16807 % 2147483647) % b.Count)]);
                if (k % 40 == 10) { g.State.Wallet.Offer = true; g.CallWreck(); }
                for (int i = 0; i < 14 * Site.HZ; i++)
                {
                    g.Step();
                    if (i % 90 == 0) { var it = g.State.Belt.Find(x => x.K != 0); if (it != null) g.Salvage(it.Id); }
                    if (i % Site.HZ == 0) g.State.Wallet.Second(1800000000 + g.State.Tick / Site.HZ);
                }
                g.Events.Clear();
                Mark("achat " + k, g);
            }
            Console.WriteLine(g.State.Text());
            g.Leave(); Mark("orbite", g);
            for (int i = 0; i < 300 * Site.HZ; i++) g.Step();
            Mark("plus tard", g);
            Console.WriteLine($"absence {g.Absence(1800000000)} {g.Absence(1800005000)}"); Mark("absence", g);
            for (int n = 0; n < 4; n++) Mark("complete " + n, Session.Complete(S, n));
            return 0;
        }
    }
}
