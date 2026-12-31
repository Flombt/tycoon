"""python -m usine parkings [liste | choisir JEU | controle [REF…] | mesurer | circulation [REF…] | modeles [REF…] | exporter REF DOSSIER]

REF : « famille » ou « famille/configuration ». `exporter` produit un dossier à copier dans n'importe quel projet Unity."""
import tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from .. import modeles
from ..commun import JEUX, Refus, dire, ecrire, lire
from . import Bibliotheque, catalogue, circulation, controle, selection


def refs(demandes):
    if not demandes:
        return list(catalogue.CONFIGS)
    r = [q for q in catalogue.CONFIGS if any(q == d or q.startswith(d.rstrip("/") + "/") for d in demandes)]
    if not r:
        raise Refus("Parking inconnu", [", ".join(demandes), "familles : " + ", ".join(catalogue.FAMILLES)])
    return r


def _concept(chemin):
    p = Path(chemin)
    if not p.exists() and (JEUX / str(chemin)).is_dir():       # un simple nom de jeu suffit
        p = JEUX / str(chemin)
    p = p if p.is_file() else p / "Fabrique/concept.json"
    if not p.is_file():
        raise Refus("Concept introuvable", [str(p)])
    return lire(p)


def liste():
    for famille, f in catalogue.FAMILLES.items():
        dire(f"\n{f['titre']} · {famille}")
        for ref in refs([famille]):
            m = {t: catalogue.capacites(ref, t) for t in catalogue.TAILLES}
            w, e, s = Bibliotheque(ref, "moyen", {}).reserve()
            dire(f"  {ref:26} {catalogue.CONFIGS[ref]['titre']:22} {m['moyen'][0]} à {m['moyen'][-1]} places (jusqu'à {m['grand'][-1]}), {e - w:.0f} × {6 - s:.0f} m")


def choisir(chemin):
    concept = _concept(chemin)
    choix = selection.choisir(concept)
    dire(f"{choix['modele']} ({choix['taille']}) : {', '.join(choix['raisons'])}")
    for q in choix.get("ensuite", []):
        dire(f"  ensuite · {q['modele']} ({q['taille']})")
    dire("  allure · " + ", ".join(f"{k} {v}" for k, v in choix.get("style", {}).items()))
    dire("Pour imposer un autre plan : « parking.modele » dans concept.json.")


def exporter(ref, dossier, taille="moyen", concept=None, options=()):
    """dix FBX, deux textures de palette, les plans des dix niveaux ; rien d'autre du jeu n'est produit"""
    if ref not in catalogue.CONFIGS:
        raise Refus("Parking inconnu", [ref])
    d = Path(dossier).resolve()
    if (d / "Fabrique/concept.json").exists() and not (d / "Fabrique/parking-exporte.json").exists():
        raise Refus("Ce dossier est celui d'un jeu", ["choisir un dossier vide : l'export n'écrit jamais dans une production"])
    c = _concept(concept) if concept else circulation.concept(ref, taille)
    c["parking"] = {**c.get("parking", {}), "modele": ref, "taille": taille}
    c["parking"].pop("choix", None)
    ecrire(d / "Fabrique/concept.json", c)
    modeles.construire(c, d, ["parking"], options)
    P = Bibliotheque(ref, taille, {})
    plan = dict(modele=ref, taille=taille, unite="mètre", axes="x est, y haut, z nord ; la route est au nord, z = 5,7",
                niveaux=[dict(niveau=n, nom=P.noms[n - 1], capacite=P.capacite(n), emprise=[*P.ouest_est(n), P.sud(n)], fosses=P.fosses(n), places=P.donnees(n)) for n in range(1, 11)])
    ecrire(d / "Fabrique/parking-exporte.json", plan)
    (d / "LISEZMOI.md").write_text(f"""# {catalogue.CONFIGS[ref]['titre']}

Copier `Assets/Jeu` dans le projet Unity. `Modeles/parking_1.fbx` à `parking_10.fbx` contiennent LOD0, LOD1 et, selon le modèle, une surface d'eau ou de verre.
À l'import, Unity inverse l'axe X : poser chaque modèle sous un objet tourné de 180° autour de Y, avec une racine de modèle sans rotation ni échelle. Les coordonnées des trajets tombent alors juste.
Tous partagent la texture `Textures/Palette.png`, en filtrage Point, sans compression.

`Fabrique/parking-exporte.json` donne, pour chaque niveau, les places et les trajets : arrivée, recul, départ, marche. Les trajets d'une place ne changent jamais d'un niveau à l'autre.
Ouvrir le sol du décor dans les rectangles `fosses` : le modèle y apporte ses murs, son fond ou son eau.
""", encoding="utf-8", newline="\n")
    dire(f"Parking exporté dans {d}")


def controler_modeles(demandes, taille="moyen", habillages=3):
    """construit les dix niveaux avec plusieurs habillages : arbres, abris et matières changent d'un jeu à l'autre, et un
    seul habillage sans défaut ne dit rien des autres"""
    def un(q):
        ref, k = q
        c = circulation.concept(ref, taille)
        c["id"] += "-" + "abcdefghij"[k]
        palette = (None, "desert", "lagon")[k % 3]      # les arbres viennent de la palette : une palme déborde là où un sapin tient
        if palette:
            c["ambiance"]["palette"] = palette
        with tempfile.TemporaryDirectory() as t:
            ecrire(Path(t) / "Fabrique/concept.json", c)
            try:
                modeles.construire(c, Path(t), ["parking"], ["sans-export"], muet=True)
                d = []
            except Refus as x:
                d = list(x.defauts)
        dire(f"  {'✗' if d else '✓'} {ref} · habillage {k + 1}")
        return [f"{ref} habillage {k + 1} : {x}" for x in d]
    with ThreadPoolExecutor(5) as x:
        return [d for l in x.map(un, [(r, k) for r in demandes for k in range(habillages)]) for d in l]


def executer(o):
    q = o.arguments
    if o.action == "liste":
        liste()
    elif o.action == "mesurer":
        dire(f"{controle.mesurer_plans()} mesures écrites pour le sélecteur")
    elif o.action == "choisir":
        if len(q) != 1:
            raise Refus("Préciser le jeu", ["python -m usine parkings choisir DOSSIER_DU_JEU"])
        choisir(q[0])
    elif o.action == "exporter":
        if len(q) != 2:
            raise Refus("Préciser le parking et le dossier", ["python -m usine parkings exporter portuaire/quais D:/MonExport"])
        exporter(q[0], q[1], o.taille, o.concept, [f"vue={Path(o.vue).as_posix()}"] if o.vue else [])
    else:
        r = refs(q)
        d = (controle.controler(r) if o.action == "controle" else controler_modeles(r, o.taille) if o.action == "modeles"
             else circulation.controler(r, o.taille, dire)[0])
        if d:
            raise Refus("Parkings à corriger", d[:40])
        dire(f"{len(r)} configuration(s) sans défaut.")
