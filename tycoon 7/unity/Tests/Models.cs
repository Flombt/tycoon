// Empreinte de chaque maillage, à comparer à celle du jeu web (Tests/empreintes.js) : mêmes octets, mêmes triangles.
using System;
using System.Collections.Generic;
using System.Linq;

namespace ClesEnMain.Tests
{
    static class ModelsTest
    {
        public static uint Empreinte(Forme f)
        {
            uint h = 2166136261; foreach (byte b in f.octets()) h = (h ^ b) * 16777619;
            foreach (int i in f.i) h = (h ^ (uint)i) * 16777619; return h;
        }
        public static IEnumerable<(string, Forme)> Tous()
        {
            var st = Enumerable.Range(1, 5).ToArray(); var F = new List<(string, Forme)>(); void P(string n, Forme f) => F.Add((n, f));
            foreach (int s in st)
            {
                for (int k = 0; k < 3; k++) { P("maison" + k + s, Modeles.maison(k, s)); P("loft" + k + s, Modeles.loft(k, s)); P("chateau" + k + s, Modeles.chateau(k, s)); }
                for (int k = 0; k < 2; k++) { P("pavillon" + k + s, Modeles.pavillon(k, s)); P("lilas" + k + s, Modeles.etageLilas(k, s)); P("villa" + k + s, Modeles.villa(k, s)); P("tour" + k + s, Modeles.etageTour(k, s)); }
                for (int k = 0; k < 8; k++) P("peniche" + k + s, Modeles.peniche(k, s));
                P("jardin" + s, Modeles.jardin(s)); P("toitLilas" + s, Modeles.toitLilas(s)); P("toitTour" + s, Modeles.toitTour(s));
            }
            P("baseLilas", Modeles.baseLilas()); P("halleTour", Modeles.halleTour());
            for (int v = 1; v < 8; v++) { P("agence" + v, Modeles.agence(v, -1, -3)); P("notaire" + v, Modeles.notaire(v, 11, -3)); P("garage" + v, Modeles.garage(v, -11, -8)); P("bureau" + v, Modeles.bureau(v)); }
            foreach (var (l, h, p) in new[] { (11.0, 3.0, 1.2), (6, 2.5, 1.2), (5, 2.8, 3), (4, 2.6, 1.6), (13, 2.7, 9), (12.4, 5.6, 11), (8, 2.8, 3), (4.6, 6, 5), (4.2, 6.4, 5), (5.8, 3.4, 5), (5.6, 5, 5), (7.2, 8, 5), (7, 8, 5), (4.4, 8, 5) }) P("chantier" + Js.Nombre(l) + "/" + Js.Nombre(h), Modeles.chantier(l, h, p));
            for (int k = 0; k < 5; k++) P("personne" + k, Modeles.personne(k)); for (int k = 0; k < 4; k++) P("voiture" + k, Modeles.voiture(k));
            P("camion", Modeles.camion()); P("tele", Modeles.tele()); P("car", Modeles.autocar()); for (int k = 0; k < 8; k++) P("arbre" + k, Modeles.arbre(k));
            foreach (var k in Modeles.petits) P(k.Key, k.Value());
            return F;
        }
        public static int Ecrire() { foreach (var (n, f) in Tous()) Console.WriteLine(n + " " + f.n + " " + f.i.Count + " " + Empreinte(f)); return 0; }
    }
}
