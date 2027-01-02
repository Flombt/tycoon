using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MobileTycoon.Park
{
    // Paysage.json: how one game composes the shared library. Everything a game may want to change is here;
    // the library itself (KIT_PAYSAGE) holds only shapes. A game without this file keeps its former forest.
    [Serializable]
    public sealed class LandscapeSpec
    {
        public int schema = 1, graine = 1;
        public string nom;
        public float maille = 13, variation = .1f, etendueSousBois = 42;
        public float masse = 34, serre = .6f;      // forests: how wide a mass is, how close two trunks stand, in crowns
        public ToneSpec[] palette = Array.Empty<ToneSpec>();
        public GroundTint sol = new GroundTint();
        public Clearances degagements = new Clearances();
        public LocalModel[] locaux = Array.Empty<LocalModel>();
        public RecipeSpec[] recettes = Array.Empty<RecipeSpec>();
        public SectorSpec[] secteurs = Array.Empty<SectorSpec>();
        public PatchSpec[] nappes = Array.Empty<PatchSpec>();
        public HillSpec[] reliefs = Array.Empty<HillSpec>();
        public ViewSpec[] vues = Array.Empty<ViewSpec>();
        public ReserveSpec[] reserves = Array.Empty<ReserveSpec>();
        public HandSpec[] poses = Array.Empty<HandSpec>();
        public EditSpec[] retouches = Array.Empty<EditSpec>();

        public IEnumerable<string> Models()
        {
            foreach (var r in recettes) foreach (var list in new[] { r.coeur, r.lisiere, r.tapis, r.roches, r.culture }) foreach (var p in list) yield return p.m;
            foreach (var s in secteurs) foreach (var list in new[] { s.isoles, s.raccord, s.bois, s.oree, s.sousBois }) foreach (var p in list) yield return p.m;
            foreach (var p in poses) if (!string.IsNullOrEmpty(p.m)) yield return p.m;
        }

        public void Validate(ICollection<string> models)
        {
            void Refuse(string why) => throw new InvalidDataException("Paysage.json · " + why);
            if (schema != 1) Refuse("version inconnue " + schema);
            if (secteurs.Length == 0) Refuse("aucun secteur");
            if (maille < 6) Refuse("maille trop fine, 6 m au minimum");
            var known = new HashSet<string>();
            foreach (var r in recettes) if (string.IsNullOrEmpty(r.id) || !known.Add(r.id)) Refuse("recette sans nom ou en double · " + r.id);
            foreach (var s in secteurs)
            {
                if (s.portee <= 0) Refuse("portée nulle · " + s.id);
                foreach (var p in s.recettes) if (!known.Contains(p.m)) Refuse($"recette inconnue · {p.m} · secteur {s.id}");
            }
            foreach (var s in secteurs) if (s.foret > 0 && s.bois.Length < 2) Refuse("forêt d’un seul arbre · " + s.id);
            foreach (var r in recettes) if (r.rangs > 0 && r.culture.Length < 2) Refuse("champ d’un seul modèle · " + r.id);
            // The same thing laid by hand again and again shows as a stamp: a field, a grove or a wood is a recipe.
            var stamps = new Dictionary<string, int>();
            foreach (var p in poses) if (!string.IsNullOrEmpty(p.m)) stamps[p.m] = stamps.TryGetValue(p.m, out int n) ? n + 1 : 1;
            foreach (var q in stamps) if (q.Value > 3) Refuse($"{q.Key} posé {q.Value} fois à la main · en faire une recette (bosquet, champ en rangs) ou une forêt");
            foreach (var p in poses) if (string.IsNullOrEmpty(p.m) && !known.Contains(p.recette ?? "")) Refuse("groupe posé sans modèle ni recette · " + p.id);
            foreach (string m in Models()) if (!models.Contains(m)) Refuse("modèle absent · " + m);
            foreach (var t in palette) if (Array.IndexOf(LandscapePalette.Roles, t.role) < 0) Refuse("couleur sans emploi · " + t.role);
        }

        public RecipeSpec Recipe(string id) => Array.Find(recettes, r => r.id == id);
    }

    [Serializable] public sealed class ToneSpec { public string role; public string[] tons = Array.Empty<string>(); }
    [Serializable] public sealed class GroundTint { public string prairie = "", lande = "", nappe = "", nappe2 = "", rive = ""; public float sousBois = .16f, lisiere = 2.2f; }
    [Serializable] public sealed class Clearances { public float arbre = 1.4f, rocher = 1.2f, buisson = .7f, sol = .35f, route = 1.4f; }
    [Serializable] public sealed class LocalModel { public string id, strate; }
    [Serializable] public sealed class PickSpec { public string m; public float poids = 1, taille = 1; }
    [Serializable] public sealed class RecipeSpec
    {
        public bool rare;                  // un groupe rare n’a jamais un autre groupe rare pour voisin
        public string id;
        public float rayonMin = 4, rayonMax = 7, allonge = 1.3f, espace = 1, semis = .1f;
        public int rochesMin, rochesMax;
        public float rangs, troncon = 2.7f;                 // a field: metres between two rows, length of one piece of row (culture)
        public int reperes;                                 // a landmark: how many on the whole map, how far from the park, how far apart
        public float presDe = 9, loinDe = 60, ecart = 44;
        public PickSpec[] culture = Array.Empty<PickSpec>();
        public PickSpec[] coeur = Array.Empty<PickSpec>(), lisiere = Array.Empty<PickSpec>(), tapis = Array.Empty<PickSpec>(), roches = Array.Empty<PickSpec>();
    }
    [Serializable] public sealed class SectorSpec
    {
        public string id, nom;
        public float x, z, portee = 30, couverture = .6f, isole = .15f, prairie, lande, tailleMin = .85f, tailleMax = 1.15f, angle, densiteRaccord = .5f;
        public float foret;                                 // share of the sector under dense woods
        public PickSpec[] bois = Array.Empty<PickSpec>(), oree = Array.Empty<PickSpec>(), sousBois = Array.Empty<PickSpec>();
        public PickSpec[] recettes = Array.Empty<PickSpec>(), isoles = Array.Empty<PickSpec>(), raccord = Array.Empty<PickSpec>();
    }
    [Serializable] public sealed class PatchSpec { public string id, forme = "mare"; public float x, z, largeur = 10, profondeur = 8, angle, ton; }
    [Serializable] public sealed class HillSpec { public float x, z, largeur = 30, profondeur = 20, hauteur = 4, angle; }
    [Serializable] public sealed class ViewSpec { public string id; public float x, z, versX, versZ, largeur = 8; }
    [Serializable] public sealed class ReserveSpec { public string id; public float x, z, rayon = 4; }
    [Serializable] public sealed class HandSpec { public string id, m, recette, secteur; public float x, z, r, s = 1, rayon = 5; public int graine; }
    [Serializable] public sealed class EditSpec { public string id; public bool retirer; public float dx, dz, r; }

    public enum Layer3D { Arbre, Rocher, Buisson, Sol }

    // One model of the library as the scene needs it. Foot: what touches the ground. Spread: the crown.
    [Serializable]
    public sealed class LandscapeModel
    {
        public string key;
        public Layer3D layer;
        public float height, spread, foot, root;      // root: the trunk alone, without the low branches of a spruce
        public Mesh near, far;
    }

    // Shapes carry a colour role and a tone, never a colour: each game paints the same trees its own way.
    public static class LandscapePalette
    {
        public static readonly string[] Roles = { "feuillage", "feuillage2", "feuillage3", "palme", "plumet", "tronc", "tronc_clair", "marque",
            "roche", "cassure", "mousse", "herbe", "couvre_sol", "fleur", "succulente", "bois_mort" };
        static readonly string[] Usual = { "#4FA06B", "#3E8A63", "#8FB08A", "#4FAE62", "#F0A9B8", "#A9785A", "#EFE6D8", "#6B4B3E",
            "#A9A6A0", "#C9C4BA", "#93B07A", "#A9BE6E", "#8FB45E", "#F2C14E", "#6FB7A4", "#A88C72" };
        static readonly float[] Shades = { .56f, .80f, 1, 1.20f };
        const int Rows = 32;        // a continuous ramp: the four tones stand at 1/8, 3/8, 5/8 and 7/8

        public static Texture2D Paint(LandscapeSpec spec)
        {
            var t = new Texture2D(Roles.Length, Rows, TextureFormat.RGBA32, false) { name = "Palette du paysage", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int c = 0; c < Roles.Length; c++)
            {
                var own = Array.Find(spec.palette, p => p.role == Roles[c])?.tons;
                var four = new Color[4];
                for (int k = 0; k < 4; k++)
                {
                    Color q;
                    if (own != null && own.Length == 4) q = ParkTools.Hex(own[k]);
                    else
                    {
                        q = ParkTools.Hex(own != null && own.Length > 0 ? own[0] : Usual[c]);
                        q = new Color(q.r * Shades[k], q.g * Shades[k], Mathf.Clamp01(q.b * Shades[k] + (1 - Shades[k]) * .08f));
                    }
                    four[k] = q;
                }
                for (int y = 0; y < Rows; y++)
                {
                    float v = Mathf.Clamp((y + .5f) / Rows * 4 - .5f, -.5f, 3.5f);
                    int k = Mathf.Clamp(Mathf.FloorToInt(v), 0, 2);
                    t.SetPixel(c, y, Color.LerpUnclamped(four[k], four[k + 1], v - k));
                }
            }
            t.Apply(false);
            return t;
        }
    }

    // Always the same draw for the same place: what stands here never depends on what stands elsewhere.
    public struct Dice
    {
        uint s;
        public Dice(uint seed) { s = seed; }
        public static uint Mix(uint h) { h ^= h >> 16; h *= 0x7feb352d; h ^= h >> 15; h *= 0x846ca68b; return h ^ (h >> 16); }
        public static uint Cell(int seed, int kind, int x, int z) => Mix(Mix(Mix((uint)seed * 0x9e3779b9 + (uint)kind) + (uint)x * 0x85ebca6b) + (uint)z * 0xc2b2ae35);
        public float Next() { s += 0x9e3779b9; return (Mix(s) >> 8) / 16777216f; }
        public float Next(float a, float b) => a + (b - a) * Next();

        public static float Noise(float x, float z, int seed)
        {
            int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z);
            float fx = x - ix, fz = z - iz;
            fx = fx * fx * (3 - 2 * fx); fz = fz * fz * (3 - 2 * fz);
            float At(int a, int b) => (Cell(seed, 77, a, b) >> 8) / 16777216f;
            return Mathf.Lerp(Mathf.Lerp(At(ix, iz), At(ix + 1, iz), fx), Mathf.Lerp(At(ix, iz + 1), At(ix + 1, iz + 1), fx), fz);
        }
    }
}
