"""Dossiers de preuves synthétiques, sans projet Unity et sans exécution du jeu."""
import json
from pathlib import Path
import struct
import sys
import tempfile
import unittest
from unittest.mock import patch
import zlib

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from usine import chaine, demarche, economie, modeles, parking, paysage, premier_jeu, preuves, regard
from usine.commun import Refus, ecrire, lire


# Mesures de ParkReview.Load, indépendantes du jeu, de la taille et de la caméra.
CHARGE = {"image moyenne ms · vue proche": 0.3, "image 95e centile ms · vue proche": 0.4,
          "image moyenne ms · vue large": 0.3, "image 95e centile ms · vue large": 0.4,
          "mémoire Mo": 213.8, "lots de foule": 7, "sons joués": 54}
PASSAGES = {"cas géométriques de passage": 24, "allées contrôlées sous le relief": 1,
            "couples pièce fixe hors relief et allée": 2, "couples rotation et allée": 0}
ARRIVEE = dict(premiere_voiture_s=1.8, premiere_voiture_ecran_s=1.8, premiere_voiture_vue_s=3.0, premiers_visiteurs_s=12.0,
               premiere_voiture_marge_pct=10, premiere_voiture_taille_px=8)
VUES_PARKING = {f"parking_vue_N{n}_{cle}": v for n in range(1, 11)
                for cle, v in (("pas", 1800), ("pas_proches", 380), ("minimum_mm", 120), ("capture_mm", 365.5))}
SORTIES = dict(visiteurs=75, sorties_limite_s=.5, sorties_interruptions=0)


def sortie(nom="roue_N1", mode="manege", groupe=4, pas=16):
    cycle = dict(places=4, file=groupe, passagers=groupe, sortie_pas=pas)
    if pas >= 16:
        cycle["reprise_sortie_pas"] = 16
    traces = dict(segments=15 if groupe > 1 else 0, paires_pas=12 if groupe > 1 else 0,
                  croisements_entre_pas=0, superposition_s=0, continu_s=0, marge_continue_s=.5)
    return {f"{mode}_{nom}_{k}": v for k, v in cycle.items()} | {f"sortie_{nom}_{k}": v for k, v in traces.items()}


class Charge(unittest.TestCase):
    def valide(self, mesures):
        return preuves.revue_complete(dict(termine=True, integrale=True, defauts=[], verifie=["Charge"],
                                           mesures=[dict(nom=k, valeur=v) for k, v in mesures.items()]))

    def test_sondes_obligatoires_meme_avec_le_marqueur_integral(self):
        self.assertTrue(self.valide(CHARGE))  # avant l'indicateur de rendu hors écran
        rapport = CHARGE | {"rendu hors écran": 1, "amorce_pas": 0, "lots de foule": 0, "sons joués": 0}
        self.assertTrue(self.valide(rapport))
        for absent in CHARGE:
            with self.subTest(absent=absent):
                self.assertFalse(self.valide({k: v for k, v in rapport.items() if k != absent}))

    def test_coordonnees_signees_sans_relacher_les_compteurs(self):
        vue = {f"paysage_{etat}_{axe}": -35.1 for etat in ("accueil", "parc") for axe in ("x", "z")}
        vue.update({f"portrait_{taille}_{axe}": -7 for taille in ("360_640", "390_844") for axe in ("x", "z")})
        self.assertFalse(self.valide(CHARGE | dict(portrait_360_640_largeur=-2)))
        self.assertTrue(self.valide(CHARGE | vue))
        for cle, valeur in (("paysage_parc_x", True), ("paysage_parc_z", float("-inf")),
                            ("paysage_accueil_x", "2"), ("paysage_parc_elements", -1),
                            ("paysage_accueil_largeur", -4), ("paysage_autre_x", -2)):
            with self.subTest(cle=cle):
                self.assertFalse(self.valide(CHARGE | vue | {cle: valeur}))

    def test_charge_invalide_et_limite_du_lecteur(self):
        p95 = "image 95e centile ms · vue large"
        self.assertTrue(self.valide(CHARGE | {p95: 16.600000381469727, "rendu hors écran": 0}))
        for nom, valeur in ((p95, 16.61), (p95, 0), (p95, float("nan")), ("image moyenne ms · vue proche", 0),
                            ("mémoire Mo", 0), ("mémoire Mo", float("inf")), ("mémoire Mo", True),
                            ("lots de foule", 2.5), ("sons joués", -1), ("rendu hors écran", 2)):
            with self.subTest(nom=nom, valeur=valeur):
                self.assertFalse(self.valide(CHARGE | {nom: valeur}))


class Equipes(unittest.TestCase):
    def test_cadrans_mesures_meme_si_les_employes_restent_visibles(self):
        prefixe = "masques du guichet · "
        with tempfile.TemporaryDirectory() as dossier:
            fiche = Path(dossier) / "Fabrique/fiches/accueil.json"
            ecrire(fiche, dict(niveaux={"1": dict(employes=[{"pose": "travail"}] * 2)}))
            niveau = dict(places=[dict(mode="guichet")] * 2)
            site = dict(facilities=[dict(id="accueil", levels=[niveau], role="entrance")])
            equipe = {"équipe accueil · " + cle: 2 for cle in
                      ("en place", "mode réduit", "travail animé", "gestes distincts")}
            donnees = {"cadrans": 2, "repères": 8, "poste 1": 15, "poste 2": 1, "postes signalés": 2}

            def essai(releves):
                mesures = equipe | {prefixe + k: v for k, v in releves.items()}
                return preuves.verifier_equipes(dossier, site, mesures)[1]

            self.assertFalse(essai(donnees))
            self.assertEqual(preuves.lire_masques({prefixe + k: v for k, v in donnees.items()}),
                             ["1 (tête, torse, main gauche, main droite)", "2 (tête)"])
            self.assertEqual(preuves.lire_masques({prefixe + "poste 1": 0.0, prefixe + "poste 2": 6.0}),
                             ["2 (torse, main gauche)"])
            self.assertFalse(essai(donnees | {"poste 1": 0, "poste 2": 0, "postes signalés": 0}))
            self.assertTrue(essai({}))
            for cle in donnees:
                self.assertTrue(essai({k: v for k, v in donnees.items() if k != cle}))
                for valeur in (True, float("nan"), -1, 1.5):
                    self.assertTrue(essai(donnees | {cle: valeur}))
            for cle, valeur in (("cadrans", 0), ("cadrans", 3), ("repères", 7), ("poste 1", 16),
                                ("postes signalés", 1), ("poste 3", 0)):
                self.assertTrue(essai(donnees | {cle: valeur}))
            niveau["places"] = [dict(mode="assis")]
            self.assertFalse(essai({}))
            self.assertTrue(essai(donnees))
            niveau["places"] = [None]
            self.assertTrue(essai({}))

    def test_postes_modes_et_gestes_depuis_les_fiches(self):
        def poste(pose):
            return {"pose": pose, "at": [0, 0, 0]}
        with tempfile.TemporaryDirectory() as dossier:
            fiche = Path(dossier) / "Fabrique/fiches/accueil.json"
            site = {"facilities": [dict(id="accueil", levels=[{}, {}], role="entrance")]}
            cles = {"en place": 7, "mode réduit": 7, "travail animé": 6, "gestes distincts": 5}
            mesures = {"équipe accueil · " + k: v for k, v in cles.items()}

            def essai(m=mesures, fige=False):
                return preuves.verifier_equipes(dossier, site, m, fige)

            self.assertTrue(essai()[1])
            self.assertEqual(essai({}, True), ([], []))
            equipe = [poste("travail")] * 6 + [poste("assis")]
            ecrire(fiche, dict(niveaux={"1": {}, "2": dict(employes=equipe)}))
            self.assertEqual(essai(), (["5-guichet"], []))
            site["facilities"][0]["batch"] = True
            self.assertEqual(essai(), ([], []))
            for cle, valeur in mesures.items():
                with self.subTest(cle=cle):
                    self.assertTrue(essai({k: v for k, v in mesures.items() if k != cle})[1])
                    for faux in (valeur - 1, valeur + 1, True, float("nan")):
                        self.assertTrue(essai(mesures | {cle: faux})[1])
            self.assertTrue(essai(mesures | {"équipe ailleurs · en place": 1})[1])
            ecrire(fiche, dict(niveaux={"2": dict(employes=[poste("assis")])}))
            self.assertTrue(essai()[1])
            self.assertEqual(essai({k: int(v == 7) for k, v in mesures.items()}), ([], []))
            for invalide in (None, {}, [None], [{}]):
                ecrire(fiche, dict(niveaux={"2": dict(employes=invalide)}))
                self.assertTrue(essai({})[1])


class Passages(unittest.TestCase):
    def test_sortie_longue_courte_et_passager_seul(self):
        niveau = dict(slots=4, queue=10, places=[dict(mode="manege")])
        site = dict(facilities=[dict(id="roue", role="activity", batch=True, levels=[niveau])])
        valide = SORTIES | sortie()
        self.assertEqual(preuves.verifier_sorties(site, valide), [])
        self.assertEqual(preuves.verifier_sorties(site, SORTIES | sortie(pas=15, groupe=1)), [])
        self.assertEqual(preuves.verifier_sorties(site, SORTIES | sortie(pas=15, groupe=2)), [])
        for absent in set(valide) - {"visiteurs"}:
            with self.subTest(absent=absent):
                incomplet = valide.copy()
                del incomplet[absent]
                self.assertTrue(preuves.verifier_sorties(site, incomplet))
                self.assertTrue(preuves.verifier_sorties(site, incomplet, fige=True))
        for k, v in (("sorties_interruptions", 1), ("sorties_interruptions", False), ("sorties_limite_s", .51),
                     ("manege_roue_N1_reprise_sortie_pas", 15), ("manege_roue_N1_passagers", 1),
                     ("sortie_roue_N1_segments", 0), ("sortie_roue_N1_croisements_entre_pas", 16),
                     ("sortie_roue_N1_continu_s", float("nan")), ("sortie_roue_N1_marge_continue_s", .49),
                     ("sortie_roue_N1_superposition_s", .5), ("sortie_roue_N2_segments", 1)):
            with self.subTest(cle=k):
                self.assertTrue(preuves.verifier_sorties(site, valide | {k: v}))
        critique = valide | dict(sortie_roue_N1_continu_s=.5, sortie_roue_N1_marge_continue_s=0)
        self.assertTrue(preuves.verifier_sorties(site, critique))
        ancien = {"sortie_roue_N1_superposition_s": .1}
        self.assertEqual(preuves.verifier_sorties(site, ancien, fige=True), [])
        self.assertTrue(preuves.verifier_sorties(site, ancien | {"charge_partielle": True}, fige=True))
        self.assertTrue(preuves.verifier_sorties(site, valide | {"charge_partielle": True}, fige=False))
        self.assertTrue(preuves.verifier_sorties(site, ancien))

    def test_vitesse_et_palier_intermediaire(self):
        niveaux = [dict(slots=4, queue=8, places=[dict(mode=mode)]) for mode in ("manege", "elevation", "fixe")]
        site = dict(walkSpeed=1.2, facilities=[dict(id="roue", role="activity", batch=True, levels=niveaux)])
        mesures = SORTIES | sortie() | sortie("roue_N3", "cycle")
        self.assertIn("roue_N2", str(preuves.verifier_sorties(site, mesures)))
        mesures.update(sortie("roue_N2", "elevation"))
        self.assertTrue(preuves.verifier_sorties(site, mesures))
        mesures["sorties_limite_s"] = .6
        for n in range(1, 4):
            mesures[f"sortie_roue_N{n}_marge_continue_s"] = .6
        self.assertEqual(preuves.verifier_sorties(site, mesures), [])

    def test_geometrie_ancienne_complete_et_tronquee(self):
        with patch.object(preuves.comparaison, "empreinte_vue_portrait", side_effect=lambda d, p: p):
            neuf = PASSAGES | ARRIVEE | VUES_PARKING
            self.assertEqual(preuves.verifier_captures(".", {}, neuf), [])
            cle = "cas géométriques de passage"
            for n in (20, 23):
                self.assertEqual(preuves.verifier_captures(".", {}, neuf | {cle: n}, True), [])
                self.assertIn(cle, str(preuves.verifier_captures(".", {}, neuf | {cle: n})))
            self.assertIn(cle, str(preuves.verifier_captures(".", {}, neuf | {cle: 19}, True)))
            for voiture in ({}, {"premiere_voiture_s": 6}):
                self.assertIn("Première voiture", str(preuves.verifier_captures(".", {}, PASSAGES | voiture)))
            for cle in PASSAGES:
                incomplet = PASSAGES.copy()
                del incomplet[cle]
                for fige in (False, True):
                    with self.subTest(cle=cle, fige=fige):
                        self.assertIn(cle, str(preuves.verifier_captures(".", {}, incomplet, fige)))
                self.assertTrue(preuves.verifier_captures(".", {}, PASSAGES | {cle: PASSAGES[cle] - .5}))
            ancien = {"allées contrôlées sous le relief": 2}
            self.assertEqual(preuves.verifier_captures(".", {}, ancien, True), [])
            self.assertTrue(preuves.verifier_captures(".", {}, ancien))

    def test_arrivee_visible_sur_la_route_avant_les_passagers(self):
        with patch.object(preuves.comparaison, "empreinte_vue_portrait", side_effect=lambda d, p: p):
            def lire_vue(champs):
                return preuves.verifier_captures(".", {}, PASSAGES | VUES_PARKING | champs)
            self.assertEqual(lire_vue(ARRIVEE | dict(premiere_voiture_vue_s=1.8, premiers_visiteurs_s=30)), [])
            tard = ARRIVEE | dict(premiere_voiture_ecran_s=5, premiere_voiture_vue_s=7)
            self.assertEqual(lire_vue(tard), [])
            self.assertIn("cinq secondes", str(lire_vue(tard | dict(premiere_voiture_ecran_s=5.01))))
            for cle in ARRIVEE:
                incomplet = ARRIVEE.copy()
                del incomplet[cle]
                self.assertTrue(lire_vue(incomplet), cle)
                for valeur in (True, float("nan"), float("inf")):
                    self.assertTrue(lire_vue(ARRIVEE | {cle: valeur}), cle)
            for changement in (dict(premiere_voiture_vue_s=1.7), dict(premiere_voiture_vue_s=12),
                               dict(premiere_voiture_ecran_s=1.7), dict(premiere_voiture_ecran_s=3.1),
                               dict(premiers_visiteurs_s=30.1), dict(premiere_voiture_marge_pct=9.9),
                               dict(premiere_voiture_marge_pct=50), dict(premiere_voiture_taille_px=7.9)):
                self.assertIn("cadrée", str(lire_vue(ARRIVEE | changement)))

    def test_services_prives_aux_extremes_et_pendant_la_visite(self):
        niveau = dict(places=[dict(mode="cabine")])
        site = dict(facilities=[dict(id="abri", role="change", levels=[niveau, {}, niveau])])
        mesures = {f"6-cabines-abri-{n} · stores {etat}": 1 for n in (1, 3) for etat in ("ouverts", "fermés")}
        self.assertEqual(preuves.vues_cabines(site, mesures),
                         (["5-service-abri", "6-cabines-abri-1", "6-cabines-abri-3"], []))
        self.assertEqual(preuves.vues_cabines(site, {}, True), ([], []))
        self.assertTrue(preuves.vues_cabines(site, {})[1])
        self.assertTrue(preuves.vues_cabines(site, mesures | {"6-cabines-abri-2 · stores fermés": 1})[1])
        for k in mesures:
            for v in (None, True, 0, 2, float("nan")):
                self.assertIn(k, str(preuves.vues_cabines(site, mesures | {k: v})[1]))

    def test_passages_mesures_jusqu_a_la_capture_de_chaque_parking(self):
        verifier = preuves._passages_parking
        self.assertEqual(verifier({}, True), [])
        self.assertEqual(len(verifier({}, False)), 10)
        self.assertEqual(verifier(VUES_PARKING | {"parking_vue_N10_pas": 3600,
                                                 "parking_vue_N2_capture_mm": 9000}, False), [])
        for fige in (False, True):
            self.assertTrue(verifier(VUES_PARKING | {"parking_vue_N5_capture_mm": 9000,
                                                     "parking_vue_N5_minimum_mm": 9000}, fige))
            for cle in VUES_PARKING:
                incomplet = VUES_PARKING.copy()
                del incomplet[cle]
                self.assertIn(cle.split("_")[2] + " ·", str(verifier(incomplet, fige)))
            for champ, v in (("pas", 1799), ("pas", 1800.1), ("pas", 3600), ("minimum_mm", -1),
                             ("pas_proches", 0), ("pas_proches", 1801), ("pas_proches", False),
                             ("minimum_mm", True), ("minimum_mm", 366), ("capture_mm", float("nan")),
                             ("capture_mm", 9001), ("capture_mm", 119), ("autre", 0)):
                self.assertTrue(verifier(VUES_PARKING | {"parking_vue_N5_" + champ: v}, fige), (champ, v))


class Interface(unittest.TestCase):
    def setUp(self):
        self.site = dict(schema=2, eventName="Tournée", zones=[{}, {}], facilities=[
            dict(id="cafe", role="food", zone=0, levels=[{}, {}]),
            dict(id="roue", role="activity", zone=1, batch=True, levels=[dict(slots=3)] * 5)],
            parking=dict(levels=[{}, dict(shuttleSeats=4, shuttleSeconds=60)] + [{}] * 8))
        self.lecture = dict(
            commandes_formats=6, commandes_cibles=24, commandes_points=120, commandes_defilement=3,
            commandes_texte_486_normal=16, commandes_texte_486_agrandi=18,
            commandes_texte_390_normal=16, commandes_texte_390_agrandi=18,
            commandes_texte_360_normal=16, commandes_texte_360_agrandi=18,
            commandes_libelles=57, commandes_agrandis=26, lumiere_initiale=2, lumiere_douce=1.6,
            lumiere_forte=2.4000001, visite_arrivee_images=16, visite_depart_images=32,
            visite_cadrages=7, visite_recouvrements=13, visite_ecart_px=3.25,
            visite_navette_niveau=2, visite_navette_pas=1800, visite_navette_positions=140,
            visite_navette_recouvrements=3, visite_navette_ecart_px=130,
            quartier_1_batiments=1, quartier_1_cadres=1, quartier_1_masques=1,
            quartier_1_largeur=34.5, quartier_1_marge_px=3, quartier_1_debord_px=0,
            quartier_2_batiments=1, quartier_2_cadres=0, quartier_2_masques=0,
            quartier_2_largeur=56, quartier_2_marge_px=0, quartier_2_debord_px=1.75,
            travaux_installation_niveau=1, travaux_installation_limite=5, travaux_installation_cycle=1,
            travaux_installation_attente_pct=99, travaux_installation_sortie_pct=99,
            travaux_installation_fin_pct=40, travaux_installation_pas=60,
            travaux_parking_niveau=2, travaux_parking_limite=10, travaux_parking_navette=1,
            travaux_parking_attente_pct=99, travaux_parking_fin_pct=30, travaux_parking_pas=24)

    def test_incomplet_meme_sur_copie_figee(self):
        vues, erreurs = preuves.vues_interface(self.site, self.lecture)
        self.assertEqual(erreurs, [])
        self.assertEqual(len(set(vues)), 17)
        self.assertEqual(preuves.vues_interface(self.site, {}, fige=True), ([], []))
        self.assertTrue(preuves.vues_interface(self.site, {})[1])
        for cle in self.lecture:
            m = self.lecture.copy()
            del m[cle]
            with self.subTest(manque=cle):
                self.assertTrue(preuves.vues_interface(self.site, m, fige=True)[1])
                self.assertTrue(preuves.vues_interface(self.site, self.lecture | {cle: True})[1])

    def test_quartier_coupe_signale_et_non_bloquant(self):
        for cle, valeur in dict(quartier_1_cadres=0, quartier_2_cadres=1, quartier_2_marge_px=.1,
                                quartier_2_masques=1, quartier_1_batiments=2, quartier_1_largeur=0,
                                commandes_formats=5, commandes_agrandis=57, commandes_points=119,
                                commandes_texte_486_normal=18, commandes_texte_390_agrandi=15,
                                commandes_texte_360_agrandi=16, visite_navette_pas=1799,
                                visite_navette_positions=1801, visite_navette_recouvrements=141,
                                visite_navette_niveau=1, visite_navette_ecart_px=0,
                                commandes_defilement=0, visite_cadrages=6, visite_depart_images=0,
                                visite_recouvrements=49, visite_ecart_px=0, lumiere_douce=2.4,
                                travaux_installation_sortie_pct=100, travaux_installation_fin_pct=99,
                                travaux_installation_niveau=2, travaux_installation_cycle=0,
                                travaux_parking_fin_pct=20, travaux_parking_navette=0, travaux_parking_pas=0,
                                travaux_parking_niveau=3, travaux_parking_attente_pct=100).items():
            with self.subTest(cle=cle):
                self.assertTrue(preuves.vues_interface(self.site, self.lecture | {cle: valeur})[1])

    def test_vente_individuelle_sans_navette_ni_escale(self):
        del self.site["eventName"]
        self.site["parking"]["levels"][1].clear()
        self.site["facilities"][1]["batch"] = False
        m = {k: v for k, v in self.lecture.items() if not k.startswith(("visite_", "travaux_parking_"))}
        m.update(travaux_installation_limite=2, travaux_installation_fin_pct=100, travaux_installation_cycle=0)
        vues, erreurs = preuves.vues_interface(self.site, m)
        self.assertEqual(erreurs, [])
        self.assertEqual(len(vues), 11)
        self.assertTrue(preuves.vues_interface(self.site, m | dict(travaux_parking_niveau=1))[1])

    def test_aucun_ecran_de_comparaison_substituable(self):
        vues, _ = preuves.vues_interface(self.site, self.lecture)
        for repere in vues:
            def cle(racine, image):
                return "même vue" if Path(image).stem in (repere, "1-accueil") else image
            with self.subTest(repere=repere), patch.object(preuves.comparaison, "empreinte_vue_portrait", cle):
                erreurs = preuves.verifier_captures(".", self.site, PASSAGES | self.lecture)
                self.assertIn("dupliquée", str(erreurs))
                self.assertIn(repere + ".png", str(erreurs))


PARKING = dict(maxVisitors=150, parking=dict(levels=[
    dict(stalls=4 * n, shuttleSeats=0 if n == 1 else 4, shuttleSeconds=periode)
    for n, (_, periode) in enumerate(economie.NAVETTE, 1)]))
SEUILS = dict(duree_s=1800, sans_arrivee_s=45, premiere_voiture_s=5, sejour_max_s=900, plein_sans_depart_s=75,
              plein_part=.5, sejour_median_s=600, cycle_depart_s=300, retours_max=2, promenades_max=3,
              graines=[2463534242, 7919, 104729, 1299709, 15485863])


def tour(n, graine):
    bus = int(n > 1)
    return dict(cas=f"parking N{n}" if n <= 10 else "parc complet", niveau=n, graine=graine, places=4 * min(n, 10),
                arrivees=60, departs=58, visiteurs=120, sejours=114, visiteurs_max=12, promenades_max=1, retours_max=1,
                arrivees_navette=8 * bus, intervalle_navette_min_s=220 * bus, arrets_navette=22 * bus, arrets_vides=0, passages_sans_arret=4 * bus,
                descentes=30 * bus, montees=28 * bus, sans_arrivee_s=31, sans_arrivee_a=90, sans_voiture_s=40,
                plein_part=.4, plein_sans_depart_s=54, sejour_median_s=152, sejour_max_s=240, cycle_voiture_s=262,
                pas_apres_30_min_s=187, visiteurs_fermeture=6, voitures_fermeture=2, passagers_navette_fermeture=2 * bus,
                deposes_voitures_fermeture=1, visiteurs_restants=0, voitures_restantes=0)


CYCLE = dict(defauts=[], premiere_voiture_s=1.8, niveaux=[
    dict(niveau=2, admissions_navette=3, passages_retour=0, attente_max_quai_s=35),
    dict(niveau=10, admissions_navette=3, passages_retour=4, attente_max_quai_s=42)])
CIRCULATION = dict(defauts=[], mode="complet", cas=30, seuils=SEUILS, premiere_voiture_s=1.8, cycle_visiteurs=CYCLE,
                   releves=[tour(n, g) for g in SEUILS["graines"] for n in (1, 2, 3, 5, 10, 11)])
CIBLE = CIRCULATION | dict(mode="cible", cas=7, seuils=SEUILS | dict(graines=SEUILS["graines"][:2]),
                           releves=CIRCULATION["releves"][:6] + [tour(11, SEUILS["graines"][1])])


class Circulation(unittest.TestCase):
    def test_fraction_de_parking_pleine_sous_un_pourcent(self):
        ancien = [0.044, 0.043, 0.028, 0.028, 0.046]
        recent = [0, 0, 0, 0, 0.024]
        with tempfile.TemporaryDirectory() as dossier:
            a, b = [Path(dossier) / v for v in ("avant", "apres")]
            for f, parts in ((a, ancien), (b, recent)):
                ecrire(f / "Site.json", PARKING | {"id": "test-flux"})
                lignes = [dict(x) for x in CIRCULATION["releves"]]
                for x in lignes:
                    i = SEUILS["graines"].index(x["graine"])
                    if x["niveau"] == 3:
                        x["plein_part"] = parts[i]
                    if x["niveau"] == 1:
                        x["plein_part"] = .001 if f == b and i == 0 else 0
                ecrire(f / "circulation-complete.json", CIRCULATION | dict(moteur="4" * 16, releves=lignes))
            r = economie.comparer_flux(a, b, archives=True)
            self.assertEqual(r["groupes"][0]["mesures"]["plein_part"]["apres"], .0002)
            self.assertEqual(r["groupes"][2]["mesures"]["plein_part"],
                             dict(avant=.0378, apres=.0048, ecart=-.033, minimum=-.044, maximum=-.022))
            with patch.object(economie, "dire") as sortie:
                economie.afficher_flux(r)
            texte = " ".join(" ".join(appel.args[0].split()) for appel in sortie.call_args_list)
            self.assertIn("3,78 % → 0,48 % -3,30 points de pourcentage", texte)
            self.assertIn("0,00 % → 0,02 % +0,02 point de pourcentage", texte)

    def test_comparer_les_graines_dans_le_desordre_et_conserver_les_sources(self):
        with tempfile.TemporaryDirectory() as dossier:
            a, b = [Path(dossier) / v / "Fabrique" for v in ("avant", "apres")]
            for f in (a, b):
                ecrire(f / "Site.json", PARKING | {"id": "test-flux"})
                marque = dict(site=economie.empreinte(f / "Site.json"), banc="3" * 16, moteur="8" * 16)
                lignes = [dict(x) for x in CIRCULATION["releves"]]
                if f == b:
                    for n, x in enumerate(lignes):
                        x["cycle_voiture_s"] += n - 5
                    lignes.reverse()
                ecrire(f / "circulation-complete.json", CIRCULATION | dict(releves=lignes, moteur=marque["moteur"], entrees=marque))
            avant = {f: f.read_bytes() for d in (a, b) for f in d.iterdir()}
            r = economie.comparer_flux(a.parent, b / "circulation-complete.json")
            self.assertEqual(len(r["groupes"]), 6)
            self.assertEqual(r["paires"], 30)
            self.assertEqual(r["groupes"][-1]["cas"], "parc complet")
            self.assertEqual(r["groupes"][0]["mesures"]["cycle_voiture_s"],
                             dict(avant=262, apres=269, ecart=7, minimum=-5, maximum=19))
            self.assertEqual(avant, {f: f.read_bytes() for d in (a, b) for f in d.iterdir()})
            ecrire(b / "Site.json", PARKING | dict(id="test-flux", entree=3))
            with self.assertRaises(Refus):
                economie.comparer_flux(a, b, archives=True)

    def test_comparaison_historique_ne_valide_pas_la_livraison(self):
        with tempfile.TemporaryDirectory() as dossier:
            a, b = [Path(dossier) / v for v in ("avant", "apres")]
            ancien = {k: v for k, v in CIRCULATION.items() if k != "cycle_visiteurs"}
            ancien.update(moteur="4" * 16, releves=[
                {k: v for k, v in x.items() if k != "intervalle_navette_min_s"} for x in CIRCULATION["releves"]])
            for f in (a, b):
                ecrire(f / "Site.json", PARKING | dict(id="test-flux"))
            ecrire(a / "circulation-complete.json", ancien)
            cible = b / "circulation-complete.json"
            ecrire(cible, CIRCULATION | dict(moteur="3" * 16))
            with self.assertRaises(Refus):
                economie.comparer_flux(a, b)
            r = economie.comparer_flux(a, b, archives=True)
            self.assertTrue(r["avant"]["ancien_protocole"])
            self.assertFalse(r["apres"]["ancien_protocole"])
            with self.assertRaises(Refus):
                economie.bilan_circulation(ancien, PARKING)
            for x in (dict(CIBLE, moteur="2" * 16), ancien | dict(a_reprendre="complet"),
                      ancien | dict(cycle_visiteurs=CYCLE), ancien | dict(defauts=["refus"]),
                      ancien | dict(releves=ancien["releves"][:-1]),
                      ancien | dict(releves=[ancien["releves"][0]] * 30),
                      ancien | dict(releves=[ancien["releves"][0] | dict(visiteurs_restants=1),
                                              *ancien["releves"][1:]])):
                ecrire(cible, x)
                with self.assertRaises(Refus):
                    economie.comparer_flux(a, b, archives=True)
            ecrire(cible, ancien)
            ecrire(b / "Site.json", PARKING | dict(id="autre"))
            with self.assertRaises(Refus):
                economie.comparer_flux(a, b, archives=True)

    def test_bornes_navette_du_banc(self):
        flux = (economie.USINE / "banc/Flux.cs").read_text(encoding="utf-8-sig")
        delai = economie._ADMISSION_NAVETTE_S
        self.assertRegex(flux, rf"intervalle_navette_min_s\s*<\s*{delai - 1}\b")
        self.assertRegex(flux, rf"j\.Tick\s*<\s*{delai}\s*\*\s*ParkSession\.Hz")
        self.assertRegex(flux, rf"j\.Tick\s*-\s*previous\s*<\s*{delai}\s*\*\s*ParkSession\.Hz")
        self.assertRegex(flux, rf"t\s*<\s*{economie._CYCLE_VISITEURS_S}\s*\*\s*ParkSession\.Hz")
        self.assertRegex(flux, rf"maxWait\s*>\s*2\s*\*[^;\n]+shuttleSeconds\s*\+\s*{economie._MARGE_QUAI_S}\b")

    def test_cycle_visiteurs_au_deuxieme_et_dernier_niveau(self):
        for r in (CIBLE, CIRCULATION):
            debut, fin = CYCLE["niveaux"]
            for invalide in (None, {}, CYCLE | dict(defauts=["reprise perdue"]), CYCLE | dict(premiere_voiture_s=2),
                             *(CYCLE | dict(niveaux=cas) for cas in (None, [debut], [fin], [debut, debut],
                                                                     [debut, fin, fin], [debut, fin | dict(niveau=9)]))):
                with self.subTest(mode=r["mode"], cycle=invalide), self.assertRaisesRegex(Refus, "Cycle des visiteurs"):
                    economie.bilan_circulation(r | dict(cycle_visiteurs=invalide), PARKING)
            for courant, autre in ((debut, fin), (fin, debut)):
                def bilan(modifie):
                    return economie.bilan_circulation(r | dict(cycle_visiteurs=CYCLE | dict(niveaux=[modifie, autre])), PARKING)

                palier = PARKING["parking"]["levels"][courant["niveau"] - 1]
                limite = 2 * palier["shuttleSeconds"] + economie._MARGE_QUAI_S
                maximum = economie._CYCLE_VISITEURS_S // economie._ADMISSION_NAVETTE_S
                self.assertEqual(bilan(courant | dict(attente_max_quai_s=limite, admissions_navette=maximum))["cas_circulation"], r["cas"])
                for cle in courant:
                    for mauvais in ({k: v for k, v in courant.items() if k != cle}, courant | {cle: True}):
                        with self.subTest(cle=cle, entree=mauvais), self.assertRaises(Refus):
                            bilan(mauvais)
                for symptome in (dict(attente_max_quai_s=limite + 1), dict(attente_max_quai_s=float("nan")),
                                  dict(admissions_navette=0), dict(admissions_navette=maximum + 1), dict(passages_retour=-1)):
                    with self.subTest(mode=r["mode"], niveau=courant["niveau"], symptome=symptome), self.assertRaises(Refus):
                        bilan(courant | symptome)

    def test_attente_selon_horaire_du_site_et_intervalles_mesures(self):
        niveaux = PARKING["parking"]["levels"]
        for periode in (None, True, 0, float("inf"), 5):
            site = PARKING | dict(parking=dict(levels=[*niveaux[:-1], niveaux[-1] | dict(shuttleSeconds=periode)]))
            with self.subTest(periode=periode), self.assertRaisesRegex(Refus, "N10"):
                economie.bilan_circulation(CIBLE, site)
        for r in (CIBLE, CIRCULATION):
            sans, bus, *suite = r["releves"]

            def bilan(intervalle, **changements):
                ligne = bus | dict(intervalle_navette_min_s=intervalle, **changements)
                return economie.bilan_circulation(r | dict(releves=[sans, ligne, *suite]), PARKING)

            borne = economie._ADMISSION_NAVETTE_S - 1
            self.assertEqual(bilan(borne)["cas_circulation"], r["cas"])
            une = dict(arrivees_navette=1, arrets_navette=3, descentes=4, montees=2)
            self.assertEqual(bilan(0, **une)["cas_circulation"], r["cas"])
            for intervalle in (borne - .01, 0, float("nan"), 300):
                with self.subTest(intervalle=intervalle), self.assertRaises(Refus):
                    bilan(intervalle)
            with self.assertRaises(Refus):
                bilan(borne, **une)

    def test_portee_ciblee_et_complete(self):
        bilan = economie.bilan_circulation(CIBLE, PARKING, complet=False)
        self.assertEqual(bilan["cas_circulation"], 7)
        for rapport, long in ((CIBLE, True), (CIRCULATION, False), (CIBLE | dict(cas=30), False),
                              (CIBLE | dict(mode="complet"), True), (CIRCULATION | dict(mode="cible"), False),
                              (CIBLE | dict(mode="autre"), False), (CIBLE | dict(seuils=SEUILS), False),
                              (CIBLE | dict(releves=CIRCULATION["releves"][:7]), False)):
            with self.subTest(mode=rapport["mode"], complet=long), self.assertRaises(Refus):
                economie.bilan_circulation(rapport, PARKING, complet=long)

    def test_tous_les_cas_une_seule_fois(self):
        releves = CIRCULATION["releves"]
        resultat = economie.bilan_circulation(CIRCULATION, PARKING)
        self.assertEqual((resultat["cas_circulation"], resultat["fermeture_max_s"]), (30, 187))
        self.assertEqual(resultat, economie.bilan_circulation(CIRCULATION | dict(releves=releves[::-1])))
        for r in (None, {}, CIRCULATION | dict(defauts=["arrêt vide"]), CIRCULATION | dict(seuils=None),
                  CIRCULATION | dict(seuils=SEUILS | dict(sans_arrivee_s=90)),
                  CIRCULATION | dict(seuils=SEUILS | dict(graines=SEUILS["graines"][1:])),
                  *(CIRCULATION | dict(releves=l) for l in (None, [], releves[:1], releves[:-1], releves + releves[:1],
                                                            [releves[-1]] + releves[1:], [None] + releves[1:])),
                  *(CIRCULATION | dict(premiere_voiture_s=t) for t in (True, 0, float("nan"), 5.01))):
            with self.subTest(rapport=str(r)[:80]), self.assertRaises(Refus):
                economie.bilan_circulation(r, PARKING)

    def test_chaque_mesure_lue_et_limites(self):
        tete, *suite = CIRCULATION["releves"]
        def bilan(x):
            return economie.bilan_circulation(CIRCULATION | dict(releves=[x, *suite]), PARKING)

        for cle in tete:
            with self.subTest(absent=cle), self.assertRaises(Refus):
                bilan({k: v for k, v in tete.items() if k != cle})
            with self.subTest(booleen=cle), self.assertRaises(Refus):
                bilan(tete | {cle: True})
        limites = dict(sans_arrivee_s=45, plein_part=.5, plein_sans_depart_s=75, sejour_max_s=900, sejour_median_s=600,
                       cycle_voiture_s=300, retours_max=2, promenades_max=3, pas_apres_30_min_s=900)
        self.assertEqual(bilan(tete | limites)["fermeture_max_s"], 900)
        for cle, valeur in limites.items():
            with self.subTest(depasse=cle), self.assertRaises(Refus):
                bilan(tete | limites | {cle: valeur + 1})
        for cle, valeur in dict(niveau=2, cas="parc complet", graine=17, places=2, arrets_vides=1, departs=29,
                                visiteurs_max=151, visiteurs_fermeture=5, passagers_navette_fermeture=1,
                                sejour_median_s=float("inf"), sans_arrivee_s=float("nan"), arrivees=60.5,
                                pas_apres_30_min_s=-1, visiteurs_restants=1, voitures_restantes=1).items():
            with self.subTest(champ=cle), self.assertRaises(Refus):
                bilan(tete | {cle: valeur})

    def test_site_et_paquet_fige(self):
        for site in ({}, PARKING | dict(maxVisitors=12), PARKING | dict(parking=dict(levels=[])),
                     PARKING | dict(parking=dict(levels=[dict(stalls=4, shuttleSeats=1)] + PARKING["parking"]["levels"][1:]))):
            with self.subTest(site=site), self.assertRaises(Refus):
                economie.bilan_circulation(CIRCULATION, site)
        with tempfile.TemporaryDirectory() as lieu, patch.object(economie, "banc") as lancer:
            f = Path(lieu)
            ecrire(f / "Site.json", PARKING)
            lancer.return_value = CIBLE.copy()
            self.assertEqual(economie.circuler(f), economie.bilan_circulation(lire(f / "circulation.json"), PARKING))
            lancer.assert_called_once_with("circuler", f / "Site.json")
            lancer.reset_mock()
            (f / "circulation.json").unlink()
            ecrire(f / "etat.json", dict(paquet_fige=True))
            self.assertEqual(economie.circuler(f), {})
            lancer.assert_not_called()
            self.assertFalse((f / "circulation.json").exists())

    def test_navette_en_cours_et_dernieres_deposes(self):
        voiture, bus, *suite = CIRCULATION["releves"]

        def bilan(**modification):
            return economie.bilan_circulation(CIRCULATION | dict(releves=[voiture, bus | modification, *suite]), PARKING)

        self.assertEqual(bilan(passagers_navette_fermeture=6)["cas_circulation"], 30)
        for changement in (dict(montees=31), dict(descentes=81), dict(montees=23), dict(arrets_navette=0),
                           dict(visiteurs_max=20, visiteurs=150, sejours=114), dict(sans_arrivee_a=1790),
                           dict(sejour_median_s=241), dict(departs=60, voitures_fermeture=0)):
            with self.subTest(changement=changement), self.assertRaises(Refus):
                bilan(**changement)
        with self.assertRaises(Refus):
            economie.bilan_circulation(CIRCULATION | dict(releves=[voiture | dict(visiteurs_max=20), bus, *suite]),
                                       PARKING | dict(maxVisitors=20))


def aplat(teinte, w=486, h=864):
    """PNG portrait uni, sans dépendance d'image"""
    bloc = lambda nom, d: struct.pack(">I", len(d)) + nom + d + struct.pack(">I", zlib.crc32(nom + d))
    ligne = b"\0" + bytes((teinte * 7 % 256, teinte * 31 % 256, 90)) * w
    return (b"\x89PNG\r\n\x1a\n" + bloc(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0))
            + bloc(b"IDAT", zlib.compress(ligne * h)) + bloc(b"IEND", b""))


def fiche_complete(concept):
    """Une fiche de preuves remplie comme on l'attend, une phrase propre à chaque case."""
    f = demarche.base(concept)
    autres = ("parkings/etendu.jpg", "ski-archives/chalet.png")
    for r, q in zip(f["references"][3:], autres):
        r["image"] = demarche.CAPTURES.rsplit("/", 1)[0] + "/" + q
    for r in f["references"]:
        r["retenu"] = f"Reprendre de {Path(r['image']).stem} la masse des arbres et le rythme des toits"
    f["regles"] = {n: f"Le parc applique {n} dès le premier quartier avec sa propre entrée" for n in f["regles"]}
    f["evenement"] = [dict(idee="Grande parade", raison="La troupe répète déjà sur la place et attire les familles", retenue=True),
                      dict(idee="Feu de joie", raison="Trop loin du métier du parc et illisible de jour", retenue=False)]
    f["rappel"] = dict(jalon="Quand la grande roue finit son premier agrandissement", ouvre="roue")
    f["parking"] = "Le terrain est plat et étroit, ce plan tient en deux rangées devant l'entrée"
    f["batiments"] = {k: dict(silhouette=f"Grand cercle ouvert sur le ciel pour {k}", toit_facade="Toit rayé et façade en bois peint",
                              objets=["caisse", "barrière", "fanion"], mouvement="La roue tourne lentement") for k in f["batiments"]}
    f["paysage"] = dict(avant="Le coin sud-est restait une prairie nue sans aucun arbre", change="Une forêt et deux rochers ferment maintenant ce coin de carte")
    f["suivi"] = {n: dict(du="portail d'entrée", au="sortie du parc", images=["suivi/01", "suivi/02"], constat=f"Le parcours {n} se termine sans arrêt ni traversée du décor") for n in f["suivi"]}
    f["limites"] = {n: f"Point {n} non vérifié sur un vrai appareil" for n in f["limites"]}
    return f


class DossierFictif:
    # Le parking active le contrôle d'interface et d'éclairage. Les références et
    # les mesures sont les mêmes pour chaque copie, les fichiers restent indépendants.
    direction = {}

    def installer_direction(self):
        revue = self.production.f / "revue"
        if not self.direction:
            vues = {}
            for i, (vue, image) in enumerate((("accueil", "1-accueil.png"), ("parc", "4-panorama.png"))):
                nom = f"maquette-{vue}.png"
                (revue / nom).write_bytes(aplat(5 + i, 390, 844))
                vues[vue] = dict(pixels_capture=preuves.comparaison.empreinte_vue_portrait(revue, image),
                                 pixels_maquette=preuves.comparaison.empreinte_vue_portrait(revue, nom))
            ecrire(revue / "projection.json", dict(vues=vues))
            (revue / "1-lumiere-douce.png").write_bytes(aplat(0, 390, 844))
            (revue / "1-lumiere-forte.png").write_bytes(aplat(33, 390, 844))
            chaine.direction.mesurer(self.production, self.mesures)
            for nom in ("maquette-accueil.png", "maquette-parc.png", "1-lumiere-douce.png", "1-lumiere-forte.png",
                        "projection.json", "direction.html", "direction.json"):
                self.direction[nom] = (revue / nom).read_bytes()
        else:
            for nom, donnees in self.direction.items():
                (revue / nom).write_bytes(donnees)

    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.d = Path(temp.name).resolve() / "Vérification fictive"
        # Vrais PNG portrait distincts. La scène de ces références n'est pas évaluée ici.
        captures = premier_jeu.CAPTURES / "snowlift-130"

        def simuler(nom, valeur=None):
            p = self.d / nom
            p.parent.mkdir(parents=True, exist_ok=True)
            if p.suffix == ".png":
                p.write_bytes((captures / f"{valeur}.png").read_bytes())
            else:
                p.write_text(json.dumps(valeur) if valeur else "témoin", encoding="utf-8")

        concept = dict(titre="A", theme="A", ambiance=dict(monde=dict(dalle=True)), zones=[], installations=[dict(id="roue", paliers=[{}])])
        simuler("Fabrique/concept.json", concept)
        self.production = p = chaine.Production(self.d)
        self.etat = p.etat
        etapes = self.etat["etapes"]
        for nom in chaine.ETAPES:
            etapes[nom] = dict(statut="faite")
        for nom, champ, valeur in (("economie", "profils", {"actif": 43}),
                                    ("epreuves", "mesures", SORTIES | economie.bilan_circulation(CIRCULATION)),
                                    ("revue", "verifie", ["Fluidité"])):
            etapes[nom]["mesures"] = valeur if nom == "epreuves" else {champ: valeur}
        self.mesures = ARRIVEE | VUES_PARKING | dict(temps=1, amorce_pas=0, premiere_vente_pas_roue=90,
                            commandes_formats=6, commandes_cibles=24, commandes_points=120, commandes_defilement=3,
                            commandes_libelles=57, commandes_agrandis=26, lumiere_initiale=2, lumiere_douce=1.6,
                            lumiere_forte=2.4, travaux_parking_niveau=2, travaux_parking_limite=10, travaux_parking_navette=1,
                            travaux_parking_attente_pct=99, travaux_parking_fin_pct=30, travaux_parking_pas=24) | CHARGE | PASSAGES
        for largeur in (486, 390, 360):
            self.mesures[f"commandes_texte_{largeur}_normal"] = 16
            self.mesures[f"commandes_texte_{largeur}_agrandi"] = 18
        etapes["revue"]["mesures"]["mesures"] = self.mesures
        self.liste = [dict(nom=nom, valeur=v) for nom, v in self.mesures.items()]
        ventes = {"roue": dict(tarif=2, premiereVente_s=3)}
        minute = dict(amorce_s=0, pas_par_seconde=30, suite=dict(sansAchat=dict(installations=ventes)))
        simuler("Fabrique/equilibre.json", dict(defauts=[], profils={"actif": 43}, premiere_minute=minute))
        simuler("Fabrique/epreuves.json", dict(defauts=[], mesures=SORTIES))
        simuler("Fabrique/circulation.json", CIRCULATION)
        simuler("Fabrique/revue/revue.json", dict(termine=True, integrale=True, defauts=[], verifie=["Fluidité"],
                                                  mesures=self.liste))
        site = PARKING | dict(facilities=[dict(id="roue", openLevel=1, fare=2)])
        simuler("Fabrique/Site.json", site)
        for nom in ("Fabrique/carte", "Fabrique/prix", "Fabrique/fiches/personnages"):
            simuler(nom + ".json", {"présent": True})
        cles = modeles.attendus(p.concept, p.d)
        registre = {nom: dict(cle=cle) for nom, cle in cles.items()}
        registre["personnages"]["triangles"] = {"ville-1": 1584}
        simuler("Fabrique/modeles.json", registre)
        simuler("Assets/Jeu/Modeles/ville-1.fbx")
        simuler("Fabrique/sons.json", {"mesures": {"clic": 0.1}})
        simuler("Assets/Jeu/Donnees/Sons.json", {"sons": [{"cle": "clic"}]})
        simuler("Assets/Jeu/Sons/clic.wav")
        for nom in cles:
            simuler(f"Fabrique/Blender/{nom}.blend")
        for nom in ("navette", "escale"):
            simuler(f"Assets/Jeu/Modeles/{nom}.fbx")
        for nom, taille in (("parking", len(parking.NIVEAUX)), ("roue", 1)):
            niveaux = {str(n): {"volume": 1} for n in range(1, taille + 1)}
            simuler(f"Fabrique/fiches/{nom}.json", dict(niveaux=niveaux))
            for n in niveaux:
                simuler(f"Assets/Jeu/Modeles/{nom}_{n}.fbx")
        parkings = ("parking", "arrivee", "billetterie", "approche", "quai-libere",
                    "guichet", "affluence", "car50", "guichet-120", "debut-parc")
        self.assertEqual(len(parkings), len(parking.NIVEAUX))
        for n, source in enumerate(parkings, 1):
            simuler(f"Fabrique/revue/8-parking-{n:02}.png", source)
        simuler("Fabrique/revue/premiere-image.html")
        simuler("Fabrique/revue/premiere-image.json", dict(schema=1, capture="1-accueil.png", mini=False, jeu={}, reference={}))
        for vue, source in (("1-accueil", "accueil"), ("2-fiche", "fiche"), ("4-parc-complet", "fin-parc"),
                            ("4-panorama", "carte"), ("4-ouest", "abri"), ("4-est", "engin"), ("7-vedette", "vol")):
            simuler(f"Fabrique/revue/{vue}.png", source)
        # Aplats distincts : seule la présence des nouvelles vues est vérifiée ici, jamais leur beauté.
        connues = {f"8-parking-{n:02}" for n in range(1, 11)} | {"1-accueil", "2-fiche", "4-parc-complet", "7-vedette"}
        interface, _ = preuves.vues_interface(site, self.mesures)
        for n, vue in enumerate(sorted(({v for L in regard.POINTS for v in L[2]} | set(interface)) - connues), 1):
            (self.d / f"Fabrique/revue/{vue}.png").write_bytes(aplat(n))
        self.installer_direction()
        f = self.d / "Fabrique"
        ecrire(f / "paysage/paysage.json", dict(termine=True, defauts=[], controles=["départ", "avant", "après"], mesures=[]))
        for n, vue in enumerate(paysage.VUES, 100):
            (f / f"paysage/{vue}.png").write_bytes(aplat(n))
        regard.preparer(self.d)
        ecrire(f / "regard/verdict.json", dict(juge="regard-exterieur", a_construit=False, vues=regard.vues(f),
                                                  serie=lire(f / "regard/a-remplir.json")["serie"],
                                                  captures={v: f"Vue {v} : arbres, chemins et bâtiments finis." for v in regard.vues(f)}, points=[
            dict(id=cle, verdict="conforme", constat="Vue examinée à taille réelle.") for cle in regard.CLES]))
        ecrire(f / "demarche.json", fiche_complete(p.concept))
        for nom in ("Builds/Revue/Tycoon.exe", "Builds/Windows/Tycoon.exe", "Jouer.cmd", "START_HERE.md",
                    "Builds/Revue/Tycoon_Data/Managed/MobileTycoon.dll",
                    "Builds/Windows/UnityPlayer.dll", "Builds/Windows/Tycoon_Data/globalgamemanagers"):
            simuler(nom)
        self.sceller()

    def sceller(self):
        p = self.production
        etapes = self.etat["etapes"]
        for nom in chaine.ETAPES:
            etapes[nom].update(cle=p.cle(nom), sorties=p.sorties(nom))
        ecrire(p.f / "etat.json", self.etat)
        ecrire(p.f / "essai/trace.json", dict(compilation=etapes["compilation"]["cle"], images=demarche.PHOTOS))
        for n in ("01", "02"):
            (p.f / "essai/suivi").mkdir(parents=True, exist_ok=True)
            (p.f / f"essai/suivi/{n}.png").write_bytes(b"image fictive")


class Regard(DossierFictif, unittest.TestCase):
    """Un défaut vu par le juge bloque la livraison, même quand toutes les mesures sont bonnes."""

    def verdict(self, **change):
        v = lire(self.d / "Fabrique/regard/verdict.json")
        ecrire(self.d / "Fabrique/regard/verdict.json", v | change)
        return regard.defauts(self.d)

    def test_blocages(self):
        self.assertEqual(regard.defauts(self.d), [])
        self.assertIn("a_construit", str(self.verdict(a_construit=True)))
        self.verdict(a_construit=False)
        points = lire(self.d / "Fabrique/regard/verdict.json")["points"]
        for i, cle in enumerate(regard.CLES):
            pire = [dict(p) for p in points]
            pire[i] = dict(id=cle, verdict="defaut", constat="Vue bâclée, à reprendre.")
            self.assertIn("bâclée", str(self.verdict(points=pire)))
            with self.assertRaises(Refus):
                self.production._livraison()
            self.assertIn(cle, str(self.verdict(points=points[:i] + points[i + 1:])))
            # Un « conforme » ajouté après coup n'efface pas le défaut déjà constaté.
            double = str(self.verdict(points=pire + [points[i]]))
            self.assertIn("deux verdicts", double)
            self.assertIn("bâclée", double)
        for vide in (None, "conforme", [None]):
            self.assertIn(regard.CLES[0], str(self.verdict(points=vide)))
        fichier = self.d / "Fabrique/regard/verdict.json"
        sain = fichier.read_bytes()
        fichier.write_text("{abîmé", encoding="utf-8")
        self.assertIn("illisible", str(regard.defauts(self.d)))
        fichier.write_bytes(sain)
        self.assertEqual(self.verdict(points=points), [])
        (self.d / "Fabrique/revue/1-office.png").write_bytes(aplat(90))
        self.assertIn("captures ont changé", str(regard.defauts(self.d)))
        (self.d / "Fabrique/regard/verdict.json").unlink()
        self.assertIn("Aucun regard", str(regard.defauts(self.d)))

    def test_page_et_modele_de_reponse(self):
        ou = regard.preparer(self.d)
        page = (ou / "regard.html").read_text(encoding="utf-8")
        for v in ("5-paysage-complet-large", "8-parking-01", "1-office", "attendu-paysage.png"):
            self.assertIn(v, page)
        self.assertEqual([p["id"] for p in lire(ou / "a-remplir.json")["points"]], regard.CLES)
        (self.d / "Fabrique/revue/5-paysage-complet-large.png").unlink()
        with self.assertRaises(Refus):
            regard.preparer(self.d)

    def test_circulation_refusee(self):
        ecrire(self.d / "Fabrique/circulation.json", CIRCULATION | {"defauts": ["bus vide"]})
        self.assertIn("circulation", str(preuves.verifier(self.d)))

    def test_circulation_tronquee_meme_apres_scellement(self):
        ecrire(self.d / "Fabrique/circulation.json", CIRCULATION | {"releves": CIRCULATION["releves"][:-1]})
        self.sceller()
        self.assertIn("circulation", str(preuves.verifier(self.d)))

    @patch("usine.qa3d.dossier.exiger_validation")
    def test_refus_approfondi_bloque_cache_et_livraison(self, validation_3d):
        p = self.production
        cible = self.d / "Fabrique/circulation-complete.json"
        self.assertTrue(p.faite("epreuves"))
        self.assertTrue(p.faite("livraison"))
        ecrire(cible, CIRCULATION | dict(a_reprendre="complet", defauts=["visiteur au cas 28"]))
        self.sceller()
        self.assertFalse(p.faite("epreuves"))
        self.assertFalse(p.faite("livraison"))
        self.assertIn("circulation-complete.json", str(preuves.verifier(self.d)))
        with patch.object(chaine.unity, "compiler") as compiler:
            with self.assertRaisesRegex(Refus, "Circulation"):
                p._livraison()
            compiler.assert_not_called()
        ecrire(cible, CIRCULATION)
        self.assertTrue(p.faite("epreuves"))
        self.assertTrue(p.faite("livraison"))
        self.assertEqual(preuves.verifier(self.d), [])


class Preuves(DossierFictif, unittest.TestCase):

    def test_ouverture_separee_du_prix_et_du_premier_encaissement(self):
        ventes = {"manege": dict(tarif=8, premiereVente_s=13.533),
                  "service": dict(tarif=2, premiereVente_s=13.867),
                  "parvis": dict(tarif=0, premiereVente_s=None)}
        minute = dict(amorce_s=136, pas_par_seconde=30, suite=dict(sansAchat=dict(installations=ventes)))
        mesures = dict(amorce_pas=4080, premiere_vente_pas_manege=406, premiere_vente_pas_service=416)
        self.assertEqual(preuves.confronter_ouverture(minute, mesures), [])
        for nom in mesures:
            with self.subTest(nom=nom):
                modifie = mesures.copy()
                modifie[nom] -= 1
                self.assertTrue(preuves.confronter_ouverture(minute, modifie))
                del modifie[nom]
                self.assertTrue(preuves.confronter_ouverture(minute, modifie))
        ventes["service"]["premiereVente_s"] = None
        self.assertTrue(preuves.confronter_ouverture(minute, mesures))
        self.assertEqual(preuves.confronter_ouverture(minute, {}, fige=True), [])

    def test_vente_omise_ou_dupliquee(self):
        minute = json.loads((self.d / "Fabrique/equilibre.json").read_bytes())["premiere_minute"]
        site = json.loads((self.d / "Fabrique/Site.json").read_bytes())
        self.assertEqual(preuves.confronter_ouverture(minute, self.mesures, site=site), [])
        site["facilities"].append(dict(id="cafe", openLevel=1, fare=3))
        self.assertIn("cafe", str(preuves.confronter_ouverture(minute, self.mesures, site=site)))
        for absent in (None, {}, dict(minute, suite={}), dict(minute, suite={"sansAchat": {"installations": {}}})):
            self.assertTrue(preuves.confronter_ouverture(absent, self.mesures))
        self.assertEqual(preuves.confronter_ouverture(None, {}, fige=True), [])
        self.assertTrue(preuves.confronter_ouverture(None, self.mesures, fige=True))
        self.assertTrue(preuves.confronter_ouverture(minute, dict(self.mesures, premiere_vente_pas_cafe=90)))
        self.assertTrue(preuves.confronter_ouverture(minute, dict(self.mesures, amorce_pas=False)))
        revue = dict(termine=True, integrale=True, defauts=[], verifie=["OK"], mesures=self.liste)
        self.assertTrue(preuves.revue_complete(revue))
        self.assertFalse(preuves.revue_complete(dict(revue, mesures=self.liste + [self.liste[1]])))

    def test_economie_suit_les_places(self):
        f = self.d / "Fabrique/fiches/roue.json"
        f.write_text(json.dumps(dict(niveaux={"1": {"volume": 1, "places": [1]}})), encoding="utf-8")
        self.assertIn("economie · empreinte périmée", preuves.verifier(self.d))

    def test_coherent_sans_modification(self):
        def instantane():
            return {p: p.read_bytes() for p in self.d.rglob("*") if p.is_file()}
        avant = instantane()
        with patch("usine.qa3d.dossier.exiger_validation") as qa:
            self.assertEqual(preuves.verifier(self.d), [])
            qa.assert_called_once_with(self.d, self.production.concept)
        self.assertEqual(instantane(), avant)

    def test_rapport_scelle_mais_controles_omis_a_la_source(self):
        racine = self.d / "Fabrique"
        sorties = self.etat["etapes"]["epreuves"]["mesures"]
        del sorties["sorties_interruptions"]
        ecrire(racine / "epreuves.json", dict(defauts=[], mesures=sorties))
        cle = "couples rotation et allée"
        del self.mesures[cle]
        revue = racine / "revue/revue.json"
        rapport = json.loads(revue.read_bytes())
        rapport["mesures"] = [m for m in rapport["mesures"] if m["nom"] != cle]
        ecrire(revue, rapport)
        self.sceller()
        with patch("usine.qa3d.dossier.exiger_validation"):
            erreurs = preuves.verifier(self.d)
        self.assertEqual(len(erreurs), 2, erreurs)
        self.assertIn("sorties_interruptions", str(erreurs))
        self.assertIn(cle, str(erreurs))

    def test_refus_3d_reel_meme_avec_toutes_les_sorties(self):
        erreurs = preuves.verifier(self.d)
        self.assertEqual(len(erreurs), 1, erreurs)
        self.assertIn("Contrôle 3D requis", erreurs[0])
        self.assertIn("roue", erreurs[0])

    def test_captures_dupliquees_avant_calcul_des_empreintes(self):
        revue = self.d / "Fabrique/revue"
        with patch("usine.qa3d.dossier.exiger_validation"):
            for source, cible in (("8-parking-01.png", "8-parking-10.png"), ("1-accueil.png", "2-fiche.png"),
                                  ("4-ouest.png", "4-est.png")):
                with self.subTest(cible=cible):
                    distincte = (revue / cible).read_bytes()
                    (revue / cible).write_bytes((revue / source).read_bytes())
                    self.sceller()
                    erreurs = preuves.verifier(self.d)
                    (revue / cible).write_bytes(distincte)
                    self.sceller()
                    self.assertEqual(preuves.verifier(self.d), [])
                    # Une vue remplacée périme aussi le verdict du regard extérieur.
                    if "depuis ce verdict" in str(erreurs):
                        self.assertIn("Série ou lecteur", str(erreurs))
                    erreurs = [e for e in erreurs if "depuis ce verdict" not in e and "Série ou lecteur" not in e]
                    self.assertEqual(len(erreurs), 1, erreurs)
                    for motif in ("dupliquée", source, cible):
                        self.assertIn(motif, erreurs[0])

    def test_vue_dupliquee_apres_recompression(self):
        revue = self.d / "Fabrique/revue"
        image = (revue / "1-accueil.png").read_bytes()
        pos = 8
        flux = bytearray()
        while pos < len(image):
            n = int.from_bytes(image[pos:pos + 4], "big")
            if image[pos + 4:pos + 8] == b"IDAT":
                flux.extend(image[pos + 8:pos + 8 + n])
            pos += n + 12
        # Conserver les lignes réelles, changer la compression et le nombre de blocs.
        bloc = b"IDAT" + zlib.compress(zlib.decompress(flux), level=0)
        copie = (image[:33] + (len(bloc) - 4).to_bytes(4, "big") + bloc
                 + zlib.crc32(bloc).to_bytes(4, "big") + image[-12:])
        self.assertNotEqual(copie, image)
        (revue / "2-fiche.png").write_bytes(copie)
        erreurs = preuves.verifier_captures(self.d, {"facilities": []}, PASSAGES | ARRIVEE | VUES_PARKING)
        self.assertEqual(len(erreurs), 1, erreurs)
        for motif in ("dupliquée", "1-accueil.png", "2-fiche.png"):
            self.assertIn(motif, erreurs[0])

    def test_niveaux_extremes_et_file_plus_courte_que_le_modele(self):
        def niveau(places):
            return dict(slots=places, queue=10, places=[dict(mode="elevation")])
        site = dict(facilities=[dict(id="vol", role="activity", batch=True, levels=[niveau(4), niveau(6), niveau(8)])])
        mesures = {}
        # Une file utilisable de trois personnes au premier niveau ne déclenche pas d'essai supplémentaire.
        for n, capacite, clients in ((1, 4, 3), (3, 8, 8)):
            for nom, valeur in (("capacité", capacite), ("attendus", clients), ("embarqués", clients),
                               ("gestes animés", clients), ("poses distinctes", 1),
                               ("positions rendues", clients * 4), ("dérive mm", 15)):
                mesures[f"6-plein-vol-{n} · {nom}"] = valeur
        self.assertEqual(preuves.vues_groupes(site, mesures), (["6-plein-vol-1", "6-plein-vol-3"], []))
        self.assertEqual(preuves.vues_groupes(site, {}, fige=True), ([], []))
        self.assertTrue(preuves.vues_groupes(site, {})[1])
        for cle in mesures:
            with self.subTest(absent=cle):
                self.assertTrue(preuves.vues_groupes(site, {k: v for k, v in mesures.items() if k != cle})[1])
        for cle, valeur in (("6-plein-vol-3 · dérive mm", 15.01), ("6-plein-vol-1 · positions rendues", 13),
                            ("6-plein-vol-1 · gestes animés", 2), ("6-plein-vol-3 · poses distinctes", True),
                            ("6-plein-vol-3 · poses distinctes", 2), ("6-plein-vol-1 · attendus", "4"),
                            ("6-plein-vol-1 · embarqués", 4), ("6-plein-vol-2 · attendus", 6)):
            with self.subTest(cle=cle):
                self.assertTrue(preuves.vues_groupes(site, mesures | {cle: valeur})[1])
        ancien = {k: v for k, v in mesures.items() if not k.endswith(("gestes animés", "poses distinctes"))}
        self.assertEqual(preuves.vues_groupes(site, ancien, True)[1], [])
        self.assertTrue(preuves.vues_groupes(site, ancien | {"6-plein-vol-3 · gestes animés": 8}, True)[1])
        for niveau in site["facilities"][0]["levels"]:
            poses = ("marche", "debout", "joie", "joie") * (niveau["slots"] // 4)
            niveau["places"] = [dict(mode="elevation", pose=p) for p in poses]
        self.assertIn("6-plein-vol-3", str(preuves.vues_groupes(site, mesures)[1]))
        mesures["6-plein-vol-3 · poses distinctes"] = 2
        self.assertEqual(preuves.vues_groupes(site, mesures)[1], [])
        niveau["places"][0]["pose"] = []
        self.assertIn("illisibles", str(preuves.vues_groupes(site, mesures)[1]))

    def test_groupes_avant_et_apres_scellement(self):
        # Une plateforme à un seul niveau doit produire deux vues différentes.
        revue = self.d / "Fabrique/revue"
        site = self.d / "Fabrique/Site.json"
        plan = json.loads(site.read_text(encoding="utf-8"))
        niveau = dict(slots=4, queue=10, places=[dict(mode="manege")])
        plan["facilities"][0].update(batch=True, role="activity", levels=[niveau])
        ecrire(site, plan)
        sorties = self.etat["etapes"]["epreuves"]["mesures"]
        sorties.update(sortie())
        ecrire(self.d / "Fabrique/epreuves.json", dict(defauts=[], mesures=sorties))
        rapport = json.loads((revue / "revue.json").read_text(encoding="utf-8"))
        plein, court = "6-plein-roue-1", "6-file-courte-roue-1"
        for nom, nombre in ((plein, 4), (court, 3)):
            for cle, valeur in (("capacité", 4), ("embarqués", nombre), ("attendus", nombre),
                                ("gestes animés", nombre), ("poses distinctes", 1),
                                ("positions rendues", 4 * nombre), ("dérive mm", .4)):
                self.mesures[nom + " · " + cle] = valeur
        rapport["mesures"] = [dict(nom=k, valeur=v) for k, v in self.mesures.items()]
        ecrire(revue / "revue.json", rapport)
        captures = premier_jeu.CAPTURES / "snowlift-130"
        vue = (captures / "tapis-1.png").read_bytes()
        (revue / (plein + ".png")).write_bytes(vue)
        # Le juge fictif doit également examiner la nouvelle vue en charge.
        fichier = self.d / "Fabrique/regard/verdict.json"
        verdict = lire(fichier)
        verdict["vues"] = regard.vues(self.d / "Fabrique")
        verdict["serie"] = regard._serie(verdict["vues"])
        verdict["captures"][plein] = "Groupe fictif en charge sur la roue."
        ecrire(fichier, verdict)
        cible = revue / (court + ".png")
        with patch.object(chaine.unity, "reviser", return_value=rapport), patch("usine.qa3d.dossier.exiger_validation"):
            for erreur, contenu in (("absente", None), ("dupliquée", vue), ("", (captures / "tapis-5.png").read_bytes())):
                with self.subTest(erreur=erreur):
                    if contenu:
                        cible.write_bytes(contenu)
                    self.sceller()
                    if erreur:
                        with self.assertRaises(chaine.Refus):
                            self.production._revue()
                        details = str(preuves.verifier(self.d))
                        self.assertIn(erreur, details)
                        self.assertIn(court, details)
                    else:
                        self.assertEqual(self.production._revue()["mesures"], self.mesures)
                        self.assertEqual(preuves.verifier(self.d), [])

    def test_revue_partielle_et_mesures_falsifiees(self):
        chemin = self.d / "Fabrique/revue/revue.json"
        rapport = json.loads(chemin.read_text(encoding="utf-8"))
        for motif, changement in (("partielle", dict(premiereMinute=True)),
                                  ("partielle", dict(integrale=False)),
                                  ("partielle", dict(integrale=1)),
                                  ("partielle", dict(mesures=[dict(nom="temps", valeur=True)])),
                                  ("mesures différentes", dict(mesures=[dict(m, valeur=999) if m["nom"] == "temps" else m
                                                                        for m in self.liste]))):
            with self.subTest(motif=motif):
                ecrire(chemin, rapport | changement)
                self.assertIn(motif, str(preuves.verifier(self.d)))

    def test_un_controle_isole_ne_valide_pas_la_chaine(self):
        ancien = dict(termine=True, defauts=[], verifie=["Plan"], mesures=[dict(nom="temps", valeur=1)])
        for r in [ancien, dict(ancien, integrale=False), dict(ancien, integrale=True,
                  mesures=[dict(nom="temps", valeur=float("nan"))])]:
            with patch.object(chaine.unity, "reviser", return_value=r):
                with self.assertRaisesRegex(chaine.Refus, "Revue partielle"):
                    self.production._revue()
        with patch.object(chaine.unity, "reviser", return_value=dict(ancien, integrale=True, mesures=self.liste)):
            self.assertEqual(self.production._revue()["mesures"], self.mesures)

    def test_lanceur_sans_double_retour_chariot(self):
        # Le témoin porte uniquement sur les octets du lanceur ; les refus de
        # couverture réels sont testés dans test_repository_engine.
        with patch.object(chaine.unity, "compiler"), patch.object(chaine, "guide"), \
                patch.object(chaine.repository, "exiger") as couverture:
            self.production._livraison()
            couverture.assert_called_once_with(self.production, "livraison")
        lanceur = (self.d / "Jouer.cmd").read_bytes()
        self.assertNotIn(b"\r\r", lanceur)
        self.assertEqual(lanceur.count(b"\r\n"), 2)

    def test_son_et_personnage_perdus(self):
        for chemin in ("Assets/Jeu/Modeles/ville-1.fbx", "Assets/Jeu/Sons/clic.wav"):
            (self.d / chemin).unlink()
        erreurs = str(preuves.verifier(self.d))
        self.assertIn("ville-1.fbx", erreurs)
        self.assertIn("clic.wav", erreurs)

    def test_etat_refuse_un_faux_termine(self):
        (self.d / "Jouer.cmd").unlink()
        self.assertIn("suite", chaine.resume(chaine.Production(self.d)))
        with self.assertRaisesRegex(chaine.Refus, "Jouer.cmd"):
            chaine.resume(chaine.Production(self.d), livrer=True)

    def test_exe_isole(self):
        (self.d / "Builds/Windows/UnityPlayer.dll").unlink()
        self.assertIn("UnityPlayer.dll", str(preuves.verifier(self.d)))

    def test_etat_fait_preuves_manquantes(self):
        manquants = ("Fabrique/modeles.json", "Fabrique/fiches/roue.json", "Fabrique/epreuves.json",
                     "Fabrique/revue/7-vedette.png", "Builds/Windows/Tycoon.exe", "Jouer.cmd")
        for nom in manquants:
            (self.d / nom).unlink()
        erreurs = "\n".join(preuves.verifier(self.d)).replace("\\", "/")
        for nom in manquants:
            self.assertIn(nom, erreurs)

    def test_revue_inachevee_et_echec_du_banc(self):
        for nom, changement in (("revue/revue", dict(termine=False)), ("epreuves", dict(defauts=["collision"])),
                                ("equilibre", dict(profils={"actif": 99}))):
            p = self.d / f"Fabrique/{nom}.json"
            p.write_text(json.dumps(json.loads(p.read_text(encoding="utf-8")) | changement), encoding="utf-8")
        erreurs = "\n".join(preuves.verifier(self.d))
        for motif in ("inachevée", "collision", "profils"):
            self.assertIn(motif, erreurs)

    def test_perime_ou_interrompu(self):
        p = self.d / "Fabrique/concept.json"
        p.write_bytes(p.read_bytes() + b"\n")
        self.etat["etapes"]["livraison"]["statut"] = "en cours"
        (self.d / "Fabrique/etat.json").write_text(json.dumps(self.etat), encoding="utf-8")
        erreurs = "\n".join(preuves.verifier(self.d))
        self.assertIn("concept · empreinte périmée", erreurs)
        self.assertIn("livraison · étape", erreurs)

    def test_invalide_ou_inexistant(self):
        self.assertTrue(preuves.verifier(None))
        ecrire(self.d / "Fabrique/etat.json", {"etapes": []})
        self.assertIn("etat.json", str(preuves.verifier(self.d)))
        (self.d / "Fabrique/etat.json").write_text("{", encoding="utf-8")
        self.assertTrue(preuves.verifier(self.d))
        inconnu = self.d / "inconnu"
        self.assertTrue(preuves.verifier(inconnu))
        self.assertFalse(inconnu.exists())


if __name__ == "__main__":
    unittest.main()
