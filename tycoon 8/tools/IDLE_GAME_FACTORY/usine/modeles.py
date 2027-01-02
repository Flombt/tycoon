"""Modèles 3D : construit dans Blender seulement ce qui a changé, en parallèle, et relit les fiches (places, employés, pièces mobiles)."""
import ast
import json
import os
import re
import shutil
import subprocess
import time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from atelier import themes
from . import parkings
from . import commun as parametres
from .commun import CACHE, USINE, Refus, dire, ecrire, empreinte, lire
from .qa3d.dossier import digest, signature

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
    for exe in (Path("/Applications/Blender.app/Contents/MacOS/Blender"), Path.home() / "Applications/Blender.app/Contents/MacOS/Blender"):
        if exe.is_file():
            v = next((re.fullmatch(r"(\d+)\.(\d+)", p.name) for p in (exe.parents[1] / "Resources").iterdir() if re.fullmatch(r"\d+\.\d+", p.name)), None)
            trouves.setdefault((int(v[1]), int(v[2])) if v else (0, 0), str(exe))
    if shutil.which("blender"):
        trouves.setdefault((0, 1), shutil.which("blender"))
    if not trouves:
        raise Refus("Blender introuvable", ["installer Blender 5.3 ou définir la variable BLENDER avec le chemin du programme Blender"])
    return trouves.get(BLENDER_ESSAYE) or trouves[max(trouves)]


def modeles_propres(dossier):
    """({gabarit du jeu: code dont il dépend}, code du décor commun, code qui agit sur tout le jeu).

    Retoucher un bâtiment ne doit refaire que lui : on suit les fonctions qu'il appelle dans son fichier.
    Une instruction libre du fichier (POSES.update…) peut toucher n'importe quel modèle, elle compte donc pour tous."""
    gabarits, communs, partout = {}, [], []
    racine = dossier / "Fabrique/modeles"
    textes, importes = {}, set()
    for f in sorted(racine.glob("*.py")):
        # batir.py charge les modules triés. Un ajout ou retrait peut modifier les inscriptions.
        partout.append(f.name)
        # Même décodage que le catalogue. La dépendance utilise exactement le texte analysé.
        try:
            textes[f.stem] = f.read_text(encoding="utf-8-sig")
            arbre = ast.parse(textes[f.stem], filename=str(f))
        except (OSError, UnicodeError, SyntaxError) as e:
            raise Refus("Module de modèle illisible", [f"{f.name} · {e}"]) from e
        corps = arbre.body
        # Un helper importé par un voisin peut être utilisé à travers un alias ou dans
        # une fonction. Les dépendances de fichier à fichier sont donc communes.
        for noeud in ast.walk(arbre):
            if isinstance(noeud, ast.Import):
                importes.update(x.name.split(".")[0] for x in noeud.names)
            elif isinstance(noeud, ast.ImportFrom) and noeud.module:
                importes.add(noeud.module.split(".")[0])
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
    for nom in sorted(importes & textes.keys()):
        partout.append(textes[nom])
    return gabarits, "\n".join(communs), "\n".join(partout)


def _cles(concept, dossier):
    gabarits, decor_propre, partout = modeles_propres(dossier)
    # Seul parking() charge ces deux modules Blender. Une extension qui les importe
    # directement sort de ce contrat et doit rétablir l'invalidation commune.
    prives = (ATELIER / "grand_parking.py", ATELIER / "parkings3d.py")
    propres = dossier / "Fabrique/modeles"
    commun = sorted(p for p in ATELIER.rglob("*")
                    if p.is_file() and "__pycache__" not in p.parts and p not in prives)
    if any(b"grand_parking" in b or b"parkings3d" in b
           for p in [*propres.rglob("*.py"), *(p for p in commun if p.suffix == ".py" and p.name != "batir.py")]
           for b in (p.read_bytes(),)):
        commun.extend(prives)
    source = signature([empreinte(*commun, USINE / "usine/parking.py"), partout])
    cle = lambda *v: signature([source, *v])[:16]
    decor, titre = concept["ambiance"], concept.get("enseigne", concept["titre"])
    utiles = lambda i: {k: v for k, v in i.items() if k not in ("prix", "attrait", "accroche", "metier")}
    # La projection des enseignes se fait dans batir, avant export de chaque installation.
    r = {i["id"]: cle(utiles(i), themes.teinte(concept, i), decor, titre, parametres.CAMERA, gabarits.get(i.get("decor3d"), ""))
         for i in concept["installations"]}
    r["communs"] = cle(decor_propre, decor, parametres.CAMERA, concept.get("evenement"), concept["theme"], sorted({(i.get("mode"), i.get("decor3d"), i.get("monture")) for i in concept["installations"]}, key=str))
    P = parkings.pour(concept)
    # l'ancien grand parking ne dépend que des couleurs ; un parking de la bibliothèque dépend aussi de son plan et de son style
    r["parking"] = (cle(decor, P.ref, P.taille, P.style, empreinte(*prives, USINE / "usine/parkings"))
                    if P.neuf else cle(decor, empreinte(prives[0])))
    metiers = [(i["id"], i["metier"]) for i in concept["installations"] if i.get("metier")]
    r["personnages"] = cle(decor, any(i.get("tenue") == "maillot" for i in concept["installations"]), *([metiers] if metiers else []))
    return r, cle(themes.retouches(decor))


def attendus(concept, dossier):
    """{modèle: empreinte de tout ce dont il dépend}"""
    return _cles(concept, dossier)[0]


def _sorties(concept, dossier, nom, triangles=None):
    """Empreintes des fichiers du modèle. Les communs et les personnages produisent un FBX par nom."""
    if nom is None:
        chemins = ["Assets/Jeu/Textures/Palette.png", "Assets/Jeu/Textures/Palette_Emission.png"]
    else:
        if not isinstance(triangles, dict) or not triangles:
            raise ValueError(f"{nom} · aucun FBX déclaré")
        if nom == "communs" and not {"escale", "navette"} <= triangles.keys():
            raise ValueError("communs · navette ou escale non déclarée")
        if nom not in ("communs", "personnages"):
            niveaux = parkings.pour(concept).noms if nom == "parking" else next(i["paliers"] for i in concept["installations"] if i["id"] == nom)
            if triangles.keys() != {str(n) for n in range(1, len(niveaux) + 1)}:
                raise ValueError(f"{nom} · {len(niveaux)} niveaux attendus, reçu {sorted(triangles)}")
        chemins = [f"Fabrique/Blender/{nom}.blend"]
        if nom != "communs":
            chemins.append(f"Fabrique/fiches/{nom}.json")
        for n in triangles:
            fbx = n if nom in ("communs", "personnages") else f"{nom}_{n}"
            if not re.fullmatch(r"[\w-]+", fbx):
                raise ValueError(f"{nom} · nom de FBX invalide · {fbx}")
            chemins.append(f"Assets/Jeu/Modeles/{fbx}.fbx")
    sorties = {}
    for chemin in chemins:
        fichier = dossier / chemin
        if not fichier.is_file() or not fichier.stat().st_size:
            raise ValueError(f"{chemin} absent ou vide")
        sorties[chemin] = digest(fichier)
    return sorties


def _valide(concept, dossier, nom, entree, cle):
    if not isinstance(entree, dict) or entree.get("cle") != cle or not entree.get("sorties"):
        return False
    try:
        return entree["sorties"] == _sorties(concept, dossier, nom, entree.get("triangles"))
    except (OSError, ValueError):
        return False


def formes_valides(concept, dossier, nom):
    """Les formes ne dispensent d'exporter que si la version sauvegardée est encore intacte."""
    entree = lire(dossier / "Fabrique/modeles.json", {}).get(nom)
    if not isinstance(entree, dict) or not _valide(concept, dossier, nom, entree, entree.get("cle")):
        return {}
    fiche = lire(dossier / f"Fabrique/fiches/{nom}.json", {})
    return fiche.get("formes", {})


def _etat(concept, dossier):
    voulu, palette = _cles(concept, dossier)
    # « palette » reste un identifiant valide pour une installation.
    cle = "_palette" if "palette" in voulu else "palette"
    registre = dossier / "Fabrique/modeles.json"
    fait = lire(registre, {})
    return registre, fait, voulu, cle, palette


def a_jour(concept, dossier):
    """Contrôle en lecture seule pour la reprise de la chaîne, y compris les deux textures."""
    _, fait, voulu, cle, palette = _etat(concept, dossier)
    return _valide(concept, dossier, None, fait.get(cle), palette) and all(
        _valide(concept, dossier, nom, fait.get(nom), valeur) for nom, valeur in voulu.items())


def _groupes(noms, concept):
    """répartit le travail : les gros d'abord, au moins chargé"""
    poids = {i["id"]: sum(q["places"] for q in i["paliers"]) + 40 for i in concept["installations"]} | {"parking": 260}
    G = [[0, []] for _ in range(min(EN_PARALLELE, len(noms)))]
    for n in sorted(noms, key=lambda n: -poids.get(n, 90)):
        g = min(G, key=lambda g: g[0])
        g[0] += poids.get(n, 90)
        g[1].append(n)
    return [g for _, g in G]


def _lancer(base, groupe, options=()):
    lot = ", ".join(groupe)
    try:
        p = subprocess.run([*base, *groupe, *options], timeout=900, stdout=subprocess.PIPE,
                           stderr=subprocess.STDOUT, text=True, encoding="utf-8", errors="replace")
    except subprocess.TimeoutExpired as e:
        raise Refus("Blender interrompu", [f"{lot} · délai de {e.timeout} s dépassé"]) from e
    except OSError as e:
        raise Refus("Blender inaccessible", [f"{lot} · {e}"]) from e
    if p.returncode:
        fin = p.stdout.strip().splitlines()[-8:]
        raise Refus("Échec de Blender", [f"{lot} · Blender a quitté avec le code {p.returncode}", *fin])
    return p.stdout


def _resultats(base, groupe, options):
    resultat = {}
    for ligne in _lancer(base, groupe, options).splitlines():
        if not ligne.startswith("RESULTAT "):
            continue
        try:
            r = json.loads(ligne[9:])
            if not isinstance(r, dict) or r.get("id") not in groupe or not isinstance(r.get("triangles"), dict) or not isinstance(r.get("defauts"), list):
                raise ValueError(f"résultat inattendu · {ligne[:160]}")
            if r["id"] in resultat:
                raise ValueError(f"{r['id']} · résultat en double")
            resultat[r["id"]] = r
        except ValueError as e:
            raise Refus("Sortie Blender invalide", [f"{', '.join(groupe)} · {e}"]) from e
    return resultat


def paralleles():
    """Permet de réduire la concurrence quand plusieurs projets tournent sur le poste."""
    import os
    valeur = os.environ.get("USINE_BLENDER_PARALLELE", str(EN_PARALLELE))
    if valeur not in ("1", "2", "3", "4"):
        raise Refus("Réglage Blender invalide", ["USINE_BLENDER_PARALLELE · entier de 1 à 4"])
    return int(valeur)


def construire(concept, dossier, noms=None, options=(), muet=False):
    """Reprise par contenu. Un contrôle seul ou un export partiel ne certifie jamais le modèle complet."""
    registre, fait, voulu, cle_palette, palette = _etat(concept, dossier)
    if noms is not None and set(noms) - voulu.keys():
        raise Refus("Modèle inconnu", sorted(set(noms) - voulu.keys()))
    faire = [n for n in voulu if (n in noms if noms is not None else not _valide(concept, dossier, n, fait.get(n), voulu[n]))]
    textures = not _valide(concept, dossier, None, fait.get(cle_palette), palette)
    if not faire and not textures:
        muet or dire(f"  modèles à jour ({len(voulu)})")
        return fait
    t0, defauts = time.time(), []
    CACHE.mkdir(parents=True, exist_ok=True)
    base = [blender(), "-b", "--factory-startup", "--python-exit-code", "1",
            "--python", str(ATELIER / "batir.py"), "--", dossier.as_posix()]
    if textures:     # une seule fois, même si les modèles sont déjà à jour
        _lancer(base, ["palette=1"])
        try:
            fait[cle_palette] = dict(cle=palette, sorties=_sorties(concept, dossier, None))
        except (OSError, ValueError) as e:
            raise Refus("Palette incomplète", [str(e)]) from e
    export = "sans-export" not in options
    complet = export and not any(o.startswith(("n=", "modele=", "taille=")) for o in options)
    vus = 0
    with ThreadPoolExecutor(max_workers=paralleles()) as pool:
        lots = [(g, pool.submit(_resultats, base, g, options)) for g in _groupes(faire, concept)]
        for groupe, futur in lots:
            if export:
                for nom in groupe:
                    fait.pop(nom, None)
            try:
                resultats = futur.result()
            except Refus as e:
                defauts.extend(e.defauts)
                continue
            for nom in groupe:
                if nom not in resultats:
                    defauts.append(f"{nom} · aucun résultat Blender")
                    continue
                r = resultats[nom]
                vus += 1
                defauts.extend(f"{nom} {d}" for d in r["defauts"])
                if not complet or r["defauts"]:
                    continue
                try:
                    sorties = _sorties(concept, dossier, nom, r["triangles"])
                    fait[nom] = dict(cle=voulu[nom], triangles=r["triangles"], sorties=sorties)
                except (OSError, ValueError) as e:
                    defauts.append(f"{nom} · {e}")
    if export:
        ecrire(registre, fait)
    muet or dire(f"  {vus} modèle(s) construits en {time.time() - t0:.0f} s, {len(defauts)} défaut(s)")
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
    return {k: {n: places_mobiles(q) for n, q in v.items()} for k, v in fiches(dossier).items() if k != "parking"}


def places_mobiles(niveau):
    """Un siège de manège est solidaire du plateau, y compris si son axe est décentré."""
    m = next((p for p in niveau.get("mobiles", ()) if p["sorte"] == "rotation"), None)
    if not m:
        return niveau.get("places", [])
    x, _, z = m["pivot"]
    return [dict(p, axisX=x, axisZ=z, turns=m["vitesse"]) if p.get("mode") == "manege" else p
            for p in niveau.get("places", [])]
