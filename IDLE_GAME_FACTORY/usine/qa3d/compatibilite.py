"""Agent 3. Comparaison des niveaux et des parcelles contiguës, en mètres.

Le pilote fournit les maillages déjà ramenés dans le repère du terrain.
Les angles positifs tournent autour de Z dans Blender. Un cas correspond à
un niveau hôte, un voisin et son niveau, deux angles et un côté du terrain.
Les boîtes couvrent le modèle entier (volume) ou le bâti seul (boite).
Un recouvrement de boîtes ne démontre pas une intersection des triangles.
"""
from itertools import product
from math import dist, isfinite
from pathlib import Path
import sys


# Même séparation entre bâti et décor que dans atelier/batir.py, controler().
sys.path.append(str(Path(__file__).resolve().parents[2] / "atelier"))
from themes import PLANTES

_DECOR = {*PLANTES, "drapeau"}
_SIDES = (("+X", 0, 1), ("-X", 0, -1), ("+Y", 1, 1), ("-Y", 1, -1))
_EPS = 1e-5


def _bounds(points):
    return tuple(tuple(op(axis) for axis in zip(*points)) for op in (min, max))


def _xyz(point):
    if len(point) != 3 or not all(isfinite(x) for x in point):
        raise ValueError("Coordonnées 3D finies requises.")
    return [round(x, 6) for x in point]


def _size(box):
    return _xyz([b - a for a, b in zip(*box)])


def _unity(box):
    if len(box) != 2:
        raise ValueError("Deux coins requis par enveloppe.")
    result = tuple(_xyz([x, z, y]) for x, y, z in box)
    if any(b < a for a, b in zip(*result)):
        raise ValueError("Bornes de fiche inversées.")
    return result


def _footprint(cfg):
    parcel = tuple(cfg["footprint"])
    if len(parcel) != 2 or not all(isfinite(x) and x > 0 for x in parcel):
        raise ValueError("Parcelle invalide.")
    return parcel


def _levels(table, name):
    numbered = {int(k): v for k, v in table.items()}
    if not numbered or len(numbered) != len(table) or sorted(numbered) != list(range(1, len(table)+1)):
        raise ValueError(f"{name} · niveaux consécutifs requis depuis le niveau 1.")
    return numbered


def _measure(objects, graph, unit):
    """Points extrêmes et pivots. Aucun recentrage sur le centre visuel."""
    all_points, structure, roots, pivots, parts = [], [], [], [], []
    for obj in objects:
        if obj.type != "MESH":
            continue
        ev = obj.evaluated_get(graph)
        mesh = ev.to_mesh()
        try:
            if not mesh.vertices:
                continue
            matrix = ev.matrix_world
            group = obj.name.split(".")[0]
            points = [tuple((matrix @ v.co) * unit) for v in mesh.vertices]
            all_points.extend(points)
            if group not in _DECOR:
                structure.extend(points)
                parts.append((obj.name, points))
            pivot = (obj.name, tuple(matrix.translation * unit))
            pivots.append(pivot)
            if group == "Structure":
                roots.append(pivot)
        finally:
            ev.to_mesh_clear()
    if not structure:
        raise ValueError("Niveau sans bâti mesurable.")
    # Sans objet Structure, le pivot le plus proche n'est qu'un indice.
    name, pivot = (max(roots, key=lambda p: dist(p[1], (0, 0, 0))) if roots else
                   min(pivots, key=lambda p: dist(p[1], (0, 0, 0))))
    return all_points, structure, parts, name, _xyz(pivot), bool(roots)


def _turn(point, steps):
    x, y, z = point
    return ((x, y, z), (-y, x, z), (-x, -y, z), (y, -x, z))[steps % 4]


def _rotations(parcel, full, body):
    for steps in range(4):
        def rotate(box):
            return _bounds([_turn(p, steps) for p in box]) if box else None
        yield steps, parcel[::-1] if steps % 2 else parcel, rotate(full), rotate(body)


def _overlap(a, b, offset, tol):
    """Recouvrement strict sur les trois axes, contact bord à bord exclu."""
    lo, hi = [], []
    for k in range(3):
        lo.append(max(a[0][k], b[0][k] + offset[k]))
        hi.append(min(a[1][k], b[1][k] + offset[k]))
        if hi[k] - lo[k] <= tol + _EPS:
            return None
    return lo, hi


def _neighbours(cfg):
    for name, spec in sorted(cfg["neighbours"].items()):
        parcel = _footprint(spec)
        levels = _levels(spec["niveaux"], name)
        for n, record in sorted(levels.items()):
            body = _unity(record["boite"]) if "boite" in record else None
            full = _unity(record["volume"]) if "volume" in record else body
            if full is None:
                raise ValueError(f"{name} N{n} · enveloppe absente.")
            yield name, n, list(_rotations(parcel, full, body))


def _placements(host, neighbours, tol):
    counts = dict(cases=0, overlaps=0, structural_overlaps=0, structural_cases=0)
    detail, worst, rank = {}, None, None
    for name, n, other in neighbours:
        row = detail.setdefault(name, dict(cases=0, overlaps=0, structural_overlaps=0))
        for (i, p, a, frame_a), (j, q, b, frame_b), (side, axis, sign) in product(host, other, _SIDES):
            # Les parcelles se touchent. Leur grand axe suit leur propre orientation.
            delta = [0., 0., 0.]
            delta[axis] = sign * (p[axis] + q[axis]) * .5
            counts["cases"] += 1
            row["cases"] += 1
            if frame_b:
                counts["structural_cases"] += 1
            envelope = _overlap(a, b, delta, tol)
            if not envelope:
                continue
            counts["overlaps"] += 1
            row["overlaps"] += 1
            solid = frame_b and _overlap(frame_a, frame_b, delta, tol)
            if solid:
                counts["structural_overlaps"] += 1
                row["structural_overlaps"] += 1
            box = solid or envelope
            # Retenir un seul témoin reproductible par niveau, en priorité le bâti.
            value = (bool(solid), box[1][axis] - box[0][axis])
            if rank is None or value > rank:
                rank = value
                center = [(x+y)*.5 for x, y in zip(*box)]
                worst = dict(neighbour=name, level=n, angle=i*90, neighbour_angle=j*90,
                             side=side, offset_m=_xyz(delta), structural=bool(solid),
                             width_m=round(value[1], 6), center_m=_xyz(_turn(center, -i)))
    return dict(**counts, by_neighbour=detail, witness=worst)


def audit(levels, cfg):
    """Lire les objets Blender et comparer les niveaux aux fiches du parc.

    cases compte les implantations, overlaps celles dont les enveloppes
    complètes se recouvrent au-delà de la tolérance. structural_cases compte
    les comparaisons disposant de deux boîtes de bâti, structural_overlaps
    le sous-ensemble des recouvrements confirmé entre ces deux boîtes.
    Les témoins utilisent les axes du terrain pour les décalages et le repère
    local du modèle pour les centres. Les mesures de chaque niveau figurent
    sous levels. Les écarts de dimensions sont consignés sous transitions.
    """
    import bpy
    parcel = _footprint(cfg)
    tol = float(cfg["tolerance"])
    if not isfinite(tol) or tol < 0:
        raise ValueError("Tolérance invalide.")
    records = _levels(cfg["niveaux"], cfg["name"])
    models = _levels(levels, cfg["name"])
    if models.keys() != records.keys():
        raise ValueError("Niveaux Blender et fiche non concordants.")
    neighbours = list(_neighbours(cfg))
    graph = bpy.context.evaluated_depsgraph_get()
    unit = bpy.context.scene.unit_settings.scale_length
    metrics = dict(levels={}, transitions=[], neighbours=len(cfg["neighbours"]),
                   cases=0, overlaps=0, structural_cases=0, structural_overlaps=0)
    issues = []
    previous = None
    for n, objects in sorted(models.items()):
        def issue(code, obj, title, pos, measure, action, severity="IMPORTANT", status="mesuré"):
            issues.append(dict(level=n, code=code, object=obj, problem=title, position=_xyz(pos),
                               measure=measure, severity=severity, status=status, correction=action))

        points, structure, parts, obj, pivot, explicit = _measure(objects, graph, unit)
        full, body = _bounds(points), _bounds(structure)
        record = records[n]
        if "volume" not in record and "boite" not in record:
            raise ValueError(f"N{n} · fiche sans enveloppe de référence.")
        current = dict(level=n, pivot=pivot, pivot_object=obj, structural_pivot=explicit,
                       size_m=_size(body), volume_m=list(map(_xyz, full)), body_m=list(map(_xyz, body)))
        metrics["levels"][str(n)] = current
        if previous:
            drift = dist(previous["pivot"], pivot)
            change = _xyz([x-y for x, y in zip(current["size_m"], previous["size_m"])])
            metrics["transitions"].append(dict(levels=[n-1, n], delta_size_m=change, drift_m=round(drift, 6)))
        else:
            drift = 0.
        previous = current
        error = dist(pivot, (0, 0, 0))
        if max(error, drift) > tol + _EPS:
            issue("T_ORIGIN", obj, "Origine d’implantation à contrôler", pivot,
                  f"Écart à l’origine {error:.3f} m · variation {drift:.3f} m",
                  "Vérifier le pivot prévu et le décalage entre collections avant tout déplacement.",
                  status="mesuré" if explicit else "à vérifier")
        # Un niveau peut grandir ou changer de silhouette. Sa fiche précise ses propres dimensions.
        for key, box, cloud in (("volume", full, points), ("boite", body, structure)):
            if key not in record:
                continue
            ref = _unity(record[key])
            diff, edge, axis = max((abs(box[e][k]-ref[e][k]), e, k) for e in range(2) for k in range(3))
            current[key+"_error_m"] = round(diff, 6)
            if diff > tol + _EPS:
                sample = min(cloud, key=lambda v: abs(v[axis]-box[edge][axis]))
                issue("T_"+key.upper(), cfg["name"], "Écart entre le modèle et la fiche", sample,
                      f"{key} sur {'XYZ'[axis]} · écart maximal {diff:.3f} m",
                      "Comparer l’export et la version Blender avant de régénérer la fiche.")
        margins = {s: round(parcel[k]*.5-sign*body[int(sign>0)][k], 6) for s, k, sign in _SIDES}
        current["body_margins_m"] = margins
        # Mêmes identifiants et extrémités que l'agent Collisions pour réunir les preuves.
        for axis in (0, 1):
            name, sample = max(((name, max(vertices, key=lambda p: abs(p[axis]))) for name, vertices in parts),
                               key=lambda pair: abs(pair[1][axis]))
            excess = abs(sample[axis]) - parcel[axis]*.5
            if excess > tol + _EPS:
                side = ("+" if sample[axis] > 0 else "-") + "XY"[axis]
                issue("EMPRISE_" + "XY"[axis], name, "Le bâti dépasse de sa parcelle", sample,
                      f"Dépassement maximal {side} de {excess*100:.2f} cm",
                      "Revoir le débord ou réserver le dégagement après accord.", "BLOQUANT")
        tests = _placements(list(_rotations(parcel, full, body)), neighbours, tol)
        current["placements"] = tests
        for key in ("cases", "overlaps", "structural_cases", "structural_overlaps"):
            metrics[key] += tests[key]
        w = tests["witness"]
        if w:
            # Le centre de deux boîtes peut être dans le vide. Cadrer le sommet voisin.
            target = min(structure if w["structural"] else points, key=lambda p: dist(p, w["center_m"]))
            w["nearest_vertex_m"] = _xyz(target)
            issue("T_NEIGHBOUR", cfg["name"], "Recouvrements possibles entre parcelles voisines",
                  target, f"{tests['overlaps']} / {tests['cases']} enveloppes, "
                  f"{tests['structural_overlaps']} du bâti · {w['neighbour']} N{w['level']} "
                  f"côté {w['side']} à {w['angle']}° et {w['neighbour_angle']}° · {w['width_m']:.3f} m · sommet proche",
                  "Confirmer le cas témoin sur les maillages avant de modifier un modèle.",
                  "IMPORTANT" if w["structural"] else "MINEUR", "à vérifier")
    return dict(metrics=metrics, issues=issues)
