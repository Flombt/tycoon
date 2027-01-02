"""Comparaison de deux versions sur des résultats d'essai synthétiques."""
from pathlib import Path
import struct
import subprocess
import sys
import tempfile
import unittest
import zlib

USINE = Path(__file__).resolve().parents[2]
CAPTURES = USINE / ".agents/skills/idle-game-factory/references/captures/espace"
sys.path.insert(0, str(USINE))
from usine import comparaison
from usine.commun import ecrire, lire


def png(lignes, *, mode=2, profondeur=8, taille=(2, 3), avant=(), flux=None, niveau=6):
    """Petits témoins indépendants de Pillow, y compris les flux volontairement invalides."""
    def bloc(nom, donnees):
        return (struct.pack(">I", len(donnees)) + nom + donnees
                + struct.pack(">I", zlib.crc32(nom + donnees)))

    entete = struct.pack(">IIBBBBB", *taille, profondeur, mode, 0, 0, 0)
    if flux is None:
        flux = zlib.compress(lignes, niveau)
    return (b"\x89PNG\r\n\x1a\n" + bloc(b"IHDR", entete) + b"".join(bloc(*b) for b in avant)
            + bloc(b"IDAT", flux[:3]) + bloc(b"IDAT", flux[3:]) + bloc(b"IEND", b""))


class Pixels(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.dossier = Path(temp.name)

    def identite(self, donnees):
        (self.dossier / "vue.png").write_bytes(donnees)
        return comparaison.empreinte_vue_portrait(self.dossier, "vue.png")

    def test_compression_filtres_et_canal_alpha(self):
        # Trois lignes identiques. Les filtres Sub, Up, Average et Paeth sont codés à la main.
        a, b = bytes([20, 40, 60]), bytes([30, 60, 90])
        brut = (b"\0" + a + b) * 3
        image = self.identite(png(brut))
        self.assertIsNotNone(image)
        sub = b"\1" + a + bytes([10, 20, 30])
        moyenne = b"\3" + bytes([10, 20, 30, 5, 10, 15])
        for voisin in (png(brut, niveau=0), png(sub + b"\2" + bytes(6) + moyenne),
                       png(sub + (b"\4" + bytes(6)) * 2),
                       png((b"\0" + a + b"\xff" + b + b"\xff") * 3, mode=6),
                       png(b"\0\x40" * 3, mode=3, profondeur=1, avant=[(b"PLTE", a + b)])):
            self.assertEqual(self.identite(voisin), image)
        for distincte in (png(brut[:-1] + b"["), png((b"\0" + a + b"\0" + b) * 3, taille=(1, 6)),
                          png(b"\0\x40" * 3, mode=3, profondeur=1, avant=[(b"PLTE", b + a)])):
            empreinte = self.identite(distincte)
            self.assertIsNotNone(empreinte)
            self.assertNotEqual(empreinte, image)

    def test_gris_palette_et_transparence(self):
        gris = self.identite(png((b"\0" + bytes(3) + b"\xff" * 3) * 3))
        self.assertIsNotNone(gris)
        # Seuls les deux bits de gauche de chaque ligne codent des pixels.
        self.assertEqual(self.identite(png(b"\0\x7f" * 3, mode=0, profondeur=1)), gris)
        transparent = self.identite(png(b"\0\x20\0\xff\xff" * 3, mode=4))
        self.assertIsNotNone(transparent)
        self.assertNotEqual(transparent, gris)
        for copie in (png(b"\0\x40" * 3, mode=0, profondeur=1, avant=[(b"tRNS", bytes(2))]),
                      png(b"\0\x40" * 3, mode=3, profondeur=1,
                          avant=[(b"PLTE", b"xyz\xff\xff\xff"), (b"tRNS", b"\0")]),
                      png((b"\0" + bytes(3) + b"\xff" * 3) * 3, avant=[(b"tRNS", bytes(6))])):
            self.assertEqual(self.identite(copie), transparent)

    def test_partage_sans_descriptions_ni_reencodage(self):
        prive = b"File\0atelier/scene.blend"
        legende = [(b"tEXt", prive), (b"eXIf", b"atelier"), (b"tIME", bytes(7)),
                   (b"zTXt", b"File\0\0" + zlib.compress(prive)), (b"iTXt", b"File" + bytes(5) + prive),
                   (b"fgPr", prive)]
        couleurs = [(b"cICP", b"\1\r\0\1"), (b"gAMA", struct.pack(">I", 45455)),
                    (b"pHYs", struct.pack(">IIB", 2835, 2835, 1)),
                    (b"PLTE", b"\0\0\0\xff\x11\x33"), (b"tRNS", b"\x7f\xff")]
        source = self.dossier / "vue.png"
        for largeur, hauteur in [(3, 2), (2, 3), (2, 2)]:
            options = dict(mode=3, profondeur=1, taille=(largeur, hauteur))
            brut = b"\0\x40" * hauteur
            image = png(brut, avant=legende + couleurs, **options)
            source.write_bytes(image)
            sortie = self.dossier / f"copie-{largeur}-{hauteur}.png"
            identite = comparaison.partager_png(source, sortie)
            self.assertEqual(source.read_bytes(), image)
            self.assertEqual(sortie.read_bytes(), png(brut, avant=couleurs, **options))
            self.assertEqual(comparaison.empreinte_vue_portrait(self.dossier, sortie.name),
                             identite if largeur < hauteur else None)

    def test_partage_sans_ecrasement(self):
        source, sortie = self.dossier / "vue.png", self.dossier / "copie.png"
        image = png(bytes(21), avant=[(b"tEXt", b"File\0atelier")])
        source.write_bytes(image)
        sortie.write_bytes(b"precedente")
        for cible in (source, sortie):
            with self.assertRaises(FileExistsError):
                comparaison.partager_png(source, cible)
        self.assertEqual(sortie.read_bytes(), b"precedente")
        self.assertEqual(source.read_bytes(), image)
        with self.assertRaises(ValueError):
            comparaison.partager_png(source, self.dossier / "autre.txt")

    def test_partage_refuse_meme_les_blocs_retires_corrompus(self):
        source, sortie = self.dossier / "vue.png", self.dossier / "copie.png"
        image = png(bytes(21), avant=[(b"tEXt", b"File\0atelier")])
        for invalide in (image.replace(b"atelier", b"ouvrage"), image[:-4], image + b"\0",
                         png(bytes(21), flux=b"invalide"), png(bytes(21), avant=[(b"acTL", bytes(8))])):
            source.write_bytes(invalide)
            with self.assertRaises(ValueError):
                comparaison.partager_png(source, sortie)
            self.assertFalse(sortie.exists())

    def test_donnees_de_pixels_invalides(self):
        brut = bytes(21)
        compresse = zlib.compress(brut)
        for invalide in (png(brut[:-1]), png(brut + b"\0"), png(b"\5" + brut[1:]),
                         png(brut, taille=(3, 2)), png(brut, taille=(65536, 65537)),
                         png(brut, flux=compresse[:-1]), png(brut, flux=compresse * 2),
                         png(brut, flux=b"simulacre"), png(brut, mode=1),
                         png(b"\0\x40" * 3, mode=3, profondeur=1, avant=[(b"PLTE", b"abc")]),
                         png(brut)[:-1] + b"\0", png(brut) + b"\0"):
            self.assertIsNone(self.identite(invalide))


class Comparaison(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        base = Path(self.temp.name)
        self.depot = base / "source"
        self.depot.mkdir()
        self.sortie = base / "essais"
        self.git("init", "-q")
        self.git("config", "user.email", "temoin@example.test")
        self.git("config", "user.name", "Comparaison témoin")
        self.git("config", "commit.gpgsign", "false")
        self.git("config", "core.hooksPath", str(base / "hooks-absents"))
        self.ref = self.commit("première version")
        self.cand = self.commit("seconde version")
        self.cadre = comparaison.conditions("Modele-temoin", "elevee", "Poste-temoin", 10)
        self.plan = comparaison.preparer(self.sortie, self.ref, self.cand, self.cadre,
                                          ["marina", "ferroviaire"], self.depot)

    def git(self, *args):
        return subprocess.run(["git", "-C", str(self.depot), *args], check=True,
                              capture_output=True, encoding="utf-8").stdout.strip()

    def commit(self, contenu):
        (self.depot / "version.txt").write_text(contenu, encoding="utf-8")
        self.git("add", "version.txt")
        self.git("commit", "-qm", contenu)
        return self.git("rev-parse", "HEAD")

    def copie(self, v, cas):
        return self.sortie / v / cas

    def resultat(self, v, cas, *, duree=180, secondes=23, relances=0, lancement="reussi"):
        dossier = self.copie(v, cas)
        trace = "trace-temoin.txt"
        (dossier / trace).write_text("Mesures SYNTHÉTIQUES · test de l'outil", encoding="utf-8")
        fichier = dossier / "resultat.json"
        resultat = lire(fichier)
        resultat.update(duree_s=duree, relances=relances, journal=trace)
        resultat["lancement"].update(etat=lancement, preuve=trace)
        if lancement == "reussi":
            resultat["decision"].update(etat="reussi", preuve=trace, seconde=secondes,
                                        action="Acheter le second poste", effet="Deux départs servis")
            (dossier / "accueil.png").write_bytes((CAPTURES / "accueil.png").read_bytes())
            (dossier / "progression.png").write_bytes((CAPTURES / "panorama.png").read_bytes())
            resultat["rendu"].update(etat="reussi", preuve="accueil.png", progression="progression.png",
                                     constat="Vues témoins pour tester les champs de la fiche")
            for controle in resultat["controles"].values():
                controle.update(etat="reussi", preuve=trace)
        elif lancement == "echec":
            resultat["cause_echec"] = "Échec de démarrage dans le témoin"
        ecrire(fichier, resultat)
        return fichier, resultat

    def test_prompts_identiques_et_copies_epinglees(self):
        self.assertEqual((self.copie("reference", "marina") / "prompt.txt").read_bytes(),
                         (self.copie("candidate", "marina") / "prompt.txt").read_bytes())
        projet = comparaison.copier(self.sortie, "reference", "marina", self.depot)
        self.assertEqual(comparaison.revision("HEAD", projet), self.ref)
        self.assertEqual((projet / "version.txt").read_text(encoding="utf-8"), "première version")
        self.assertEqual(comparaison.git("remote", depot=projet), "")
        with self.assertRaises(ValueError):
            comparaison.copier(self.sortie, "reference", "marina", self.depot)
        with self.assertRaises(FileExistsError):
            comparaison.preparer(self.sortie, self.ref, self.cand, self.cadre, (), self.depot)

    def test_comparaison_complete_synthetique(self):
        for v in comparaison.VERSIONS:
            self.resultat(v, "marina", duree=120)
            self.resultat(v, "ferroviaire", duree=180,
                          lancement="echec" if v == "reference" else "reussi")
        bilan = comparaison.comparer(self.sortie)
        self.assertEqual((bilan["paires_evaluees"], bilan["paires_prevues"]), (2, 2))
        m = bilan["indicateurs"]
        self.assertEqual((m["reference"]["reussites"], m["candidate"]["reussites"]), (1, 2))
        self.assertEqual(m["candidate"]["duree_mediane_s"], 150)
        self.assertEqual((m["gain_points"], m["ratio_taux"]), (50, 2))

    def test_retard_relance_et_budget_sont_des_echecs(self):
        cas = self.plan["cas"][0]
        for opts, indice in ((dict(secondes=60.1), "60 secondes"),
                             (dict(relances=1), "correction"), (dict(duree=601), "Budget")):
            with self.subTest(indice=indice):
                fichier, resultat = self.resultat("reference", cas["id"], **opts)
                resultat["cause_echec"] = "Écart du témoin"
                ecrire(fichier, resultat)
                v = comparaison.evaluer(fichier.parent, self.plan, "reference", cas)
                self.assertEqual(v["etat"], "echec")
                self.assertTrue(any(indice in m for m in v["motifs"]))

    def test_preuve_absente_et_version_divergente_ne_font_pas_des_echecs(self):
        cas = self.plan["cas"][0]
        fichier, resultat = self.resultat("candidate", cas["id"])
        resultat["decision"]["preuve"] = "../hors-dossier.txt"
        (fichier.parent.parent / "hors-dossier.txt").write_text("Témoin hors du cas", encoding="utf-8")
        ecrire(fichier, resultat)
        self.assertEqual(comparaison.evaluer(fichier.parent, self.plan, "candidate", cas)["etat"], "incomplet")
        resultat["conditions"]["modele"] = "Autre-modele"
        ecrire(fichier, resultat)
        self.assertEqual(comparaison.evaluer(fichier.parent, self.plan, "candidate", cas)["etat"], "non_comparable")
        (fichier.parent / "prompt.txt").write_text("Autre demande", encoding="utf-8")
        self.assertIn("contenu du prompt", comparaison.evaluer(fichier.parent, self.plan, "candidate", cas)["motifs"][0])
        self.assertIsNone(comparaison.comparer(self.sortie)["indicateurs"])

    def test_le_rendu_demande_deux_vues_et_un_verdict_independant(self):
        cas = self.plan["cas"][0]
        fichier, resultat = self.resultat("candidate", cas["id"])
        dossier = fichier.parent
        accueil = (dossier / "accueil.png").read_bytes()
        (dossier / "progression.png").write_bytes(accueil)
        self.assertEqual(comparaison.evaluer(dossier, self.plan, "candidate", cas)["etat"], "incomplet")
        (dossier / "accueil.png").write_bytes(png(bytes(21)))
        (dossier / "progression.png").write_bytes(png(bytes(21), niveau=0))
        self.assertEqual(comparaison.evaluer(dossier, self.plan, "candidate", cas)["etat"], "incomplet")
        (dossier / "progression.png").write_bytes(png(bytes(20) + b"\1", niveau=0))
        self.assertEqual(comparaison.evaluer(dossier, self.plan, "candidate", cas)["etat"], "reussi")
        (dossier / "accueil.png").write_bytes(accueil)
        (dossier / "progression.png").write_bytes(accueil[:24])
        self.assertIsNone(comparaison.empreinte_vue_portrait(dossier, "progression.png"))
        resultat["rendu"].update(etat="echec", constat="Volumes provisoires au premier écran")
        resultat["cause_echec"] = "La finition du jeu livré reste à réaliser"
        ecrire(fichier, resultat)
        verdict = comparaison.evaluer(dossier, self.plan, "candidate", cas)
        self.assertEqual(verdict["etat"], "echec")
        self.assertIn("Finition visuelle · échec.", verdict["motifs"])


if __name__ == "__main__":
    unittest.main()
