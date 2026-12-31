// Port de js/ui/icons.js : icônes et vignettes en SVG, une famille, un trait, des aplats. UI/Svg.cs les dessine.
using System.Collections.Generic;

namespace Trone
{
    public static class Icons
    {
        const string L = "fill=\"none\" stroke=\"currentColor\" stroke-width=\"2.4\" stroke-linecap=\"round\" stroke-linejoin=\"round\"";
        // Boîte de vue : 24 pour les icônes, 64 pour les vignettes.
        public static readonly Dictionary<string, string> I = new Dictionary<string, string>
        {
            ["piece"] = "<circle cx=\"12\" cy=\"12.6\" r=\"10.4\" fill=\"#c9801c\"/><circle cx=\"12\" cy=\"11.6\" r=\"10\" fill=\"#ffc93c\"/><circle cx=\"12\" cy=\"11.6\" r=\"7.4\" fill=\"#ffdf7a\"/><path d=\"M8 8h8v2.6a4 4 0 0 1-2.4 3.7V17H10v-2.7a4 4 0 0 1-2-3.7z\" fill=\"#d48a1b\"/>",
            ["joyau"] = "<path d=\"M6.4 3.6h11.2L22 9.4 12 21.4 2 9.4z\" fill=\"#2aa7e8\"/><path d=\"M6.4 3.6 8.6 9.4H2zM17.6 3.6 15.4 9.4H22z\" fill=\"#8fe0ff\"/><path d=\"M8.6 9.4h6.8L12 21.4z\" fill=\"#5cc6f7\"/><path d=\"M6.4 3.6h11.2l-2.2 5.8H8.6z\" fill=\"#c9f2ff\"/>",
            ["ferme"] = "<path d=\"M6 6l12 12M18 6L6 18\" " + L + " stroke-width=\"3.2\"/>",
            ["plus"] = "<path d=\"M12 5v14M5 12h14\" " + L + " stroke-width=\"3.4\"/>",
            ["moins"] = "<path d=\"M5 12h14\" " + L + " stroke-width=\"3.4\"/>",
            ["carnet"] = "<rect x=\"4\" y=\"2.6\" width=\"16\" height=\"19\" rx=\"3\" fill=\"#e5634d\"/><rect x=\"7\" y=\"2.6\" width=\"13\" height=\"19\" rx=\"2.4\" fill=\"#fffdf6\"/><path d=\"M10 8.4l1.6 1.6 3-3.2M10 14.6l1.6 1.6 3-3.2\" fill=\"none\" stroke=\"#18ad74\" stroke-width=\"2.1\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>",
            ["usine"] = "<path d=\"M2.6 21V10.4l6 3.4v-3.4l6 3.4V4.4h5.6V21z\" fill=\"#fffcf4\"/><path d=\"M15.6 4.4h3.6V2.6h-3.6z\" fill=\"#ffce52\"/><path d=\"M5.4 16h2.8v2.6H5.4zm5.6 0h2.8v2.6H11zm5.6 0h2.2v2.6h-2.2z\" fill=\"#087576\"/>",
            ["reglages"] = "<path d=\"M10 2h4l.6 2.7 2 .9 2.4-1.5 2.8 2.8-1.5 2.4.9 2L24 12l0 0-2.8 2.7-.9 2 1.5 2.4-2.8 2.8-2.4-1.5-2 .9L14 24h-4l-.6-2.7-2-.9L5 21.900 2.200 19.100l1.500-2.400-.9-2L0 14v-4l2.800-.7.9-2L2.200 4.900 5 2.100l2.400 1.500 2-.9z\" transform=\"translate(1.700 1.600) scale(.86)\" fill=\"#17354a\"/><circle cx=\"12\" cy=\"12\" r=\"3.700\" fill=\"#fffcf4\"/>",
            ["viseur"] = "<circle cx=\"12\" cy=\"12\" r=\"6\" " + L + "/><path d=\"M12 2.500v4M12 17.500v4M2.500 12h4M17.500 12h4\" " + L + "/>",
            ["oeil"] = "<path d=\"M2.500 12S6 5.500 12 5.500 21.500 12 21.500 12 18 18.500 12 18.500 2.500 12 2.500 12z\" " + L + "/><circle cx=\"12\" cy=\"12\" r=\"2.800\" fill=\"currentColor\"/>",
            ["file"] = "<path d=\"M3 17.500h18v3H3zM5 8h6v7H5zM13 5h6v10h-6z\" fill=\"currentColor\"/>",
            ["places"] = "<circle cx=\"12\" cy=\"6.500\" r=\"4\" fill=\"currentColor\"/><path d=\"M4.500 21c0-5 3-8.500 7.500-8.500s7.500 3.500 7.500 8.500z\" fill=\"currentColor\"/>",
            ["cadence"] = "<circle cx=\"12\" cy=\"13\" r=\"8.300\" " + L + "/><path d=\"M12 8.500V13l3 2M9.500 2.500h5\" " + L + "/>",
            ["tarif"] = "<path d=\"M2.500 11.500V3.500h8L21.500 14.500l-8 7z\" fill=\"currentColor\"/><circle cx=\"7\" cy=\"8\" r=\"1.900\" fill=\"#fff\"/>",
            ["niveau"] = "<path d=\"M12 20V5M5.500 11 12 4.500 18.500 11\" " + L + " stroke-width=\"3.200\"/>",
            ["vitesse"] = "<path d=\"M13.500 2 4 13.500h6.500L9 22l10.500-12.500H13z\" fill=\"currentColor\"/>",
            ["camion"] = "<path d=\"M1.500 5.500h13v11h-13zM15.500 9h4l3 3.600v3.900h-7z\" fill=\"currentColor\"/><circle cx=\"6\" cy=\"18\" r=\"2.600\" fill=\"#17354a\"/><circle cx=\"17.700\" cy=\"18\" r=\"2.600\" fill=\"#17354a\"/>",
            ["halls"] = "<path d=\"M2 11 12 3.500 22 11v10H2z\" fill=\"currentColor\"/><path d=\"M8.500 21v-7h7v7z\" fill=\"#fff\"/>",
            ["etoile"] = "<path d=\"M12 2.300l3 6.300 6.800.9-5 4.700 1.300 6.800L12 17.700 5.900 21l1.300-6.800-5-4.700 6.800-.9z\" fill=\"currentColor\"/>",
            ["coche"] = "<path d=\"M5 12.500l4.600 4.600L19.500 7\" " + L + " stroke-width=\"3.600\"/>",
            ["cadeau"] = "<rect x=\"3\" y=\"10\" width=\"18\" height=\"11.500\" rx=\"2\" fill=\"#e5484d\"/><rect x=\"2\" y=\"6.500\" width=\"20\" height=\"4.700\" rx=\"1.500\" fill=\"#ff6b6b\"/><path d=\"M10.300 6.500h3.400v15h-3.400z\" fill=\"#ffce52\"/><path d=\"M12 6.500C8 6.500 6.500 1.500 9.500 1.500c2 0 2.500 5 2.500 5s.5-5 2.500-5c3 0 1.500 5-2.500 5z\" fill=\"#ffce52\"/>",
            ["fourgon"] = "<path d=\"M2 8.500h13l5 4V18H2z\" fill=\"#13a39a\"/><path d=\"M14 10h2l3 2.700h-5z\" fill=\"#cdeefc\"/><circle cx=\"6.500\" cy=\"18.500\" r=\"2.500\" fill=\"#17354a\"/><circle cx=\"16.500\" cy=\"18.500\" r=\"2.500\" fill=\"#17354a\"/><path d=\"M4 7c0-2.400 7-2.400 7 0z\" fill=\"#e5484d\"/><path d=\"M10 4.700 18 2\" stroke=\"#c58a4e\" stroke-width=\"1.800\" stroke-linecap=\"round\"/>",
            ["festival"] = "<path d=\"M1.500 6h13v11h-13zM15.500 9.500h4l3 3.600V17h-7z\" fill=\"#8662e8\"/><circle cx=\"6\" cy=\"18.200\" r=\"2.500\" fill=\"#17354a\"/><circle cx=\"17.700\" cy=\"18.200\" r=\"2.500\" fill=\"#17354a\"/><path d=\"M3 2.500l1.700 3L6.400 2.500zM7.400 2.500l1.700 3 1.700-3zM11.800 2.500l1.700 3 1.700-3z\" fill=\"#ffce52\"/>",
            ["x2"] = "<circle cx=\"12\" cy=\"12\" r=\"11\" fill=\"#17354a\"/><text x=\"12\" y=\"16.400\" text-anchor=\"middle\" font-size=\"12\" font-weight=\"800\" fill=\"#ffce52\" font-family=\"inherit\">×2</text>",
            ["lecture"] = "<rect x=\"2\" y=\"4\" width=\"20\" height=\"16\" rx=\"3.500\" fill=\"currentColor\"/><path d=\"M10 8.500v7l6-3.500z\" fill=\"#fff\"/>",
            ["musique"] = "<path d=\"M8.500 17.500V5.500l11-2.500v12\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2.600\" stroke-linejoin=\"round\"/><ellipse cx=\"6\" cy=\"17.800\" rx=\"3.300\" ry=\"2.700\" fill=\"currentColor\"/><ellipse cx=\"17\" cy=\"15.300\" rx=\"3.300\" ry=\"2.700\" fill=\"currentColor\"/>",
            ["effets"] = "<path d=\"M3 9.500h4L12.500 5v14L7 14.500H3z\" fill=\"currentColor\"/><path d=\"M16 9a4 4 0 0 1 0 6M18.500 6a8.300 8.300 0 0 1 0 12\" " + L + "/>",
            ["calme"] = "<path d=\"M9 5.500h6M3 5.500h2.500M3 12h4M3 18.500h2.500M9 18.500h6\" " + L + "/><path d=\"M13 8.500h2.600v7H13zM17.900 8.500h2.600v7h-2.600z\" fill=\"currentColor\"/>",
            ["texte"] = "<path d=\"M2.500 19 8 5l5.500 14M4.600 14.500h6.800M15 19l3.300-8 3.300 8M16.100 16.400h4.400\" " + L + "/>",
            ["carte"] = "<path d=\"M12 22.500C7.500 17 4.500 13.500 4.500 9.500a7.500 7.500 0 0 1 15 0c0 4-3 7.500-7.500 13z\" fill=\"currentColor\"/><circle cx=\"12\" cy=\"9.500\" r=\"3\" fill=\"#fff\"/>",
            ["horloge"] = "<circle cx=\"12\" cy=\"12\" r=\"9\" " + L + "/><path d=\"M12 7v5l3.400 2\" " + L + "/>",
        };

        // Vignettes : la cuvette au stade de l'atelier, sur un fond teinté.
        static string Fond(string c) => $"<rect width=\"64\" height=\"64\" rx=\"15\" fill=\"{c}\"/>";
        static string Bol(string c, string o = "#c9cfda") => $"<path d=\"M17 52h22l-2 8H19z\" fill=\"{o}\"/><path d=\"M12 36h34c0 9-6 17-13 17H25c-7 0-13-8-13-17z\" fill=\"{c}\"/><ellipse cx=\"29\" cy=\"35.500\" rx=\"17.500\" ry=\"5\" fill=\"{o}\"/><ellipse cx=\"29\" cy=\"35.500\" rx=\"13.500\" ry=\"3.200\" fill=\"#5ac4ee\"/>";
        static string Res(string c, string o = "#c9cfda") => $"<rect x=\"38\" y=\"13\" width=\"17\" height=\"25\" rx=\"3\" fill=\"{c}\"/><rect x=\"36.500\" y=\"10\" width=\"20\" height=\"5\" rx=\"2.200\" fill=\"{o}\"/><circle cx=\"46.500\" cy=\"9\" r=\"2\" fill=\"#8b98a8\"/>";
        public static readonly Dictionary<string, string> V = new Dictionary<string, string>
        {
            ["moulage"] = Fond("#ffe1c4") + Bol("#c98f68", "#a87450").Replace("#5ac4ee", "#8f5f40") + "<path d=\"M8 12h18l-4 9h-10z\" fill=\"#ff8a30\"/><path d=\"M15 21h4v9h-4z\" fill=\"#c98f68\"/>",
            ["emaillage"] = Fond("#d3f3f0") + Bol("#cfeef0", "#9fd4d8") + "<path d=\"M8 10h15v7h5v4h-5v5H8z\" fill=\"#13a39a\"/><circle cx=\"33\" cy=\"17\" r=\"2.200\" fill=\"#7fd6de\"/><circle cx=\"38\" cy=\"21\" r=\"1.800\" fill=\"#7fd6de\"/><circle cx=\"36\" cy=\"26\" r=\"1.700\" fill=\"#7fd6de\"/>",
            ["four"] = Fond("#ffd9cc") + "<path d=\"M27 5h10l1 10c7 6 12 16 12 28v16H14V43c0-12 5-22 12-28z\" fill=\"#cb6b4c\"/><path d=\"M14 44h36v4H14zM19 28h26v3.500H19z\" fill=\"#7c8a99\"/><path d=\"M24 59v-9a8 8 0 0 1 16 0v9z\" fill=\"#ffa63d\"/><path d=\"M28 59v-7a4 4 0 0 1 8 0v7z\" fill=\"#ffe08a\"/>",
            ["chasse"] = Fond("#d5e8ff") + Bol("#fffdf8") + Res("#fffdf8") + "<path d=\"M8 26c0-5 5-9 5-13 3 4 5 8 5 11a5 5 0 0 1-10 2z\" fill=\"#2f86f0\"/>",
            ["decor"] = Fond("#ffe0ec") + Bol("#fffdf8") + Res("#fffdf8") + "<path d=\"M13 39.500c8 3 24 3 32 0l-1 4c-8 3-22 3-30 0z\" fill=\"#e5484d\"/><circle cx=\"21\" cy=\"43.500\" r=\"1.800\" fill=\"#ffce52\"/><circle cx=\"29\" cy=\"44.500\" r=\"1.800\" fill=\"#ffce52\"/><circle cx=\"37\" cy=\"43.500\" r=\"1.800\" fill=\"#ffce52\"/><path d=\"M6 8l12 12-3 3L4 12z\" fill=\"#c58a4e\"/><path d=\"M15 23l3-3c4 1 5 4 5 7-4 1-7-1-8-4z\" fill=\"#8662e8\"/>",
            ["jets"] = Fond("#e4dcff") + Bol("#fffdf8") + Res("#fffdf8") + "<path d=\"M29 34V22M24 34c0-6-3-8-6-9M34 34c0-4 1-6 2-7\" stroke=\"#2f9fe8\" stroke-width=\"3\" fill=\"none\" stroke-linecap=\"round\"/><path d=\"M8 20V9l9-2v10\" stroke=\"#8662e8\" stroke-width=\"2.600\" fill=\"none\"/><circle cx=\"6\" cy=\"20\" r=\"3\" fill=\"#8662e8\"/><circle cx=\"15\" cy=\"18\" r=\"3\" fill=\"#8662e8\"/>",
            ["dorure"] = Fond("#fff0c2") + Bol("#f7c145", "#d9982b") + Res("#f7c145", "#d9982b") + "<path d=\"M12 9l1.800 5 5 1.800-5 1.800L12 22.500l-1.800-5-5-1.800 5-1.800z\" fill=\"#ffb300\"/>",
            ["royal"] = Fond("#ffd9e0") + Bol("#f7c145", "#c22a4a") + Res("#c22a4a", "#f7c145") + "<path d=\"M8 27l-2-14 7 5 5-9 5 9 7-5-2 14z\" fill=\"#ffb300\"/><circle cx=\"18\" cy=\"8\" r=\"2.200\" fill=\"#e5484d\"/>",
            ["essai"] = Fond("#d8f5e2") + Bol("#fffdf8") + Res("#fffdf8") + "<circle cx=\"16\" cy=\"18\" r=\"11\" fill=\"#35b26b\"/><path d=\"M10.500 18l4 4 7-7.500\" stroke=\"#fff\" stroke-width=\"3.400\" fill=\"none\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>",
            ["papier"] = Fond("#e8ecf6") + "<path d=\"M36 12h16v34c-4-3-6 3-10 0s-4 1-6 0z\" fill=\"#fff\"/><ellipse cx=\"28\" cy=\"25\" rx=\"17\" ry=\"17\" fill=\"#fffdf8\"/><ellipse cx=\"28\" cy=\"25\" rx=\"17\" ry=\"17\" fill=\"none\" stroke=\"#cfd6e6\" stroke-width=\"2\"/><circle cx=\"28\" cy=\"25\" r=\"10.500\" fill=\"none\" stroke=\"#dfe4ef\" stroke-width=\"2\"/><circle cx=\"28\" cy=\"25\" r=\"5.500\" fill=\"#c9966a\"/>",
            ["abattants"] = Fond("#e6ddff") + "<path d=\"M32 6c13 0 19 11 19 24S44 58 32 58 13 43 13 30 19 6 32 6zm0 11c-7 0-10 6-10 14s4 17 10 17 10-9 10-17-3-14-10-14z\" fill=\"#8662e8\" fill-rule=\"evenodd\"/><path d=\"M25 7h4v5h-4zm10 0h4v5h-4z\" fill=\"#5a3ab0\"/>",
            ["emballage"] = Fond("#ffe6c9") + "<path d=\"M9 22l23-9 23 9v26l-23 10L9 48z\" fill=\"#d9a566\"/><path d=\"M9 22l23 10v26L9 48z\" fill=\"#c58a4e\"/><path d=\"M26 15.500l23 9v9l-6 2.500v-9L20 18z\" fill=\"#e5484d\"/>",
            ["expedition"] = Fond("#dbe6ff") + "<path d=\"M5 25 32 10l27 15v6H5z\" fill=\"#13a39a\"/><path d=\"M9 31h46v23H9z\" fill=\"#fffdf8\"/><path d=\"M15 36h34v18H15z\" fill=\"#2c3f5e\"/><path d=\"M23 41h18v13H23z\" fill=\"#d9a566\"/><path d=\"M30 41h4v13h-4z\" fill=\"#e5484d\"/><path d=\"M6 54h52v4H6z\" fill=\"#ffce52\"/>",
            ["quai"] = Fond("#d3f3f0") + "<path d=\"M5 20h33v27H5z\" fill=\"#fffdf8\"/><path d=\"M5 27h33v6H5z\" fill=\"#13a39a\"/><path d=\"M39 27h11l9 10v10H39z\" fill=\"#13a39a\"/><path d=\"M43 30h6l6 7H43z\" fill=\"#cdeefc\"/><circle cx=\"17\" cy=\"48\" r=\"6.500\" fill=\"#353b47\"/><circle cx=\"47\" cy=\"48\" r=\"6.500\" fill=\"#353b47\"/><circle cx=\"17\" cy=\"48\" r=\"2.600\" fill=\"#b9c4cf\"/><circle cx=\"47\" cy=\"48\" r=\"2.600\" fill=\"#b9c4cf\"/>",
        };
    }
}
