// Essai -sauver : « Sauvegarder » visé à chaque image pendant que la fiche monte, se redessine et se ferme, images rapides puis lentes.
// Puis chaque réponse possible du bouton. Essai -rejeu : les derniers gestes du scénario où la panne est apparue le 30 décembre, répétés.
// Trois façons de viser : là où la dernière image montrait le bouton, là où il était trois images plus tôt (l'essai d'origine), là où il se pose une fois la fiche ouverte.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Trone
{
    public sealed partial class Capture
    {
        const string SAUVER = "act=sauver"; readonly List<string> journal = new List<string>(); bool espion;
        static string Nom(VisualElement e) { for (var v = e; v != null; v = v.parent) if (v.userData is N n && n.cle != null) return n.cle; return e == null ? "rien" : e.name == "vue" ? "carte" : e.GetClasses().FirstOrDefault() ?? e.name; }
        void Espionner()
        {
            if (espion) return; espion = true;
            j.Ecran.RegisterCallback<PointerDownEvent>(e => journal.Add("bas " + Nom(e.target as VisualElement)), TrickleDown.TrickleDown); j.Ecran.RegisterCallback<PointerUpEvent>(e => journal.Add("haut " + Nom(e.target as VisualElement)), TrickleDown.TrickleDown);
        }
        static readonly string[] REPONSES = { "Partie sauvegardée" };
        // Ce que l'appui a donné, vu par la personne qui joue.
        string Effet(bool ouverte)
        {
            if (j.hud.AnnonceVue != null && REPONSES.Contains(j.hud.AnnonceVue)) return "répond"; if (j.hud.AnnonceVue != null) return "autre message"; if (j.s.showcase) return "Tout au maximum"; if (j.confirme) return "Réinitialiser"; if (!j.s.state.hintSeen) return "Revoir l’aide";
            if (Page == null) return ouverte ? "ferme la fiche sans rien dire" : "rien, fiche fermée"; return Page == "reglages" ? "rien" : "ouvre " + Page;
        }
        IEnumerator Remettre() { lenteur = 0; if (j.s.showcase) { j.Agir("max"); yield return Attendre(0.3f); } j.confirme = false; j.s.state.hintSeen = true; if (Page != null) j.hud.Fermer(); yield return Attendre(0.36f); yield return null; j.hud.Taire(); j.hud.Dessiner(); }
        IEnumerator Sauvegardes()
        {
            yield return Attendre(1); j.Essayer(Json.Copy(Session.Complete(j.s.site).state)); j.s.state.hintSeen = true; j.s.state.coins = 1e7; j.prefs.offres = false; yield return Attendre(0.5f); Espionner(); notes.Add($"     application {(Application.isFocused ? "active" : "inactive")}");
            yield return Remettre(); j.hud.Ouvrir("reglages"); j.hud.Montrer(SAUVER); yield return Attendre(0.5f); j.hud.Lieu(SAUVER, out var repos); notes.Add($"     au repos, le bouton est à {repos}, la fiche à {j.hud.Fiche}");
            var total = new Dictionary<string, int>(); int bons = 0, tous = 0;
            foreach (int lent in new[] { 0, 100, 250 })
            {
                int images = lent == 0 ? 36 : lent == 100 ? 5 : 4, fois = lent == 0 ? 1 : 4; string vite = lent == 0 ? "images rapides" : $"{1000 / lent} images par seconde";
                foreach (string moment in new[] { "la fiche monte", "la fiche se redessine", "la fiche se ferme" }) foreach (string visee in moment == "la fiche monte" ? new[] { "vu", "essai", "repos" } : new[] { "vu" })
                {
                    var b = new Bilan2(); for (int k = 0; k < images; k++) for (int f = 0; f < fois; f++)
                    {
                        yield return Remettre(); lenteur = lent; yield return null; bool ferme = moment == "la fiche se ferme"; Vector2 p = repos, q; var places = new List<Vector2>();
                        if (moment != "la fiche monte") { lenteur = 0; j.hud.Ouvrir("reglages"); j.hud.Montrer(SAUVER); yield return Attendre(0.45f); lenteur = lent; yield return null; if (ferme) j.hud.Fermer(); }
                        else { j.hud.Ouvrir("reglages"); j.hud.Montrer(SAUVER); }
                        double t0 = Time.realtimeSinceStartupAsDouble; for (int i = 0; i <= k; i++) { yield return new WaitForEndOfFrame(); if (j.hud.Lieu(SAUVER, out q)) places.Add(q); else if (ferme) places.Clear(); if (i < k) yield return null; }
                        if (visee == "vu") { if (places.Count == 0) continue; p = places[places.Count - 1]; } if (visee == "essai") { if (places.Count == 0) continue; p = places[Math.Max(0, places.Count - 4)]; } if (!Dedans2(p)) continue;
                        journal.Clear(); j.hud.Taire(); double t = Time.realtimeSinceStartupAsDouble - t0; Bouger(p, false); Bouger(p, true);
                        if (moment == "la fiche se redessine") { yield return null; for (int i = 0; i < k % 6; i++) yield return null; Redessiner(); yield return null; Bouger(p, false); yield return Images(2); } else { yield return Images(2); Bouger(p, false); yield return Images(2); }
                        if (lent == 0) yield return Images(3); string effet = Effet(!ferme); b.n++; tous++; if (effet == "répond") { b.bons++; bons++; } else b.rates.Add($"{t * 1000:F0} ms {effet} [{string.Join(", ", journal)}]"); b.effets[effet] = b.effets.TryGetValue(effet, out int d) ? d + 1 : 1;
                    }
                    lenteur = 0; string nom = $"{moment}, {(visee == "vu" ? "visé là où il est montré" : visee == "essai" ? "visé comme l’essai d’origine" : "visé là où il va se poser")}, {vite}";
                    Verifier(nom, b.n > 0 && b.bons == b.n, $"{b.bons}/{b.n}" + (b.bons < b.n ? " · " + string.Join(", ", b.effets.Where(x => x.Key != "répond").OrderByDescending(x => x.Value).Select(x => $"{x.Value} {x.Key}")) + " · " + string.Join(" ; ", b.rates.Take(60)) : ""));
                }
            }
            yield return Remettre(); notes.Add($"     « Sauvegarder » à tous les instants : {bons}/{tous}"); yield return Reponses();
        }
        // Un appui sur « Sauvegarder » doit toujours répondre. Deux appuis à chaque fois : le second ne doit pas être muet. Les refus viennent du vrai disque.
        IEnumerator Reponses()
        {
            const string QUI = "trone/proprietaire"; var B = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic; void Mettre(string champ, object v) => typeof(Main).GetField(champ, B).SetValue(j, v);
            string mien = j.Disque.Get(QUI), rangee = Path.Combine(Main.dossier, "trone", "normal"), cote = rangee + "-a-cote";
            IEnumerator Cas(string quoi, string attendu, bool ecrite)
            {
                var vus = new List<string>(); int tick = 0;
                for (int k = 0; k < 2; k++) { yield return Remettre2(); j.hud.Ouvrir("reglages"); j.hud.Montrer(SAUVER); yield return Attendre(0.4f); j.hud.Montrer(SAUVER); yield return Images(2); j.hud.Lieu(SAUVER, out var p); tick = j.s.Tick; Bouger(p, false); Bouger(p, true); yield return Images(2); Bouger(p, false); yield return Images(3); vus.Add(j.hud.AnnonceVue ?? "rien"); if (k == 0) { yield return Attendre(0.4f); yield return Photo("reponse-" + quoi.Replace(' ', '-')); } }
                Session lue = null; try { lue = new RevisionStore(j.Disque, "trone/normal").Load(x => new Session(Site.Courant, x)); } catch (Exception) { } bool sur = !ecrite || lue != null && lue.Tick >= tick;
                Verifier("réponse, " + quoi, vus.All(v => v.Contains(attendu)) && sur, string.Join(" puis ", vus) + (ecrite ? sur ? ", relue sur le disque" : ", ABSENTE du disque" : ""));
            }
            IEnumerator Remettre2() { j.confirme = false; if (Page != null) j.hud.Fermer(); yield return Attendre(0.36f); yield return null; j.hud.Taire(); }
            j.Essayer(new Session(Site.Courant).state); j.s.state.hintSeen = true; yield return Cas("partie normale", "Partie sauvegardée", true);
            j.Agir("max"); yield return Attendre(0.4f); yield return Cas("tout au maximum", "jamais sauvegardée", false); j.Agir("max"); yield return Attendre(0.4f);
            Directory.Move(rangee, cote); File.WriteAllText(rangee, ""); yield return Cas("écriture refusée", "Sauvegarde impossible", false); File.Delete(rangee); Directory.Move(cote, rangee); yield return Cas("écriture revenue", "Partie sauvegardée", true);
            j.Disque.Remove(QUI); yield return Cas("nom du propriétaire effacé", "Partie sauvegardée", true);
            Mettre("sansDisque", true); yield return Cas("disque indisponible au lancement", "Sauvegarde indisponible", false); Mettre("sansDisque", false);
            j.Disque.Set(QUI, "autre"); yield return Cas("partie ouverte ailleurs", "dans une autre fenêtre", false); j.Disque.Set(QUI, mien); Mettre("perdu", false); yield return Cas("partie reprise", "Partie sauvegardée", true);
            yield return Remettre2(); j.hud.Ouvrir("reglages"); yield return Images(2); yield return Photo("fiche-qui-monte"); yield return Attendre(0.5f); j.hud.Fermer(); yield return Images(2); yield return Photo("fiche-qui-s-efface"); yield return Remettre2();
        }
        // La cause de la panne, provoquée à coup sûr : « Réglages » appuyé pendant que la fiche précédente s'efface, puis « Sauvegarder ».
        IEnumerator Enchaine()
        {
            yield return Attendre(1); j.Essayer(Json.Copy(Session.Complete(j.s.site).state)); j.s.state.hintSeen = true; j.prefs.offres = false; yield return Attendre(0.5f); Espionner();
            foreach (int lent in new[] { 0, 100, 250 })
            {
                var b = new Bilan2(); int photos = 0; for (int k = 0; k < (lent == 0 ? 36 : 4); k++) for (int f = 0; f < (lent == 0 ? 1 : 4); f++)
                {
                    yield return Remettre(); j.hud.Ouvrir("reglages"); yield return Attendre(0.45f); j.hud.Lieu("page=reglages", out var p); lenteur = lent; yield return null; j.hud.Fermer(); for (int i = 0; i <= k; i++) yield return null;
                    journal.Clear(); Bouger(p, false); Bouger(p, true); yield return Images(2); Bouger(p, false); yield return Images(2); lenteur = 0; yield return Attendre(0.4f); string la = Page ?? "aucune";
                    j.hud.Montrer(SAUVER); yield return Images(2); if (j.hud.Lieu(SAUVER, out var q)) { Bouger(q, false); Bouger(q, true); yield return Images(2); Bouger(q, false); yield return Images(3); }
                    string effet = Effet(true); b.n++; if (effet == "répond") { b.bons++; continue; } if (la == "aucune" && Page == null) effet = "ni fiche ni message"; b.effets[effet] = b.effets.TryGetValue(effet, out int d) ? d + 1 : 1; b.rates.Add($"image {k} {effet} [{string.Join(", ", journal)}]"); if (photos++ == 0) yield return Photo("enchaine-" + lent);
                }
                Verifier("« Réglages » pendant que la fiche précédente s’efface, puis « Sauvegarder », " + (lent == 0 ? "images rapides" : $"{1000 / lent} images par seconde"), b.bons == b.n, $"{b.bons}/{b.n}" + (b.rates.Count > 0 ? " · " + string.Join(", ", b.effets.Select(x => $"{x.Value} {x.Key}")) + " · " + string.Join(" ; ", b.rates.Take(12)) : ""));
            }
        }
        // Les derniers gestes du scénario où la panne est apparue, avec les gestes de ce jour-là : revenir de « Tout au maximum », ouvrir Réglages, sauvegarder.
        IEnumerator Rejeu()
        {
            IEnumerator Geste(string cle) { j.hud.Montrer(cle); yield return null; yield return null; if (!j.hud.Lieu(cle, out var p)) { journal.Add(cle + " absent"); yield break; } journal.Add($"vise {cle} à {p.y:F0}"); Bouger(p, false); yield return null; Bouger(p, true); yield return Attendre(0.06f); Bouger(p, false); yield return Attendre(0.08f); }
            if (A("-rejeu")) { yield return Attendre(1); j.Essayer(Json.Copy(Session.Complete(j.s.site).state)); j.s.state.hintSeen = true; j.prefs.offres = false; yield return Attendre(0.5f); Espionner(); }
            foreach (string allure in new[] { "images rapides", "à-coups", "4 images par seconde" })
            {
                var b = new Bilan2(); int photos = 0, ailleurs = 0; accroc = allure == "à-coups" ? new System.Random(6) : null; int fois = allure[0] == 'i' ? 10 : allure[0] == '4' ? 12 : 50;
                for (int k = 0; k < fois; k++)
                {
                    lenteur = 0; var garde = accroc; accroc = null; yield return Remettre(); j.Agir("max"); yield return Attendre(0.5f); journal.Clear(); accroc = garde; if (allure[0] == '4') lenteur = 250;
                    yield return Geste("page=reglages"); yield return Attendre(0.5f); yield return Geste("act=max"); yield return Attendre(0.6f); if (j.s.showcase) { ailleurs++; continue; }      // un autre bouton raté plus tôt : ce n'est pas cette panne-là
                    journal.Add("|"); j.hud.Taire(); yield return Geste("page=reglages"); yield return Attendre(0.4f); string la = Page ?? "aucune"; yield return Geste(SAUVER); yield return Attendre(0.3f);
                    string effet = Effet(true); if (effet[0] == 'f' && la == "aucune") effet = journal.Contains(SAUVER + " absent") ? "Réglages perdu, bouton absent" : "la panne d’origine : ni fiche ni message"; else if (effet[0] == 'f') effet = "la panne d’origine : la fiche se ferme sans message";
                    b.n++; if (effet == "répond") b.bons++; else { b.effets[effet] = b.effets.TryGetValue(effet, out int d) ? d + 1 : 1; b.rates.Add($"essai {k} {effet} [{string.Join(", ", journal)}]"); if (effet[0] == 'l' && photos++ == 0) yield return Photo("panne-" + allure.Split(' ')[0]); }
                }
                accroc = null; lenteur = 0; Verifier("la fin du scénario d’origine, " + allure, b.bons == b.n, $"{b.bons}/{b.n}, {ailleurs} écarté(s)" + (b.rates.Count > 0 ? " · " + string.Join(", ", b.effets.Select(x => $"{x.Value} {x.Key}")) + " · " + string.Join(" ; ", b.rates.OrderBy(x => x.Contains("panne") ? 0 : 1).Take(8)) : ""));
            }
        }
        System.Random accroc; void LateUpdate() { if (accroc != null && accroc.Next(12) == 0) System.Threading.Thread.Sleep(accroc.Next(40, 400)); }
        void Redessiner() { j.hud.Corps.dedans.Clear(); j.hud.Dessiner(); }
        bool Dedans2(Vector2 p) => p.x > 2 && p.y > 2 && p.x < Screen.width / j.Dpr - 2 && p.y < Screen.height / j.Dpr - 2;
        sealed class Bilan2 { public int bons, n; public readonly List<string> rates = new List<string>(); public readonly Dictionary<string, int> effets = new Dictionary<string, int>(); }
    }
}
