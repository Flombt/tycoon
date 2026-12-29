"""Vérifie une trace de navigation en mètres dans le plan XY, Z vers le haut."""
import argparse
from bisect import bisect_right
from dataclasses import dataclass
from itertools import combinations
import json
from math import cos, hypot, isfinite, pi, radians, sin
from pathlib import Path
import sys


MODES = {"bateau", "quai", "obstacle", "pare-battage"}
SONDES = ("proue", "poupe", "babord", "tribord")
SEUILS = {"eau_m": .04, "flottaison_m": .12, "sous_quille_m": .25, "pont_m": 0.}
EPS = 1e-10
BUDGET_INTERVALLES = 32768


def nombre(x, nom):
    if type(x) not in (int, float) or not isfinite(x):
        raise ValueError(f"{nom} doit être un nombre fini")
    return float(x)


def vecteur(valeurs, n, nom):
    if not isinstance(valeurs, (list, tuple)) or len(valeurs) != n:
        raise ValueError(f"{nom} doit contenir {n} coordonnées")
    return tuple(nombre(x, nom) for x in valeurs)


def nommer(x):
    if not isinstance(x, str) or not x.strip() or x != x.strip():
        raise ValueError("Identifiant vide ou mal formé")
    return x


def rotation(a, b):
    return (b - a + pi) % (2 * pi) - pi


def interpole(a, b, u):
    return a + (b - a) * u


def arrondir(position):
    return [round(float(x), 6) for x in position]


def dot2(a, b):
    return a[0] * b[0] + a[1] * b[1]


@dataclass(frozen=True)
class Pose:
    xyz: tuple
    lacet: float

    def vers(self, autre, u):
        return Pose(tuple(interpole(a, b, u) for a, b in zip(self.xyz, autre.xyz)),
                    self.lacet + u * rotation(self.lacet, autre.lacet))

    def axes(self):
        c, s = cos(self.lacet), sin(self.lacet)
        return (c, s), (-s, c)


@dataclass(frozen=True)
class Objet:
    nom: str
    mode: str
    demi: tuple
    z: tuple
    temps: tuple
    poses: tuple
    sondes: tuple

    def pose(self, t):
        if len(self.poses) == 1:
            return self.poses[0]
        if t == self.temps[-1]:
            return self.poses[-1]
        i = bisect_right(self.temps, t) - 1
        return self.poses[i].vers(self.poses[i + 1], (t - self.temps[i]) / (self.temps[i + 1] - self.temps[i]))


def lire_objet(d):
    nom = nommer(d["id"])
    mode = d["type"]
    demi = vecteur(d["demi_xy"], 2, nom)
    z = vecteur(d["z_local"], 2, nom)
    if mode not in MODES or min(demi) <= 0 or z[0] >= z[1]:
        raise ValueError(f"Enveloppe ou type invalide · {nom}")
    temps = tuple(nombre(p["t"], "Temps en secondes") for p in d["poses"])
    if not temps or (mode == "bateau" and len(temps) < 2):
        raise ValueError(f"Trajectoire manquante ou trop courte · {nom}")
    if mode == "pare-battage" and len(temps) != 1:
        raise ValueError(f"Le pare-battage doit être fixe · {nom}")
    if any(b <= a for a, b in zip(temps, temps[1:])):
        raise ValueError(f"Les temps doivent être strictement croissants · {nom}")
    poses = tuple(Pose(vecteur(p["xyz"], 3, nom), radians(nombre(p["cap"], "Cap en degrés") % 360.))
                  for p in d["poses"])
    if any(abs(abs(rotation(a.lacet, b.lacet)) - pi) < EPS for a, b in zip(poses, poses[1:])):
        raise ValueError(f"Demi-tour ambigu entre deux captures · {nom} · Ajouter une pose intermédiaire")
    noms_sondes = d.get("sondes_requises", SONDES)
    if not isinstance(noms_sondes, (list, tuple)):
        raise ValueError(f"Les sondes requises doivent être listées · {nom}")
    sondes = tuple(nommer(s) for s in noms_sondes) if mode == "bateau" else ()
    if len(set(sondes)) != len(sondes) or (mode == "bateau" and not sondes):
        raise ValueError(f"Inventaire des sondes invalide · {nom}")
    return Objet(nom, mode, demi, z, temps, poses, sondes)


def _rayon(demi, axes, axe):
    return sum(h * abs(dot2(u, axe)) for h, u in zip(demi, axes))


@dataclass(frozen=True)
class Amortisseur:
    temps: tuple
    maximum: float


def _amortisseurs(rows, corps, horizon):
    regles = {}
    for d in rows:
        a, b = corps[d["bateau"]], corps[d["pare_battage"]]
        t0, t1 = vecteur(d["t"], 2, "Intervalle de contact")
        bas, haut = (vecteur(pt, 2, "Zone de contact") for pt in d["zone_xy"])
        limite = nombre(d["recouvrement_max_m"], "Profondeur de contact")
        pair = tuple(sorted((a.nom, b.nom)))
        if (a.mode != "bateau" or b.mode != "pare-battage" or pair in regles or
                not horizon[0] <= t0 < t1 <= horizon[1] or limite < 0 or any(l >= h for l, h in zip(bas, haut))):
            raise ValueError(f"Exception d'accostage invalide · {a.nom} / {b.nom}")
        pose = b.poses[0]
        for k, axe in enumerate(((1, 0), (0, 1))):
            r = _rayon(b.demi, pose.axes(), axe)
            if pose.xyz[k] - r < bas[k] - EPS or pose.xyz[k] + r > haut[k] + EPS:
                raise ValueError(f"Pare-battage hors de la zone permise · {b.nom}")
        regles[pair] = Amortisseur((t0, t1), limite)
    return regles


def _milieu(a, b):
    return tuple((x + y) * .5 for x, y in zip(a, b))


def _projection(a, b, pa, pb):
    """(axe horizontal ou None pour Z, distance signée, somme des rayons)."""
    axes_a, axes_b = pa.axes(), pb.axes()
    relatif = tuple(y - x for x, y in zip(pa.xyz, pb.xyz))
    for axe in axes_a + axes_b:
        yield axe, dot2(relatif, axe), _rayon(a.demi, axes_a, axe) + _rayon(b.demi, axes_b, axe)
    hauteur = (b.z[1] - b.z[0] + a.z[1] - a.z[0]) * .5
    yield None, relatif[2] + (sum(b.z) - sum(a.z)) * .5, hauteur


def _distance_axes(a, b, pa, pb):
    return [r - abs(d) for _, d, r in _projection(a, b, pa, pb)]


def _chevauchement(a, b, pa, pb, horiz, vert):
    axes = _distance_axes(a, b, pa, pb)
    return min(axes[:4]) > horiz + EPS and axes[4] > vert + EPS


def _translation(a, b, p, q, horiz, vert):
    """Fenêtre exacte des intersections significatives à cap constant."""
    lo, hi = 0., 1.
    for (axe, d, r), (_, fin, _) in zip(_projection(a, b, p[0], q[0]), _projection(a, b, p[1], q[1])):
        marge = r - (vert if axe is None else horiz) - EPS
        if marge <= 0:
            return None
        e = fin - d
        if abs(e) <= EPS:
            if abs(d) >= marge:
                return None
            continue
        x, y = sorted(((-marge - d) / e, (marge - d) / e))
        lo, hi = max(lo, x), min(hi, y)
        if hi <= lo:
            return None
    return (lo + hi) * .5


def _angle_controle(a, b, p, q, t0, t1, horiz, vert, resolution, metrics):
    """Encadre le déplacement des sommets et certifie la séparation par sous-intervalle."""
    pas = [(t0, t1, p, q)]
    doute = None
    debit = BUDGET_INTERVALLES
    while pas:
        debut, fin, (ap, aq), (bp, bq) = pas.pop()
        if debit == 0:
            return doute or (debut, fin), None
        debit -= 1
        metrics["intervalles_tournants"] += 1
        am, bm = ap.vers(aq, .5), bp.vers(bq, .5)
        milieu = (debut + fin) * .5
        if _chevauchement(a, b, am, bm, horiz, vert):
            return doute, (milieu, am, bm, debut, fin)
        delta = tuple((w - x) - (y - z) for w, x, y, z in zip(bq.xyz, bp.xyz, aq.xyz, ap.xyz))
        angle_a = abs(rotation(ap.lacet, aq.lacet))
        angle_b = abs(rotation(bp.lacet, bq.lacet))
        ecart_rot = (hypot(*a.demi) * angle_a + hypot(*b.demi) * angle_b) * .5
        if any(r - abs(d) + (.5 * abs(delta[2]) if axe is None else .5 * abs(dot2(delta, axe)) + ecart_rot)
               <= (vert if axe is None else horiz) + EPS for axe, d, r in _projection(a, b, am, bm)):
            continue
        if fin - debut <= resolution or milieu in (debut, fin):
            for t, pa, pb in ((debut, ap, bp), (fin, aq, bq)):
                if _chevauchement(a, b, pa, pb, horiz, vert):
                    return doute, (t, pa, pb, debut, fin)
            doute = doute or (debut, fin)
            continue
        pas.append((milieu, fin, (am, aq), (bm, bq)))
        pas.append((debut, milieu, (ap, am), (bp, bm)))
    return doute, None


def _collision(a, b, t0, t1, rule, tol, resolution, metrics):
    couples = tuple(sorted({t0, t1, *a.temps, *b.temps, *(rule.temps if rule else ())}))
    doutes = None
    for debut, fin in zip(couples, couples[1:]):
        if not t0 <= debut < fin <= t1:
            continue
        p, q = (a.pose(debut), a.pose(fin)), (b.pose(debut), b.pose(fin))
        autorisee = rule and rule.temps[0] <= debut < fin <= rule.temps[1]
        horiz = rule.maximum if autorisee else tol
        metrics["intervalles"] += 1
        if autorisee:
            metrics["intervalles_amortisseurs"] += 1
        if all(abs(rotation(poses[0].lacet, poses[1].lacet)) <= EPS for poses in (p, q)):
            u = _translation(a, b, p, q, horiz, tol)
            if u is not None:
                return doutes, (interpole(debut, fin, u), p[0].vers(p[1], u), q[0].vers(q[1], u), debut, fin)
        else:
            doute, hit = _angle_controle(a, b, p, q, debut, fin, horiz, tol, resolution, metrics)
            doutes = doutes or doute
            if hit:
                return doutes, hit
    return doutes, None


def _point_contact(a, b, pa, pb):
    """Point de la partie commune, obtenu en découpant un rectangle par l'autre."""
    ua, va = pa.axes()
    hx, hy = a.demi
    poly = [(pa.xyz[0] + sx * hx * ua[0] + sy * hy * va[0],
             pa.xyz[1] + sx * hx * ua[1] + sy * hy * va[1])
            for sx, sy in ((1, 1), (-1, 1), (-1, -1), (1, -1))]
    for axe, bord in zip(pb.axes(), b.demi):
        for signe in (-1, 1):
            if not poly:
                break
            def distance(p):
                return signe * dot2(p, axe) - signe * dot2(pb.xyz, axe) - bord
            precedent = poly[-1]
            d0 = distance(precedent)
            garde = []
            for point in poly:
                d1 = distance(point)
                if (d0 <= 0) != (d1 <= 0):
                    u = d0 / (d0 - d1)
                    garde.append(tuple(interpole(x, y, u) for x, y in zip(precedent, point)))
                if d1 <= 0:
                    garde.append(point)
                precedent, d0 = point, d1
            poly = garde
    xy = [sum(v) / len(v) for v in zip(*poly)] if poly else _milieu(pa.xyz, pb.xyz)[:2]
    bas = max(pa.xyz[2] + a.z[0], pb.xyz[2] + b.z[0])
    haut = min(pa.xyz[2] + a.z[1], pb.xyz[2] + b.z[1])
    return (*xy, (bas + haut) * .5)


def _note(code, objets, t, position, probleme, mesure, gravite, correction, statut="mesuré"):
    return dict(code=code, object=" / ".join(objets), objects=list(objets), temps_s=round(t, 6),
                position=arrondir(position), problem=probleme, measure=mesure, severity=gravite,
                correction=correction, status=statut)


def _surfaces(sondes, corps, seuils, tol, metrics):
    temps_mesures = {b.nom: set() for b in corps.values() if b.mode == "bateau"}
    relevés = {}
    for grille in sondes:
        id_bateau, nom = grille["bateau"], nommer(grille["nom"])
        t = nombre(grille["t"], "Temps en secondes")
        cle = (nom, t)
        b = corps[id_bateau]
        if (b.mode != "bateau" or not b.temps[0] <= t <= b.temps[-1] or cle in temps_mesures[id_bateau]):
            raise ValueError(f"Sonde en dehors de la trace ou dupliquée · {id_bateau} / {nom} · {t:g} s")
        temps_mesures[id_bateau].add(cle)
        xy = vecteur(grille["xy"], 2, "Emplacement de la sonde")
        pose = b.pose(t)
        decalage = tuple(a - p for a, p in zip(xy, pose.xyz))
        if any(abs(dot2(decalage, axe)) > demi + tol + EPS for axe, demi in zip(pose.axes(), b.demi)):
            raise ValueError(f"Sonde hors de la coque · {id_bateau} / {nom} · {t:g} s")
        eau, dessin, ligne, quille, pont, fond = (
            nombre(grille[c], c) for c in ("eau_physique", "eau_visuelle", "flottaison", "quille", "pont", "fond"))
        if not quille <= ligne <= pont:
            raise ValueError(f"Cotes de coque incompatibles · {id_bateau} / {nom} · {t:g} s")
        metrics["sondes"] += 1
        def constater(code, écart, seuil, z, texte, action, important="IMPORTANT"):
            dépassement = écart - seuil
            if dépassement <= EPS:
                return
            k = (code, id_bateau, nom)
            n = _note(code, (id_bateau,), t, (*xy, z), texte, dict(sonde=nom, écart_m=round(écart, 6),
                      seuil_m=round(seuil, 6)), important, action)
            if k not in relevés:
                relevés[k] = (dépassement, n, 1, t)
            else:
                perte, ancien, compte, premier = relevés[k]
                relevés[k] = (max(dépassement, perte), n if dépassement > perte else ancien, compte + 1, min(premier, t))

        constater("ECART_EAU", abs(dessin - eau), seuils["eau_m"], dessin,
                   "Surface visible et surface physique décalées",
                   "Comparer les origines, paramètres, horloges et calculs de houle du rendu et de la physique.")
        constater("FLOTTAISON", abs(ligne - dessin), seuils["flottaison_m"], ligne,
                   "Coque trop haute au-dessus de l’eau" if ligne > dessin else "Coque trop enfoncée",
                   "Vérifier le tirant d’eau, les appuis sur la houle et la pose du bateau.")
        constater("PONT_SUBMERGE", max(eau, dessin) - pont, seuils["pont_m"], pont,
                   "Crête de vague au-dessus du pont",
                   "Rejouer au même instant avec le profil de houle prévu pour cette zone.")
        if fond > quille + tol:
            constater("TALONNAGE", fond - quille, tol, quille, "Fond au-dessus de la quille",
                       "Vérifier la bathymétrie et le tirant d’eau au creux de la houle.", "BLOQUANT")
        else:
            constater("DEGAGEMENT_QUILLE", fond - quille, -seuils["sous_quille_m"], quille,
                       "Marge sous la quille insuffisante",
                       "Vérifier l’accès au poste à la houle et à la marée défavorables.")

    issues = []
    for _, n, compte, premier in relevés.values():
        n["measure"]["échantillons"] = compte
        n["measure"]["premier_s"] = round(premier, 6)
        issues.append(n)
    for id_bateau, presentes in temps_mesures.items():
        b = corps[id_bateau]
        requises = {(nom, t) for t in b.temps for nom in b.sondes}
        absentes = sorted(requises - presentes, key=lambda x: (x[1], x[0]))
        if absentes:
            nom, t = absentes[0]
            issues.append(_note("SONDES_MANQUANTES", (id_bateau,), t, b.pose(t).xyz,
                                "Couverture des sondes incomplète",
                                dict(sonde=nom, mesures_manquantes=len(absentes), mesures_attendues=len(requises)),
                                "IMPORTANT", "Exporter les hauteurs au même instant et aux mêmes points.",
                                "incomplet"))
        metrics["sondes_attendues"] += len(requises)
    return issues


def audit(config):
    if config["unites"] != "m-s":
        raise ValueError("Le repère attendu est en mètres et secondes, Z vertical")
    tol = nombre(config.get("tolerance_m", .01), "Tolérance")
    resolution = nombre(config.get("resolution_s", .002), "Résolution des intervalles")
    if tol < 0 or resolution <= 0:
        raise ValueError("Tolérance négative ou résolution non positive")
    opts = config.get("seuils", {})
    if not isinstance(opts, dict) or set(opts) - SEUILS.keys():
        raise ValueError("Clé de seuil inconnue")
    seuils = {k: nombre(opts.get(k, v), k) for k, v in SEUILS.items()}
    if min(seuils.values()) < 0:
        raise ValueError("Les seuils sont positifs ou nuls")
    objets = [lire_objet(o) for o in config["objets"]]
    corps = {o.nom: o for o in objets}
    if len(corps) != len(objets) or not any(o.mode == "bateau" for o in objets):
        raise ValueError("Les objets doivent avoir des noms distincts et inclure au moins un bateau")
    horizons = {(o.temps[0], o.temps[-1]) for o in objets if len(o.temps) > 1}
    if len(horizons) != 1:
        raise ValueError("Toutes les traces mobiles doivent couvrir la même période")
    t0, t1 = next(iter(horizons))
    règles = _amortisseurs(config.get("amortisseurs", []), corps, (t0, t1))
    metrics = dict(bateaux=sum(o.mode == "bateau" for o in objets), paires=0, intervalles=0,
                   intervalles_tournants=0, intervalles_amortisseurs=0, sondes=0, sondes_attendues=0,
                   période_s=[t0, t1], tolerance_m=tol, resolution_s=resolution, seuils=seuils)
    issues = []
    for a, b in combinations(objets, 2):
        if a.mode != "bateau" and b.mode != "bateau":
            continue
        metrics["paires"] += 1
        noms = (a.nom, b.nom)
        doute, collision = _collision(a, b, t0, t1, règles.get(tuple(sorted(noms))), tol, resolution, metrics)
        if collision:
            t, pa, pb, début, fin = collision
            ecarts = _distance_axes(a, b, pa, pb)
            issues.append(_note("COLLISION_NAVIGATION", noms, t, _point_contact(a,b,pa,pb),
                               "Recouvrement des enveloppes de navigation",
                               dict(recouvrement_xy_m=round(min(ecarts[:4]), 6), recouvrement_z_m=round(ecarts[4], 6),
                                    intervalle_s=[round(début, 6), round(fin, 6)]),
                               "BLOQUANT", "Rejouer au temps indiqué et comparer les coques et appuis réels."))
        elif doute:
            debut, fin = doute
            t = (debut + fin) * .5
            issues.append(_note("NAVIGATION_A_VERIFIER", noms, t, _milieu(a.pose(t).xyz, b.pose(t).xyz),
                               "Séparation indéterminée dans le virage",
                               dict(intervalle_s=[round(debut, 6), round(fin, 6)]), "IMPORTANT",
                               "Exporter une pose intermédiaire ou affiner la résolution.", "incomplet"))
    issues.extend(_surfaces(config.get("sondes", []), corps, seuils, tol, metrics))
    issues.sort(key=lambda i: (i["temps_s"], i["code"], i["object"]))
    for n, issue in enumerate(issues, 1):
        issue["id"] = f"NAV-{n:03}"
    statut = "INCOMPLET" if any(i["status"] == "incomplet" for i in issues) else "À CORRIGER" if issues else "CONFORME"
    return dict(statut=statut, issues=issues, metrics=metrics)


def main():
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("trace", type=Path)
    parser.add_argument("--sortie", type=Path, help="Fichier JSON neuf pour le rapport")
    args = parser.parse_args()
    try:
        résultat = audit(json.loads(args.trace.read_text(encoding="utf-8-sig")))
        texte = json.dumps(résultat, ensure_ascii=False, allow_nan=False, indent=2)
        if args.sortie:
            with args.sortie.open("x", encoding="utf-8") as flux:
                flux.write(texte + "\n")
            print(f"{résultat['statut']} · {len(résultat['issues'])} signalements · {args.sortie}")
        else:
            print(texte)
        return {"CONFORME": 0, "À CORRIGER": 1, "INCOMPLET": 2}[résultat["statut"]]
    except (OSError, ValueError, TypeError, KeyError) as exc:
        print(f"Contrôle de navigation incomplet · {exc}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
