"""Agent Collisions. Lecture seule, géométrie évaluée en coordonnées monde Blender (m).
La configuration utilise XYZ, Z vertical. Les exceptions sont bornées et consignées.
"""
from collections import defaultdict
from itertools import combinations
from math import hypot
from pathlib import Path
import sys
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.append(str(Path(__file__).resolve().parents[2] / "atelier"))
from themes import PLANTES

EPS = 1.e-5


def _xyz(p):
    return [round(float(c), 6) for c in p]


def _bounds(points):
    return tuple(Vector([op(v[i] for v in points) for i in range(3)]) for op in (min, max))


def _near(box, other, margin):
    return all(box[0][i] <= other[1][i] + margin and other[0][i] <= box[1][i] + margin
               for i in range(3))


def _closed_parts(vertices, triangles):
    """Séparer les coques par arêtes, même si plusieurs volumes sont dans un objet."""
    adj = defaultdict(list)
    by_face = []
    for i, t in enumerate(triangles):
        edges = [tuple(sorted(e)) for e in combinations(t, 2)]
        by_face.append(edges)
        for e in edges:
            adj[e].append(i)
    remaining = set(range(len(triangles)))
    while remaining:
        group, todo, closed = [], [remaining.pop()], True
        while todo:
            i = todo.pop()
            group.append(triangles[i])
            for e in by_face[i]:
                closed &= len(adj[e]) == 2
                for j in adj[e]:
                    if j in remaining:
                        remaining.remove(j)
                        todo.append(j)
        if closed:
            points = [vertices[j] for t in group for j in t]
            yield _bounds(points), BVHTree.FromPolygons(vertices, group, all_triangles=True)


def _inside(point, shell):
    """Majorité de trois rayons obliques. Un bord n'est pas une inclusion stricte."""
    box, tree = shell
    if not all(box[0][i] < point[i] < box[1][i] for i in range(3)):
        return False
    if tree.find_nearest(point, EPS)[0] is not None:
        return False
    votes = 0
    for axis in ((1, .2393, .1169), (-.171, 1, .3547), (.1499, -.323, 1)):
        direction, start, count = Vector(axis).normalized(), point, 0
        while count < 256:
            pos = tree.ray_cast(start, direction)[0]
            if pos is None:
                break
            start = pos + direction * EPS
            count += 1
        votes += count % 2
    return votes >= 2


class _World:
    def __init__(self, source, graph):
        self.name = source.name
        self.profondeurs = {}      # enfoncement réel des sommets dans les pièces voisines
        ev = source.evaluated_get(graph)
        mesh = ev.to_mesh()
        try:
            mesh.calc_loop_triangles()
            unit = bpy.context.scene.unit_settings.scale_length
            self.points = [(ev.matrix_world @ v.co) * unit for v in mesh.vertices]
            idx = [tuple(t.vertices) for t in mesh.loop_triangles if t.area > 1e-12]
        finally:
            ev.to_mesh_clear()
        if not idx:
            raise ValueError(f"{self.name} sans triangle exploitable")
        self.box = _bounds(self.points)
        self.tree = BVHTree.FromPolygons(self.points, idx, all_triangles=True)
        self.shells = list(_closed_parts(self.points, idx))
        self.tri = [tuple(self.points[i] for i in t) for t in idx]
        self.boxes = [_bounds(t) for t in self.tri]


def _section(t, plane):
    a, b, c = plane
    n = (b-a).cross(c-a).normalized()
    ds = [(v-a).dot(n) for v in t]
    pts = [v for v, d in zip(t, ds) if abs(d) <= EPS]
    for i, j in ((0, 1), (1, 2), (2, 0)):
        if ds[i] * ds[j] < 0:
            pts.append(t[i].lerp(t[j], ds[i] / (ds[i]-ds[j])))
    return pts, min(ds) < -EPS and max(ds) > EPS, n


def _intersection(a, b):
    """Chercher un intervalle commun, et non une simple superposition de boîtes."""
    s, i, n = _section(a, b)
    t, j, m = _section(b, a)
    axis = n.cross(m)
    if not s or not t or axis.length < EPS:
        return None
    axis.normalize()
    u, v = [sorted(p.dot(axis) for p in section) for section in (s, t)]
    lo, hi = max(u[0], v[0]), min(u[-1], v[-1])
    if hi < lo - EPS:
        return None
    return i and j and hi - lo > EPS, [s[0] + axis * (x - s[0].dot(axis)) for x in (lo, hi)]


def _pair(a, b, tolerance):
    if not _near(a.box, b.box, tolerance):
        return None
    overlaps = a.tree.overlap(b.tree)
    hits, crosses = [], 0
    for i, j in overlaps:
        s = _intersection(a.tri[i], b.tri[j])
        if s:
            crosses += int(s[0])
            hits.extend(s[1])
    contained, inner = [], []
    for source, host in ((a, b), (b, a)):
        for box, tree in host.shells:
            if not _near(source.box, box, 0):
                continue
            inside = [v for v in source.points if _inside(v, (box, tree))]
            if len(inside) == len(source.points) and not overlaps:
                contained.append(source.name)
            inner.extend(inside)
    if contained:
        return "inclusion", inner, len(overlaps), crosses, contained[0]
    if overlaps and not (crosses or inner):
        # Deux boîtes alignées peuvent se traverser sans sommet intérieur :
        # tester leur zone commune et les centres des triangles en contact.
        center = Vector([(max(a.box[0][i], b.box[0][i]) + min(a.box[1][i], b.box[1][i])) / 2
                         for i in range(3)])
        if all(any(_inside(center, shell) for shell in obj.shells) for obj in (a, b)):
            inner.append(center)
        else:
            for source, host, k in ((a, b, 0), (b, a, 1)):
                for idx in sorted({pair[k] for pair in overlaps}):
                    point = sum(source.tri[idx], Vector()) / 3
                    if any(_inside(point, s) for s in host.shells):
                        inner.append(point)
    if crosses or inner:
        fond = 0.
        for source, host in ((a, b), (b, a)):
            for v in inner:
                libre = host.tree.find_nearest(v)[3]
                if libre is not None and any(_inside(v, shell) for shell in host.shells):
                    fond = max(fond, libre)
        a.profondeurs[b.name] = round(fond, 6)
        return "traversée", hits + inner, len(overlaps), crosses, None
    if not hits:
        for source, host in ((a, b), (b, a)):
            for v in source.points:
                if host.tree.find_nearest(v, tolerance + EPS)[0] is not None:
                    hits.append(v)
    if hits:
        return "contact", hits, len(overlaps), 0, None
    if overlaps:
        return "ambigu", [(a.box[0]+a.box[1]+b.box[0]+b.box[1])*.25], len(overlaps), 0, None
    return None


def _cross(a, b, c):
    return (b.x-a.x)*(c.y-a.y) - (b.y-a.y)*(c.x-a.x)


def _hull(points):
    ordered = sorted(points, key=lambda p: (p.x, p.y, p.z))
    def half(seq):
        chain = []
        for p in seq:
            while len(chain) > 1 and _cross(chain[-2], chain[-1], p) <= 0:
                chain.pop()
            chain.append(p)
        return chain
    return half(ordered)[:-1] + half(reversed(ordered))[:-1] or ordered[:1]


def _corridor(start, end, tri, height, bottom):
    """Distance horizontale minimale au cylindre vertical balayé sans pas discret.
    Le triangle moins le segment est un prisme convexe. Découper par les deux
    plans horizontaux puis projeter en XY. W conserve l’abscisse dans le trajet.
    """
    corners = [Vector((v.x-p.x, v.y-p.y, v.z-p.z, t))
               for t, p in enumerate((start, end)) for v in tri]
    pts = [p for p in corners if bottom <= p.z <= height]
    for i, j in ((0,1), (1,2), (2,0), (3,4), (4,5), (5,3), (0,3), (1,4), (2,5)):
        p, q = corners[i], corners[j]
        for z in (bottom, height):
            if (p.z - z) * (q.z - z) < 0:
                pts.append(p.lerp(q, (z-p.z)/(q.z-p.z)))
    if not pts:
        return None
    poly = _hull(pts)
    origin = Vector((0, 0))
    if len(poly) >= 3:
        a = poly[0]
        for b, c in zip(poly[1:-1], poly[2:]):
            det = _cross(a,b,c)
            if det <= 1e-12:
                continue
            u, v = _cross(a,origin,c)/det, _cross(a,b,origin)/det
            if u >= 0 and v >= 0 and u+v <= 1:
                p = a*(1-u-v) + b*u + c*v
                return 0.0, start.lerp(end, p.w) + p.to_3d()
    best = None
    for p, q in zip(poly, poly[1:] + poly[:1]):
        d = q - p
        w = -(p.x*d.x+p.y*d.y) / max(1e-18, d.x*d.x+d.y*d.y)
        v = p.lerp(q, max(0, min(1, w)))
        dist = hypot(v.x, v.y)
        if best is None or dist < best[0]:
            best = dist, start.lerp(end, v.w) + v.to_3d()
    return best


def _path(mesh, path, height, tol):
    best = None
    for index, (a, b) in enumerate(zip(path, path[1:])):
        center = a + Vector((0, 0, height/2))
        if any(_inside(center, shell) for shell in mesh.shells):
            return 0., center, index
        x0, x1, y0, y1 = min(a.x,b.x), max(a.x,b.x), min(a.y,b.y), max(a.y,b.y)
        bas, haut = min(a.z,b.z) + tol, max(a.z,b.z) + height
        for tri, (lo, hi) in zip(mesh.tri, mesh.boxes):
            if hi.z < bas or lo.z > haut:
                continue
            # L'écart entre boîtes minore la vraie distance : un triangle plus loin que le meilleur ne change rien.
            if best and hypot(max(lo.x-x1, x0-hi.x, 0), max(lo.y-y1, y0-hi.y, 0)) >= best[0]:
                continue
            d = _corridor(a, b, tri, height, tol)
            if d and (best is None or d[0] < best[0]):
                best = *d, index
    return best


def _sans_dernier_pas(path, nom, portee):
    """Retire au plus `portee` mètres du côté du siège : fin d'une arrivée, début d'une sortie."""
    if not nom.startswith(("arrivée", "sortie")):
        return path
    points = [p.copy() for p in (path[::-1] if nom.startswith("arrivée") else path)]
    reste = min(portee, .8)
    while len(points) > 1:
        longueur = (points[1] - points[0]).length
        if longueur > reste:
            points[0] = points[0].lerp(points[1], reste / longueur)
            return points[::-1] if nom.startswith("arrivée") else points
        reste -= longueur
        points.pop(0)
    return None


def _animated(o):
    while o is not None:
        if o.animation_data or o.constraints or o.modifiers or o.data and (
            getattr(o.data, 'animation_data', None) or getattr(o.data, 'shape_keys', None)):
            return True
        o = o.parent
    return False


def _foot_depth(mesh, path):
    """Plus grand écart vertical de l’axe des pieds à une surface de marche.
    Restreindre le segment à la projection XY de chaque triangle par ses
    coordonnées barycentriques. Sur l'intervalle l'écart est affine.
    """
    best = None
    for start, end in zip(path, path[1:]):
        for a,b,c in mesh.tri:
            det = _cross(a,b,c)
            if abs(det) < EPS*EPS:
                continue
            def coords(p):
                u, v = _cross(a,p,c)/det, _cross(a,b,p)/det
                return u, v, 1-u-v
            lo, hi = 0., 1.
            for x, y in zip(coords(start), coords(end)):
                if x < -EPS and y < -EPS:
                    hi = -1
                    break
                if x < 0 <= y:
                    lo = max(lo, x/(x-y))
                if y < 0 <= x:
                    hi = min(hi, x/(x-y))
            if lo <= hi + EPS:
                for t in (lo, hi):
                    p = start.lerp(end, t)
                    u, v, w = coords(p)
                    top = w*a.z + u*b.z + v*c.z
                    diff = top-p.z
                    if best is None or diff > best[0]:
                        best = diff, Vector((p.x, p.y, top))
    return best


def _frame(world, cfg, frame):
    issues, contacts, skips, paths = [], [], [], {}
    ground, tol = cfg["ground"], cfg["tolerance"]
    radius, height = cfg["radius"], cfg["height"]
    origin, footprint = cfg["origin"], cfg["footprint"]
    rules = cfg.get("exceptions", [])
    supports, linked = set(), defaultdict(set)

    def issue(code, obj, problem, pos, measure, severity, correction, check=False):
        issues.append(dict(code=code, object=obj, problem=problem, position=_xyz(pos),
                           measure=measure, severity=severity, correction=correction,
                           status="à vérifier" if check else "mesuré", frame=frame))

    def allow(rule, **info):
        skips.append(dict(reason=rule["reason"], kind=rule["kind"], **info))

    def rule_for(kind, name):
        return next((r for r in rules if r['kind']==kind and r.get('object')==name), None)

    margins = {}
    for o in world:
        lo, hi = o.box
        if lo.z <= ground + tol <= hi.z + tol*2:
            supports.add(o.name)
        if lo.z < ground - tol:
            rule, depth = rule_for("ground", o.name), ground-lo.z
            if rule and depth <= rule["max_depth"] + EPS:
                allow(rule, object=o.name, depth_m=round(depth,6))
            else:
                issue("SOL", o.name, "Objet en dessous du sol", min(o.points,key=lambda p:p.z),
                      f"Enfoncement de {depth*100:.2f} cm", "IMPORTANT",
                      "Confirmer l’ancrage ou revoir la cote après accord.")
        for axis in (0,1):
            extent = footprint[axis]*.5
            v = max(o.points, key=lambda p:abs(p[axis]-origin[axis]))
            margin = extent-abs(v[axis]-origin[axis])
            margins.setdefault(o.name, []).append(round(margin,6))
            if margin < -tol:
                issue("EMPRISE_"+"XY"[axis], o.name, "Dépassement de l’emprise", v,
                      f"Axe {'XY'[axis]} de {-margin*100:.2f} cm",
                      "IMPORTANT" if o.name.split(".")[0] in (*PLANTES,"drapeau") else "BLOQUANT",
                      "Vérifier la référence d’implantation avant de modifier la forme.")

    for a,b in combinations(world,2):
        hit = _pair(a,b,tol)
        if not hit:
            continue
        category, pts, raw, cuts, hidden = hit
        lo, hi = _bounds(pts)
        name = f"{a.name} / {b.name}"
        item = dict(objects=[a.name,b.name], kind=category, overlap=raw, cuts=cuts,
                    box=[_xyz(lo),_xyz(hi)], depth_m=a.profondeurs.get(b.name))
        contacts.append(item)
        if category in ("contact","traversée"):
            linked[a.name].add(b.name)
            linked[b.name].add(a.name)
        if category == "contact":
            continue
        if hidden:
            issue("CACHE", name, f"{hidden} entièrement dans une coque fermée", pts[0],
                  "100 % des sommets intérieurs, aucune intersection de surfaces", "IMPORTANT",
                  "Vérifier la fonction de la pièce et demander accord avant tout retrait.")
            continue
        rule = next((r for r in rules if r["kind"]=="joint" and
                     set(r["objects"])=={a.name,b.name} and category=="traversée" and
                     all(r["box"][0][i]-EPS <= lo[i] and hi[i] <= r["box"][1][i]+EPS
                         for i in range(3))),None)
        if rule:
            allow(rule, objects=item["objects"], box=item["box"])
            continue
        issue("TRAVERSEE",name,"Intersection de surfaces à examiner",pts[0],
              f"{raw} couples de triangles BVH, {cuts} coupes franches", "IMPORTANT",
              "Examiner la jonction puis demander accord pour toute modification.", category=="ambigu")

    direct = sorted(supports)
    todo = list(supports)
    while todo:
        for voisin in linked[todo.pop()] - supports:
            supports.add(voisin)
            todo.append(voisin)
    for o in world:
        if o.name not in supports and o.box[0].z > ground+tol:
            issue("APPUI", o.name, "Aucun appui détecté dans le périmètre", min(o.points,key=lambda p:p.z),
                  f"Base à {(o.box[0].z-ground)*100:.2f} cm du sol", "IMPORTANT",
                  "Confirmer la suspension ou le point de fixation.", True)

    for nom, coords in cfg["paths"].items():
        if not coords:
            raise ValueError(f"Trajet vide · {nom}")
        path = [Vector(v) for v in coords]
        if len(path)==1:
            path.append(path[0])
        paths[nom] = []
        for o in world:
            rule = rule_for("walkable", o.name)
            name = f"{o.name} / {nom}"
            if rule and o.box[1].z <= ground + rule["max_top"] + EPS:
                # Au bout d'un siège, le point d'assise n'est plus un pied au sol : même règle que pour les obstacles.
                sieges = [s for s in world for r in [rule_for("seat", s.name)] if r and s.box[1].z <= ground + r["max_top"] + EPS]
                bout = path[-1] if nom.startswith("arrivée") else path[0]
                assis = any(hypot(max(s.box[0].x-bout.x, bout.x-s.box[1].x, 0), max(s.box[0].y-bout.y, bout.y-s.box[1].y, 0)) < .1 for s in sieges)
                pieds = _sans_dernier_pas(path, nom, .8) if assis else path
                depth = _foot_depth(o, pieds) if pieds else None
                if depth:
                    allow(rule, object=o.name, path=nom, foot_depth_m=round(depth[0],6))
                    if depth[0] > tol+EPS:
                        issue("PIEDS", name, "Axe des pieds sous la surface praticable", depth[1],
                              f"Écart vertical maximal de {100*depth[0]:.2f} cm", "MINEUR",
                              "Contrôler la pose des pieds sur la marche dans Unity.", True)
                continue
            assise = rule_for("seat", o.name)
            marche = path
            if assise and o.box[1].z <= ground + assise["max_top"] + EPS:
                # S'asseoir n'est pas marcher : seul le dernier pas vers ce siège est retiré, le reste du trajet est mesuré.
                marche = _sans_dernier_pas(path, nom, assise["reach"])
                allow(assise, object=o.name, path=nom, reach_m=assise["reach"])
                if marche is None:
                    continue
            dist = _path(o,marche,height,tol)
            if dist is None:
                continue
            gap = dist[0] - radius
            paths[nom].append(dict(object=o.name, margin_m=round(gap,6), segment=dist[2],
                                  position=_xyz(dist[1])))
            if gap < -tol-EPS:
                issue("PASSAGE", name, "Obstacle dans le gabarit du visiteur",dist[1],
                      f"Marge de {100*gap:.2f} cm pour un rayon de {100*radius:.1f} cm",
                      "BLOQUANT", "Confirmer le gabarit et ajuster le trajet après accord.")
            elif gap <= tol+EPS:
                issue("MARGE", name, "Passage tangent au gabarit du visiteur", dist[1],
                      f"Marge latérale de {round(100*gap,2)+0:.2f} cm pour un rayon de {100*radius:.1f} cm",
                      "IMPORTANT", "Vérifier la largeur réelle du personnage en mouvement avant décision.",True)
        paths[nom].sort(key=lambda d:d["margin_m"])
    return dict(frame=frame, issues=issues, contacts=contacts, exceptions=skips, paths=paths,
                supports_directs=direct, supports_indirects=sorted(supports-set(direct)),
                margins_xy_m=margins, bounds={o.name:list(map(_xyz,o.box)) for o in world},
                shells={o.name:len(o.shells) for o in world})


def _epaules(world, cfg):
    """Sonde latérale sur une ligne droite. Le gabarit n'est pas une animation Unity."""
    opts = cfg["shoulder_probe"]
    route = [Vector(v) for v in cfg["paths"][opts["path"]]]
    i = opts["segment"]
    start, end = route[i:i+2]
    direction = (end - start).normalized()
    right = Vector((direction.y, -direction.x, 0)).normalized()
    half = opts['joint_x'] + opts['shoulder_radius']
    report = []
    for shift in (0., opts["lateral_probe"]):
        # La liste et les vecteurs d'origine restent intacts.
        path = [v + right * shift if j in (i,i+1) else v.copy() for j,v in enumerate(route)]
        a, b = path[i:i+2]
        contacts = []
        gaps = []
        for obj in world:
            if any(r['kind']=='walkable' and r['object']==obj.name and
                   obj.box[1].z <= cfg['ground']+r['max_top']+EPS for r in cfg.get('exceptions',[])):
                continue
            res = _path(obj, path, cfg['height'], cfg['tolerance'])
            if res:
                gaps.append((round(res[0]-cfg['radius'],6),obj.name))
            # Milieu de chaque montant fermé coupant le segment de sortie longitudinalement.
            for box, tree in obj.shells:
                mid = (box[0]+box[1])*.5
                dist = (mid-a).dot(direction)
                if dist<0 or dist>(b-a).length:
                    continue
                axis = a+direction*dist+Vector((0,0,opts['joint_height']))
                if not box[0].z <= axis.z <= box[1].z:
                    continue
                normal = right if (mid-axis).dot(right)>0 else -right
                pt,_,_,d=tree.ray_cast(axis,normal,half+.15)
                if pt is None:
                    continue
                joint=axis + normal*opts['joint_x']
                contacts.append(dict(object=obj.name,axis=_xyz(axis),hit=_xyz(pt),
                    shoulder_center=_xyz(joint),joint_inside=_inside(joint,(box,tree)),
                    distance_m=round(d,6),margin_m=round(d-half,6)))
        report.append(dict(offset_m=shift,points=[_xyz(a),_xyz(b)],cross_sections=contacts,
                           body_margins=sorted(gaps)))
    return report


def audit(objects, config):
    """Renvoie les mesures et les alertes, sans sauvegarde ni modification du maillage."""
    sources = sorted((o for o in objects if o.type=="MESH"), key=lambda o:o.name)
    if not sources or not config["paths"]:
        raise ValueError("Maillages et trajets requis.")
    if min(config["step"], config["height"], config["radius"], *config["footprint"]) <= 0:
        raise ValueError("Fréquence, gabarit et emprise doivent être positifs.")
    scene = bpy.context.scene
    current, sub = scene.frame_current, scene.frame_subframe
    animated = any(_animated(o) for o in sources)
    frames = [current]
    if animated:
        frames = list(range(scene.frame_start,scene.frame_end+1,int(config["step"])))
        if frames[-1] != scene.frame_end:
            frames.append(scene.frame_end)
    reports, dedup = [], {}
    try:
        for f in frames:
            if animated:
                scene.frame_set(f)
            graph = bpy.context.evaluated_depsgraph_get()
            world = [_World(o,graph) for o in sources]
            report = _frame(world,config,f)
            if config.get("shoulder_probe"):
                report["shoulders"] = _epaules(world,config)
            reports.append(report)
            for problem in report["issues"]:
                key = problem["code"], problem["object"]
                first = dedup.setdefault(key,dict(problem,frames=[]))
                first["frames"].append(f)
    finally:
        if animated:
            scene.frame_set(current, subframe=sub)
    metrics = dict(objects=len(sources), frames=frames, animated=animated,
                   pairs_per_frame=len(sources)*(len(sources)-1)//2, paths=len(config["paths"]),
                   segments=sum(max(0,len(path)-1) for path in config["paths"].values()),
                   contacts=sum(len(r["contacts"]) for r in reports),
                   allowed_joints=sum(e["kind"]=="joint" for r in reports for e in r["exceptions"]),
                   blocked=sum(k[0]=="PASSAGE" for k in dedup),
                   hidden=sum(k[0]=="CACHE" for k in dedup),
                   unsupported=sum(k[0]=="APPUI" for k in dedup))
    return dict(issues=list(dedup.values()),metrics=metrics,frames=reports)
