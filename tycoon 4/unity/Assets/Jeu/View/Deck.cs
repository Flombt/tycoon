// Le grand clavier : chaque touche physique du joueur enfonce la sienne à l'écran (portage de js/view/deck.js).
using System;
using System.Collections.Generic;
using System.Linq;

namespace Thock
{
    public sealed class Deck
    {
        public sealed class Key { public string code; public double w, x, z, y, v, glow, fall = -9; public bool held; public int mod; }
        struct Wave { public double x, z, t, h; }
        static readonly Dictionary<string, string> AZERTY = new Dictionary<string, string> { ["KeyQ"] = "A", ["KeyW"] = "Z", ["KeyA"] = "Q", ["KeyZ"] = "W", ["Semicolon"] = "M", ["KeyM"] = "," };
        static readonly Dictionary<string, string> NAMES = new Dictionary<string, string>
        {
            ["Backquote"] = "Échap", ["Escape"] = "Échap", ["Minus"] = ")", ["Equal"] = "=", ["Backspace"] = "⌫", ["Tab"] = "Tab", ["BracketLeft"] = "^", ["BracketRight"] = "$", ["Backslash"] = "*", ["CapsLock"] = "Verr", ["Quote"] = "ù", ["Enter"] = "Entrée", ["ShiftLeft"] = "Maj", ["ShiftRight"] = "Maj",
            ["IntlBackslash"] = "<", ["Comma"] = ";", ["Period"] = ":", ["Slash"] = "!", ["ControlLeft"] = "Ctrl", ["ControlRight"] = "Ctrl", ["AltLeft"] = "Alt", ["AltRight"] = "Alt", ["MetaLeft"] = "Cmd", ["MetaRight"] = "Cmd", ["ContextMenu"] = "Fn"
        };
        public static readonly string[] LABELS = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789".Select(c => c.ToString()).Concat(new[] { "Échap", "Tab", "Verr", "Maj", "Ctrl", "Alt", "Cmd", "Fn", "Entrée", "⌫", ",", ";", ":", "=", "-", ")", "^", "$", "*", "<", "⇧", "⏎", "²", "'", "!", "/", ".", "ù" }).ToArray();
        static readonly Dictionary<string, int> GLYPH = LABELS.Select((t, i) => (t, i)).ToDictionary(o => o.t, o => o.i);
        static string Base(string code) => AZERTY.TryGetValue(code, out var a) ? a : code.StartsWith("Key", StringComparison.Ordinal) ? code.Substring(3) : code.StartsWith("Digit", StringComparison.Ordinal) ? code.Substring(5) : NAMES.TryGetValue(code, out a) ? a : "";
        static IEnumerable<(string, double)> K(string s) => s.Select(c => ("Key" + c, 1.0));
        static (string, double)[] Row(params object[] parts) => parts.SelectMany(p => p is IEnumerable<(string, double)> many ? many : new[] { ((string, double))p }).ToArray();
        static readonly (string, double)[][] FULL =
        {
            Row(("Escape", 1.0), "1234567890".Select(c => ("Digit" + c, 1.0)), ("Minus", 1.0), ("Equal", 1.0), ("Backspace", 2.0)),
            Row(("Tab", 1.5), K("QWERTYUIOP"), ("BracketLeft", 1.0), ("BracketRight", 1.0), ("Backslash", 1.5)),
            Row(("CapsLock", 1.75), K("ASDFGHJKL"), ("Semicolon", 1.0), ("Quote", 1.0), ("Enter", 2.25)),
            Row(("ShiftLeft", 1.25), ("IntlBackslash", 1.0), K("ZXCVBNM"), ("Comma", 1.0), ("Period", 1.0), ("Slash", 1.0), ("ShiftRight", 2.75)),
            Row(("ControlLeft", 1.25), ("AltLeft", 1.25), ("MetaLeft", 1.25), ("Space", 6.25), ("MetaRight", 1.25), ("AltRight", 1.25), ("ContextMenu", 1.25), ("ControlRight", 1.25))
        };
        // Petite largeur : dix touches par rangée, assez larges pour le pouce
        static readonly (string, double)[][] SMALL = { Row(K("QWERTYUIOP")), Row(K("ASDFGHJKL"), ("Semicolon", 1.0)), Row(("ShiftLeft", 1.5), K("ZXCVBNM"), ("Backspace", 1.5)), Row(("ControlLeft", 1.5), ("Space", 5.5), ("Enter", 3.0)) };
        static readonly string[] LETTERS = { "Key", "Digit", "Space", "Comma", "Period", "Slash", "Semicolon", "Quote", "Bracket", "Minus", "Equal", "Backslash", "IntlB" };

        public readonly Scene scene = new Scene(500); public readonly Lens cam = new Lens(0, 1.02) { sun = new V3(-0.35, 0.86, 0.40).Norm };
        readonly Dictionary<string, string> learned = new Dictionary<string, string>(); readonly List<Wave> waves = new List<Wave>(); readonly Random dice = new Random();
        public Key[] keys; public readonly Dictionary<string, Key> map = new Dictionary<string, Key>(); public int cols, rows; public double time; public bool small; bool ready;

        public Deck() { Set(false); }
        public void Set(bool s)
        {
            if (ready && small == s) return; ready = true; small = s; map.Clear(); var list = new List<Key>(); var plan = s ? SMALL : FULL; cols = s ? 10 : 15; rows = plan.Length;
            for (int z = 0; z < rows; z++) { double x = -cols / 2.0; foreach (var (code, w) in plan[z]) { var k = new Key { code = code, w = w, x = x + w / 2, z = z - (rows - 1) / 2.0, mod = code == "Enter" || code == "Escape" ? 2 : LETTERS.Any(p => code.StartsWith(p, StringComparison.Ordinal)) ? 0 : 1 }; list.Add(k); map[code] = k; x += w; } }
            keys = list.ToArray();
        }
        public string Label(string code) => learned.TryGetValue(code, out var l) ? l : Base(code);
        public char Letter(string code) { string l = Label(code); return l.Length == 1 && l[0] >= 'A' && l[0] <= 'Z' ? l[0] : '\0'; }
        // La vraie disposition du joueur : donnée par le système au lancement, corrigée à la frappe.
        public void Learn(string code, char letter) { string l = letter.ToString(); if (Label(code) != l) learned[code] = l; }
        public Key Find(char letter) { foreach (var k in keys) { string l = Label(k.code); if (l.Length == 1 && l[0] == letter) return k; } return null; }

        public Key Down(string code)
        {
            if (!map.TryGetValue(code, out var k)) k = keys[dice.Next(keys.Length)];
            k.held = true; k.fall = time; waves.Add(new Wave { x = k.x, z = k.z, h = dice.NextDouble() }); if (waves.Count > 9) waves.RemoveAt(0); return k;
        }
        public void Up(Key k) { k.held = false; }
        public void ReleaseAll() { foreach (var k in keys) k.held = false; }
        public Key Pick(double px, double py) { cam.Ground(px, py, 0.5, out double x, out double z); foreach (var k in keys) if (Math.Abs(x - k.x) <= k.w / 2 && Math.Abs(z - k.z) <= 0.5) return k; return null; }

        public void Update(double dt, View view)
        {
            time += dt;
            foreach (var k in keys)
            {
                double goal = k.held || time - k.fall < 0.045 ? -0.30 : 0;
                if (goal < 0) { k.y += (goal - k.y) * Math.Min(1, dt * 60); k.v = 0; } else { k.v += (-k.y * 900 - k.v * 34) * dt; k.y += k.v * dt; if (double.IsNaN(k.y) || Math.Abs(k.y) > 1) k.y = k.v = 0; }
                k.glow = Math.Max(0, k.glow - dt * 2.4);
            }
            for (int i = 0; i < waves.Count; i++) { var w = waves[i]; w.t += dt; waves[i] = w; }
            while (waves.Count > 0 && waves[0].t > 1.5) waves.RemoveAt(0);
            double needW = cols + (small ? 0.5 : 1.6), needH = (rows + 0.9) * Math.Sin(cam.pitch) + 1.1;
            cam.height = Math.Max(needH, needW * view.h / view.w); cam.z = 0.05; cam.Update(view, Math.Max(10, cols * 0.72));
        }

        public void Build(Session session, V3[] kit, Workshop world)
        {
            var G = scene; double t = time; var st = session.state; bool frenzy = session.frenzy > 0; double boost = session.ComboBoost; G.Clear();
            double hw = cols + (small ? 0.36 : 0.7), hd = rows + (small ? 0.36 : 0.7); V3 dark = Tint.Mix(kit[3], Tint.Rgb("#15181c"), 0.55), mat = Tint.Rgb(world.mat);
            G.Box(0, -1.55, 0.2, 90, 0.5, cam.height * 1.5, mat, 0.35, 0, 1, -1, 0.05);
            double hz = -cam.height * 0.75 + 0.2; G.Box(0, -1.3, hz + 0.12, 90, 0.06, 0.09, Tint.Mix(mat, Tint.Rgb("#ffffff"), 0.4), 0.02, 0, 1, -1, 0);
            G.Box(0, -0.78, 0, hw, 1.05, hd, kit[3], 0.24, 0, 1, -1, 0.6); G.Box(0, -0.24, 0, hw - 0.28, 0.08, hd - 0.28, dark, 0.03, 0, 1, -1, 0.2);
            var next = Find(session.Word[st.typed]); bool full = st.charge >= 100;
            foreach (var k in keys)
            {
                double e = k.glow, hue = 0.55;
                foreach (var w in waves) { double d = Num.Hypot(k.x - w.x, k.z - w.z) - w.t * 13, g = Math.Exp(-(d * d) * 0.55) * Math.Max(0, 1 - w.t / 1.1) * (0.35 + 0.65 * boost); if (g > 0.02) { e += g; hue = w.h; } }
                double on = frenzy ? 1 : Math.Min(1, 0.12 + boost * 0.35 + e); var light = Tint.Hue(frenzy ? k.x * 0.05 + k.z * 0.06 - t * 1.1 : e > 0.1 ? hue : 0.5 + k.x * 0.02 + t * 0.05);
                G.Bit(k.x, -0.17, k.z, k.w - 0.02, 0.08, 0.98, Tint.Mix(dark, light, on), 0.02, on * 0.85);
                var col = kit[k.mod]; double glow = frenzy ? 0.18 : Math.Min(0.5, e * 0.4);
                if (glow != 0) col = Tint.Mix(col, light, Math.Min(0.6, glow * 1.3));
                if (k == next) { double b = 0.55 + 0.45 * Math.Sin(t * 7); col = Tint.Mix(col, Tint.Rgb("#ffc93c"), 0.55 + 0.4 * b); glow = 0.25 + 0.3 * b; }
                if (full && k.code == "Enter") { double b = 0.5 + 0.5 * Math.Sin(t * 9); col = Tint.Mix(Tint.Rgb("#ff4f7b"), Tint.Rgb("#ffd23c"), b); glow = 0.55 + 0.35 * b; }
                G.Box(k.x, 0.2 + k.y, k.z, k.w - 0.09, 0.66, 0.91, col, 0.11, glow, k.w > 1.9 ? 0.93 : 0.82, GLYPH.TryGetValue(Label(k.code), out int text) ? text : -1, 0.5);
            }
        }
    }
}
