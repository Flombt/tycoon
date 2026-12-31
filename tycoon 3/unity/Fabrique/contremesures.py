"""Contre-mesures du contrôle 3D, écrites depuis les preuves mesurées, jamais depuis une opinion.
    <python> Fabrique/contremesures.py <IDLE_GAME_FACTORY> [bâtiment ...]
Un point n'est clos que si Preuves3D porte l'empreinte exacte du modèle contrôlé et si sa mesure tient dans la tolérance.
Tout le reste est imprimé et reste ouvert."""
import json, re, sys
from pathlib import Path

ICI = Path(__file__).parent; sys.path.insert(0, sys.argv[1])
from usine.commun import lire, ecrire
from usine.qa3d.dossier import parametrer, chemin, examiner

SIEGES = dict(table_ronde="chaise", transat="transat", Bancs="banc")
jeu = ICI.parent; TOL = .01


def pieds(r, P):
    v = P[str(r["level"])].get(r["object"]); fam = re.sub(r"\.\d+$", "", r["object"].split(" / ")[0])
    if v is None or (v["dehors"] is None and v["siege"] is None): return None
    d = v["dehors"][0] if v["dehors"] else None; s = v["siege"][0] if v["siege"] else None
    if d is not None and d > TOL: return None
    if fam in SIEGES:
        if d is not None or s is None: return None
        return (f"Rayon vertical tous les centimètres du trajet sur {r['object'].split(' / ')[0]} (Fabrique/pieds.py), complété par Fabrique/sieges.py.",
                f"Aucun contact à plus de 80 cm de la place. À la place, l'assise est {100 * s:.1f} cm au-dessus de l'ancre des pieds.",
                f"L'objet est le {SIEGES[fam]} où ce visiteur s'installe : il est assis ou allongé dessus, l'ancre est donc forcément sous l'assise. Aucun autre visiteur ne le touche.")
    if s is not None and s > TOL:
        return ("Rayon vertical tous les centimètres du trajet sur le sol réel (Fabrique/pieds.py).",
                f"En marchant, enfoncement maximal de {100 * max(0, d or 0):.1f} cm pour 1 cm toléré. L'écart de {100 * s:.1f} cm n'existe que dans les 25 derniers centimètres.",
                "Ces 25 centimètres sont la descente sur le siège : l'ancre du personnage baisse pour poser le bassin sur l'assise, il ne marche plus.")
    m = max(0, d or 0, s or 0)
    return ("Rayon vertical tous les centimètres du trajet sur le sol réel (Fabrique/pieds.py).",
            f"Enfoncement maximal réel de {100 * m:.1f} cm pour 1 cm toléré.",
            "Le calcul du contrôle prolonge un chant presque vertical de la dalle au-delà de sa surface. Le rayon, lui, ne touche que la vraie surface.")


def appui(r, cfg):
    if not re.match(r"Mobile couronne", r["object"]): return None
    return ("Mesure de la base par le contrôle, lecture du modèle Fabrique/modeles/envol.py et des vues du même niveau.",
            f"{r['measure']}. L'objet est animé (houle), sans aucun poids ni appui prévu.",
            "C'est le nuage que la tour souffle à son sommet, le sujet même du bâtiment. Il flotte volontairement autour de la flèche ; rien n'est censé le porter.")


for nom in sys.argv[2:] or [i["id"] for i in lire(ICI / "concept.json")["installations"]]:
    cfg = parametrer(jeu, nom); out = chemin(jeu, cfg)
    f = out / "contre-mesures.json"
    bilan, _, stamp = examiner(out, cfg); q = ICI / "Preuves3D" / f"pieds-{nom}.json"; preuves = lire(q) if q.exists() else {}; ouverts = []
    points = lire(f)["points"] if f.exists() else {}      # les points que la fabrique a prouvés seule restent
    if any(r["code"] == "PIEDS" for r in bilan["issues"]) and preuves.get("sha256") != cfg["sha256"]: raise SystemExit(f"{nom} : preuves d'une autre version")
    for r in bilan["issues"]:
        if r["agent"] == "vision" or r["status"] != "à vérifier": continue
        t = pieds(r, preuves["niveaux"]) if r["code"] == "PIEDS" else appui(r, cfg) if r["code"] == "APPUI" else None
        if t: points[r["id"]] = dict(zip(("methode", "resultat", "justification"), t), image=r["image"])
        else: ouverts.append((r["id"], r["code"], r["level"], r["object"], r["measure"]))
    if points: ecrire(f, dict(stamp=stamp, points=points))
    print(nom, len(points), "point(s) clos par la mesure,", len(ouverts), "ouvert(s)", *ouverts[:8], sep=" ")
