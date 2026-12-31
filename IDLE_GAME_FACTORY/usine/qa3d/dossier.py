"""Paramètres par bâtiment et identité exacte des entrées contrôlées."""
import hashlib
import json
import math
import re
from pathlib import Path

from .. import conception, parkings
from ..commun import lire, Refus


def digest(path):
    h = hashlib.sha256()
    with Path(path).open("rb") as f:
        for chunk in iter(lambda: f.read(1048576), b""):
            h.update(chunk)
    return h.hexdigest()


def signature(obj):
    return hashlib.sha256(json.dumps(obj, sort_keys=True, ensure_ascii=False, allow_nan=False).encode()).hexdigest()


def vue_initiale(carte, concept, yaw, niveaux=None, pitch=46):
    from ..carte import cadrage_depart
    return cadrage_depart(concept, carte, niveaux=niveaux, camera=(pitch, yaw))[2] * 864 / 486


def trajets(carte, nom, niveau):
    t = carte["terrains"][nom]
    def local(x, z):
        return [round(x-t["x"], 6), round(z-t["z"], 6), 0]
    def node(i):
        p = carte["noeuds"][i]
        return local(p["x"], p["z"])
    def xyz(a):
        if len(a) % 3:
            raise ValueError("Trajet Unity incomplet")
        return [[a[i], a[i+2], a[i+1]] for i in range(0, len(a), 3)]
    def dedup(pt):
        return [p for i,p in enumerate(pt) if not i or pt[i-1] != p]
    queue = local(*t["queue"][:2]) if t.get("queue") else node(t["door"])
    paths = {}
    for k, place in enumerate(niveau["places"], 1):
        a,b = xyz(place["access"]), xyz(place["leave"])
        ride = xyz(place["ride"])
        if not (a or ride) or not (b or ride):
            raise ValueError(f"Accès ou sortie absent · {nom} place {k}")
        paths[f"arrivée {k}"] = dedup([queue] + a + ride[:1])
        paths[f"sortie {k}"] = dedup(ride[-1:] + b + [node(t["leave"])])
    # Inclure toute voie traversant le terrain, même sans passage au guichet.
    for e in carte["aretes"]:
        a, b = node(e["a"]), node(e["b"])
        if all(min(a[i],b[i]) <= size/2 and max(a[i],b[i]) >= -size/2
               for i, size in enumerate((t["width"], t["depth"]))):
            paths[f"voie {e['a']}–{e['b']}"] = [a,b]
    return paths


def parametrer(jeu, nom):
    root = Path(jeu).resolve()
    f = root/"Fabrique"
    carte, concept = lire(f/"carte.json"), conception.ouverture(parkings.verser(lire(f/"concept.json"), f))
    batiments = {item["id"]: item for item in concept["installations"]}
    if nom not in batiments or not all(re.fullmatch(r"[a-zA-Z0-9_-]+", k) for k in batiments):
        raise ValueError("Identifiant de bâtiment absent ou invalide")
    def fiche(k):
        t = carte["terrains"][k]
        info = lire(f/"fiches"/(k+".json"))
        expected = {str(n+1) for n in range(len(batiments[k]["paliers"]))}
        if info["id"] != k or set(info["niveaux"]) != expected or not expected:
            raise ValueError(f"Niveaux manquants ou inattendus · {k}")
        return dict(footprint=[t["width"],t["depth"]], niveaux=info["niveaux"])
    def enveloppe(q):
        """Garder les fiches complètes pour le cadrage, seulement les volumes pour les contacts entre voisins."""
        return dict(q, niveaux={n:{c:v[c] for c in ("boite","volume") if c in v} for n, v in q["niveaux"].items()})
    obj = fiche(nom)
    source = f/"Blender"/(nom+".blend")
    opt = lire(f/"Parametres3D"/(nom+".json"), {})
    camera = opt.get("camera", [46, -11.5])
    voisins = {k:fiche(k) for k in batiments if k!=nom}
    ouverts = {k:(obj if k==nom else voisins[k])["niveaux"][str(i["ouvert"])]
               for k,i in batiments.items() if i.get("ouvert")}
    cfg = dict(name=nom, **obj, title=batiments[nom]["titre"], sha256=digest(source),
               camera=camera, camera_height=opt.get("camera_height", vue_initiale(carte,concept,camera[1],ouverts,camera[0])),
               origin=[0,0,0], ground=0, step=5, budget=70000, budget_lod1=32000,
               radius=.22, height=1.55, tolerance=.01, weld=.00001,
               neighbours={k:enveloppe(q) for k,q in voisins.items()}, levels={},
               exports={k:digest(root/"Assets/Jeu/Modeles"/f"{nom}_{k}.fbx") for k in obj["niveaux"]})
    for key in ("tolerance","radius","height","budget","budget_lod1","weld","camera_height"):
        val = opt.get(key,cfg[key])
        if not math.isfinite(val) or val <= 0:
            raise ValueError("Paramètre positif attendu · "+key)
        cfg[key] = val
    for k, v in obj["niveaux"].items():
        par = opt.get("levels",{}).get(k,{})
        cfg["levels"][k] = dict(paths=trajets(carte,nom,v),
                exceptions=par.get("exceptions",[]), pivots=par.get("pivots",{}),
                open_materials=par.get("open_materials",{}))
        if par.get("shoulder_probe"):
            cfg["levels"][k]["shoulder_probe"] = par["shoulder_probe"]
    cfg["tools"] = {p:signature(Path(__file__).with_name(p+".py").read_text(encoding="utf-8")) for p in
                    ("analyser","geometrie","collisions","compatibilite","vues","chef","dossier","declarer")}
    # Compatibilité et déclarations utilisent la même classification des végétaux.
    from atelier.themes import PLANTES
    cfg["tools"]["plantes"] = signature(sorted(PLANTES))
    cfg["stamp"] = signature(cfg)
    return cfg


VUES = {"jeu","avant","arriere","droite","gauche","dessus","echelle"}


def chemin(jeu, cfg):
    return Path(jeu)/"Fabrique/Qualite3D"/cfg["name"]/cfg["stamp"]


def examiner(out,cfg):
    """Recalculer le verdict à partir des entrées courantes et des preuves associées."""
    from .chef import fusionner
    def exiger(ok, note):
        if not ok:
            raise ValueError(f"{cfg['name']} · {note}")
    exiger(lire(out/"entree.json")==cfg and digest(out/"copie.blend")==cfg["sha256"],
           "Copie périmée ou paramètres modifiés")
    m, v = lire(out/"mesures.json"), lire(out/"vues.json")
    keys = set(cfg["levels"])
    exiger(keys==set(m["levels"])==set(v["views"]) and m["stamp"]==cfg["stamp"], "Niveaux incomplets")
    brutes, fichiers = [], {}
    for k in sorted(keys,key=int):
        for agent in ("geometrie","collisions"):
            name=f"{agent}-{k}.json"
            data=lire(out/name)
            fichiers[name]=digest(out/name)
            if agent=="geometrie":
                objets = data["metrics"]["evaluated"]["objects"]
                exiger(bool(objets), "Maillage absent")
                exiger(set(data["metrics"]["origins"]) == set(objets), "Relevé des origines incomplet")
            else:
                metrics=data["metrics"]
                exiger(metrics["paths"]==len(cfg["levels"][k]["paths"]) and metrics["objects"]>0
                       and metrics["frames"]==[f["frame"] for f in data["frames"]] and data["frames"],
                       "Parcours ou images incomplets")
            brutes.extend(dict(r,level=int(k),agent=agent) for r in data["issues"])
    comp=lire(out/"compatibilite.json")
    fichiers["compatibilite.json"]=digest(out/"compatibilite.json")
    attendu=len(keys)*64*sum(len(z["niveaux"]) for z in cfg["neighbours"].values())
    exiger(comp["metrics"]["cases"]==m["cases"]==attendu, "Voisinages incomplets")
    exiger_voisins(comp["metrics"], cfg)
    brutes.extend(dict(r,agent="compatibilite") for r in comp["issues"])
    exiger(m["issues"]==[dict(r,id=f"P{n:03}") for n,r in enumerate(brutes,1)], "Mesures divergentes")
    exiger(set(v["zooms"])=={r["id"] for r in m["issues"]}, "Localisations manquantes")
    par_n = {}
    lignes = [dict(r,image=v["zooms"][r["id"]]) for r in m["issues"]]
    for k, views in v["views"].items():
        exiger(set(views)==VUES and len(set(views.values()))==7, "Vues manquantes")
        zooms={r["image"] for r in lignes if str(r["level"])==k}
        par_n[k]=zooms|set(views.values())
        for img in par_n[k]:
            exiger(re.fullmatch(rf"images/n{k}-[a-z0-9-]+[.]png",img), "Chemin image invalide")
            p=out/img
            with p.open("rb") as stream:
                exiger(stream.read(8)==b"\x89PNG\r\n\x1a\n" and p.stat().st_size>64,"Image invalide")
            fichiers[img]=digest(p)
    stamp=signature([m,v,fichiers])
    avis=lire(out/"vision.json") if (out/"vision.json").exists() else None
    if avis is not None:
        exiger(avis["stamp"]==stamp,"Relecture périmée. Mesures ou images modifiées.")
        exiger_lecture(cfg["name"], avis["levels"])
        for r in avis["issues"]:
            exiger(r["image"] in par_n[str(r["level"])], "Image hors niveau")
    # Un risque hypothétique peut être clos par une contre-mesure positive
    # sur la même version. Conserver l'observation initiale et sa gravité.
    clos = []
    if (out/"contre-mesures.json").is_file():
        suivi = lire(out/"contre-mesures.json")
        exiger(suivi["stamp"] == stamp, "Contre-mesures périmées")
        exiger_justifications(cfg["name"], suivi["points"])
        par_id = {r["id"]:r for r in lignes}
        for ident, preuve in suivi["points"].items():
            r = par_id[ident]
            exiger(r["status"]=="à vérifier" and r["severity"]!="BLOQUANT" and
                   r["code"] in {"G_SEAM","G_OPEN","T_NEIGHBOUR","APPUI","MARGE","PIEDS","EPAULE"},
                   "Une contre-mesure ne peut écarter un défaut établi")
            exiger(all(isinstance(preuve.get(k),str) and preuve[k].strip()
                       for k in ("methode","resultat","justification")), "Preuve de contrôle incomplète")
            exiger(preuve["image"] in par_n[str(r["level"])], "Image hors niveau")
            exiger(not any(v.get("related_id")==ident for v in (avis or {}).get("issues",[])),
                   "Présence d’un désaccord visuel à résoudre")
            clos.append(dict(r,controle=preuve))
        lignes=[r for r in lignes if r["id"] not in suivi["points"]]
    bilan=fusionner(lignes,avis,sorted(map(int,keys)))
    bilan["closed"]=clos
    bilan.update(stamp=stamp,source=cfg["sha256"],version=cfg["stamp"])
    return bilan, par_n, stamp


def exiger_lecture(nom, niveaux):
    """« vu » engage : les sept vues ouvertes, et une note propre à ce niveau."""
    notes = []
    for k, q in niveaux.items():
        if not isinstance(q, dict) or q.get("status") != "vu":
            continue
        vues = q.get("vues")
        if not isinstance(vues, list) or set(map(str, vues)) != VUES:
            raise ValueError(f"{nom} N{k} · « vues » doit citer les sept vues ouvertes : {', '.join(sorted(VUES))}")
        notes.append(str(q.get("note", "")).strip().casefold())
    if len(notes) != len(set(notes)):
        raise ValueError(f"{nom} · la même note sert à deux niveaux : écrire ce qui se voit sur chacun")


def exiger_justifications(nom, points):
    """Un texte produit en série par un script ne prouve pas que les gros plans ont été ouverts."""
    dits = [re.sub(r"[\W\d_]+", " ", str(p.get("justification", "")).casefold()).strip() for p in points.values() if isinstance(p, dict)]
    if dits and max(map(dits.count, dits)) > 5:
        raise ValueError(f"{nom} · une même justification ferme plus de cinq alertes : ouvrir les gros plans, ou corriger la cause")


def exiger_voisins(metrics, cfg):
    """Un total juste ne suffit pas lorsqu'un voisin a été compté deux fois."""
    attendus = {nom: 64 * len(v["niveaux"]) for nom, v in cfg["neighbours"].items()}
    if set(metrics["levels"]) != set(cfg["levels"]):
        raise ValueError(f"{cfg['name']} · niveaux de voisinage incomplets")
    for k, niveau in metrics["levels"].items():
        p = niveau["placements"]
        effectifs = {nom: v["cases"] for nom, v in p["by_neighbour"].items()}
        if effectifs != attendus or p["cases"] != sum(attendus.values()):
            raise ValueError(f"{cfg['name']} N{k} · voisin manquant ou nombre de rotations incorrect")


def exiger_declarations(jeu, noms):
    """Un avis ancien peut être intact alors que ses règles de déclaration ont changé."""
    from .declarer import perimees
    noms = list(noms)
    if not all(re.fullmatch(r"[a-zA-Z0-9_-]+", nom) for nom in noms):
        raise ValueError("Identifiant de bâtiment invalide")
    vieux = perimees(jeu, noms)
    if vieux:
        raise Refus("Déclarations 3D à refaire avec les règles actuelles",
                    [f'python -B -m usine.qa3d declarer "{jeu}" {",".join(vieux)}'])


def exiger_validation(jeu, concept):
    """Contrôle avant l'entrée en production, y compris lors de la reprise du cache."""
    exiger_declarations(jeu, (item["id"] for item in concept["installations"]))
    erreurs=[]
    for item in concept["installations"]:
        nom=item["id"]
        try:
            cfg=parametrer(jeu,nom)
            out=chemin(jeu,cfg)
            if not (out/"chef.json").is_file():
                erreurs.append(f"{nom} · audit absent ou périmé")
                continue
            bilan,_,_=examiner(out,cfg)
            if bilan!=lire(out/"chef.json") or bilan["verdict"]!="VALIDÉ":
                erreurs.append(f"{nom} · {bilan['verdict']} ou avis non finalisé · {out}")
        except (OSError,ValueError,TypeError,KeyError) as e:
            erreurs.append(f"{nom} · preuves invalides · {e}")
    if erreurs:
        raise Refus("Contrôle 3D requis avant intégration",
                    [f'python -B -m usine.qa3d declarer "{jeu}" tous, jusqu\'à zéro point signalé',
                     f'python -B -m usine.qa3d analyser "{jeu}" tous',
                     "Faire relire les images, compléter vision.json puis lancer conclure.", *erreurs])
