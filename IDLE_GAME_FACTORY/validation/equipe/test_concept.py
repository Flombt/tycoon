"""Anomalies de brief à arrêter avant les maquettes, Blender et Unity."""
import copy
from pathlib import Path
import sys
import unittest

USINE = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(USINE))

from atelier import traces
from usine import conception
from usine.commun import Refus, lire


EXEMPLES = [lire(USINE / "exemples" / f"{nom}.json") for nom in ("ferme", "fete-foraine", "parc-aquatique")]


class ContratConcept(unittest.TestCase):
    def refus(self, concept, champ):
        with self.assertRaises(Refus) as e:
            conception.exiger(concept)
        self.assertIn(champ, str(e.exception).lower())

    def test_trois_univers_sans_mutation(self):
        for original in EXEMPLES:
            with self.subTest(jeu=original["id"]):
                c = copy.deepcopy(original)
                self.assertIs(conception.exiger(c), c)
                self.assertEqual(original, c)

    def test_tarif_gratuit_et_plancher_des_prix_positifs(self):
        from usine.assemblage import CRANS, assembler, tarif_unitaire
        from usine.carte import generer
        self.assertEqual(tarif_unitaire(0, .4), 0)
        self.assertEqual(tarif_unitaire(.1, .4), 1)
        self.assertEqual(tarif_unitaire(6), 6)
        c = conception.ouverture(copy.deepcopy(EXEMPLES[1]))
        gratuit = next(i for i in c["installations"] if i["prix"] == 0)
        prix = {"installations": {gratuit["id"]: {"tarif": [10] * CRANS}}}
        site = assembler(c, generer(c, essais=40), prix=prix)
        services = {f["id"]: f for f in site["facilities"]}
        self.assertEqual(services[gratuit["id"]]["fare"], 0)
        self.assertEqual(services[gratuit["id"]]["fareCosts"], [0] * CRANS)
        entree = next(i for i in c["installations"] if i["role"] == "entrance")
        self.assertEqual(services[entree["id"]]["fare"], entree["prix"])
        entree["prix"] = 0
        c["premier_choix"] = {"capacite": next(i["id"] for i in c["installations"]
                                              if i["role"] == "activity" and i.get("ouvert"))}
        self.refus(c, "entrée payante")

    def test_champs_lus_par_assemblage_et_modeles(self):
        for original in EXEMPLES:
            for rubrique, cles in (("zones", ("titre", "accroche", "nouveaute")),
                                   ("installations", ("id", "role", "mode", "zone", "decor3d", "prix", "attrait", "ouvert")),
                                   ("paliers", ("places", "file", "duree"))):
                for cle in cles:
                    with self.subTest(jeu=original["id"], rubrique=rubrique, cle=cle):
                        c = copy.deepcopy(original)
                        liste = c["installations"][0]["paliers"] if rubrique == "paliers" else c[rubrique]
                        del liste[0][cle]
                        self.refus(c, cle)

    def test_types_et_capacites(self):
        for cle, valeur in (("id", []), ("zone", False), ("zone", "0"), ("role", {}), ("mode", []),
                            ("prix", True), ("prix", -1), ("prix", 2**31), ("prix", "5"),
                            ("attrait", None), ("attrait", 0), ("attrait", float("inf")),
                            ("ouvert", -1), ("ouvert", 6), ("ouvert", 1.0), ("ouvert", False),
                            ("emprise", [8]), ("emprise", [8, "6"]), ("hauteur", None),
                            ("paliers", [None] * 5), ("titre", "   "), ("personnel", 4), ("requis", [])):
            with self.subTest(cle=cle, valeur=valeur):
                c = copy.deepcopy(EXEMPLES[0])
                c["installations"][0][cle] = valeur
                self.refus(c, cle)

    def test_mouvement_et_premier_choix(self):
        c = copy.deepcopy(EXEMPLES[0])
        a = next(i for i in c["installations"] if i.get("ouvert") and i["role"] == "activity")
        c["premier_choix"] = dict(capacite=a["id"])
        conception.exiger(c)
        for valeur in ("elevation", "elevtion", 3, {}, False):
            with self.subTest(mouvement=valeur):
                a["mouvement"] = valeur
                self.refus(c, "mouvement")
        del a["mouvement"]
        for choix in ([], {}, dict(capacite=a["id"], billets=True),
                      dict(capacite=a["id"], billets=0), dict(capacite=a["id"], billets=11),
                      dict(capacite="accueil"), dict(capacite="absent")):
            self.refus(dict(c, premier_choix=choix), "premier_choix")
        a["ouvert"] = len(a["paliers"])
        self.refus(c, "premier_choix")
        a["ouvert"] = 1
        a["paliers"][1]["places"] = a["paliers"][0]["places"]
        self.refus(c, "premier_choix")

    def test_arrivees_et_guichet(self):
        c = copy.deepcopy(EXEMPLES[0])
        a = next(i for i in c["installations"] if i.get("ouvert") and i["role"] == "activity")
        c.update(premier_choix=dict(capacite=a["id"], guichet="places", billets=1),
                 arrivees=dict(avance=92, cadence=15))
        conception.exiger(c)
        for val in ([], {"avance": True}, {"avance": -3}, {"avance": 10.1},
                    {"cadence": 0}, {"cadence": float("inf")}, {"cadenec": 5}):
            self.refus(dict(c, arrivees=val), "arrivees")
        for val in ("guichet", None, {}, 1):
            self.refus(dict(c, premier_choix=dict(c["premier_choix"], guichet=val)), "premier_choix")
        entree = next(i for i in c["installations"] if i["role"] == "entrance")
        entree["ouvert"] = len(entree["paliers"])
        self.refus(c, "premier_choix.guichet")

    def test_structure_json(self):
        self.refus([], "concept")
        for cle, valeur in (("zones", {}), ("zones", [None, None]), ("installations", None),
                            ("installations", [False]), ("ambiance", []), ("parking", None),
                            ("parking", {"modele": {}}), ("parking", {"noms": [{}] * 10}),
                            ("theme", 3), ("titre", None), ("duree_h", 0)):
            with self.subTest(cle=cle, valeur=valeur):
                self.refus(dict(EXEMPLES[0], **{cle: valeur}), cle)

    def test_places_et_voies_par_circuit(self):
        for original in EXEMPLES:
            for cle, valeur in (("voies", 0), ("voies", 1.5), ("voies", 20), ("places", 1.5),
                                ("file", 3.5), ("intervalle", "rapide"), ("intervalle", float("nan")),
                                ("nom", {}), ("apport", 3)):
                with self.subTest(jeu=original["id"], cle=cle, valeur=valeur):
                    c = copy.deepcopy(original)
                    i = next(i for i in c["installations"] if i["mode"] == "circuit")
                    i["paliers"][0][cle] = valeur
                    self.refus(c, cle)

    def test_trace_incomplet(self):
        c = copy.deepcopy(EXEMPLES[1])
        i = next(i for i in c["installations"] if i["id"] == "grandhuit")
        i.update(decor3d=traces.GABARIT, parcours=traces.reglages("descente"))
        self.assertEqual([], conception.controler(c))
        i["emprise"] = [12]
        self.refus(c, "emprise")

    def test_parking_et_choix_fige(self):
        for parking in ({"taille": []}, {"choix": "inconnu"}, {"choix": {"modele": "absent", "taille": "moyen"}}):
            with self.subTest(parking=parking):
                self.refus(dict(EXEMPLES[0], parking=parking), "parking")
        parking = {"choix": {"modele": "etendu/epis", "taille": "moyen"}}
        self.assertEqual([], conception.controler(dict(EXEMPLES[0], parking=parking)))

    def test_pas_de_gain_fictif_sur_un_guichet(self):
        c = copy.deepcopy(EXEMPLES[0])
        a, b = c["installations"][0]["paliers"][:2]
        a["intervalle"] = 4
        b.update(places=a["places"], file=a["file"], duree=a["duree"], intervalle=3)
        self.refus(c, "cadence")
        b["file"] += 1
        self.assertEqual([], conception.controler(c))

    def test_entree_et_dependances(self):
        for original in EXEMPLES:
            c = copy.deepcopy(original)
            entree = next(i for i in c["installations"] if i["role"] == "entrance")
            a, b = [i for i in c["installations"] if i["role"] == "activity"][:2]
            with self.subTest(jeu=original["id"], anomalie="entrée fermée"):
                entree["ouvert"] = 0
                self.refus(c, "entrée")
            with self.subTest(jeu=original["id"], anomalie="billet exigé avant réservation"):
                entree["ouvert"] = 1
                a["requis"] = entree["id"]
                self.refus(c, "requis")
            with self.subTest(jeu=original["id"], anomalie="auto-référence"):
                a["requis"] = a["id"]
                self.refus(c, "cycle")
            with self.subTest(jeu=original["id"], anomalie="prérequis fermé"):
                a["requis"] = b["id"]
                self.refus(c, "ouvert")
            with self.subTest(jeu=original["id"], anomalie="références croisées"):
                b["requis"] = a["id"]
                self.refus(c, "cycle")

    def test_extension_personnalisee(self):
        c = copy.deepcopy(EXEMPLES[0])
        c["ambiance"] = {"palette": "marine", "monde": {"eau": "#aabbcc", "sol": "123456", "ombre": [.4, .5, .6]},
                         "palette_retouches": {"bois": "#c38C3C"}, "couleurs": {"toit": "bois"}}
        c["installations"][0]["decor3d"] = "pavillon-maison"
        c["ambiance"]["monde"]["dalle"] = True
        self.assertEqual([], conception.controler(c))
        c["ambiance"]["decor"] = {"arbre": ["tilleul", "tilleul", "pin"]}
        self.assertEqual([], conception.controler(c))

    def test_decor_et_palettes(self):
        for cle, valeur in (("decor", []), ("decor", {"arbre": "pin"}), ("decor", {"lampe": []}),
                            ("decor", {"fleur": [""]}), ("monde", {"chemin": 1}),
                            ("monde", {"route": "#01234G"}), ("monde", {"bord": [0, 0]}),
                            ("palette_retouches", {"bois": "miel"}), ("couleurs", []), ("palette", {})):
            with self.subTest(cle=cle, valeur=valeur):
                c = copy.deepcopy(EXEMPLES[0])
                c["ambiance"][cle] = valeur
                self.refus(c, cle)


if __name__ == "__main__":
    unittest.main()
