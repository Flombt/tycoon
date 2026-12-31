using System;
using System.IO;
using System.Text;

namespace Vallee
{
    // La force de chaque effet, tranche par tranche de 20 ms. Témoin : Tests/son.js, dans la console du jeu web.
    static class Noise
    {
        public static int Run(string folder)
        {
            var b = new StringBuilder();
            foreach (string name in new[] { "achat", "ouvert", "objectif", "refus", "traineau", "touche", "musique" })
            {
                var set = new Settings { musique = name == "musique" ? 40 : 0, effets = 70 };
                var s = new Sound(set, 48000, 1);
                s.Wake();
                if (name == "musique") s.Probe(); else s.Fx(name);
                var data = new float[48000 * 2];
                s.Render(data, 1);
                b.Append(name);
                for (int i = 0; i < 100; i++) { double e = 0; for (int k = 0; k < 960; k++) e += (double)data[i * 960 + k] * data[i * 960 + k]; b.Append(' ').Append(Math.Sqrt(e / 960).ToString("0.0000", Js.Inv)); }
                b.Append('\n');
            }
            File.WriteAllText(Path.Combine(folder, "son.cs.txt"), b.ToString());
            Console.WriteLine("son.cs.txt écrit");
            return Retune();
        }
        // Brancher un casque peut faire passer la sortie de 48 000 à 44 100 Hz pendant une note : hauteur et moment doivent tenir.
        static int Retune()
        {
            double Pitch(float[] d, int rate) { int n = 0; for (int i = 1; i < d.Length; i++) if (d[i - 1] <= 0 && d[i] > 0) n++; return n * (double)rate / d.Length; }
            var s = new Sound(new Settings { musique = 0, effets = 70 }, 48000, 1);
            s.Wake();
            s.Fx("achat");
            var skip = new float[9600]; s.Render(skip, 1);
            var a = new float[4800]; s.Render(a, 1);
            double t0 = s.Played / 48000.0;
            s.Retune(44100);
            double t1 = s.Played / 44100.0;
            var b = new float[4410]; s.Render(b, 1);
            double f0 = Pitch(a, 48000), f1 = Pitch(b, 44100);
            bool ok = Math.Abs(f0 - f1) <= 20 && f0 > 200 && Math.Abs(t0 - t1) < .001;
            Console.WriteLine((ok ? "ok      " : "ÉCHEC   ") + $"changement de cadence : {f0:0} Hz puis {f1:0} Hz, à {t0:0.000} s puis {t1:0.000} s");
            return ok ? 0 : 1;
        }
    }
}
