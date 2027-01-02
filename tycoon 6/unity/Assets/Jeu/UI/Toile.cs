// Ce que UI Toolkit ne sait pas faire et que le CSS du web demande : ombres floues, dégradé, entailles du ticket, polices à graisse précise.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using TextElement = UnityEngine.UIElements.TextElement;

namespace Trone
{
    public static class Toile
    {
        public static float pixel = 1;      // taille d'un pixel de l'écran, en pixels logiques
        static readonly Dictionary<string, Color> couleurs = new Dictionary<string, Color>();
        public static Color Hex(string c) { if (!couleurs.TryGetValue(c, out var v)) { ColorUtility.TryParseHtmlString(c, out v); couleurs[c] = v; } return v; }
        static Vertex S(Vector2 p, Color c, float a = 1) { c.a *= a; return new Vertex { position = new Vector3(p.x, p.y, Vertex.nearZ), tint = c }; }

        // Contour fermé vu tout entier depuis son centre, bord adouci sur un pixel ; la couleur peut dépendre du point.
        public static void Forme(MeshGenerationContext g, List<Vector2> o, Func<Vector2, Color> teinte)
        {
            int n = o.Count; if (n < 3) return; var m = Vector2.zero; float aire = 0;
            for (int i = 0; i < n; i++) { m += o[i] / n; var a = o[i]; var b = o[(i + 1) % n]; aire += a.x * b.y - b.x * a.y; }
            var v = new Vertex[1 + n * 2]; var t = new ushort[n * 9]; v[0] = S(m, teinte(m)); float sens = aire > 0 ? 1 : -1;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = (o[i] - o[(i + n - 1) % n]).normalized, b = (o[(i + 1) % n] - o[i]).normalized, q = (a + b).normalized, dehors = new Vector2(q.y, -q.x) * sens * pixel * 0.5f; var c = teinte(o[i]);
                v[1 + i] = S(o[i] - dehors, c); v[1 + n + i] = S(o[i] + dehors, c, 0);
                int k = (i + 1) % n, u = i * 9; ushort A = (ushort)(1 + i), B = (ushort)(1 + k), D = (ushort)(1 + n + i), E = (ushort)(1 + n + k);
                if (sens > 0) { t[u] = 0; t[u + 1] = A; t[u + 2] = B; t[u + 3] = A; t[u + 4] = D; t[u + 5] = E; t[u + 6] = A; t[u + 7] = E; t[u + 8] = B; }
                else { t[u] = 0; t[u + 1] = B; t[u + 2] = A; t[u + 3] = A; t[u + 4] = E; t[u + 5] = D; t[u + 6] = A; t[u + 7] = B; t[u + 8] = E; }
            }
            var w = g.Allocate(v.Length, t.Length); w.SetAllVertices(v); w.SetAllIndices(t);
        }
        public static void Arc(List<Vector2> o, float x, float y, float rx, float ry, float a, float b, int n) { for (int i = 0; i <= n; i++) { float q = Mathf.Lerp(a, b, i / (float)n) * Mathf.Deg2Rad; o.Add(new Vector2(x + Mathf.Cos(q) * rx, y + Mathf.Sin(q) * ry)); } }
        // Rectangle : rayons haut gauche, haut droit, bas droit, bas gauche ; entaille ronde au milieu des côtés.
        public static List<Vector2> Cadre(Rect r, Vector4 c, float entaille = 0)
        {
            var o = new List<Vector2>();
            void Coin(float x, float y, float q, float a) { if (q > 0.01f) Arc(o, x, y, q, q, a, a + 90, 10); else o.Add(new Vector2(x, y)); }
            Coin(r.xMin + c.x, r.yMin + c.x, c.x, 180); Coin(r.xMax - c.y, r.yMin + c.y, c.y, 270); if (entaille > 0) Arc(o, r.xMax, r.center.y, entaille, entaille, 270, 90, 12);
            Coin(r.xMax - c.z, r.yMax - c.z, c.z, 0); Coin(r.xMin + c.w, r.yMax - c.w, c.w, 90); if (entaille > 0) Arc(o, r.xMin, r.center.y, entaille, entaille, 90, -90, 12);
            return o;
        }
        public static void Disque(MeshGenerationContext g, Vector2 c, float r, Color teinte) { if (r <= 0) return; var o = new List<Vector2>(); int n = Mathf.Clamp((int)(r * 3), 14, 48); for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; o.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); } Forme(g, o, _ => teinte); }

        // Une bordure basse ou haute du CSS : un croissant qui s'affine dans les coins arrondis (rayon à gauche, à droite).
        public static void Bord(MeshGenerationContext g, Rect r, float rg, float rd, float e, Color c, bool haut)
        {
            const int n = 10; var v = new List<Vertex>(); var t = new List<ushort>(); float h = pixel * 0.5f; Vector2 P(float x, float y) => new Vector2(x, haut ? r.yMin + r.yMax - y : y);
            void Colonne(float x, float yi, float yo, Vector2 d) { v.Add(S(P(x, yi - h), c, 0)); v.Add(S(P(x, Mathf.Min(yi + h, yo)), c)); v.Add(S(P(x - d.x * h, yo - d.y * h), c)); v.Add(S(P(x + d.x * h, yo + d.y * h), c, 0)); }
            void Coin(float cx, float q, float de) { for (int i = 0; i <= n; i++) { float a = (de - 90f * i / n) * Mathf.Deg2Rad, k = Mathf.Cos(a), s = Mathf.Sin(a); Colonne(cx + k * q, r.yMax - q + s * Mathf.Max(0, q - e), r.yMax - q + s * q, new Vector2(k, s)); } }
            if (rg > 0.01f) Coin(r.xMin + rg, rg, 180); else Colonne(r.xMin, r.yMax - e, r.yMax, new Vector2(0, 1));
            if (rd > 0.01f) Coin(r.xMax - rd, rd, 90); else Colonne(r.xMax, r.yMax - e, r.yMax, new Vector2(0, 1));
            // Les deux sens : une face vue de dos ne se dessine pas, et le miroir du haut retourne tout.
            void Face(int a, int b, int d) { t.Add((ushort)a); t.Add((ushort)b); t.Add((ushort)d); t.Add((ushort)a); t.Add((ushort)d); t.Add((ushort)b); }
            for (int i = 0; i + 4 < v.Count; i += 4) for (int j = 0; j < 3; j++) { Face(i + j, i + 4 + j, i + 5 + j); Face(i + j, i + 5 + j, i + j + 1); }
            var w = g.Allocate(v.Count, t.Count); w.SetAllVertices(v.ToArray()); w.SetAllIndices(t.ToArray());
        }

        static float Erf(float x) { float s = Mathf.Sign(x), q; x = Mathf.Abs(x); q = 1 / (1 + 0.3275911f * x); return s * (1 - ((((1.061405429f * q - 1.453152027f) * q + 1.421413741f) * q - 0.284496736f) * q + 0.254829592f) * q * Mathf.Exp(-x * x)); }
        // Ombre portée : un rectangle flouté par une gaussienne d'écart type flou / 2, comme box-shadow.
        public static void Ombre(MeshGenerationContext g, Rect r, float flou, Color c, float rayon)
        {
            float sigma = flou / 2; var X = Coupes(r.xMin, r.xMax, flou); var Y = Coupes(r.yMin, r.yMax, flou); int n = X.Count, m = Y.Count; var v = new Vertex[n * m]; var t = new ushort[(n - 1) * (m - 1) * 6];
            for (int j = 0; j < m; j++) for (int i = 0; i < n; i++)
            {
                // Distance au cadre arrondi, adoucie : suit les coins mieux qu'un produit de deux flous.
                float qx = Mathf.Abs(X[i] - r.center.x) - r.width / 2 + rayon, qy = Mathf.Abs(Y[j] - r.center.y) - r.height / 2 + rayon, d = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - rayon;
                v[j * n + i] = S(new Vector2(X[i], Y[j]), c, 0.5f - 0.5f * Erf(d / (sigma * 1.41421f)));
            }
            int k = 0; for (int j = 0; j < m - 1; j++) for (int i = 0; i < n - 1; i++) { int a = j * n + i; t[k++] = (ushort)a; t[k++] = (ushort)(a + 1); t[k++] = (ushort)(a + n + 1); t[k++] = (ushort)a; t[k++] = (ushort)(a + n + 1); t[k++] = (ushort)(a + n); }
            var w = g.Allocate(v.Length, t.Length); w.SetAllVertices(v); w.SetAllIndices(t);
        }
        static List<float> Coupes(float a, float b, float flou)
        {
            var o = new List<float>(); float dans = Mathf.Min(flou + 8, (b - a) / 2); const int n = 9;
            for (int i = 0; i <= n; i++) o.Add(Mathf.Lerp(a - flou * 1.3f, a + dans, i / (float)n)); for (int i = 0; i <= n; i++) o.Add(Mathf.Lerp(b - dans, b + flou * 1.3f, i / (float)n)); return o;
        }
    }

    // La police du système, celle que Chrome affiche pour le jeu web ; une par graisse et par interligne. Rien n'est embarqué.
    // Safari, lui, suit « ui-rounded » : pour ce dessin arrondi, FICHIER = SFNSRounded.ttf et INSTANCES = 7, 8, 9, 10.
    public static class Polices
    {
        const string FICHIER = "/System/Library/Fonts/SFNS.ttf", PENCHEE = "/System/Library/Fonts/SFNSItalic.ttf", EMOJI = "/System/Library/Fonts/Apple Color Emoji.ttc";
        static readonly Dictionary<int, int> INSTANCES = new Dictionary<int, int> { [600] = 6, [700] = 7, [800] = 8, [900] = 9 };
        static readonly Dictionary<int, float> CHIFFRE = new Dictionary<int, float> { [600] = 0.6037f, [700] = 0.6207f, [800] = 0.6439f, [900] = 0.6651f };      // mesuré dans Chrome
        static readonly Dictionary<(int, int, bool), FontAsset> faites = new Dictionary<(int, int, bool), FontAsset>();
        static FontAsset emoji;
        public static bool Systeme { get; private set; }
        const int CORPS = 96, MARGE = 10;

        // interligne : en centièmes du corps. chiffres : largeur égale pour les chiffres (« tabular-nums »).
        static FontAsset penchee; public static FontAsset Penchee() { if (!penchee) { penchee = File.Exists(PENCHEE) ? Ouvrir(PENCHEE, INSTANCES[800] << 16, CORPS, MARGE, GlyphRenderMode.SDFAA) : null; if (penchee) penchee.hideFlags = HideFlags.HideAndDontSave; else penchee = De(800); } return penchee; }
        public static FontAsset De(int graisse, int interligne = 125, bool chiffres = false)
        {
            if (faites.TryGetValue((graisse, interligne, chiffres), out var f) && f) return f;
            if (File.Exists(FICHIER)) f = Ouvrir(FICHIER, INSTANCES[graisse] << 16, CORPS, MARGE, GlyphRenderMode.SDFAA);
            Systeme = f; if (!f) f = FontAsset.CreateFontAsset(Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"), CORPS, MARGE, GlyphRenderMode.SDFAA, 1024, 1024);
            f.name = $"Système {graisse}"; f.hideFlags = HideFlags.HideAndDontSave; f.isMultiAtlasTexturesEnabled = true;
            var i = f.faceInfo; float ajout = (interligne / 100f * i.pointSize - (i.ascentLine - i.descentLine)) / 2; i.ascentLine += ajout; i.descentLine -= ajout; i.lineHeight = interligne / 100f * i.pointSize; f.faceInfo = i;
            if (chiffres)
            {
                f.TryAddCharacters("0123456789"); float large = CHIFFRE[graisse] * i.pointSize;
                for (char c = '0'; c <= '9'; c++) { var q = f.characterLookupTable[c].glyph; var m = q.metrics; m.horizontalBearingX += (large - m.horizontalAdvance) / 2; m.horizontalAdvance = large; q.metrics = m; }
            }
            if (File.Exists(EMOJI)) { if (!emoji) { emoji = Ouvrir(EMOJI, 0, 64, 4, GlyphRenderMode.COLOR); if (emoji) emoji.hideFlags = HideFlags.HideAndDontSave; } if (emoji) f.fallbackFontAssetTable = new List<FontAsset> { emoji }; }
            return faites[(graisse, interligne, chiffres)] = f;
        }
        // Unity prévient à tort que la police est illisible tant que le chemin n'est pas posé : on se tait, puis on relit.
        static FontAsset Ouvrir(string fichier, int face, int corps, int marge, GlyphRenderMode mode)
        {
            bool journal = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false; FontAsset f = null;
            try { f = FontAsset.CreateFontAsset(fichier, face, corps, marge, mode, 1024, 1024); } finally { Debug.unityLogger.logEnabled = journal; }
            if (f) f.ReadFontAssetDefinition(); return f;
        }
        public static float Montee(FontAsset f) => f.faceInfo.ascentLine / f.faceInfo.pointSize;
    }

    // Un texte placé comme par Chrome : l'espacement que macOS donne à sa police selon le corps, et la même ligne de base.
    public sealed class Texte : TextElement
    {
        static readonly CustomStyleProperty<float> REGLE = new CustomStyleProperty<float>("--regle");
        // Largeur moyenne à ajouter par lettre, en millièmes du corps, mesurée dans Chrome (l'instance de la police est dessinée pour les grands corps).
        static readonly float[] CORPS = { 11.5f, 12, 12.5f, 13, 13.5f, 14, 15, 15.5f, 16, 17, 18, 19, 19.5f, 20, 21, 24, 28, 30, 36 };
        static readonly Dictionary<int, float[]> AJOUT = new Dictionary<int, float[]> {
            [600] = new[] { 57.0f, 54.1f, 51.2f, 48.3f, 45.8f, 43.4f, 38.5f, 36.5f, 34.6f, 28.7f, 27.3f, 25.7f, 22.2f, 18.7f, 16.2f, 12.4f, 13.3f, 12.8f, 9.8f },
            [700] = new[] { 53.6f, 50.7f, 47.8f, 44.8f, 42.4f, 40.0f, 35.1f, 33.1f, 31.2f, 25.3f, 23.8f, 22.4f, 19.1f, 15.8f, 13.6f, 10.8f, 12.1f, 11.6f, 8.7f },
            [800] = new[] { 44.1f, 41.2f, 38.3f, 35.4f, 32.9f, 30.5f, 25.6f, 23.6f, 21.7f, 15.8f, 14.6f, 13.2f, 10.1f, 7.0f, 5.1f, 3.1f, 4.9f, 4.4f, 1.5f },
            [900] = new[] { 37.2f, 34.2f, 31.3f, 28.4f, 25.9f, 23.5f, 18.6f, 16.7f, 14.7f, 8.8f, 7.6f, 6.4f, 3.4f, 0.4f, -1.1f, -2.1f, -0.0f, -0.5f, -3.5f } };
        public int graisse = 800, interligne = 125;
        // Changer un style pendant que Unity les calcule lui en fait oublier d'autres : on note, puis « Regler » passe après.
        static readonly HashSet<Texte> attente = new HashSet<Texte>(); public static bool Nouveaux { get; private set; }
        public Texte() { enableRichText = false; parseEscapeSequences = false; pickingMode = PickingMode.Ignore; AddToClassList("t"); Nouveaux = true; RegisterCallback<CustomStyleResolvedEvent>(_ => attente.Add(this)); RegisterCallback<GeometryChangedEvent>(_ => attente.Add(this)); }
        public static void Regler() { Nouveaux = false; if (attente.Count == 0) return; foreach (var t in attente) if (t.panel != null) t.Placer(); attente.Clear(); }
        static float Ajout(int graisse, float s) { var a = AJOUT[graisse]; int i = 0; while (i < CORPS.Length - 2 && s > CORPS[i + 1]) i++; return Mathf.Lerp(a[i], a[i + 1], (s - CORPS[i]) / (CORPS[i + 1] - CORPS[i])); }
        float corps, marge = float.NaN, reste; int reglee, serree;
        void Placer()
        {
            float s = resolvedStyle.fontSize; if (!(s > 0) || !Polices.Systeme) return; const float A = 1980 / 2048f, D = 432 / 2048f; float l = interligne / 100f * s;
            if (s != corps || graisse != reglee || interligne != serree)
            {
                corps = s; reglee = graisse; serree = interligne; style.letterSpacing = Ajout(graisse, s) / 10;      // Unity compte en centièmes du corps
                float a = Mathf.Round(A * s), d = Mathf.Round(D * s); style.translate = new Translate(0, a + Mathf.Floor((l - a - d) / 2) - (A * s + (l - (A + D) * s) / 2));      // Chrome arrondit la montée et la descente au pixel
            }
            // Unity arrondit chaque texte au demi-pixel supérieur : rendu en marge, sinon la page s'allonge ligne après ligne.
            if (float.IsNaN(marge)) marge = resolvedStyle.marginBottom; if (!(contentRect.width > 0)) return;
            float h = MeasureTextSize(text, contentRect.width + 0.01f, MeasureMode.AtMost, 0, MeasureMode.Undefined).y, r = h - Mathf.Round(h / l) * l; if (r > 0 && r < 0.7f && Mathf.Abs(r - reste) > 0.02f) { reste = r; style.marginBottom = marge - r; }
        }
    }

    // Boîte dont l'ombre, le fond et la bordure basse viennent de propriétés « -- » de Hud.uss.
    public sealed class Boite : VisualElement
    {
        static CustomStyleProperty<float> P(string n) => new CustomStyleProperty<float>(n);
        static readonly CustomStyleProperty<float> OY = P("--ombre-y"), FLOU = P("--ombre-flou"), BORD = P("--bord-bas"), RAYON = P("--rayon"), ENTAILLE = P("--entaille"), COINS = P("--coins");
        static readonly CustomStyleProperty<Color> OMBRE = new CustomStyleProperty<Color>("--ombre"), FOND = new CustomStyleProperty<Color>("--fond"), BAS = new CustomStyleProperty<Color>("--fond-bas"), TEINTE = new CustomStyleProperty<Color>("--bord"), HAUT = new CustomStyleProperty<Color>("--bord-haut");
        float oy, flou, bord, rayon, entaille; int coins; Color ombre, fond, bas, teinte, dessus; bool peint, degrade;
        public float Bord => bord; public float Entaille => entaille; public bool Peint => peint;      // pour mesurer les marges
        public Boite() { RegisterCallback<CustomStyleResolvedEvent>(Lire); generateVisualContent += Peindre; }
        void Lire(CustomStyleResolvedEvent e)
        {
            var s = e.customStyle; peint = s.TryGetValue(FOND, out fond); if (!peint) { MarkDirtyRepaint(); return; }
            float F(CustomStyleProperty<float> p) => s.TryGetValue(p, out float v) ? v : 0;
            oy = F(OY); flou = F(FLOU); bord = F(BORD); rayon = F(RAYON); entaille = F(ENTAILLE); coins = (int)F(COINS); s.TryGetValue(OMBRE, out ombre); degrade = s.TryGetValue(BAS, out bas); s.TryGetValue(TEINTE, out teinte); if (!s.TryGetValue(HAUT, out dessus)) dessus = Color.clear; MarkDirtyRepaint();
        }
        void Peindre(MeshGenerationContext g)
        {
            if (!peint) return; var r = new Rect(0, 0, resolvedStyle.width, resolvedStyle.height); if (!(r.width > 1 && r.height > 1)) return;
            float R = Mathf.Min(rayon, Mathf.Min(r.width, r.height) / 2); var c = coins == 1 ? new Vector4(R, R, 0, 0) : coins == 2 ? new Vector4(R, 0, 0, R) : coins == 3 ? new Vector4(0, R, R, R) : new Vector4(R, R, R, R);      // 1 : arrondi en haut ; 2 : à gauche ; 3 : partout sauf en haut à gauche
            if (flou > 0) Toile.Ombre(g, new Rect(0, oy, r.width, r.height), flou, ombre, R);
            Toile.Forme(g, Toile.Cadre(r, c, entaille), p => degrade ? Color.Lerp(fond, bas, Mathf.Clamp01(p.y / r.height)) : fond);
            float b = bord > 0 ? bord : resolvedStyle.borderBottomWidth, h = resolvedStyle.borderTopWidth;      // « border-…-width » garde la place, la couleur vient de --bord
            if (b > 0) { if (coins == 2) BordGauche(g, r, R); else Toile.Bord(g, r, c.w, c.z, b, teinte, false); }
            if (h > 0 && dessus.a > 0) Toile.Bord(g, r, c.x, c.y, h, dessus, true);
        }
        void BordGauche(MeshGenerationContext g, Rect r, float R)      // l'offre touche le bord droit : seul son coin gauche s'arrondit
        { var o = new List<Vector2>(); Toile.Arc(o, R, r.height - R, R, R, 180, 90, 10); o.Add(new Vector2(r.width, r.height)); o.Add(new Vector2(r.width, r.height - bord)); Toile.Arc(o, R, r.height - R, R, R - bord, 90, 180, 10);
          var p = g.painter2D; p.fillColor = teinte; p.BeginPath(); p.MoveTo(o[0]); for (int i = 1; i < o.Count; i++) p.LineTo(o[i]); p.ClosePath(); p.Fill(); }
    }

    public sealed class Icone : VisualElement
    {
        Svg svg; float vue; string source;
        TextElement mot;      // le « ×2 » : penché, comme tout texte d'une balise <i>
        public Icone() { pickingMode = PickingMode.Ignore; generateVisualContent += g => svg?.Dessiner(g, contentRect, vue, resolvedStyle.color); RegisterCallback<CustomStyleResolvedEvent>(_ => MarkDirtyRepaint()); RegisterCallback<GeometryChangedEvent>(_ => Poser()); }
        void Poser()
        {
            if (svg == null || svg.Mot == null) { mot?.RemoveFromHierarchy(); mot = null; return; } var f = Polices.Penchee();
            if (mot == null) { mot = new TextElement { pickingMode = PickingMode.Ignore }; mot.style.position = Position.Absolute; mot.style.left = mot.style.right = 0; mot.style.unityTextAlign = TextAnchor.UpperCenter; mot.style.whiteSpace = WhiteSpace.NoWrap; mot.style.unityFontDefinition = new FontDefinition { fontAsset = f }; hierarchy.Add(mot); }
            float k = contentRect.width / vue; if (!(k > 0)) return; mot.text = svg.Mot; mot.style.fontSize = svg.MotCorps * k; mot.style.color = svg.MotTeinte; mot.style.top = contentRect.y + svg.MotY * k - Polices.Montee(f) * svg.MotCorps * k;
        }
        public string Source { get => source; set { if (source == value) return; source = value; bool v = value[0] == '@'; vue = v ? 64 : 24; svg = Svg.De(v ? Icons.V[value.Substring(1)] : Icons.I[value]); Poser(); MarkDirtyRepaint(); } }      // « @four » : vignette ; « four » : icône
    }

    // Zone qui défile : molette, doigt. Le contenu garde sa hauteur, la zone prend celle qui reste.
    public sealed class Defile : VisualElement
    {
        public readonly VisualElement dedans = new VisualElement { name = "dedans" }; readonly VisualElement barre = new VisualElement();
        float ou, vitesse, montre; public Action bouge;
        public Defile() { AddToClassList("corps"); dedans.AddToClassList("dedans"); barre.AddToClassList("barre"); barre.pickingMode = PickingMode.Ignore; hierarchy.Add(dedans); hierarchy.Add(barre); RegisterCallback<WheelEvent>(e => { Aller(ou + e.delta.y * Main.MOLETTE); e.StopPropagation(); }); RegisterCallback<GeometryChangedEvent>(_ => Aller(ou)); dedans.RegisterCallback<GeometryChangedEvent>(_ => Aller(ou)); }
        public override VisualElement contentContainer => dedans;
        public float Fin => Mathf.Max(0, dedans.layout.height - layout.height); public float Ou => ou;
        public void Aller(float y)
        {
            float n = float.IsNaN(Fin) ? 0 : Mathf.Clamp(y, 0, Fin); if (n != ou) { ou = n; montre = 1.2f; bouge?.Invoke(); }
            dedans.style.translate = new Translate(0, -Mathf.Round(ou / Toile.pixel) * Toile.pixel);
            float h = layout.height; if (h > 0 && Fin > 0) { float l = Mathf.Max(24, h * h / dedans.layout.height); barre.style.height = l; barre.style.top = (h - l) * ou / Fin; }
        }
        public void Glisser(float dy, float dt) { Aller(ou - dy); if (dt > 0) vitesse = Mathf.Lerp(vitesse, -dy / dt, 0.5f); }
        public void Lacher(bool elan) { if (!elan) vitesse = 0; }
        public void Avancer(float dt, bool tenu) { if (!tenu && Mathf.Abs(vitesse) > 8) { Aller(ou + vitesse * dt); vitesse *= Mathf.Exp(-dt * 3.2f); } else if (!tenu) vitesse = 0; montre -= dt; barre.style.opacity = Mathf.Clamp01(montre * 3); }
    }
}
