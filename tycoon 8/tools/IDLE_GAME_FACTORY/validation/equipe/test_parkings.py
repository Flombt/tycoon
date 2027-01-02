"""Bibliothèque de parkings : le choix, la stabilité d'un niveau à l'autre et les défauts déjà rencontrés."""
import ast
import builtins
from contextlib import nullcontext
import json
import math
from pathlib import Path
import re
import runpy
import sys
import tempfile
from types import SimpleNamespace
import unittest
from unittest.mock import patch

USINE = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(USINE))
from usine import carte, parkings
from usine.assemblage import assembler
from usine.parkings import catalogue, controle, selection, trace

FERME = json.loads((USINE / "exemples/ferme.json").read_text(encoding="utf-8-sig"))


def jeu(ident="essai", theme="", **parking):
    return dict(FERME, id=ident, titre=ident, theme=theme or FERME.get("theme", ""), parking=dict(titre="Parking", **parking))


def atelier_parking(**primitives):
    """Interroger le générateur réel sans charger Blender ni NumPy en CI."""
    scalaire = SimpleNamespace(abs=abs, minimum=min, maximum=max, hypot=math.hypot)
    atelier = SimpleNamespace(module=lambda f: f, part=nullcontext, delaunay_2d_cdt=None, **primitives)
    modules = {"numpy": scalaire, "gabarits": atelier, "grand_parking": atelier, "mathutils.geometry": atelier}
    with patch.dict(sys.modules, modules), patch.object(sys, "path", sys.path.copy()):
        return runpy.run_path(str(USINE / "atelier/parkings3d.py"))


class Parkings(unittest.TestCase):
    def test_choix_suit_le_terrain(self):
        for relief, familles in {"pente": {"terrasses", "montagnard"}, "littoral": {"portuaire"}, "ville": {"souterrain", "etages"}, "espace": {"orbital"}}.items():
            c = selection.choisir(jeu(theme="parc", terrain=dict(relief=relief, largeur=60, profondeur=50, visiteurs=150)))
            self.assertIn(c["modele"].split("/")[0], familles, relief)
            self.assertTrue(c["raisons"])

    def test_emprise_et_variete(self):
        c = jeu(terrain=dict(relief="ville", largeur=40, profondeur=30, visiteurs=120))
        un = selection.choisir(c)
        w, e, s = parkings.Bibliotheque(un["modele"], un["taille"], {}).reserve()
        self.assertLessEqual(e - w, 40)
        self.assertNotEqual(un["modele"], selection.choisir(c, [un["modele"]])["modele"])

    def test_choix_fige_et_ancien_jeu_intact(self):
        with tempfile.TemporaryDirectory() as t:
            f = Path(t) / "Jeu/Fabrique"
            (f / "fiches").mkdir(parents=True)
            a = parkings.figer(jeu("un"), f)
            self.assertEqual(a, parkings.figer(jeu("un", theme="port de mer"), f))
            g = Path(t) / "Ancien/Fabrique"
            (g / "fiches").mkdir(parents=True)
            (g / "fiches/parking.json").write_text("{}", encoding="utf-8")
            self.assertEqual("classique", parkings.figer(jeu("deux"), g)["modele"])

    def test_places_et_trajets_stables(self):
        """condition pour ouvrir une extension sans arrêter la circulation"""
        for ref in ("etendu/epis", "souterrain/patio", "etages/helice", "montagnard/lacets"):
            avant = {}
            for n in (1, 5, 10):
                P = parkings.Bibliotheque(ref, "moyen", {}).donnees(n)
                ici = {p["id"]: p for p in P}
                for i, p in avant.items():
                    self.assertEqual(p, ici[i], f"{ref} place {i}")
                avant = ici

    def test_parvis_fourni_par_le_modele(self):
        """Le sol planté et les marquages du modèle restent visibles dès le premier niveau."""
        plantes = ("vegetalise/verger", "vegetalise/clairieres", "vegetalise/canopee")
        for ref in (*plantes, "etendu/epis", "portuaire/quais", "orbital/bras", "classique"):
            with self.subTest(ref=ref):
                c = jeu("route", theme="jardin", modele=ref, taille="compact")
                niveaux = assembler(c, carte.generer(c, essais=8))["parking"]["levels"]
                self.assertEqual([i for i, n in enumerate(niveaux, 1) if n.get("modelForecourt")],
                                 [1] if ref in plantes else [])
                if ref in plantes:
                    places = {p["id"]: p for p in niveaux[1]["places"]}
                    for p in niveaux[0]["places"]:
                        self.assertEqual(places[p["id"]], p)

    def test_marquage_des_parkings_vegetalises(self):
        """Les cases et le sens des voies se lisent avant le portique et les haies."""
        traits, fleches = [], []

        def trait(points, faces, matiere, **options):
            a, b, c, _ = points
            centre = ((a[0] + c[0]) / 2, (a[1] + c[1]) / 2)
            traits.append((math.dist(a, b), math.dist(b, c), matiere, centre))

        def fleche(x, y, cap, z, m, s=1):
            fleches.append((x, y, math.radians(cap), m, s))

        modele = atelier_parking(emit=trait, fleche=fleche)
        matieres = modele["MATIERES"]["vegetalise"]
        self.assertEqual(len(set(matieres)), 1)
        self.assertEqual(matieres[0][2:], ("gravier2", "gazon", "panneau3", "ivoire"))
        for ref in ("vegetalise/verger", "vegetalise/canopee", "vegetalise/clairieres"):
            for n in (1, 2, 3):
                with self.subTest(ref=ref, niveau=n):
                    niveau = catalogue.niveau(ref, n, "compact")
                    voie = niveau.places[0].voie
                    # Isoler une ligne droite ouverte, y compris l'allée oblique et la boucle à sens unique.
                    points = voie.ligne.bout(0, niveau.ouvert[voie])
                    a, b = max(zip(points, points[1:]), key=lambda ab: math.dist(*ab))
                    traits.clear()
                    fleches.clear()
                    lieu = SimpleNamespace(fam=niveau.famille, n=n, N=niveau, m=matieres[n - 1],
                                           lanes=[(a, b, voie.demi, voie)], pas={}, jeu_pied=lambda q: 9.)
                    modele["marquage"](lieu)
                    cases = [p for d, w, m, p in traits if d > 2.9 and w >= .13 and m == "ivoire"]
                    self.assertEqual(len(cases), sum(len(r) + 1 for r in niveau.rangees()))
                    if ref.endswith("/verger") and n == 2:
                        for p in niveau.rangees()[-1]:  # même les cases de la courte rangée du bas
                            for c in (-1, 1):
                                bord = (p.x + c * p.ay * trace.PAS / 2, p.y - c * p.ax * trace.PAS / 2)
                                self.assertLess(min(math.dist(bord, q) for q in cases), .03)
                    self.assertEqual(any(d < 1 and w >= .1 and m == "ivoire" for d, w, m, _ in traits), not voie.unique)
                    directions = set()
                    ux, uy = ((b[i] - a[i]) / math.dist(a, b) for i in (0, 1))
                    for x, y, cap, m, s in fleches:
                        droite = (x - a[0]) * uy - (y - a[1]) * ux
                        sens = ux * math.sin(cap) + uy * math.cos(cap)
                        self.assertAlmostEqual(sens, 1 if voie.unique or droite > 0 else -1)
                        directions.add(round(sens))
                        self.assertEqual(m, "ivoire")
                        self.assertGreaterEqual(s, 1.2)
                    self.assertEqual(directions, {1} if voie.unique else {-1, 1})

    def test_repere_permanent_du_parvis_integre(self):
        """Le P reste face au portail après les travaux, hors chaussée et hors trajectoire de la navette."""
        lecteur = USINE.parent / "MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Park/ParkArrival.cs"
        code = re.sub(r"//[^\n]*|\s+", "", lecteur.read_text(encoding="utf-8-sig"))
        permanent, ouverture = code.split("internalParkShapesParking(ParkSpecsite)")
        # Le décor d'ouverture disparaît dès les travaux. L'ancien jeu garde son îlot complet.
        garde = "if(l.modelForecourt)returnmesh;"
        self.assertIn(garde, ouverture)
        self.assertNotIn("Block(", ouverture.split(garde)[0])
        self.assertIn("Marker(", ouverture.split(garde)[1])

        def cotes(motif):
            trouve = re.search(motif.replace("#", r"([\d.]+)f"), permanent)
            self.assertIsNotNone(trouve, motif)
            return map(float, trouve.groups())

        recul, = cotes(r"row=site.nodes\[p.node\].z-#;")
        ecart, sol, largeur, profondeur = cotes(r"Island\(walk-#,row,#,#,#,true,p.levels\[0\].modelForecourt\)")
        terre, = cotes(r"floatb=y\+#;if\(parking\)")
        hauteur, avance = cotes(r"ParkingPlate\(newVector3\(x,b\+#,z-#\)\)")
        dy, dz = cotes(r"varup=newVector3\(0,#,#\)")
        w, h = cotes(r"Plate\(0,0,#,#,0,milk\)")
        # Plus à l'ouest, la navette rabat son flanc dans sa baie en arrivant : aucun autre bac n'y est admis.
        self.assertLessEqual(ecart + largeur / 2, 6.2)
        self.assertEqual(len(re.findall(r"Island\(walk-", permanent)), 1)
        self.assertLess(w, largeur)
        self.assertGreater(ecart - largeur / 2, 2.35 + .35)  # feu du passage
        z = carte.TROTTOIR_Z - recul
        self.assertGreater(z - max(profondeur / 2, avance + dz*h/2), carte.ROUTE_Z + carte.DEMI_ROUTE)
        # Projecter le haut de la plaque sur le trottoir avec la caméra d'ouverture.
        pente = math.cos(math.radians(11.5)) / math.tan(math.radians(46))
        fond = z - avance + dz*h/2 + pente*(sol + terre + hauteur + dy*h/2)
        self.assertGreater(carte.TROTTOIR_Z - fond, .64)

    def test_fleches_sur_la_voie_parcourue(self):
        """Les flèches pointent vers +x sur la voie d'arrivée et vers -x sur celle du retour."""
        paquet = USINE.parent / "MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon"

        def compact(f):
            return re.sub(r"//[^\n]*|\s+", "", (paquet / f).read_text(encoding="utf-8-sig"))

        route, panneaux = compact("Core/ParkSession.Traffic.cs"), compact("Park/ParkArrival.cs")
        sens = {"+": 1, "-": -1}
        ecart = float(re.search(r"floatLane=([\d.]+)f", route).group(1))
        signe, recul = re.search(r"lane=p\.roadZ([+-])dir\*([\d.]+)f", panneaux).groups()
        self.assertIn("b=a+Vector3.right*(.54f*dir)", panneaux)
        for direction, motif in ((1, r"into\.Insert\(0,newP3\(-p.roadHalf,0,p.roadZ([+-])Lane\)"),
                                  (-1, r"out_\.Add\(newP3\(-p.roadHalf,0,p.roadZ([+-])Lane\)")):
            voie = sens[re.search(motif, route).group(1)] * ecart
            self.assertAlmostEqual(sens[signe] * direction * float(recul), voie)

    def test_sondes_sur_les_pneus_des_trois_carrosseries(self):
        """Les sondes du banc Unity visent les contacts des pneus dessinés par l'atelier."""
        source = (USINE / "validation/parkings/EssaiParkings.cs").read_text(encoding="utf-8-sig")
        source = re.sub(r"//[^\n]*|/\*.*?\*/", "", source, flags=re.S)
        tableau = re.search(r"Vector3\s*\[\s*\]\s+pneus\s*=\s*\{([^}]*)\}", source)
        self.assertIsNotNone(tableau, "Tableau des sondes de pneus introuvable")
        sondes = [tuple(float(v.strip().rstrip("fF")) for v in xyz.split(","))
                  for xyz in re.findall(r"new\s+Vector3\s*\(([^()]*)\)", tableau[1])]
        self.assertEqual(len(sondes), 4)
        self.assertEqual(len(set(sondes)), 4)

        # Appeler le générateur réel. Seules les primitives graphiques sont remplacées.
        contacts = []

        def tube(axe, rayon, couleur, *args, **kwargs):
            if couleur != "noir":  # écarter les jantes
                return
            (x1, y1, z1), (x2, y2, z2) = axe
            self.assertEqual((y1, z1), (y2, z2), "Essieu incliné, revoir la projection du pneu")
            # Blender (largeur, longueur, hauteur) vers Unity (largeur, hauteur, longueur).
            contacts.append(((x1 + x2) / 2, z1 - rayon, y1))

        # Toute autre pièce de l'atelier devient muette, y compris celles ajoutées plus tard aux carrosseries.
        noms = {n.id for n in ast.walk(ast.parse((USINE / "atelier/communs.py").read_text(encoding="utf-8")))
                if isinstance(n, ast.Name)} - set(dir(builtins))
        atelier = SimpleNamespace(**dict.fromkeys(noms, lambda *a, **k: None) | dict(
            module=lambda f: f, POSES={}, tube=tube, math=math, TAU=math.tau, V=tuple, clair=lambda m: m, fonce=lambda m: m))
        with patch.dict(sys.modules, {"gabarits": atelier}):
            voiture = runpy.run_path(str(USINE / "atelier/communs.py"))["voiture"]
        for sorte in range(3):
            with self.subTest(sorte=sorte):
                contacts.clear()
                voiture(sorte=sorte)
                self.assertCountEqual([tuple(round(v, 6) for v in point) for point in contacts], sondes)

    def test_appui_du_virage_en_epi(self):
        """Les quatre centres de pneus signalés par Unity doivent reposer sur la dalle."""

        modele = atelier_parking()
        champ = modele["Champ"].__new__(modele["Champ"])
        champ.vide = lambda: 99.

        def distance(niveau, x, y, marge):
            champ.gx, champ.gy = x, y
            lieu = SimpleNamespace(C=champ, N=niveau)
            return modele["Lieu"].champ(lieu, trace.SOL, marge, voies=False, pied=False)

        epis = parkings.Bibliotheque("etendu/epis", "moyen", {})
        for n in (1, 5):      # chaque roue de chaque place, aux cotes des trois carrosseries
            niveau = epis.niveau(n)
            for p in niveau.places:
                for large, long in ((-.66, -.92), (.66, -.92), (-.66, .92), (.66, .92)):
                    x, y = p.x + p.ax * long - p.ay * large, p.y + p.ay * long + p.ax * large
                    self.assertLess(distance(niveau, x, y, .2 if n == 1 else .34), -.1, (n, x, y))
        # Une place perpendiculaire garde sa profondeur initiale.
        p = parkings.Bibliotheque("etendu/quartiers", "moyen", {}).niveau(1).places[0]
        self.assertGreater(distance(SimpleNamespace(places=[p]), p.x - p.ax * 2.2, p.y - p.ay * 2.2, .2), 0)

    def test_deux_voies_superposees_refusees(self):
        def voie(nom, pts):
            v = trace.Voie(nom, [(0, 0, 0), (1, 0, 0)])
            v.ligne = trace.Ligne(pts)
            return v

        class Ouvert:
            def __init__(self, *voies):
                self.ouvert = {v: v.ligne.l for v in voies}
        a, b, c = voie("étage", [(0, 0, 2.2), (12, 0, 2.2)]), voie("rampe", [(0, .8, 2.2), (12, .8, 3.4)]), voie("dessus", [(0, .8, 4.4), (12, .8, 4.4)])
        self.assertTrue(controle.etages_trop_proches("essai", Ouvert(a, b)))
        self.assertFalse(controle.etages_trop_proches("essai", Ouvert(a, c)))

    def test_cabine_hors_des_allees(self):
        """l'ascenseur de la tour hélice était posé sur l'allée du rez-de-chaussée : 21 trajets le traversaient"""
        haut = [(4, -8, 2.2), (4, -4, 2.2), (4, -4, .05), (4, 5, .05)]
        allee = [(4, -9, .05), (4, 5, .05)]
        trajets = {1: (0, 0, 0, haut), 2: (0, 0, 0, allee)}
        self.assertTrue(controle.cabines_sur_une_allee("essai", trajets))
        a_cote = [(4, -8, 2.2), (4, -4, 2.2), (5.3, -4, 2.2), (5.3, -4, .05), (4, -4, .05), (4, 5, .05)]
        self.assertFalse(controle.cabines_sur_une_allee("essai", {1: (0, 0, 0, a_cote), 2: (0, 0, 0, allee)}))

    def test_marcheur_reel(self):
        """le marcheur tient sa droite : l'axe seul laissait passer un contact de 16 cm"""
        M = trace.marcheurs([(0, 0, .05), (0, 10, .05)])
        milieu = min(M[:len(M) // 2], key=lambda p: abs(p[1] - 5))
        self.assertAlmostEqual(.2, abs(milieu[0]), places=2)
        self.assertGreater(trace.QUAI - .2 - trace.FILET, 1.07)

    def test_carte_et_simulation_lisent_le_meme_plan(self):
        c = jeu("route", modele="etendu/quartiers")
        k = carte.generer(c, essais=60)
        p = assembler(c, k)["parking"]
        self.assertGreater(p["bendRadius"], 0)
        w, e, _ = parkings.Bibliotheque("etendu/quartiers", "moyen", {}).reserve()
        self.assertGreaterEqual(p["bendFrom"], max(abs(w), abs(e)) * .5)
        self.assertEqual([len(n["places"]) for n in p["levels"]], catalogue.capacites("etendu/quartiers", "moyen"))
        self.assertTrue(all(b["south"] <= a["south"] for a, b in zip(p["levels"], p["levels"][1:])))
        self.assertTrue(math.isfinite(p["bendAngle"]))


if __name__ == "__main__":
    unittest.main()
