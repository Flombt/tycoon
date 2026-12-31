// Essai -appuis : chaque bouton de chaque fiche, appuyé dans les situations où un vrai appui peut se perdre ou toucher autre chose.
// L'appui vise toujours ce que la dernière image montrée affichait sous le doigt, comme le ferait un joueur.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Trone
{
    public sealed partial class Capture
    {
        readonly List<string> touches = new List<string>(); Mouse vraie;
        static readonly (string page, int arg)[] FICHES = { (null, -1), ("atelier", 0), ("atelier", 1), ("usine", -1), ("quai", -1), ("carnet", -1), ("gains", -1), ("saison", -1), ("reglages", -1) };
        static IEnumerable<string> Cles(VisualElement e)
        {
            if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.visibility == Visibility.Hidden) yield break; if (e.userData is N n && n.cle != null) yield return n.cle;
            foreach (var x in e.hierarchy.Children()) foreach (var q in Cles(x)) yield return q;
        }
        IEnumerator Fiche(string page, int arg) { if (Page != null) { j.hud.Fermer(); yield return Attendre(0.32f); yield return null; } if (page != null) { j.hud.Ouvrir(page, arg); yield return Attendre(0.32f); yield return null; yield return null; } }
        bool Dedans(Vector2 p) => p.x > 2 && p.y > 2 && p.x < Screen.width / j.Dpr - 2 && p.y < Screen.height / j.Dpr - 2;
        bool Visible(string cle, out Vector2 p) => j.hud.Lieu(cle, out p) && Dedans(p) && (!j.hud.DansFiche(cle) || j.hud.Corps.worldBound.Contains(p) || cle == "act=fermer");

        sealed class Bilan { public int bons, n; public readonly List<string> rates = new List<string>(); }
        // Aux images lentes, un achat part pendant que le bouton est tenu, et non au relâchement : l'appui est servi, une seule fois.
        void Compter(Bilan b, string cle, string ou) { b.n++; string tenu = j.hud.tenuAchete; j.hud.tenuAchete = null; if (touches.Count == 1 && touches[0] == cle || touches.Count == 0 && tenu == cle) b.bons++; else b.rates.Add($"{ou} {cle} → {(touches.Count == 0 ? "rien" : string.Join("+", touches))}"); touches.Clear(); }
        void Dire(string quoi, Bilan b) => Verifier(quoi, b.n > 0 && b.bons == b.n, $"{b.bons}/{b.n}{(b.rates.Count > 0 ? " · " + string.Join(" ; ", b.rates.Take(6)) : "")}");

        // Un appui sur chaque bouton de chaque fiche ; « faire » dit ce qui arrive entre l'appui et le relâchement.
        IEnumerator Partout(string quoi, Bilan b, int pasSur, Func<Vector2, bool, IEnumerator> faire)
        {
            int k = 0;
            foreach (var (page, arg) in FICHES)
            {
                yield return Fiche(page, arg);
                foreach (string cle in Cles(j.hud.Racine).Distinct().ToArray())
                {
                    if (k++ % pasSur != 0) continue; if (page == null && Page != null) yield return Fiche(null, -1);
                    j.hud.Montrer(cle); yield return null; yield return null; if (!Visible(cle, out var p)) continue;
                    if (page != null && !j.hud.DansFiche(cle)) continue;      // la barre du bas est sous la fiche
                    touches.Clear(); yield return faire(p, page != null); yield return null; yield return null; Compter(b, cle, page ?? "carte");
                }
            }
            Dire(quoi, b);
        }

        IEnumerator Appuis()
        {
            yield return Attendre(1); j.Essayer(Json.Copy(Session.Complete(j.s.site).state)); j.s.state.hintSeen = true; j.s.state.facilities[1].level = 0; j.s.state.zones = 3; j.prefs.offres = false; yield return Attendre(0.5f);
            j.hud.essai = c => { touches.Add(c); return true; };
            foreach (int lent in new[] { 0, 250 })
            {
                lenteur = lent; string a = lent > 0 ? ", quatre images par seconde" : ""; int part = lent > 0 ? 7 : 1;
                yield return Partout("fiche immobile" + a, new Bilan(), part, (p, f) => Tenir(p, 3));
                yield return Partout("appui et relâchement dans la même image" + a, new Bilan(), part, (p, f) => Eclair(p));
                if (lent == 0) yield return Partout("boutons recréés pendant l'appui", new Bilan(), part, (p, f) => Refaire(p));
                yield return Partout("fiche qui bouge sous le doigt" + a, new Bilan(), part, (p, f) => Decaler(p));
                var g = new Bilan();
                foreach (var (page, arg) in FICHES.Skip(1)) foreach (int attente in lent > 0 ? new[] { 1, 2 } : new[] { 1, 2, 4, 7, 12, 20 })
                {
                    yield return Fiche(null, -1); j.hud.Ouvrir(page, arg); if (page == "reglages") j.hud.Montrer("act=sauver"); for (int i = 0; i < attente; i++) yield return null; yield return new WaitForEndOfFrame();
                    var vus = Cles(j.hud.Racine).Distinct().Where(c => j.hud.DansFiche(c) && Visible(c, out _)).ToArray(); if (vus.Length == 0) continue; string cle = page == "reglages" && vus.Contains("act=sauver") ? "act=sauver" : vus[attente % vus.Length]; Visible(cle, out var p);
                    touches.Clear(); yield return Tenir(p, 2); yield return null; yield return null; Compter(g, cle, $"{page}, image {attente} :");
                }
                Dire("appui pendant que la fiche monte" + a, g);
                // La fiche qui descend ne doit plus rien vendre : l'appui va à la barre du bas ou à la carte.
                var d = new Bilan(); j.hud.essai = c => { touches.Add(c); return true; };
                foreach (int attente in lent > 0 ? new[] { 1 } : new[] { 1, 3, 6, 10 })
                {
                    yield return Fiche("usine", -1); j.hud.Fermer(); for (int i = 0; i < attente; i++) yield return null; yield return new WaitForEndOfFrame(); j.hud.Lieu("page=carnet", out _); var barre = j.hud.Racine.Q(className: "b-carnet").worldBound.center; touches.Clear(); yield return Tenir(barre, 2); yield return null; yield return null;
                    d.n++; if (!touches.Any(c => c.StartsWith("achat=") || c.StartsWith("page=atelier"))) d.bons++; else d.rates.Add($"image {attente} → {string.Join("+", touches)}"); touches.Clear();
                }
                Dire("appui pendant que la fiche descend" + a, d);
                // Deux appuis rapides sur « Usine » : le second tombe sur la fiche qui arrive, il ne doit rien acheter.
                var e = new Bilan(); j.hud.essai = c => { touches.Add(c); return !c.StartsWith("page="); };
                foreach (float pause in lent > 0 ? new[] { 0.05f } : new[] { 0.03f, 0.06f, 0.1f, 0.15f, 0.2f })
                {
                    yield return Fiche(null, -1); j.hud.Lieu("page=usine", out var p); touches.Clear(); yield return Tenir(p, 2); yield return Attendre(pause); yield return Tenir(p, 2); yield return null; yield return null;
                    e.n++; if (touches.Count == 1 && Page == "usine") e.bons++; else e.rates.Add($"{pause * 1000:F0} ms → {string.Join("+", touches)}, fiche {Page ?? "aucune"}"); touches.Clear();
                }
                Dire("deux appuis rapides au même endroit" + a, e);
                yield return Fiche(null, -1); j.monde.cam.Recentrer(); yield return Attendre(1); var m = new Bilan();
                for (int k = 0; k < 4; k++) { yield return Fiche(null, -1); yield return Attendre(0.6f); j.hud.dernier = "rien"; yield return Tenir(Atelier(j.s.source), lent > 0 ? 1 : 3); yield return null; yield return null; m.n++; if (Page == "atelier") m.bons++; else m.rates.Add($"touche {j.hud.dernier}"); }
                Dire("toucher un atelier sur la carte" + a, m);
            }
            lenteur = 0; j.hud.essai = null;
            // Acheter pour de vrai pendant que la fiche monte : un appui, un seul chantier, un seul prix.
            foreach (int lent in new[] { 0, 250 })
            {
                var v = new Bilan();
                for (int k = 0; k < (lent > 0 ? 8 : 20); k++)
                {
                    lenteur = 0; var neuf = new Session(Site.Courant).state; neuf.hintSeen = true; neuf.coins = 1e6; j.Essayer(neuf); yield return Fiche(null, -1); lenteur = lent; j.hud.Ouvrir("atelier", 1); for (int i = 0; i < (lent > 0 ? 1 + k % 3 : 10 + k % 5 * 4); i++) yield return null; yield return new WaitForEndOfFrame();
                    var f = j.s.state.facilities[1]; double prix = j.s.QuoteOf(Kind.Level, 1).cost, reste = j.s.state.coins - j.s.state.earned; if (!Visible("achat=level:1", out var p)) continue;
                    yield return Tenir(p, 2); yield return null; yield return null; v.n++; double paye = reste - (j.s.state.coins - j.s.state.earned); if ((f.finishAt > 0 || f.level == 1) && Math.Abs(paye - prix) < 0.01) v.bons++; else v.rates.Add($"essai {k}, payé {paye} pour {prix}, fin {f.finishAt}");
                }
                Dire("acheter pendant que la fiche monte, un seul achat payé" + (lent > 0 ? ", quatre images par seconde" : ""), v);
            }
            lenteur = 0; j.hud.tenuAchete = null;
            // L'écriture sur le disque, sans aucun bouton, puis le vrai bouton du début à la fin.
            j.Essayer(new Session(Site.Courant).state); yield return Attendre(0.4f); int ecrits = 0; double pire = 0;
            for (int k = 0; k < 200; k++) { j.s.Step(); double t = Time.realtimeSinceStartupAsDouble; bool oui = j.Sauver(); pire = Math.Max(pire, Time.realtimeSinceStartupAsDouble - t); var lu = new RevisionStore(j.Disque, "trone/normal").Load(x => new Session(Site.Courant, x)); if (oui && lu != null && lu.Tick == j.s.Tick) ecrits++; if (k % 20 == 0) yield return null; }
            Verifier("sauvegarder sans passer par le bouton, relu à chaque fois", ecrits == 200, $"{ecrits}/200, au plus {pire * 1000:F0} ms");
            foreach (int lent in new[] { 0, 250 })
            {
                var v = new Bilan(); for (int k = 0; k < (lent > 0 ? 6 : 20); k++) { lenteur = 0; yield return Fiche(null, -1); lenteur = lent; yield return Bouton("page=reglages"); j.hud.Taire(); yield return Bouton("act=sauver"); v.n++; if (j.hud.AnnonceVue == "Partie sauvegardée") v.bons++; else v.rates.Add($"essai {k}, touche {j.hud.dernier}, fiche {Page ?? "aucune"}"); }
                Dire("« Sauvegarder », du bouton au message" + (lent > 0 ? ", quatre images par seconde" : ""), v);
            }
            lenteur = 0; yield return Natifs();
        }
        IEnumerator Tenir(Vector2 p, int images) { Bouger(p, false); Bouger(p, true); yield return Images(images); Bouger(p, false); yield return Images(2); }
        IEnumerator Eclair(Vector2 p) { Bouger(p, false); Bouger(p, true); Bouger(p, false); yield return Images(2); }
        IEnumerator Refaire(Vector2 p) { Bouger(p, false); Bouger(p, true); yield return Images(2); j.hud.Refaire(); yield return Images(2); Bouger(p, false); yield return Images(2); }
        IEnumerator Decaler(Vector2 p) { Bouger(p, false); Bouger(p, true); yield return Images(2); float o = j.hud.Corps.Ou; j.hud.Corps.Aller(o + 50); if (j.hud.Corps.Ou == o) j.hud.Corps.Aller(o - 50); yield return Images(2); Bouger(p, false); yield return Images(2); }

        // De vrais événements de macOS, glissés dans la file de cette application seulement : le chemin complet, du système au bouton.
        IEnumerator Natifs()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (vraie == null) { notes.Add("     pas de souris réelle : événements de macOS non essayés"); yield break; }
            InputSystem.DisableDevice(souris); InputSystem.EnableDevice(vraie); vraie.MakeCurrent(); yield return Images(3);
            foreach (int tenue in new[] { 3, 0 })
            {
                var v = new Bilan(); int recus = 0; Vector2 la = default, voulu = default;
                for (int k = 0; k < 20; k++)
                {
                    yield return Fiche("reglages", -1); j.hud.Montrer("act=sauver"); yield return Images(3); j.hud.Taire(); j.hud.dernier = "rien"; if (!j.hud.Lieu("act=sauver", out var p)) continue;
                    voulu = p; Natif(5, p); yield return null; Natif(1, p); if (tenue == 0) Natif(2, p); bool vu = false; for (int i = 0; i < 7; i++) { if (tenue > 0 && i == tenue) Natif(2, p); yield return null; if (vraie.leftButton.isPressed || vraie.leftButton.wasPressedThisFrame) { vu = true; la = vraie.position.ReadValue() / j.Dpr; } } if (vu) recus++; v.n++; if (j.hud.AnnonceVue == "Partie sauvegardée") v.bons++; else v.rates.Add($"essai {k}, touche {j.hud.dernier}, fiche {Page ?? "aucune"}");
                }
                notes.Add($"     événements de macOS reçus par le jeu : {recus}/20, au point {la} pour {new Vector2(voulu.x, Screen.height / j.Dpr - voulu.y)}, application active : {Application.isFocused}, sans fenêtre : {sansFenetre}");
                if (recus == 0) { notes.Add("     événements de macOS : non jugé, un jeu lancé par un essai n’a pas de fenêtre active et n’en reçoit aucun"); continue; }
                Dire(tenue > 0 ? "événements de macOS" : "événements de macOS, appui et relâchement ensemble", v);
            }
            InputSystem.DisableDevice(vraie); InputSystem.EnableDevice(souris); souris.MakeCurrent();
#else
            yield break;
#endif
        }
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        [StructLayout(LayoutKind.Sequential)] struct Point { public double x, y; }
        [DllImport("/usr/lib/libobjc.dylib")] static extern IntPtr objc_getClass(string n);
        [DllImport("/usr/lib/libobjc.dylib")] static extern IntPtr sel_registerName(string n);
        [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")] static extern IntPtr Env(IntPtr o, IntPtr s);
        [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")] static extern double EnvD(IntPtr o, IntPtr s);
        [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")] static extern void EnvPoster(IntPtr o, IntPtr s, IntPtr e, byte debut);
        [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")] static extern IntPtr EnvSouris(IntPtr o, IntPtr s, ulong type, Point ou, ulong touches, double quand, long fenetre, IntPtr contexte, long numero, long clics, float pression);
        static long numero; int sansFenetre;
        void Natif(ulong type, Vector2 p)      // 1 appui, 2 relâchement, 5 déplacement
        {
            IntPtr S(string n) => sel_registerName(n); var app = Env(objc_getClass("NSApplication"), S("sharedApplication")); var f = Env(app, S("keyWindow")); if (f == IntPtr.Zero) f = Env(app, S("mainWindow")); if (f == IntPtr.Zero) { sansFenetre++; return; }
            double t = EnvD(Env(objc_getClass("NSProcessInfo"), S("processInfo")), S("systemUptime")); if (type == 1) numero++;
            var e = EnvSouris(objc_getClass("NSEvent"), S("mouseEventWithType:location:modifierFlags:timestamp:windowNumber:context:eventNumber:clickCount:pressure:"), type, new Point { x = p.x, y = Screen.height / j.Dpr - p.y }, 0, t, (long)Env(f, S("windowNumber")), IntPtr.Zero, numero, type == 5 ? 0 : 1, type == 1 ? 1 : 0);
            EnvPoster(app, S("postEvent:atStart:"), e, 0);
        }
#endif
    }
}
