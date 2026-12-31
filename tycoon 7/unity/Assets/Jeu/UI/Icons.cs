// Pictogrammes et portraits, dessinés ici en SVG, comme sur le web. Svg.cs les trace à l'écran. Port de js/ui/icons.js.
using System.Collections.Generic;

namespace ClesEnMain
{
    public static class Icons
    {
        static string S(string corps) => "<svg viewBox=\"0 0 32 32\" aria-hidden=\"true\">" + corps + "</svg>";
        public static readonly string
            piece = S("<circle cx=\"16\" cy=\"17\" r=\"13\" fill=\"#b9761a\"/><circle cx=\"16\" cy=\"15\" r=\"13\" fill=\"#ffc93f\"/><circle cx=\"16\" cy=\"15\" r=\"9.6\" fill=\"#ffdf7a\"/><path d=\"M10.5 17.2V15l5.5-4.8 5.5 4.8v2.2M12.5 15.4V20h7v-4.6\" fill=\"none\" stroke=\"#b9761a\" stroke-width=\"2.3\" stroke-linejoin=\"round\" stroke-linecap=\"round\"/>"),
            joyau = S("<path d=\"M9 5h14l6 8-13 15L3 13z\" fill=\"#0c8f8a\"/><path d=\"M9 4h14l6 8-13 14L3 12z\" fill=\"#35d6c4\"/><path d=\"M9 4l-6 8h7l6-8zM22.9 4l6.1 8h-7l-6-8z\" fill=\"#8bf3e4\"/><path d=\"M10 12h12l-6 14z\" fill=\"#1fb9ae\"/>"),
            ticket = S("<path d=\"M3 9h26v5a3 3 0 000 6v5H3v-5a3 3 0 000-6z\" fill=\"#fff\" opacity=\".95\"/><text x=\"16\" y=\"21.5\" text-anchor=\"middle\" font-size=\"12\" font-weight=\"900\" fill=\"#c77700\" font-family=\"Arial Rounded MT Bold,Avenir Next,sans-serif\">×2</text>"),
            carnet = S("<rect x=\"6\" y=\"3\" width=\"21\" height=\"26\" rx=\"4\" fill=\"#c8553a\"/><rect x=\"9\" y=\"5.500\" width=\"16\" height=\"21\" rx=\"2\" fill=\"#fffaf0\"/><path d=\"M12.500 11.500l1.800 1.800 3-3.400M12.500 19l1.800 1.800 3-3.400M19.800 12h3M19.800 19.500h3\" stroke=\"#17354a\" stroke-width=\"1.900\" fill=\"none\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/><path d=\"M4 9h4M4 16h4M4 23h4\" stroke=\"#17354a\" stroke-width=\"2.200\" stroke-linecap=\"round\"/>"),
            quartiers = S("<path d=\"M3 27V15l6-5 6 5v12z\" fill=\"#fff6df\"/><path d=\"M2 15.500L9 9l7 6.500\" fill=\"none\" stroke=\"#ffc93f\" stroke-width=\"3\" stroke-linejoin=\"round\" stroke-linecap=\"round\"/><rect x=\"16.500\" y=\"5\" width=\"12.500\" height=\"22\" rx=\"2\" fill=\"#fff\"/><path d=\"M20 10h2M24 10h2M20 15h2M24 15h2M20 20h2M24 20h2\" stroke=\"#1a8f97\" stroke-width=\"2.400\" stroke-linecap=\"round\"/><rect x=\"7\" y=\"19\" width=\"4\" height=\"8\" rx=\"1\" fill=\"#e0633f\"/>"),
            reglages = S("<path d=\"M16 3l2 3.600 4-.900 1.300 3.900 4 .900-.500 4.100 2.700 3-3 2.800.300 4.100-4 .700-1.600 3.800-3.900-1.300L16 30l-3.300-2.300-3.900 1.300-1.600-3.800-4-.700.300-4.100-3-2.800 2.700-3-.500-4.100 4-.900L8 5.700l4 .900z\" fill=\"#5a6b7c\" transform=\"translate(.8 .6) scale(.95)\"/><circle cx=\"16\" cy=\"16.300\" r=\"5.200\" fill=\"#fff9ec\"/>"),
            centre = S("<circle cx=\"16\" cy=\"16\" r=\"8.500\" fill=\"none\" stroke=\"#17354a\" stroke-width=\"3\"/><circle cx=\"16\" cy=\"16\" r=\"3\" fill=\"#e0533a\"/><path d=\"M16 2v6M16 24v6M2 16h6M24 16h6\" stroke=\"#17354a\" stroke-width=\"3\" stroke-linecap=\"round\"/>"),
            maison = S("<path d=\"M5 28V14L16 5l11 9v14z\" fill=\"#ffe3b0\"/><path d=\"M3 15.500L16 4.500l13 11\" fill=\"none\" stroke=\"#d2553a\" stroke-width=\"4\" stroke-linejoin=\"round\" stroke-linecap=\"round\"/><rect x=\"13\" y=\"18\" width=\"6.500\" height=\"10\" rx=\"1.200\" fill=\"#2f7d86\"/>"),
            personne = S("<circle cx=\"16\" cy=\"10\" r=\"6.500\" fill=\"#f2bd92\"/><path d=\"M9.500 9.500c0-9 13-9 13 0-3-3.500-9-3.500-13 0z\" fill=\"#5b3a24\"/><path d=\"M4 29c0-8 5-11 12-11s12 3 12 11z\" fill=\"#3c86c6\"/>"),
            chrono = S("<circle cx=\"16\" cy=\"18\" r=\"11.500\" fill=\"#fff\" stroke=\"#17354a\" stroke-width=\"3\"/><path d=\"M16 11v7l5 3\" stroke=\"#e0533a\" stroke-width=\"3\" fill=\"none\" stroke-linecap=\"round\"/><path d=\"M12.500 3h7\" stroke=\"#17354a\" stroke-width=\"3.500\" stroke-linecap=\"round\"/>"),
            etoile = S("<path d=\"M16 2.500l4.200 8.700 9.500 1.300-6.900 6.600 1.700 9.400L16 24l-8.500 4.500 1.700-9.400-6.900-6.600 9.500-1.300z\" fill=\"#ffc22e\" stroke=\"#c98210\" stroke-width=\"1.500\" stroke-linejoin=\"round\"/>"),
            voiture = S("<path d=\"M3 21v-5l4-1 3-6h11l4 6 4 1.500V21z\" fill=\"#e8574b\"/><path d=\"M11 14.500l2-3.500h3v3.500zM18 11h2.500l2.300 3.500H18z\" fill=\"#cdeaf2\"/><circle cx=\"9.500\" cy=\"22\" r=\"3.600\" fill=\"#2b2f36\"/><circle cx=\"22.500\" cy=\"22\" r=\"3.600\" fill=\"#2b2f36\"/><circle cx=\"9.500\" cy=\"22\" r=\"1.400\" fill=\"#d8dde2\"/><circle cx=\"22.500\" cy=\"22\" r=\"1.400\" fill=\"#d8dde2\"/>"),
            parking = S("<rect x=\"3\" y=\"3\" width=\"26\" height=\"26\" rx=\"7\" fill=\"#2f7fd6\"/><path d=\"M12 24V8.500h5.500a5 5 0 010 10H12\" fill=\"none\" stroke=\"#fff\" stroke-width=\"3.800\" stroke-linejoin=\"round\" stroke-linecap=\"round\"/>"),
            bureau = S("<rect x=\"3\" y=\"15\" width=\"26\" height=\"4\" rx=\"1.500\" fill=\"#b8794a\"/><path d=\"M6 19v9M26 19v9\" stroke=\"#8a5530\" stroke-width=\"3.500\" stroke-linecap=\"round\"/><rect x=\"9\" y=\"4\" width=\"14\" height=\"9\" rx=\"1.500\" fill=\"#34465a\"/><path d=\"M16 13v2\" stroke=\"#34465a\" stroke-width=\"3\"/><rect x=\"11\" y=\"6\" width=\"10\" height=\"5\" fill=\"#9fe0ee\"/>"),
            cle = S("<circle cx=\"10\" cy=\"11\" r=\"6\" fill=\"none\" stroke=\"#f2b134\" stroke-width=\"4.200\"/><path d=\"M14.500 15.500L27 28M22 23l4-4M18.500 19.500l3-3\" stroke=\"#f2b134\" stroke-width=\"4\" stroke-linecap=\"round\"/>"),
            plume = S("<path d=\"M27 3C14 4 8 13 7 24l3 1C21 23 27 15 27 3z\" fill=\"#4f79c4\"/><path d=\"M5 29C9 19 15 12 22 8\" stroke=\"#17354a\" stroke-width=\"2.300\" fill=\"none\" stroke-linecap=\"round\"/>"),
            fleur = S("<g fill=\"#f2657d\"><circle cx=\"16\" cy=\"6.500\" r=\"4.500\"/><circle cx=\"22\" cy=\"11\" r=\"4.500\"/><circle cx=\"19.700\" cy=\"18\" r=\"4.500\"/><circle cx=\"12.300\" cy=\"18\" r=\"4.500\"/><circle cx=\"10\" cy=\"11\" r=\"4.500\"/></g><circle cx=\"16\" cy=\"12.500\" r=\"4\" fill=\"#ffcf3f\"/><path d=\"M16 21v9M16 27c4 0 6-2 6-4\" stroke=\"#3f9a55\" stroke-width=\"2.800\" fill=\"none\" stroke-linecap=\"round\"/>"),
            lustre = S("<path d=\"M16 2l2.600 8.200L27 13l-8.400 2.800L16 24l-2.600-8.200L5 13l8.400-2.800z\" fill=\"#ffc22e\"/><path d=\"M25 20l1.200 3.600L30 25l-3.800 1.400L25 30l-1.200-3.600L20 25l3.800-1.400z\" fill=\"#ff9f43\"/>"),
            pourcent = S("<circle cx=\"16\" cy=\"16\" r=\"13.500\" fill=\"#2e9f6c\"/><circle cx=\"11.500\" cy=\"11.500\" r=\"3\" fill=\"none\" stroke=\"#fff\" stroke-width=\"2.500\"/><circle cx=\"20.500\" cy=\"20.500\" r=\"3\" fill=\"none\" stroke=\"#fff\" stroke-width=\"2.500\"/><path d=\"M21.500 9.500l-11 13\" stroke=\"#fff\" stroke-width=\"2.700\" stroke-linecap=\"round\"/>"),
            moteur = S("<path d=\"M4 22a12.500 12.500 0 1124 0\" fill=\"none\" stroke=\"#dfe6ec\" stroke-width=\"5\" stroke-linecap=\"round\"/><path d=\"M4 22a12.500 12.500 0 0117.500-11\" fill=\"none\" stroke=\"#2eb57a\" stroke-width=\"5\" stroke-linecap=\"round\"/><path d=\"M16 22l6-8\" stroke=\"#e0533a\" stroke-width=\"3.500\" stroke-linecap=\"round\"/><circle cx=\"16\" cy=\"22\" r=\"3.300\" fill=\"#17354a\"/>"),
            marteau = S("<path d=\"M18 13L6.500 26.500\" stroke=\"#b8794a\" stroke-width=\"5\" stroke-linecap=\"round\"/><path d=\"M12 7l9-4 8 8-4 6-3-3-3 1-5-5z\" fill=\"#5a6b7c\"/>"),
            coeur = S("<path d=\"M16 28S3 20 3 11.500C3 4 12.500 2.500 16 9c3.500-6.500 13-5 13 2.500C29 20 16 28 16 28z\" fill=\"#ff4d6d\"/>"),
            cadeau = S("<rect x=\"4\" y=\"12\" width=\"24\" height=\"16\" rx=\"2.500\" fill=\"#e8574b\"/><rect x=\"2.500\" y=\"8.500\" width=\"27\" height=\"6\" rx=\"2\" fill=\"#ff7a62\"/><path d=\"M16 8.500V28\" stroke=\"#ffd34d\" stroke-width=\"4\"/><path d=\"M16 8.500c-2-7-10-6-7.500-1.500 1 1.500 7.500 1.500 7.500 1.500s6.500 0 7.500-1.500C26 2.500 18 1.500 16 8.500z\" fill=\"none\" stroke=\"#ffd34d\" stroke-width=\"2.800\"/>"),
            cadenas = S("<rect x=\"6\" y=\"14\" width=\"20\" height=\"14\" rx=\"4\" fill=\"#8794a3\"/><path d=\"M10.500 14v-4a5.500 5.500 0 0111 0v4\" fill=\"none\" stroke=\"#8794a3\" stroke-width=\"3.500\"/><circle cx=\"16\" cy=\"20.500\" r=\"2.300\" fill=\"#fff\"/>"),
            croix = S("<path d=\"M8.500 8.500l15 15M23.500 8.500l-15 15\" stroke=\"currentColor\" stroke-width=\"4.500\" stroke-linecap=\"round\"/>"),
            tele = S("<rect x=\"3\" y=\"8\" width=\"26\" height=\"18\" rx=\"4\" fill=\"#d23a4b\"/><rect x=\"6\" y=\"11\" width=\"16\" height=\"12\" rx=\"2\" fill=\"#d5f1f7\"/><path d=\"M11 3l5 5 5-5\" fill=\"none\" stroke=\"#17354a\" stroke-width=\"2.500\" stroke-linecap=\"round\"/><circle cx=\"25.500\" cy=\"14\" r=\"1.600\" fill=\"#fff\"/><circle cx=\"25.500\" cy=\"19\" r=\"1.600\" fill=\"#fff\"/>"),
            car = S("<rect x=\"2\" y=\"7\" width=\"28\" height=\"17\" rx=\"4\" fill=\"#17a0a5\"/><rect x=\"5\" y=\"10\" width=\"5.500\" height=\"6\" rx=\"1\" fill=\"#e2f7fa\"/><rect x=\"12.500\" y=\"10\" width=\"5.500\" height=\"6\" rx=\"1\" fill=\"#e2f7fa\"/><rect x=\"20\" y=\"10\" width=\"7\" height=\"6\" rx=\"1\" fill=\"#e2f7fa\"/><circle cx=\"9\" cy=\"24.500\" r=\"3.300\" fill=\"#2b2f36\"/><circle cx=\"23\" cy=\"24.500\" r=\"3.300\" fill=\"#2b2f36\"/>"),
            oui = S("<circle cx=\"16\" cy=\"16\" r=\"14\" fill=\"#23a067\"/><path d=\"M9.500 16.500l4.500 4.500 9-9.500\" stroke=\"#fff\" stroke-width=\"4\" fill=\"none\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>"),
            valise = S("<path d=\"M11.500 9V6.500a2 2 0 012-2h5a2 2 0 012 2V9\" fill=\"none\" stroke=\"#17354a\" stroke-width=\"2.800\"/><rect x=\"3\" y=\"9\" width=\"26\" height=\"18\" rx=\"4\" fill=\"#f0a63c\"/><path d=\"M10 9v18M22 9v18\" stroke=\"#c77c1c\" stroke-width=\"2.500\"/>"),
            lune = S("<path d=\"M21 3a13 13 0 108 20A12 12 0 0121 3z\" fill=\"#ffd977\"/>");

        // Portraits : même visage simple, métier reconnaissable à sa tenue.
        static readonly Dictionary<string, string[]> P = new Dictionary<string, string[]>
        {
            ["Conseillère"] = new[] { "#f6cfae", "#7a3f24", "M", "long", "" },
            ["Notaire"] = new[] { "#eab38a", "#c9c5c0", "#2b3a55", "court", "lunettes" },
            ["Architecte"] = new[] { "#c98d62", "#2f2420", "#f1b63b", "court", "casque" },
            ["Mécanicien"] = new[] { "#f6cfae", "#b7472f", "#3c78b8", "court", "casquette" },
            ["Capitaine"] = new[] { "#eab38a", "#efeae2", "#1f3f66", "court", "marin" },
            ["Intendante"] = new[] { "#96633f", "#1d1c22", "#7b3fa0", "chignon", "" },
            ["Voiturier"] = new[] { "#6d4429", "#1d1c22", "#c23b3b", "court", "casquette" }
        };
        public static string Portrait(string metier, string marque)
        {
            var m = P.TryGetValue(metier ?? "", out var q) ? q : P["Conseillère"]; string peau = m[0], chev = m[1], h = m[2] == "M" ? marque : m[2], coupe = m[3], plus = m[4];
            string derriere = coupe == "long" ? $"<path d=\"M15 27c-3-20 37-20 34 0l1 17H14z\" fill=\"{chev}\"/>" : coupe == "chignon" ? $"<circle cx=\"32\" cy=\"8\" r=\"7\" fill=\"{chev}\"/>" : "";
            string dessus = plus switch
            {
                "casque" => "<path d=\"M14 23c0-19 36-19 36 0z\" fill=\"#ffc93f\"/><rect x=\"11\" y=\"21\" width=\"42\" height=\"5\" rx=\"2.500\" fill=\"#e9a11b\"/><rect x=\"29\" y=\"7\" width=\"6\" height=\"14\" rx=\"3\" fill=\"#ffe08a\"/>",
                "casquette" => $"<path d=\"M15 22c0-17 34-17 34 0z\" fill=\"{h}\"/><path d=\"M13 22h32c7 0 9 3 9 5H13z\" fill=\"#17354a\"/>",
                "marin" => "<path d=\"M13 19c2-13 36-13 38 0z\" fill=\"#fff\"/><rect x=\"15\" y=\"18\" width=\"34\" height=\"6\" rx=\"2\" fill=\"#17354a\"/><circle cx=\"32\" cy=\"14\" r=\"3\" fill=\"#ffc93f\"/>",
                _ => $"<path d=\"M16 28C14 6 50 6 48 28c-4-9-10-11-17-11-7 1-12 4-15 11z\" fill=\"{chev}\"/>"
            };
            string lun = plus == "lunettes" ? "<g fill=\"none\" stroke=\"#17354a\" stroke-width=\"2\"><circle cx=\"25\" cy=\"31\" r=\"5\"/><circle cx=\"39\" cy=\"31\" r=\"5\"/><path d=\"M30 31h4\"/></g>" : "";
            return $"<svg viewBox=\"0 0 64 64\" aria-hidden=\"true\"><circle cx=\"32\" cy=\"32\" r=\"32\" fill=\"#cfeaf5\"/><clipPath id=\"r\"><circle cx=\"32\" cy=\"32\" r=\"32\"/></clipPath><g clip-path=\"url(#r)\">{derriere}<path d=\"M8 68c0-16 10-21 24-21s24 5 24 21z\" fill=\"{h}\"/><path d=\"M25 46l7 9 7-9v-5H25z\" fill=\"{peau}\"/><path d=\"M24 47l8 9-5 6-7-12zM40 47l-8 9 5 6 7-12z\" fill=\"#fff\"/><ellipse cx=\"32\" cy=\"30\" rx=\"15.500\" ry=\"17\" fill=\"{peau}\"/>{dessus}<circle cx=\"25.500\" cy=\"31\" r=\"2.200\" fill=\"#2a2230\"/><circle cx=\"38.500\" cy=\"31\" r=\"2.200\" fill=\"#2a2230\"/><path d=\"M26 38c3 4.500 9 4.500 12 0\" fill=\"none\" stroke=\"#9c3b36\" stroke-width=\"2.400\" stroke-linecap=\"round\"/><g fill=\"#f08a7c\" opacity=\".45\"><circle cx=\"21\" cy=\"36\" r=\"3\"/><circle cx=\"43\" cy=\"36\" r=\"3\"/></g>{lun}</g></svg>";
        }
    }
}
