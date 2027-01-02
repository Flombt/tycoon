"""Agent Géométrie, Blender 5.3. Analyse en mémoire, sans sauvegarde ou modification.

audit(objects, config) travaille sur le niveau explicitement fourni.
Les tolérances, pivots, coordonnées et résultats sont exprimés en mètres.
Les indices de face et de sommet de l'annexe partent de zéro.
"""
from collections import defaultdict
from math import fsum
import bpy
import bmesh
from mathutils import Vector
from mathutils.kdtree import KDTree


def _xyz(p):
    return [round(x, 7) for x in p]


def _mean(points):
    return sum(points, Vector()) / len(points)


def _overlap(first, second, normal):
    """Découpage de Sutherland-Hodgman des triangles coplanaires dans leur plan."""
    def side(a, b, p):
        return (b - a).cross(p - a).dot(normal)

    poly = list(second)
    for a, b in zip(first, first[1:] + first[:1]):
        if not poly:
            return 0., None
        before, poly = poly, []
        prev = before[-1]
        d = side(a, b, prev)
        for point in before:
            k = side(a, b, point)
            if (k >= 0) != (d >= 0):
                poly.append(prev.lerp(point, d / (d - k)))
            if k >= 0:
                poly.append(point)
            prev, d = point, k
    if len(poly) < 3:
        return 0., None
    area = abs(fsum(side(poly[0], a, b) for a, b in zip(poly[1:], poly[2:]))) * .5
    return area, _mean(poly)


def _surface(name, mesh, matrix, config, report):
    eps = float(config.get("weld", 1e-5))
    vertices = [matrix @ v.co for v in mesh.vertices]
    bm = bmesh.new()
    try:
        bm.from_mesh(mesh)
        bm.transform(matrix)
        # Chaque composante liée par ses arêtes est examinée séparément.
        shells, by_face, islands = [], {}, defaultdict(set)
        todo = set(bm.faces)
        for seed in bm.faces:
            if seed not in todo:
                continue
            todo.remove(seed)
            faces = [seed]
            for f in faces:
                for edge in f.edges:
                    for adjacent in edge.link_faces:
                        if adjacent in todo:
                            todo.remove(adjacent)
                            faces.append(adjacent)
            corners = {v.index for f in faces for v in f.verts}
            center = _mean([vertices[i] for i in sorted(corners)])
            edges = {e for f in faces for e in f.edges}
            boundary = sorted(e.index for e in edges if e.is_boundary)
            closed = all(e.is_manifold for e in edges)
            winding = all(e.is_contiguous for e in edges if e.is_manifold)
            index = len(shells)
            for f in faces:
                by_face[f.index] = index
            for v in corners:
                islands[v].add(index)
            shells.append(dict(faces=sorted(f.index for f in faces), center=_xyz(center),
                               closed=closed, coherent=winding, boundary=boundary,
                               materials=sorted({mesh.materials[f.material_index].name
                                                 for f in faces if f.material_index < len(mesh.materials)
                                                 and mesh.materials[f.material_index]})))
        isolated = [v.index for v in bm.verts if not v.link_edges]
        wires = [e.index for e in bm.edges if e.is_wire]
        multiple = [e.index for e in bm.edges if len(e.link_faces) > 2]
        flipped = [e.index for e in bm.edges if e.is_manifold and not e.is_contiguous]
        for code, ids, label, sev, suggestion in (
            ("G_WIRE", wires, "Arêtes sans face", "MINEUR", "Vérifier la fonction avant tout retrait."),
            ("G_EDGE", multiple, "Arêtes partagées par plus de deux faces", "IMPORTANT", "Vérifier les raccords avant toute séparation."),
            ("G_WINDING", flipped, "Orientation incohérente de faces voisines", "IMPORTANT", "Recalculer les normales de la pièce après vérification de sa fermeture.")):
            if ids:
                bm.edges.ensure_lookup_table()
                report(code, name, label, _mean([v.co for v in bm.edges[ids[0]].verts]),
                       f"{len(ids)} arête(s)", sev, suggestion)
    finally:
        bm.free()

    if isolated:
        report("G_ISOLATED", name, "Sommets isolés", vertices[isolated[0]], f"{len(isolated)} sommet(s)",
               "MINEUR", "Vérifier leur rôle avant de proposer un retrait.")
    tree = KDTree(len(vertices))
    for k, point in enumerate(vertices):
        tree.insert(point, k)
    tree.balance()
    doubles, seams = [], []
    for k, point in enumerate(vertices):
        proches = [(i, d) for _, i, d in tree.find_range(point, eps) if i < k]
        if not proches:
            continue
        i, distance = min(proches, key=lambda a: (not bool(islands[a[0]] & islands[k]), a[1], a[0]))
        distinct = bool(islands[i] and islands[k] and not islands[i] & islands[k])
        (seams if distinct else doubles).append(dict(vertices=[i, k], distance=distance, position=_xyz(point)))
    if doubles:
        report("G_DOUBLE", name, "Sommets confondus sur une même pièce", doubles[0]["position"],
               f"{len(doubles)} position(s) à ≤ {eps * 1000:g} mm", "IMPORTANT",
               "Vérifier les coutures et les matériaux avant une fusion locale.")
    if seams:
        report("G_SEAM", name, "Sommets coïncidents entre pièces distinctes", seams[0]["position"],
               f"{len(seams)} sommets supplémentaires dans une tolérance de {eps * 1000:g} mm", "MINEUR",
               "Conserver les séparations de pièces et vérifier les coutures avant toute fusion.", "à vérifier")

    mesh.calc_loop_triangles()
    volumes = [0.] * len(shells)
    normales = [[] for _ in shells]
    areas = [0.] * len(mesh.polygons)
    tris, filtered = [], [0] * len(mesh.polygons)
    for t in mesh.loop_triangles:
        fi = t.polygon_index
        shell_index = by_face[fi]
        ref = Vector(shells[shell_index]["center"])
        a, b, c = (vertices[i] for i in t.vertices)
        n = (b - a).cross(c - a)
        areas[fi] += n.length * .5
        # Même filtre que fusion.maille dans atelier/batir.py avant le LOD0 du parc.
        if n.length > 1e-7 and not (max(a.z, b.z, c.z) < .012 and n.z < 0):
            filtered[fi] += 1
        volumes[shell_index] += (a - ref).dot(n) / 6.
        if n.length > eps ** 2:
            tris.append((name, fi, shell_index, n.normalized(), (a, b, c)))
            normales[shell_index].append(n)
    # Une transformation miroir est signalée par le contrôle d'échelle.
    sign = -1 if matrix.to_3x3().determinant() < 0 else 1
    inverted, flat, open_faces, expected = [], [], [], []
    allowed = set(config.get("open_materials", {}).get(name, []))
    for i, shell in enumerate(shells):
        v = volumes[i] * sign
        if shell["closed"] and shell["coherent"]:
            shell["volume_m3"] = v
            if len(shell["faces"]) == 2:
                # Deux polygones dos à dos ne forment pas un solide. Le volume
                # signé résiduel d'une palme ne prouve pas une inversion.
                shell["two_sided"] = True
            elif v < -eps ** 3:
                inverted.append(i)
            elif abs(v) <= eps ** 3:
                flat.append(i)
        elif shell["boundary"]:
            # Nappe mince : toutes les faces regardent du même côté. Un volume percé n'en est jamais une,
            # même s'il ne lui manque qu'une face : ses flancs sont alors d'équerre avec le fond.
            moyenne = sum(normales[i], Vector())
            shell["sheet"] = moyenne.length > eps ** 2 and all(
                n.normalized().dot(moyenne.normalized()) > .02 for n in normales[i]
                if n.length > 1e-3 * sum(m.length for m in normales[i]))
            known = shell["materials"] and set(shell["materials"]) <= allowed
            (expected if known else open_faces).append(i)
    for code, group, title, action in (
        ("G_INVERTED", inverted, "Composante fermée orientée vers l’intérieur", "Vérifier les cavités avant de retourner les normales."),
        ("G_VOLUME", flat, "Volume fermé presque nul", "Vérifier la superposition des parois.")):
        if group:
            report(code, name, title, shells[group[0]]["center"],
                   f"{len(group)} volume(s) · premier volume signé {volumes[group[0]] * sign:.7g} m³",
                   "IMPORTANT", action)
    if open_faces:
        edges = sum(len(shells[i]["boundary"]) for i in open_faces)
        report("G_OPEN", name, "Bords libres sur des surfaces ouvertes", shells[open_faces[0]]["center"],
               f"{edges} arêtes sur {len(open_faces)} pièce(s)", "MINEUR",
               "Confirmer la fonction de surface mince ou proposer une fermeture si le volume doit être plein.", "à vérifier")
    degenerate = [i for i, a in enumerate(areas) if a <= eps ** 2]
    if degenerate:
        face = mesh.polygons[degenerate[0]]
        report("G_DEGEN", name, "Faces d’aire négligeable", matrix @ face.center,
               f"{len(degenerate)} face(s) ≤ {eps ** 2:.3g} m²", "IMPORTANT", "Contrôler la construction de ces faces.")
    mat_names = [m.name if m else None for m in mesh.materials]
    faces_mat = [mat_names[p.material_index] if p.material_index < len(mat_names) else None for p in mesh.polygons]
    data = dict(vertices=len(vertices), polygons=len(mesh.polygons), triangles=len(mesh.loop_triangles),
                face_materials=faces_mat, lod0_kept=filtered, lod0_estimate=sum(filtered),
                closed=sum(s["closed"] for s in shells), inverted=inverted, flat=flat, shells=shells,
                boundary_edges=sum(len(s["boundary"]) for s in shells), expected_open=expected,
                isolated=isolated, duplicates=doubles, seams=seams, loose_edges=wires,
                nonmanifold_edges=multiple, inconsistent_edges=flipped, degenerate=degenerate)
    return data, tris, areas


def _coplanar(data, triangles, areas, eps, report):
    if not triangles:
        return []
    # Une intersection BVH seule peut ignorer les triangles exactement coplanaires.
    # Balayage sur l'axe le plus étendu, puis découpe plane sur les candidats.
    bounds = [(tuple(map(min, zip(*t[-1]))), tuple(map(max, zip(*t[-1])))) for t in triangles]
    x = max(range(3), key=lambda k: max(b[1][k] for b in bounds) - min(b[0][k] for b in bounds))
    y, z = (x + 1) % 3, (x + 2) % 3

    def candidates():
        active = []
        for j in sorted(range(len(bounds)), key=lambda k: bounds[k][0][x]):
            lo, hi = bounds[j]
            active = [i for i in active if bounds[i][1][x] >= lo[x] - eps]
            for i in active:
                a, b = bounds[i]
                if (b[y] >= lo[y] - eps and hi[y] >= a[y] - eps and
                        b[z] >= lo[z] - eps and hi[z] >= a[z] - eps):
                    yield i, j
            active.append(j)

    pairs = {}
    for i, j in candidates():
        a, b = triangles[i], triangles[j]
        if a[:2] == b[:2] or abs(a[3].dot(b[3])) < .999999:
            continue
        if any(abs(a[3].dot(p - a[-1][0])) > eps for p in b[-1]):
            continue
        if any(abs(b[3].dot(p - b[-1][0])) > eps for p in a[-1]):
            continue
        area, pos = _overlap(a[-1], b[-1], a[3])
        if area <= max(1e-10, eps ** 2, min(areas[a[:2]], areas[b[:2]]) * 1e-6):
            continue
        key = tuple(sorted((a[:2], b[:2])))
        if key not in pairs:
            closed = all(data[x[0]]["shells"][x[2]]["closed"] and
                         data[x[0]]["shells"][x[2]]["coherent"] for x in (a, b))
            interface = a[3].dot(b[3]) < 0 and closed and (a[0], a[2]) != (b[0], b[2])
            pairs[key] = dict(faces=list(key), area_m2=0., position=_xyz(pos), interface=interface,
                              same_direction=a[3].dot(b[3]) >= 0)
        pairs[key]["area_m2"] += area
    groups = defaultdict(list)
    for key in sorted(pairs):
        row = pairs[key]
        row["full"] = all(abs(row["area_m2"] - areas[k]) <= max(eps ** 2, areas[k] * 1e-5) for k in key)
        row["excluded_lod0"] = any(not data[name]["lod0_kept"][fi] for name, fi in key)
        # Les feuilles bicolores et les fanions ont chacun un recto et un verso
        # de même contour. Garder la preuve séparée des surfaces de même sens.
        row["two_sided"] = (not row["same_direction"] and key[0][0] == key[1][0] and
            any(s.get("two_sided") and set(s["faces"]) == {fi for _,fi in key}
                for s in data[key[0][0]]["shells"]))
        if not row["interface"] and not row["excluded_lod0"] and not row["two_sided"]:
            mats = [data[name]["face_materials"][fi] for name, fi in key]
            row["materials"] = mats
            groups[tuple(sorted({k[0] for k in key})), row["full"]].append(row)
    for (names, full), rows in groups.items():
        area = sum(r["area_m2"] for r in rows)
        contrast = [r for r in rows if len(set(r["materials"])) > 1]
        contrast_area = sum(r["area_m2"] for r in contrast)
        detail = (f" · {len(contrast)} entre matériaux distincts ({contrast_area * 1e4:.4g} cm²)"
                  if contrast else " · même matériau")
        report("G_DUP_FACE" if full else "G_OVERLAP", " / ".join(names),
               "Faces géométriquement doublées" if full else "Recouvrement coplanaire partiel",
               (contrast or rows)[0]["position"], f"{len(rows)} paire(s) · cumul {area * 1e4:.4g} cm²" + detail,
               "IMPORTANT" if contrast or full else "MINEUR",
               "Vérifier la visibilité et le risque de scintillement avant toute modification des faces.")
    return [pairs[k] for k in sorted(pairs)]


def audit(objects, config):
    """Analyser les maillages fournis sur l'image courante. Aucun changement de scène."""
    meshes = sorted((o for o in objects if o.type == "MESH"), key=lambda o: o.name)
    if not meshes:
        raise ValueError("Aucun maillage dans la sélection.")
    if config.get("weld", 1e-5) <= 0 or config.get("budget", 70000) <= 0:
        raise ValueError("Seuil de fusion et budget positifs requis.")
    deps = bpy.context.evaluated_depsgraph_get()
    unit = bpy.context.scene.unit_settings.scale_length
    issues, states = {}, {}

    def report(code, name, problem, position, measure, severity, correction, status="mesuré"):
        key = name, code
        if key not in issues:
            issues[key] = dict(code=code, object=name, problem=problem,
                               severity=severity, correction=correction, status=status, stages=[])
        issues[key].update(position=_xyz(position), measure=measure)
        issues[key]["stages"].append(stage)

    for stage in ("source", "evaluated"):
        data, triangles, areas = {}, [], {}
        for original in meshes:
            target = original if stage == "source" else original.evaluated_get(deps)
            matrix = target.matrix_world.copy()
            for i in range(3):
                matrix[i] *= unit
            if stage == "source":
                scale = original.scale
                if any(abs(v - 1) > 1e-5 for v in scale):
                    report("G_SCALE", original.name, "Échelle locale non appliquée", matrix.translation,
                           " × ".join(f"{n:.6g}" for n in scale), "IMPORTANT",
                           "Appliquer l’échelle sur copie en préservant la géométrie monde.")
                reference = config.get("pivots", {}).get(original.name, config.get("origin"))
                if reference is not None:
                    error = (matrix.translation - Vector(reference)).length
                    if error > config.get("tolerance", .01):
                        report("G_ORIGIN", original.name, "Origine décalée du pivot spécifié", matrix.translation,
                               f"Écart de {error:.5g} m", "IMPORTANT",
                               "Confirmer le pivot prévu avant toute modification de l’origine.")
            try:
                mesh = target.data if stage == "source" else target.to_mesh()
                result, tris, surface = _surface(original.name, mesh, matrix, config, report)
                data[original.name] = result
                triangles.extend(tris)
                areas.update({(original.name, i): a for i, a in enumerate(surface)})
            finally:
                if stage != "source":
                    target.to_mesh_clear()
        pairs = _coplanar(data, triangles, areas, config.get("coplanar_epsilon", 1e-6), report)
        states[stage] = dict(objects=data, coplanar=pairs, interfaces=sum(x["interface"] for x in pairs),
                             **{k: sum(d[k] for d in data.values()) for k in
                               ("vertices", "triangles", "polygons", "boundary_edges", "closed", "lod0_estimate")})
    budget = int(config.get("budget", 70000))
    count = states["evaluated"]["triangles"]
    if count > budget:
        report("G_BUDGET", "Bâtiment", "Budget de triangles dépassé", config.get("origin") or [0, 0, 0],
               f"{count} triangles pour {budget} autorisés", "BLOQUANT",
               "Proposer une réduction ciblée des détails et demander validation.")
    return dict(issues=list(issues.values()), metrics=states, budget=budget,
                limits="Orientation absolue sur volumes fermés cohérents. Les interfaces de deux volumes fermés aux normales opposées sont répertoriées à part. La visibilité des surfaces coplanaires n’est pas évaluée.")
