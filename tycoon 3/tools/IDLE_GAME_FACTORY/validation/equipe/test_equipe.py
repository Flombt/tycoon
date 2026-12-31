"""Contrats d’équipe sur des fichiers temporaires, sans service externe."""
from pathlib import Path
import shutil
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from usine import chaine, equipe, skills


class Equipe(unittest.TestCase):
    def test_prevention(self):
        cas = dict(vu="Barre de service", origine="Exemple", cause="Indicateur générique",
                   prevention="Cadran", controle="Capture", skill="tycoon-cycles", agent="qa-cycles")
        self.assertEqual(equipe.prevention([cas]), [])
        for champ, fragment in (("agent", "Agent inconnu"), ("skill", "Skill inconnu"), ("controle", "incomplète")):
            valeur = "absent" if champ != "controle" else " "
            self.assertIn(fragment, str(equipe.prevention([{**cas, champ: valeur}])))
        self.assertIn("déjà recensé", str(equipe.prevention([cas, dict(cas, vu="  BARRE  de service ")])))
        self.assertTrue(equipe.prevention([]))
        source = "MOBILE_TYCOON_FRAMEWORK/Tools/Commerce/serveur/service.py"
        self.assertIn("attendu commerce-retour", str(equipe.prevention([dict(cas, source=source)])))
        self.assertEqual(equipe.prevention([dict(cas, source=source, agent="commerce-retour")]), [])

    def test_prevention_des_sources_du_pilote_reste_independante(self):
        cas = dict(vu="Lot", origine="Essai", cause="Verrou", prevention="Réservation", controle="Simulation",
                   skill="tycoon-capitalisation", source="IDLE_GAME_FACTORY/usine/lots.py")
        for nom in ("coherence-depot", "qa-capitalisation"):
            self.assertEqual(equipe.prevention([dict(cas, agent=nom)]), [])
        for nom in ("pilote", "modeleur", "revue-push"):
            self.assertTrue(equipe.prevention([dict(cas, agent=nom)]))

    def test_repere_de_prevention_dans_la_source_attribuee(self):
        cas = dict(vu="Partage", origine="Essai", cause="Verrou", prevention="Réservation", controle="Simulation",
                   skill="tycoon-capitalisation", agent="qa-capitalisation",
                   source="IDLE_GAME_FACTORY/usine/lots.py", repere="modifier")
        self.assertEqual(equipe.prevention([cas]), [])
        # Deux fichiers réels et de même responsable ne portent pas le même symbole.
        for autre in (dict(cas, source="IDLE_GAME_FACTORY/usine/equipe.py"),
                      dict(cas, repere="modifi"), dict(cas, repere=""), dict(cas, repere=4),
                      {k: v for k, v in cas.items() if k != "source"}):
            self.assertIn("Repère", str(equipe.prevention([autre])))

    def test_inventaire(self):
        self.assertEqual(equipe.controle(), [])
        racine = equipe.RACINE
        sources = equipe.inventaire(racine)
        self.assertTrue(sources)
        for f in ("KIT_PAYSAGE/installer.py", "KIT_BILLETTERIE/Sources/ControleUnity.cs",
                  "KIT_RESTAURATION/Sources/batir.py", "IDLE_GAME_FACTORY/exemples/ferme.json"):
            if (racine / f).is_file():
                self.assertIn(f, sources)
        actifs = {nom for nom, _ in equipe.repartir(sources)}
        self.assertEqual(actifs, set(equipe.SOURCES))

    def test_contrats_des_neuf_etapes(self):
        self.assertEqual(tuple(chaine.ETAPES), tuple(equipe.ETAPES))
        for a, b in equipe.ETAPES.values():
            self.assertNotEqual(a, b)
            self.assertTrue({a, b} <= equipe.ROLES)
        nouvelles = list(chaine.ETAPES) + ["nouvelle"]
        self.assertIn("non couvertes", str(equipe.verifier(equipe.depot(), nouvelles, equipe.RACINE / equipe.GUIDE)))

    def test_capacite(self):
        for mission in equipe.MISSIONS:
            attendu = [r for _, groupe in equipe.plan(mission, 3) for r in groupe]
            for capacite in (1, 2, 3, 10):
                lots = list(equipe.plan(mission, capacite))
                self.assertEqual(attendu, [r for _, groupe in lots for r in groupe])
                self.assertTrue(all(0 < len(groupe) <= capacite for _, groupe in lots))
        jeu = {r for _, g in equipe.plan("jeu", 3) for r in g}
        self.assertEqual(equipe.ROLES - jeu, equipe.PROFILS_CIBLES)
        publication = {r for _, g in equipe.plan("publication", 3) for r in g}
        maritime = {r for _, g in equipe.plan("maritime", 3) for r in g}
        self.assertEqual(equipe.ROLES, jeu | publication | maritime)
        self.assertEqual(maritime - jeu, {"qa-eau-visuelle", "qa-navigation"})
        self.assertIn("qa-eau-visuelle", {r for _, g in equipe.plan("eau", 3) for r in g})
        with self.assertRaises(ValueError):
            list(equipe.plan("jeu", 0))

    def test_exploration_accueil_et_cycles(self):
        jeu = [r for _, groupe in equipe.plan("jeu", 3) for r in groupe]
        for mission, responsables, controle in (
            ("exploration", {"terrain-parking", "integration-unity", "interface-son"}, "qa-exploration"),
            ("accueil", {"terrain-parking", "modeleur", "flux-visiteurs"}, "qa-exploration"),
            ("capitalisation", {"reproduction-jeu", "qualite-tests"}, "qa-capitalisation"),
            ("cycles", {"flux-visiteurs", "interface-son", "reproduction-jeu"}, "qa-cycles"),
        ):
            noms = [r for _, groupe in equipe.plan(mission, 2) for r in groupe]
            self.assertIn(controle, equipe.LECTEURS)
            for role in responsables:
                self.assertLess(noms.index(role), noms.index(controle))
                self.assertLess(jeu.index(role), jeu.index(controle))
            skill = "tycoon-" + mission
            guide = equipe.RACINE / equipe.GUIDE
            self.assertIn(skill, guide.read_text(encoding="utf-8"))
            self.assertIn(skill, (guide.parents[1] / "SKILL.md").read_text(encoding="utf-8"))
            contrat = guide.parents[2] / skill / "SKILL.md"
            self.assertTrue(contrat.is_file())
            self.assertEqual(skills.trouver()[skill], contrat)
            self.assertTrue((equipe.depot() / ".claude/skills" / skill / "SKILL.md").is_file())

    def test_son_et_decor_separes(self):
        for chemin, nom in {
            "IDLE_GAME_FACTORY/usine/audio.py": "audio-jeu",
            "IDLE_GAME_FACTORY/atelier/escales.py": "evenements",
            "IDLE_GAME_FACTORY/atelier/themes.py": "direction-artistique",
            equipe.PREFIXES["p"] + "/Park/ParkSound.cs": "audio-jeu",
            equipe.PREFIXES["p"] + "/Park/ParkHud.cs": "interface-son",
        }.items():
            self.assertEqual(equipe.responsable(chemin), nom)
        self.assertIn("coherence-depot", {n for _, g in equipe.plan("depot", 2) for n in g})

    def test_car_offert_et_barriere(self):
        groupes = list(equipe.plan("car", 3))
        self.assertEqual(set(groupes[0][1]), {"terrain-parking", "commerce-retour", "flux-visiteurs"})
        noms = [nom for _, groupe in groupes for nom in groupe]
        self.assertEqual(len(noms), len(set(noms)))
        self.assertTrue({"animation-visiteurs", "integration-unity", "qualite-tests", "performance"} <= set(noms))

    def test_responsabilites(self):
        p = equipe.PREFIXES["p"]
        for chemin, nom in {
            "Futurs_jeux/test/Fabrique/concept.json": "concepteur",
            "Futurs_jeux/test/Fabrique/modeles/piste.py": "modeleur",
            p + "/Core/ParkSession.cs": "pilote",
            p + "/Core/ParkSession.Traffic.cs": "flux-visiteurs",
            p + "/Core/RevisionStore.cs": "sauvegardes",
            p + "/Park/ParkCrowd.cs": "animation-visiteurs",
            p + "/Park/ParkReview.cs": "qualite-tests",
            p + "/Park/Commerce/StoreServices.cs": "commerce-retour",
            p + "/Park/Commerce/TradePanel.cs": "interface-son",
        }.items():
            self.assertEqual(equipe.responsable(chemin), nom)

    def test_refus_conflits_et_hors_perimetre(self):
        f = "IDLE_GAME_FACTORY/usine/carte.py"
        with self.assertRaisesRegex(ValueError, "deux fois"):
            list(equipe.repartir([f, f.upper().replace("/", chr(92))]))
        for invalide in ("../" + f, "C:/" + f, "Futurs_jeux/a/Fabrique/etat.json",
                         "IDLE_GAME_FACTORY/usine/futur.py", "Futurs_jeux/a/b/Fabrique/modeles/x.py"):
            with self.assertRaises(ValueError):
                equipe.responsable(invalide)
        with patch.object(equipe, "REGLES", equipe.REGLES + [("autre", equipe.motif(f))]):
            with self.assertRaisesRegex(ValueError, "arbitrer"):
                equipe.responsable(f)

    def test_profils_et_outils(self):
        with tempfile.TemporaryDirectory() as temporaire:
            racine = Path(temporaire)
            for dossier in (".claude/agents", ".codex/agents"):
                shutil.copytree(equipe.depot() / dossier, racine / dossier)
            for nom in ("AGENTS.md", "CLAUDE.md", "MEMOIRE.md"):
                shutil.copyfile(equipe.depot() / nom, racine / nom)
            def erreurs():
                return equipe.verifier(racine, chaine.ETAPES, equipe.RACINE / equipe.GUIDE)
            self.assertEqual(erreurs(), [])
            codex = racine / ".codex/agents/livraison.toml"
            avant = codex.read_bytes()
            codex.write_bytes(avant + b"\n")
            self.assertIn("divergent", str(erreurs()))
            codex.unlink()
            self.assertIn("absent", str(erreurs()))
            codex.write_bytes(avant)
            visuel = racine / ".claude/agents/regard-exterieur.md"
            visuel.write_bytes(visuel.read_bytes().replace(b"Read, Glob", b"Read, Glob, Write"))
            self.assertIn("Outils inattendus", str(erreurs()))

    def test_livraison_controlee_avant_annonce(self):
        from usine import __main__, preuves
        with patch.object(chaine, "trouver"), patch.object(chaine, "Production"), \
                patch.object(preuves, "verifier", return_value=["Jouer.cmd absent"]) as controle, \
                patch.object(__main__, "dire") as message, patch.object(sys, "argv", ["usine", "produire", "temoin"]):
            with self.assertRaisesRegex(SystemExit, "2"):
                __main__.main()
            controle.assert_called_once()
            self.assertIn("Jouer.cmd absent", str(message.call_args))


if __name__ == "__main__":
    unittest.main()
