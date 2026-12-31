"""Prépare Fabrique/Parametres3D/<bâtiment>.json à partir des mesures, une raison par entrée.

Le contrôle 3D ne sait pas qu'un pied de table est posé sur un plancher ou qu'un poteau entre dans une poutre :
il demande de déclarer ces assemblages. Le faire à la main pour soixante niveaux prenait des heures, donc personne
ne le faisait. Ce module déclare seulement les cas dont la mesure prouve qu'ils sont des assemblages. Le reste
reste refusé et se corrige dans le modèle ou se justifie à la main. Il ne change ni les seuils ni le verdict,
et la relecture des images reste due pour chaque niveau.

Sont déclarés :
- « walkable » : une pièce basse (une marche de 0,25 m, ou 0,40 m si un trajet passe dessus) ou le tablier d'une passerelle. Le contrôle des pieds reste actif ;
- « seat » : un siège de 1,15 m au plus : seul le dernier pas du visiteur qui s'y assied, 80 cm au plus, est retiré du trajet ;
- « ground » : un ancrage de 1 à 25 cm sous le terrain ;
- « open_materials » : une nappe mince, dont toutes les faces regardent du même côté ;
- « joint » : deux pièces fixes qui s'emboîtent, quand la zone commune est mince (35 cm au plus dans une direction,
  ou 60 % de la plus petite des deux pièces), ou quand rien ne s'enfonce de plus de 12 cm dans l'autre pièce, et qu'aucun visiteur ne passe dedans.
Jamais déclarés : une plante qui traverse le bâti, une pièce mobile, une pièce cachée dans une autre, un passage bloqué, une sortie de parcelle."""
import json
import hashlib
from pathlib import Path

from atelier.themes import PLANTES

from ..commun import ecrire, lire

SIEGES = ("Assise", "transat", "banc", "chaise", "table_ronde")
BAS, HAUT_SIEGE, PAS_SIEGE, ANCRAGE, MINCE, PART, FOND, JEU = .4, 1.15, .8, .25, .35, .6, .12, .002
GABARIT, TAILLE = .22, 1.55
MARCHE = .25      # au-dessus, une pièce basse frôlée par un trajet est un obstacle ; il faut marcher dessus pour qu'elle soit un sol


def _nom(objet):
    return objet.split(".")[0]


def _etendue(b):
    return [b[1][k] - b[0][k] for k in range(3)]


def _loin(boite, trajets, foulees_haut):
    """aucun trajet ne traverse la zone de jonction, à hauteur de visiteur"""
    (x0, y0, z0), (x1, y1, z1) = boite
    for chemin in trajets.values():
        for a, b in zip(chemin, chemin[1:] or chemin):
            pas = max(1, int(max(abs(b[0] - a[0]), abs(b[1] - a[1])) / .08))
            for k in range(pas + 1):
                x, y, z = (a[i] + (b[i] - a[i]) * k / pas for i in range(3))
                if z1 > max(z, foulees_haut) + .02 and z0 < z + TAILLE and max(x0 - x, x - x1, 0) ** 2 + max(y0 - y, y - y1, 0) ** 2 < GABARIT ** 2:
                    return False
    return True


def _foule(boite, trajets):
    """l'axe d'un trajet passe au-dessus de la pièce, il ne fait pas que la frôler"""
    (x0, y0, _), (x1, y1, _) = boite
    for chemin in trajets.values():
        for a, b in zip(chemin, chemin[1:] or chemin):
            pas = max(1, int(max(abs(b[0] - a[0]), abs(b[1] - a[1])) / .08))
            if any(x0 < a[0] + (b[0] - a[0]) * k / pas < x1 and y0 < a[1] + (b[1] - a[1]) * k / pas < y1 for k in range(pas + 1)):
                return True
    return False


def version():
    """empreinte des règles : une déclaration faite avec d'autres règles est à refaire"""
    return hashlib.sha256(Path(__file__).read_text(encoding="utf-8").encode()).hexdigest()[:16]


def perimees(jeu, noms):
    """bâtiments dont les déclarations viennent d'une version antérieure des règles"""
    return [n for n in noms if lire(Path(jeu) / "Fabrique/Parametres3D" / (n + ".json"), {}).get("regles", version()) != version()]


def niveau(collisions, trajets):
    """(exceptions, refus) d'un niveau, à partir de collisions-N.json et des trajets du dossier"""
    image = collisions["frames"][0]
    bornes, contacts = image["bounds"], {tuple(sorted(c["objects"])): c for c in image["contacts"]}
    exceptions, refus, sols, assis = [], [], {}, set()
    for p in collisions["issues"]:
        if p["code"] != "PASSAGE":
            continue
        objet = p["object"].split(" / ")[0]
        haut = bornes[objet][1][2]
        if objet not in sols and not objet.startswith("Mobile") and (haut <= MARCHE or haut <= BAS and _foule(bornes[objet], trajets) or _nom(objet) == "Tablier"):
            sols[objet] = haut
            exceptions.append(dict(kind="walkable", object=objet, max_top=round(haut + JEU, 4),
                                   reason=f"Surface foulée par les visiteurs, haute de {100 * haut:.0f} cm. Le contrôle des pieds reste actif."))
        elif objet not in sols and _nom(objet) in SIEGES and haut <= HAUT_SIEGE and not any(e.get("object") == objet for e in exceptions):
            exceptions.append(dict(kind="seat", object=objet, max_top=round(haut + JEU, 4), reach=PAS_SIEGE,
                                   reason="Le visiteur s'assied ici. Seul son dernier pas est retiré, le reste du trajet est mesuré."))
            assis.add(objet)
    plancher = max([h for h in sols.values() if h <= BAS], default=0)
    # Les visiteurs sont mesurés contre chaque pièce qui n'est ni un sol ni un siège : si l'une des deux gêne, la jonction attend.
    gene = {p["object"].split(" / ")[0] for p in collisions["issues"] if p["code"] == "PASSAGE"} - set(sols) - assis
    libres = set(sols) | assis
    for p in collisions["issues"]:
        code, objet = p["code"], p["object"]
        if code == "SOL":
            fond = -bornes[objet][0][2]
            if fond <= ANCRAGE and not objet.startswith("Mobile"):
                exceptions.append(dict(kind="ground", object=objet, max_depth=round(fond + JEU, 4),
                                       reason=f"Pied ancré de {100 * fond:.1f} cm dans le terrain, sans vide visible sous la pièce."))
            else:
                refus.append(f"{objet} : {100 * fond:.0f} cm sous le terrain")
        elif code == "PASSAGE" and objet.split(" / ")[0] not in sols and objet.split(" / ")[0] not in assis:
            refus.append(f"{objet} : {p['measure']}")
        elif code == "TRAVERSEE":
            a, b = objet.split(" / ")
            c = contacts.get(tuple(sorted((a, b))))
            if not c or c["kind"] != "traversée" or a.startswith("Mobile") or b.startswith("Mobile"):
                refus.append(f"{objet} : pièce mobile ou contact incertain")
                continue
            if any(_nom(q) in PLANTES and _nom(r) not in (*PLANTES, "Sol", "jardiniere") for q, r in ((a, b), (b, a))):
                refus.append(f"{objet} : plante au travers du bâti")
                continue
            zone, petite = _etendue(c["box"]), min((_etendue(bornes[a]), _etendue(bornes[b])), key=lambda e: e[0] * e[1] * e[2])
            fin = min(zone)
            rapport = min(z / max(.001, q) for z, q in zip(zone, petite))
            pose = "Sol" in (_nom(a), _nom(b)) and c["box"][1][2] <= BAS + JEU      # planté ou posé dans l'épaisseur du plancher
            if fin > MINCE and rapport > PART and not pose and not 0 < (c.get("depth_m") or 9) <= FOND:
                refus.append(f"{objet} : emboîtement épais de {100 * fin:.0f} cm")
            elif {a, b} & gene or {a, b} <= libres and not _loin(c["box"], trajets, plancher):
                refus.append(f"{objet} : jonction dans le passage des visiteurs")
            else:
                dessus = a if a in sols else b if b in sols else None
                autre = b if dessus == a else a
                raison = (f"{autre} est posé sur {dessus}, emboîtement de {100 * zone[2]:.1f} cm en hauteur."
                          if dessus else f"Assemblage fixe de {_nom(a)} et {_nom(b)}, épaisseur commune de {100 * fin:.1f} cm, hors des trajets.")
                exceptions.append(dict(kind="joint", objects=[a, b], box=[[round(v - JEU, 4) for v in c["box"][0]], [round(v + JEU, 4) for v in c["box"][1]]], reason=raison))
    return exceptions, refus


def ouvertures(geometrie):
    """{objet: matières} des nappes minces : toile, feuille, lettre, tache au sol. Un objet qui garde un volume percé n'y entre pas."""
    sortie = {}
    for objet, mesure in geometrie["metrics"]["evaluated"]["objects"].items():
        coques = [c for c in mesure["shells"] if c["boundary"]]
        if coques and all(c.get("sheet") for c in coques):
            sortie[objet] = sorted({m for c in coques for m in c["materials"]})
    return sortie


def coutures(remarques, geometries, images):
    """Contre-mesures des sommets confondus entre deux pièces distinctes : sans face superposée ni couture sur une même pièce,
    deux coins qui se touchent ne se voient pas. {identifiant: preuve}, seulement quand la mesure le montre."""
    points = {}
    for r in remarques:
        if r["code"] != "G_SEAM" or r["status"] != "à vérifier":
            continue
        g = geometries[str(r["level"])]
        plans = [c for c in g["metrics"]["evaluated"]["coplanar"] if r["object"] in json.dumps(c, ensure_ascii=False) and not c.get("interface")
                 and not (c.get("two_sided") and not c.get("same_direction"))]      # l'endroit et l'envers d'une même feuille : une seule face est dessinée à la fois
        autres = [i for i in g["issues"] if i["object"] == r["object"] and i["code"] in ("G_DOUBLE", "G_DUP_FACE", "G_OVERLAP", "G_EDGE", "G_DEGEN", "G_INVERTED")]
        vues = images.get(str(r["level"])) or []
        if plans or autres or not vues:
            continue
        points[r["id"]] = dict(methode="Recherche des faces superposées, des arêtes communes et des sommets doublés de cet objet dans geometrie-%s.json." % r["level"],
                               resultat=f"{r['measure']}. Aucune face superposée, aucune arête partagée par plus de deux faces, aucun doublon sur une même pièce.",
                               justification="Deux pièces séparées se touchent par un coin. Sans plan commun, rien ne scintille, et chaque pièce garde son volume.", image=vues[0])
    return points


def declarer(jeu, nom, mesures, cfg):
    """écrit les déclarations du bâtiment et renvoie les refus par niveau. mesures : dossier contenant collisions-N.json"""
    chemin = Path(jeu) / "Fabrique/Parametres3D" / (nom + ".json")
    p = lire(chemin, {})
    refus = {}
    for n in cfg["levels"]:
        exceptions, refus[n] = niveau(lire(Path(mesures) / f"collisions-{n}.json"), cfg["levels"][n]["paths"])
        q = p.setdefault("levels", {}).setdefault(n, {})
        # une entrée écrite à la main (« manuel ») est toujours conservée
        q["exceptions"] = [e for e in q.get("exceptions", []) if e.get("manuel")] + exceptions
        # Les nappes déclarées d'office sont refaites à chaque mesure ; une déclaration écrite à la main reste.
        libres = {o: m for o, m in q.get("open_materials", {}).items() if o not in q.get("nappes", [])}
        trouvees = {o: m for o, m in ouvertures(lire(Path(mesures) / f"geometrie-{n}.json")).items() if o not in libres}
        q["nappes"], q["open_materials"] = sorted(trouvees), {**trouvees, **libres}
    p["regles"] = version()
    ecrire(chemin, p)
    return refus
