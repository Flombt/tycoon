"""Anomalies de brief à arrêter avant les maquettes, Blender et Unity."""
import copy
import math
from pathlib import Path
import sys
import unittest

USINE = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(USINE))

from atelier import themes, traces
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

    def test_capital_initial_independant_des_prix(self):
        from usine.assemblage import assembler, cout_choix
        from usine.carte import generer
        c = conception.ouverture(copy.deepcopy(EXEMPLES[1]))
        plan = generer(c, essais=40)
        self.assertEqual(assembler(c, plan, prix={"depart": 999})["startingCoins"], 100)
        c["capital_initial"] = 230
        self.assertEqual(assembler(c, plan)["startingCoins"], 230)
        self.assertGreater(cout_choix(c), 230)
        for valeur in (-1, True, 1.5, "100"):
            c["capital_initial"] = valeur
            self.refus(c, "capital_initial")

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
                 arrivees=dict(intervalle=[9, 34]))
        conception.exiger(c)
        for val in ([], {"avance": 92, "cadence": 15}, {"intervalle": 12}, {"intervalle": [20, 8]}, {"intervalle": [0, 20]},
                    {"intervalle": [8, 60]}, {"intervalle": [8, float("inf")]}, {"intervalle": [True, 20]}, {"cadenec": 5}):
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

    def test_contour_simple_independant_du_repere(self):
        trace = [[-3, 0], [1, 0], [2, 2], [0, 1], [-2, 3]]
        ancien = copy.deepcopy(trace)
        forme = traces.insigne(dict(contour=trace))
        self.assertEqual(trace, ancien)
        self.assertEqual(forme[1:], ("nuit", "c"))
        for sens in (trace, trace[::-1]):
            for n in range(len(sens)):
                points = [[57 + 3*x, 40 + 3*y] for x, y in sens[n:] + sens[:n]]
                self.assertEqual(forme, traces.insigne(dict(contour=points + [points[0]])))
        for n in (3, 48, 49):
            points = [[math.cos(k * math.tau / n), math.sin(k * math.tau / n)] for k in range(n)]
            if n == 49:
                with self.assertRaises(ValueError):
                    traces.insigne(dict(contour=points))
            else:
                self.assertEqual(len(traces.insigne(dict(contour=points + [points[0]]))[0]), n)

    def test_motif_invalide_avant_blender(self):
        c = copy.deepcopy(EXEMPLES[0])
        i = next(i for i in c["installations"] if i["id"] == "gouter")
        contour = [[0, 0], [1, 0], [1, 1], [0, 1]]
        i["motif"] = dict(contour=contour)
        self.refus(c, "totem")
        del i["totem"]
        self.assertEqual(conception.controler(c), [])
        for forme in (None, {}, contour[:2], contour + [[1, 1]],
                      [[0, 0], [1000000, 0], [500000, .4]],  # aplati par la quantification
                      [[0, 0], [2, 1], [0, 1], [1, 0]],  # croisement
                      [[0, 0], [3, 0], [2, 1], [1, 0], [0, 1]],  # point sur une arête
                      [[0, 2], [5, 0], [3, 1], [4, 1], [2, 4], [5, 4], [3, 5]],  # tangence oblique
                      [[5, 1], [3, 3], [1, 0], [2, 4]],  # alignement masqué par l’arrondi
                      [[0, 0], [1, 0], [2, 0]], [[0, 0], [0, 0], [0, 0]],
                      [[0, 0], [1, 0], [2, 1, 2]], [[True, 1], [2, 0], [0, 0]],
                      [[0, 0], [0, 1], [float("inf"), 0]], [[0, 0], [0, 1], [float("nan"), 0]]):
            with self.subTest(contour=forme):
                i["motif"] = dict(contour=forme)
                self.refus(c, "motif.contour")
        for mauvais in (None, "fruit", [], {"couleur": "a"}, {"face": "arbres"}, {"fond": False},
                        {"fond": "b", "face": "b"}, {"face": ["a"]}):
            with self.subTest(motif=mauvais):
                i["motif"] = dict(mauvais, contour=contour) if isinstance(mauvais, dict) else mauvais
                self.refus(c, "motif")
        i["motif"] = dict(contour=contour)
        for cle, valeur in (("role", "activity"), ("mode", "poste"), ("decor3d", "restaurant")):
            original = i[cle]
            i[cle] = valeur
            self.refus(c, "motif")
            i[cle] = original
        i.update(paliers=i["paliers"][:4], niveaux=4)
        self.refus(c, "motif")

    def test_vitrines_du_meme_quartier_et_des_quartiers_voisins(self):
        c = copy.deepcopy(EXEMPLES[1])
        a, b = [i for i in c["installations"] if i["id"] in ("gaufres", "barbe")]
        a.update(teinte=0, totem="verre")
        b.update(teinte=0, totem="verre")
        self.refus(c, "gaufres et barbe")
        b.update(zone=a["zone"], decor3d="boutique")
        self.refus(c, "même enseigne")
        a["totem"], b["totem"] = "gaufre", "jus"
        self.assertEqual(conception.controler(c), [])
        for role, symbole in (("food", "cornet"), ("drink", "tasse"), ("shop", "sac")):
            with self.subTest(role=role):
                a.update(role=role)
                a.pop("totem", None)
                b.update(role=role, totem=symbole)
                self.assertEqual(themes.totem(a), symbole)
                self.refus(c, "même enseigne")

    def test_vitrines_apres_retouches_de_palette(self):
        c = copy.deepcopy(EXEMPLES[1])
        a, b = [i for i in c["installations"] if i["id"] in ("gaufres", "barbe")]
        a.update(teinte=0)
        b.update(role="food", teinte=1)
        self.assertEqual(conception.controler(c), [])
        c["ambiance"]["couleurs"] = dict(a="bleu", b="bleu", c="bleu")
        self.refus(c, "même enseigne")
        del c["ambiance"]["couleurs"]
        c["ambiance"]["palette_retouches"] = dict(framboise="#5e4d32", violet="5E4D32", citron="5e4d32")
        self.refus(c, "même enseigne")
        b["totem"] = "burger"
        self.assertEqual(conception.controler(c), [])

    def test_totem_inconnu_reserve_aux_modeles_originaux(self):
        c = copy.deepcopy(EXEMPLES[1])
        a, b = [i for i in c["installations"] if i["id"] in ("gaufres", "barbe")]
        a.update(teinte=0, totem="tarte")
        b.update(teinte=0, totem="fraise", decor3d="boutique")
        self.assertEqual([x.split()[0] for x in conception.controler(c) if "totem inconnu" in x], ["gaufres", "barbe"])
        a["decor3d"], b["decor3d"] = "four-du-parc", "juicerie"
        self.assertEqual(conception.controler(c), [])
        b["decor3d"] = "boutique"
        for symbole in themes.TOTEMS:
            with self.subTest(symbole=symbole):
                b["totem"] = symbole
                self.assertEqual(conception.controler(c), [])

    def test_produit_sur_toit_trop_bas_ou_juste_assez_haut(self):
        c = copy.deepcopy(EXEMPLES[1])
        a = next(i for i in c["installations"] if i["id"] == "gaufres")
        for produit in ("gaufre", "jus"):
            a.update(totem=produit, hauteur=4.14)
            self.assertIn("au-dessus du toit", str(conception.controler(c)))
            a["hauteur"] = 4.15
            self.assertEqual(conception.controler(c), [])

    def test_motif_couleurs_et_vitrines_voisines(self):
        c = copy.deepcopy(EXEMPLES[1])
        a, b = [i for i in c["installations"] if i["id"] in ("gaufres", "barbe")]
        for i in (a, b):
            i.pop("totem", None)
            i.update(teinte=0, motif=dict(contour=[[0, 0], [2, 0], [0, 3]]))
        b["motif"]["contour"] = [[8, 8], [4, 8], [4, 14]]
        self.refus(c, "même enseigne")
        b["motif"]["contour"][2] = [5, 14]
        self.assertEqual(conception.controler(c), [])
        b.update(motif=copy.deepcopy(a["motif"]), teinte=1)
        self.assertEqual(conception.controler(c), [])
        c["ambiance"]["couleurs"] = dict(a="bleu", b="bleu", c="bleu")
        self.refus(c, "même enseigne")
        del c["ambiance"]["couleurs"]
        # Après rotation de la palette de fête, le rôle c désigne le framboise chez le voisin.
        c["ambiance"]["palette_retouches"] = {"framboise": "#203854"}
        self.refus(c, "motif invisible")
        c["ambiance"]["palette_retouches"]["framboise"] = "D0197A"
        self.assertEqual(conception.controler(c), [])
        for mauvais in ("verre", "eau", "inconnu"):
            c["ambiance"]["couleurs"] = {"a": mauvais}
            self.refus(c, "opaque")

    def test_motif_par_defaut_sur_les_recettes_du_catalogue(self):
        for nom in ("ferme", "fete-foraine", "parc-aquatique", "val-des-fossiles"):
            concept = lire(USINE / "exemples" / f"{nom}.json")
            for lieu in concept["installations"]:
                if lieu["decor3d"] not in ("kiosque", "boutique"):
                    continue
                c = copy.deepcopy(concept)
                i = next(v for v in c["installations"] if v["id"] == lieu["id"])
                i.pop("totem", None)
                i["motif"] = dict(contour=[[0, 2], [1, 1], [.65, 0], [-.65, 0], [-1, 1]])
                for palette in themes.THEMES:
                    c["ambiance"]["palette"] = palette
                    for rang in range(3):
                        with self.subTest(jeu=nom, id=i["id"], palette=palette, teinte=rang):
                            i["teinte"] = rang
                            self.assertEqual(conception.controler(c), [])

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
