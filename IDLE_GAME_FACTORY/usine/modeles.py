"""Modèles 3D : construit dans Blender seulement ce qui a changé, en parallèle, et relit les fiches (places, employés, pièces mobiles)."""
import ast
import json
import os
import re
import shutil
import subprocess
import time
from pathlib import Path

from atelier import themes
from . import parkings
from .commun import CACHE, USINE, Refus, dire, ecrire, empreinte, lire

ATELIER = USINE / "atelier"
BLENDER_ESSAYE = (5, 3)
EN_PARALLELE = 4      # au-delà, Blender et Unity se disputent la mémoire


def blender():
    """la variable BLENDER, sinon la version d'essai de l'usine, sinon la plus récente trouvée sur le PC"""
    voulu = os.environ.get("BLENDER")
    if voulu and os.path.isfile(voulu):
        return voulu
    trouves = {}
    for d in "CDEFG":
        for lieu in ("Program Files/Blender Foundation", "Applications", "Program Files", "Blender"):
            for exe in Path(f"{d}:/{lieu}").glob("Blender*/blender.exe"):
                v = re.search(r"(\d+)\.(\d+)", exe.parent.name)
                trouves.setdefault((int(v[1]), int(v[2])) if v else (0, 0), str(exe))
    if shutil.which("blender"):
        trouves.setdefault((0, 1), shutil.which("blender"))
    if not trouves:
        raise Refus("Blender introuvable", ["installer Blender 5.3 ou définir la variable BLENDER avec le chemin de blender.exe"])
    return trouves.get(BLENDER_ESSAYE) or trouves[max(trouves)]


def modeles_propres(dossier):
    """({gabarit du jeu: code dont il dépend}, code du décor commun, code qui agit sur tout le jeu).

    Retoucher un bâtiment ne doit refaire que lui : on suit les fonctions qu'il appelle dans son fichier.
    Une instruction libre du fichier (POSES.update…) peut toucher n'importe quel modèle, elle compte donc pour tous."""
    gabarits, communs, partout = {}, [], []
    racine = dossier / "Fabrique/modeles"
    for f in sorted(racine.glob("*.py")) if racine.exists() else ():
        texte = f.read_text(encoding="utf-8")
        corps = ast.parse(texte).body
        code = lambda n: "\n".join(ast.unparse(d) for d in getattr(n, "decorator_list", [])) + ast.unparse(n)
        noms, libres = {}, []
        for n in corps:
            if isinstance(n, (ast.FunctionDef, ast.ClassDef)):
                noms.setdefault(n.name, []).append(n)
            elif isinstance(n, (ast.Assign, ast.AnnAssign, ast.AugAssign)):
                cibles = [c.id for q in (n.targets if isinstance(n, ast.Assign) else [n.target]) for c in ast.walk(q) if isinstance(c, ast.Name) and isinstance(c.ctx, ast.Store)]
                for c in cibles:
                    noms.setdefault(c, []).append(n)
                if not cibles or any(isinstance(q, (ast.Subscript, ast.Attribute)) for q in (n.targets if isinstance(n, ast.Assign) else [n.target])):
                    libres.append(n)
            elif not (isinstance(n, ast.Expr) and isinstance(n.value, ast.Constant)):
                libres.append(n)

        def suivre(depart):
            vus, pile = set(), [depart]
            sorties = [code(depart)]
            while pile:
                for x in ast.walk(pile.pop()):
                    if isinstance(x, ast.Name) and x.id in noms and x.id not in vus:
                        vus.add(x.id)
                        for m in noms[x.id]:
                            pile.append(m)
                            sorties.append(code(m))
            return "\n".join(sorted(sorties))

        for n in libres:
            decor = isinstance(n, (ast.Expr, ast.Assign)) and re.match(r"communs\.(COMMUNS|ESCALES)\b", ast.unparse(n))
            (communs if decor else partout).append(suivre(n))
        for liste in noms.values():
            for n in liste:
                for d in getattr(n, "decorator_list", []):
                    if isinstance(d, ast.Call) and getattr(d.func, "id", "") == "gabarit":
                        for x in d.args:
                            gabarits[ast.literal_eval(x)] = suivre(n)
    return gabarits, "\n".join(communs), "\n".join(partout)


def attendus(concept, dossier):
    """{modèle: empreinte de tout ce dont il dépend}"""
    import hashlib
    propres, decor_propre, partout = modeles_propres(dossier)
    source = empreinte(ATELIER, USINE / "usine/parking.py") + partout
    cle = lambda *v: hashlib.sha256((source + json.dumps(v, sort_keys=True, ensure_ascii=False)).encode()).hexdigest()[:16]
    decor, titre = concept["ambiance"], concept.get("enseigne", concept["titre"])
    utiles = lambda i: {k: v for k, v in i.items() if k not in ("prix", "attrait", "accroche")}
    teinte = lambda i: themes.teinte(concept, i)
    r = {i["id"]: cle({**utiles(i), **({"teinte": teinte(i)} if teinte(i) else {})}, decor, titre, propres.get(i.get("decor3d"), "")) for i in concept["installations"]}
    r["communs"] = cle(decor_propre, decor, concept.get("evenement"), concept["theme"], sorted({(i.get("decor3d"), i.get("monture")) for i in concept["installations"]}, key=str))
    P = parkings.pour(concept)
    # l'ancien grand parking ne dépend que des couleurs ; un parking de la bibliothèque dépend aussi de son plan et de son style
    r["parking"] = cle(decor, P.ref, P.taille, P.style, empreinte(USINE / "usine/parkings")) if P.neuf else cle(decor)
    r["personnages"] = cle(decor, any(i.get("tenue") == "maillot" for i in concept["installations"]))
    return r


def _groupes(noms, concept):
    """répartit le travail : les gros d'abord, au moins chargé"""
    poids = {i["id"]: sum(q["places"] for q in i["paliers"]) + 40 for i in concept["installations"]} | {"parking": 260}
    G = [[0, []] for _ in range(min(EN_PARALLELE, len(noms)))]
    for n in sorted(noms, key=lambda n: -poids.get(n, 90)):
        g = min(G, key=lambda g: g[0])
        g[0] += poids.get(n, 90)
        g[1].append(n)
    return [g for _, g in G]


def construire(concept, dossier, noms=None, options=(), muet=False):
    """reprend là où la fabrication s'est arrêtée ; un modèle refusé n'est jamais marqué comme fait"""
    registre = dossier / "Fabrique/modeles.json"
    fait, voulu = lire(registre, {}), attendus(concept, dossier)
    sortie = dossier / "Assets/Jeu/Modeles"
    present = lambda n: (dossier / f"Fabrique/fiches/{n}.json").exists() or n == "communs" and (sortie / "navette.fbx").exists() and (sortie / "escale.fbx").exists()
    faire = [n for n in voulu if (noms is None or n in noms) and (noms is not None or fait.get(n, {}).get("cle") != voulu[n] or not present(n))]
    if not faire:
        dire(f"  modèles à jour ({len(voulu)})")
        return fait
    t0, defauts = time.time(), []
    CACHE.mkdir(parents=True, exist_ok=True)
    base = [blender(), "-b", "--factory-startup", "--python", str(ATELIER / "batir.py"), "--", dossier.as_posix()]
    teinte = voulu["communs"]      # l'atelier, les retouches de couleurs du concept et les modèles du jeu
    if not (sortie.parent / "Textures/Palette.png").exists() or fait.get("palette") != teinte:
        subprocess.run([*base, "palette"], capture_output=True)      # une seule fois, avant les processus parallèles
        fait["palette"] = teinte
    en_cours = [subprocess.Popen([*base, *g, *options], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf-8", errors="replace") for g in _groupes(faire, concept)]
    vus = set()
    for p in en_cours:
        journal, _ = p.communicate(timeout=900)
        for l in journal.splitlines():
            if l.startswith("RESULTAT "):
                r = json.loads(l[9:])
                vus.add(r["id"])
                defauts += [f"{r['id']} {d}" for d in r["defauts"]]
                fait[r["id"]] = dict(cle="" if r["defauts"] else voulu[r["id"]], triangles=r["triangles"])
        if p.returncode:
            defauts += [l.strip() for l in journal.splitlines() if "Error" in l][-2:]
    ecrire(registre, fait)
    defauts += [f"{n} : rien produit" for n in faire if n not in vus]
    muet or dire(f"  {len(vus)} modèle(s) construits en {time.time() - t0:.0f} s, {len(defauts)} défaut(s)")
    if defauts:
        raise Refus("Modèles à corriger", defauts)
    return fait


def fiches(dossier):
    r = {}
    for f in sorted((dossier / "Fabrique/fiches").glob("*.json")):
        d = lire(f)
        if "niveaux" in d:
            r[d.get("id", f.stem)] = d["niveaux"]      # la fiche porte le nom de son bâtiment
    return r


def places(dossier):
    """{id: {niveau: [places]}} pour l'assemblage"""
    return {k: {n: q.get("places", []) for n, q in v.items()} for k, v in fiches(dossier).items() if k != "parking"}
