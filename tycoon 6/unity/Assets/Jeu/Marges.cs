// Essai -marges : distance de chaque texte de bouton à son bord, à ses icônes et aux entailles du ticket (pendant de comparer/marges_web.py).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Trone
{
    public sealed partial class Capture
    {
        static readonly string[] BOITES = { "bouton", "acheter", "chip", "pilule", "but", "bulle", "suivi", "onglet", "mesure" };
        const float COTE = 4, ICONE = 3, HAUT = 1.5f;
        int mesures; readonly Dictionary<string, (float d, string ou)> pire = new Dictionary<string, (float, string)>(); readonly SortedDictionary<string, (float d, int n, string ou)> pres = new SortedDictionary<string, (float, int, string)>();

        static bool Montre(VisualElement e) { for (; e != null; e = e.parent) if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.visibility == Visibility.Hidden) return false; return true; }
        // L'encre d'un texte, et non sa boîte : largeur mesurée, placée selon l'alignement ; hauteur d'un corps au milieu.
        static Rect Encre(Texte t)
        {
            Rect c = t.contentRect, w = t.worldBound; var m = t.MeasureTextSize(t.text, c.width + 0.01f, t.resolvedStyle.whiteSpace == WhiteSpace.NoWrap ? VisualElement.MeasureMode.Undefined : VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined);
            bool milieu = t.resolvedStyle.unityTextAlign == TextAnchor.UpperCenter || t.resolvedStyle.unityTextAlign == TextAnchor.MiddleCenter; float l = m.x, x = w.x + c.x + (milieu ? (c.width - l) / 2 : 0), s = t.resolvedStyle.fontSize; float lignes = Mathf.Max(1, Mathf.Round(m.y / (s * 1.25f)));
            float h = s * 0.9f + (lignes - 1) * s * t.interligne / 100f; return new Rect(x, w.center.y - h / 2, l, h);
        }
        void Releve(string genre, float d, float seuil, string nom, string ou)
        {
            mesures++; if (!pire.TryGetValue(genre, out var p) || d < p.d) pire[genre] = (d, nom + " · " + ou);
            if (d < seuil) { string k = genre + " " + nom; pres.TryGetValue(k, out var q); pres[k] = q.n == 0 || d < q.d ? (d, q.n + 1, ou) : (q.d, q.n + 1, q.ou); }
        }
        void Mesurer(string ou)
        {
            foreach (string classe in BOITES) foreach (var b in j.hud.Racine.Query(className: classe).ToList())
            {
                if (!Montre(b) || b.worldBound.width < 1) continue; var q = b.worldBound; var boite = b as Boite; bool nu = boite == null || !boite.Peint && b.resolvedStyle.backgroundColor.a == 0;
                var textes = b.Query<Texte>().ToList().Where(t => Montre(t) && !string.IsNullOrWhiteSpace(t.text)).Select(t => (t, r: Encre(t))).ToList(); if (textes.Count == 0) continue;
                string nom = string.Concat(textes.Select(t => t.t.text)); nom = nom.Substring(0, Math.Min(34, nom.Length)) + " [" + string.Join(" ", b.GetClasses()) + "]"; float coupe = boite?.Entaille ?? 0, bas = boite?.Bord ?? 0;
                foreach (var (t, r) in textes)
                {
                    if (!nu) { Releve("cote", Mathf.Min(r.xMin - q.xMin, q.xMax - r.xMax) - coupe, COTE, nom, ou); Releve("haut", Mathf.Min(r.yMin - q.yMin, q.yMax - bas - r.yMax), HAUT, nom, ou); } else Releve("nu", Mathf.Min(r.xMin - q.xMin, q.xMax - r.xMax), -0.5f, nom, ou);
                    foreach (var i in b.Query<Icone>().ToList()) { if (!Montre(i)) continue; var w = i.worldBound; if (w.width < 1) continue; float h = Mathf.Max(w.xMin - r.xMax, r.xMin - w.xMax), v = Mathf.Max(w.yMin - r.yMax, r.yMin - w.yMax); Releve("icone", v > 0 ? Mathf.Max(h, v + 2) : h, ICONE, nom, ou); }
                    foreach (var (u, w) in textes) if (u != t) { float d = Mathf.Max(Mathf.Max(w.xMin - r.xMax, r.xMin - w.xMax), Mathf.Max(w.yMin - r.yMax, r.yMin - w.yMax)); if (d < 0) Releve("texte", d, -0.5f, nom, ou); }
                }
            }
        }
        IEnumerator Marges()
        {
            yield return Attendre(0.5f); j.arret = true; var w = j.s.state.wallet;
            void Cas(int riche, int bonus, string carte)
            {
                var s = j.s; w = s.state.wallet; s.state.coins = riche > 0 ? 987654321 : 12; w.gems = riche > 0 ? 12345 : 10; s.state.boostThrough = bonus > 0 ? s.Tick + 1799 * 30 : 0; w.offer = carte; w.offerCash = carte == "prime" ? 123456 : 0; w.shownAt = w.clock; s.state.hintSeen = carte != ""; w.baseCash = w.absenceSeconds = 0;
            }
            void Etat(int e)
            {
                var st = j.s.state; st.zones = e > 0 ? 3 : 1; st.parking = e > 1 ? 10 : e > 0 ? 5 : 1;
                for (int i = 0; i < st.facilities.Length; i++) { var f = st.facilities[i]; f.level = e > 1 ? 5 : e > 0 ? 1 + i % 4 : j.s.site.facilities[i].openLevel; f.speed = e > 1 ? 5 : e > 0 ? 1 + i % 5 : 1; f.fare = e > 1 ? 5 : e > 0 ? 1 + i * 2 % 5 : 1; }
            }
            IEnumerator Voir(string ou) { j.hud.Dessiner(); yield return null; yield return null; j.hud.ChaqueImage(0.02f); yield return null; Mesurer(ou); }
            for (int grand = 0; grand < 2; grand++)
            {
                if (j.prefs.grand != grand > 0) j.Agir("pref:grand"); yield return Attendre(0.2f);
                for (int bonus = 0; bonus < 2; bonus++) for (int e = 0; e < 3; e++) for (int riche = 0; riche < 2; riche++)
                {
                    string ici = $"{Screen.width / j.Dpr:F0} {(grand > 0 ? "grand" : "normal")} {(bonus > 0 ? "×2" : "—")} état {e} {(riche > 0 ? "riche" : "pauvre")} "; Etat(e);
                    foreach (string carte in new[] { "", "prime", "group" }) { j.confirme = false; j.hud.Fermer(); yield return Attendre(0.15f); Cas(riche, bonus, carte); yield return Voir(ici + "carte " + carte); if (e == 2 && riche == 1 && carte == "") yield return Photo($"m{grand}{bonus}-barre"); }
                    Cas(riche, bonus, "");
                    foreach (var (page, arg) in new[] { ("usine", -1), ("quai", -1), ("carnet", -1), ("gains", -1), ("reglages", -1), ("atelier", 0), ("atelier", 1), ("atelier", 8), ("atelier", 12), ("saison", -1), ("retour", -1), ("demande", -1) })
                    {
                        w = j.s.state.wallet; if (page == "retour") { w.baseCash = 12345678; w.absenceSeconds = 28800; } j.confirme = false; j.hud.Ouvrir(page == "demande" ? "reglages" : page, arg); j.confirme = page == "demande"; yield return Voir(ici + page + (arg >= 0 ? " " + arg : "")); if (e == 2 && riche == 1 && page == "gains") yield return Photo($"m{grand}{bonus}-gains"); w.baseCash = w.absenceSeconds = 0;
                    }
                }
            }
            if (j.prefs.grand) j.Agir("pref:grand"); j.confirme = false; j.hud.Fermer(); yield return Attendre(0.3f); Cas(0, 0, ""); int objectif = j.s.state.goal;
            for (int g = 0; g < j.s.site.goals.Length; g++) foreach (var (pieces, joyaux) in new[] { (60.0, 10), (999999, 150), (987654321, 12345) }) { j.s.state.goal = g; j.s.state.coins = pieces; j.s.state.wallet.gems = joyaux; yield return Voir($"{Screen.width / j.Dpr:F0} objectif {g} bourse {pieces}"); if (g == 0 && pieces > 1e6) yield return Photo("m-bourse-pleine"); }
            j.s.state.goal = objectif;
            j.confirme = false; j.hud.Fermer(); foreach (var p in pire.OrderBy(p => p.Key)) notes.Add($"     au plus près, {p.Key} : {p.Value.d:F1} px · {p.Value.ou}");
            foreach (var p in pres.OrderBy(p => p.Value.d).Take(40)) notes.Add($"     trop près, {p.Key} : {p.Value.n} fois, pire {p.Value.d:F1} px, {p.Value.ou}");
            Verifier("aucun texte ne touche un bord, une icône ou un pointillé", pres.Count == 0 && mesures > 5000, $"{mesures} mesures, {pres.Count} texte(s) trop près");
        }
    }
}
