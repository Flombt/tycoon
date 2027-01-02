"""Compiler les vrais bancs, y compris les configurations absentes du jeu actuel."""
import io
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tarfile
import tempfile
import unittest

USINE = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(USINE))

from usine import assemblage, carte, conception, economie, preuves
from usine.commun import ecrire, lire


def indisponible(raison):
    # Sur la CI du dépôt officiel, le SDK et l'historique complet sont installés.
    if os.environ.get("USINE_BANC_CI", "").lower() == "true":
        raise AssertionError(raison)
    raise unittest.SkipTest(raison)


class BancCompile(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        if not shutil.which("dotnet") or not any(
                ligne.startswith(b"10.") for ligne in subprocess.check_output(["dotnet", "--list-sdks"]).splitlines()):
            indisponible("SDK .NET 10 absent")

    def setUp(self):
        temporaire = tempfile.TemporaryDirectory()
        self.addCleanup(temporaire.cleanup)
        self.d = Path(temporaire.name)
        # Le banc n'a aucune dépendance NuGet. Une source locale vide suffit.
        source = self.d / "source"
        source.mkdir()
        env = dict(RestoreSources=str(source), NuGetAudit="false", DOTNET_CLI_HOME=str(self.d),
                   DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE="true",
                   DOTNET_GENERATE_ASPNET_CERTIFICATE="false", GIT_NO_LAZY_FETCH="1")
        # Réécrire tout l'environnement perd les valeurs Git vides sous Windows.
        for nom, valeur in env.items():
            if nom in os.environ:
                self.addCleanup(os.environ.__setitem__, nom, os.environ[nom])
            else:
                self.addCleanup(os.environ.pop, nom, None)
            os.environ[nom] = valeur

    def archive(self, revision, panorama=False):
        git = ["git", "-C", str(USINE.parent)]
        if not shutil.which("git"):
            indisponible("Git absent")
        temoin = subprocess.run([*git, "cat-file", "-e", revision + "^{commit}"], capture_output=True)
        if temoin.returncode:
            raison = temoin.stderr.decode("utf-8", "replace").strip()
            indisponible(f"Historique Git absent pour {revision[:7]} ({temoin.returncode}) · {raison}")
        paquet = economie.MOTEUR.parent.relative_to(USINE.parent).as_posix()
        sources = ["Core/*.cs"]
        if panorama:
            sources += ["Park/ParkGame.cs", "Park/ParkCatalog.cs", "Park/ParkPanorama.cs"]
        donnees = subprocess.check_output([*git, "archive", "--format=tar", revision + ":" + paquet, "--", *sources])
        with tarfile.open(fileobj=io.BytesIO(donnees)) as archive:
            for fichier in archive:
                if fichier.isfile():
                    cible = (self.d / fichier.name).resolve()
                    self.assertTrue(cible.is_relative_to(self.d.resolve()) and cible.suffix == ".cs")
                    cible.parent.mkdir(parents=True, exist_ok=True)
                    cible.write_bytes(archive.extractfile(fichier).read())
        return self.d / "Core"

    def compiler(self, moteur, reduit=False, panorama=False):
        sortie = self.d / ("reduit" if reduit else "complet")
        cle = economie.empreinte(*economie.sources_banc(moteur))
        erreurs = economie._construire(moteur, sortie, cle, economie_seule=reduit, panorama=panorama)
        if not erreurs:
            self.assertTrue((sortie / "bin/banc.dll").is_file())
        return erreurs

    def verifier_repli(self, moteur, panorama=False):
        self.assertEqual(self.compiler(moteur, reduit=True, panorama=panorama), [])
        for commande in ("eprouver", "circuler", "cycle-visiteurs"):
            with self.subTest(commande=commande):
                r = subprocess.run(["dotnet", "reduit/bin/banc.dll", commande, "absent.json"],
                                   cwd=self.d, capture_output=True, encoding="utf-8")
                self.assertEqual(r.returncode, 2, r.stderr)
                self.assertIn("mode économie seule", r.stderr)

    def test_complet(self):
        self.assertEqual(self.compiler(economie.MOTEUR), [])
        # Données du concept public et places provisoires. Ne pas dépendre
        # d'un dossier Unity, d'une sauvegarde ou d'une maquette locale.
        c = conception.ouverture(lire(USINE / "exemples/fete-foraine.json"))
        c["parking"].update(modele="etendu/grand-mail", taille="compact")
        c["promenade"] = dict(frequence=5, supplement_s=80)
        site = assemblage.assembler(c, carte.generer(c, essais=40))
        ecrire(self.d / "Site.json", site)

        def simuler(commande, *args):
            r = subprocess.run(["dotnet", "complet/bin/banc.dll", commande, "Site.json", *args],
                               cwd=self.d, capture_output=True, encoding="utf-8")
            self.assertEqual(r.returncode, 0, r.stderr)
            rapport = json.loads(r.stdout)
            if commande not in ("achats", "jouer"):
                self.assertEqual(rapport["defauts"], [])
            return rapport

        mesures = simuler("eprouver")["mesures"]
        self.assertFalse(preuves.verifier_promenades(site, mesures, concept=c))
        self.assertGreater(mesures["promenades_terminees"], 0)
        self.assertEqual(mesures["promenades_reprises"], 3)
        self.assertEqual(mesures["visiteurs_restants"] + mesures["voitures_restantes"], 0)
        cible = simuler("circuler")
        self.assertEqual(economie.bilan_circulation(cible, site, complet=False)["cas_circulation"], 7)
        circulation = simuler("circuler", "complet")
        self.assertEqual(economie.bilan_circulation(circulation, site, complet=True)["cas_circulation"], 30)
        for releve in cible["releves"]:
            self.assertIn(releve, circulation["releves"])
        for cle in ("passagers_navette_fermeture", "deposes_voitures_fermeture"):
            self.assertGreater(sum(x[cle] for x in circulation["releves"]), 0)
        # Le sondage de prix doit partager les pas et les choix du profil actif.
        court = simuler("achats")
        profils = simuler("jouer", "0.05")
        actif, = [b for b in profils if b["profil"] == "actif"]
        self.assertIs(type(court), int)
        self.assertEqual(court, actif["achats3"])
        # La charge est relevée pendant le même passage que l'occupation arrondie.
        # Même un profil interrompu peut encore avoir des bâtiments fermés.
        self.assertEqual(len(profils), 7)
        for b in profils:
            with self.subTest(profil=b["profil"]):
                s = b["sondageOccupation"]
                self.assertEqual((s["prechauffage_s"], s["duree_s"], s["releves"]), (600, 480, 240))
                lignes = s["installations"]
                self.assertEqual(set(lignes), {f["id"] for f in site["facilities"]})
                for cle in ("services", "somme_actifs"):
                    self.assertGreater(s[cle], 0)
                    self.assertEqual(s[cle], sum(m[cle] for m in lignes.values()))
                for f in site["facilities"]:
                    k = f["id"]
                    m = lignes[k]
                    self.assertTrue(all(type(v) is int and v >= 0 for v in m.values()))
                    if k not in b["usage"]:
                        self.assertEqual(m, dict(places=0, services=0, somme_actifs=0))
                        continue
                    self.assertIn(m["places"], [niveau["slots"] for niveau in f["levels"]])
                    capacite = m["places"] * s["releves"]
                    self.assertLessEqual(m["somme_actifs"], capacite)
                    self.assertAlmostEqual(m["somme_actifs"] / capacite, b["usage"][k], delta=.0050000001)

    def test_economie_seule(self):
        self.verifier_repli(economie.MOTEUR)

    def test_archive_avec_sondes(self):
        moteur = self.archive("674f78e8a3ea017dcecf2a277e077aed43809b27")
        self.assertEqual(self.compiler(moteur), [])
        for commande in ("circuler", "cycle-visiteurs"):
            r = subprocess.run(["dotnet", "complet/bin/banc.dll", commande, "absent.json"],
                               cwd=self.d, capture_output=True, encoding="utf-8")
            self.assertEqual(r.returncode, 2, r.stderr)
            self.assertIn("cycle actuel", r.stderr)

    def test_archive_sans_sondes(self):
        moteur = self.archive("d4f514e63a835332eb43ba6a15f867ffbc26d403", panorama=True)
        self.assertTrue(economie._panorama_equivalent(moteur))
        erreurs = self.compiler(moteur)
        for sonde in ("ArrivalsClosed", "ParkingBuildProgress"):
            self.assertIn(sonde, "\n".join(erreurs))
        for erreur in erreurs:
            self.assertRegex(erreur, economie._ANCIEN)
        self.verifier_repli(moteur, panorama=True)


if __name__ == "__main__":
    unittest.main()
