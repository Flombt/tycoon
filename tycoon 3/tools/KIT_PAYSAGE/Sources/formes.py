"""Formes de base du kit paysage : volumes de feuillage, troncs, palmes, étages de conifères, roches cassées.

Mètres, Z en haut, sol à Z = 0. Chaque face porte un rôle de couleur et un ton continu (0 sombre à 3 clair) :
la couleur vient de la palette du jeu, jamais du modèle."""
import math
import random

import bmesh
from mathutils import Matrix, Vector, noise

V, TAU, HAUT = Vector, math.tau, Vector((0, 0, 1))
ROLES = ("feuillage", "feuillage2", "feuillage3", "palme", "plumet", "tronc", "tronc_clair", "marque",
         "roche", "cassure", "mousse", "herbe", "couvre_sol", "fleur", "succulente", "bois_mort")
TONS = 4
JOUR = Vector((-.42, -.50, .76)).normalized()      # d'où vient la lumière peinte dans les tons, vue de la caméra du jeu


class Forme:
    """Un modèle en cours. `loin` donne la version allégée, avec les mêmes tirages et la même silhouette."""

    def __init__(self, graine, loin=False):
        self.r, self.loin, self.graine = random.Random(graine), loin, graine
        self.points, self.faces, self.styles, self.masses, self.lobes, self.houppiers = [], [], [], [], [], 0

    def face(self, pts, role, ton):
        k = len(self.points)
        self.points += [V(p) for p in pts]
        self.faces.append(tuple(range(k, k + len(pts))))
        borne = lambda q: max(-.2, min(TONS - .55, float(q)))
        self.styles.append((ROLES.index(role), [borne(q) for q in ton] if isinstance(ton, (list, tuple)) else borne(ton)))      # un ton, ou un par sommet pour un dégradé

    # ------------------------------------------------------------ feuillage
    def masse(self, centre, taille, role="feuillage", relief=.2, dessous=.55, tour=0., detail=2, clair=0., role_haut=None):
        """volume de feuillage facetté, aplati dessous ; les faces cachées dans une masse voisine sont retirées"""
        self.masses.append((V(centre), V(taille), role, relief, dessous, tour, detail, clair, role_haut, self.r.random() * 90))

    def _masses(self):
        for i, (c, t, role, relief, dessous, tour, detail, clair, role_haut, g) in enumerate(self.masses):
            b = bmesh.new()
            bmesh.ops.create_icosphere(b, subdivisions=max(1, detail - self.loin), radius=1)
            rot = Matrix.Rotation(tour, 3, "Z")
            enfle = 1.09 if self.loin else 1
            for v in b.verts:
                d = v.co.normalized()
                k = enfle * (1 + relief * 1.5 * noise.noise(d * 1.5 + V((g, 0, 0))) + relief * .7 * noise.noise(d * 3.4 + V((0, g, 0))))
                z = d.z * k
                v.co = rot @ V((d.x * k * t.x, d.y * k * t.y, (z if z > 0 else z * dessous) * t.z)) + c
            b.normal_update()
            autres = [(m[0], m[1] * .84) for j, m in enumerate(self.masses) if j != i]
            for f in b.faces:
                m = f.calc_center_median()
                if any(sum(((m[a] - o[a]) / s[a]) ** 2 for a in range(3)) < 1 for o, s in autres):
                    continue
                n, h = f.normal, (m.z - c.z) / max(.01, t.z)
                lumiere = n.z * .95 + h * .55 - n.x * .16 - n.y * .22 + clair + (noise.noise(m * 1.9 + V((g, g, 0))) * .35)
                ton = 3 if lumiere > .98 else 2 if lumiere > .32 else 1 if lumiere > -.22 else 0
                self.face([v.co.copy() for v in f.verts], role_haut if role_haut and ton >= 2 else role, ton)
            b.free()

    # ------------------------------------------------------------ houppiers
    def houppier(self, centre, taille, n=11, lobe=.5, role="feuillage", bas=-.35, relief=.2, clair=0., role_haut=None, creux=.0, plein=True, fin=None):
        """Couronne d'arbre : des touffes de tailles différentes posées sur un volume, avec un seul dégradé pour l'ensemble,
        sombre et bleuté dessous, clair du côté du soleil. `bas` : jusqu'où les touffes descendent (-1 sous le ventre, 0 à
        mi-hauteur). `creux` : irrégularité du contour. `role_haut` : couleur des touffes les plus hautes (fleurs, neige)."""
        c, t = V(centre), V(taille)
        num, self.houppiers = self.houppiers, self.houppiers + 1
        dec, ecart = self.r.random() * TAU, [self.r.uniform(-1, 1) for _ in range(5 * n)]
        loin = self.loin
        k_n = (max(3, round(n * .5)) if n > 8 else max(1, round(n * .34))) if loin else n
        moyen = (t.x + t.y + t.z) / 3
        if loin and n > 8:         # de loin, une grande couronne est un seul dôme bosselé : quelques grosses boules auraient l'air de papier froissé
            self.lobes.append((c, t * .93, num, role_haut or role, relief * .9, clair, c, t, 2))
            for i in range(3):
                a, e = dec + i * TAU / 3 + ecart[i] * .5, .5 + .1 * ecart[i + 5]
                p = c + V((math.cos(a) * t.x * .62, math.sin(a) * t.y * .62, t.z * (.12 + .3 * ecart[i + 9])))
                self.lobes.append((p, V((t.x * e, t.y * e, t.z * .62)), num, role, relief, clair + .2 * ecart[i + 13], c, t, 1))
            return
        for i in range(k_n):
            e = ecart[5 * (i * n // k_n):][:5]
            z = 1 - (i + .5) / k_n * (1 - bas)
            a, r = dec + i * 2.39996 + e[0] * .3, math.sqrt(max(0, 1 - z * z))
            d = V((math.cos(a) * r, math.sin(a) * r, z))
            q = lobe * (1 + .24 * e[1]) * (1.26 if loin and n > 8 else 1.42 if loin and n > 2 else 1) * (1 - .12 * (z < 0))
            retrait = 1 - q * .72 + creux * e[2]
            p = c + V((d.x * t.x, d.y * t.y, d.z * t.z)) * retrait
            s = V((max(t.x, moyen * .7), max(t.y, moyen * .7), min(t.z * 1.05, moyen))) * q
            self.lobes.append((p, V((s.x, s.y, s.z)), num, role_haut if role_haut and z > .15 + .3 * e[3] else role, relief, .22 * e[4] + clair, c, t, (0 if moyen < .55 else 1) if loin else (fin if fin is not None else 1 if q * moyen < .5 else 2)))
        if plein or loin:         # un cœur plein : on ne voit jamais le ciel à travers la couronne
            self.lobes.append((c - HAUT * t.z * .12, t * .74, num, role, relief * .5, clair - .5, c, t, 1))

    def _houppiers(self):
        for i, (p, s, num, role, relief, clair, c, t, detail) in enumerate(self.lobes):
            b = bmesh.new()
            bmesh.ops.create_icosphere(b, subdivisions=max(1, detail), radius=1)
            g = self.r.random() * 90
            rot = Matrix.Rotation(self.r.random() * TAU, 3, "Z") @ Matrix.Rotation(self.r.random() * 1.2, 3, "X")
            for v in b.verts:
                d = (rot @ v.co).normalized()
                k = 1 + relief * 1.3 * noise.noise(d * 1.7 + V((g, 0, 0))) + relief * .5 * noise.noise(d * 3.7 + V((0, g, 0)))
                v.co = V((d.x * s.x, d.y * s.y, (d.z if d.z > 0 else d.z * .72) * s.z)) * k + p
            b.normal_update()
            autres = [(o[0], o[1] * .86) for j, o in enumerate(self.lobes) if j != i and (o[0] - p).length < max(o[1]) + max(s)]
            for f in b.faces:
                m = f.calc_center_median()
                if any(sum(((m[a] - o[a]) / q[a]) ** 2 for a in range(3)) < 1 for o, q in autres):
                    continue
                n = f.normal
                # L'ombre tient dans les creux entre deux touffes et s'efface vers le bord de chacune.
                creuse = [max(0, 1 - (min((math.sqrt(sum(((v.co[a] - o[a]) / q[a]) ** 2 for a in range(3))) for o, q in autres), default=9) - .92) / .50) for v in f.verts]
                haut = max(-1, min(1, (m.z - c.z) / max(.01, t.z)))
                large = V(((m.x - c.x) / t.x, (m.y - c.y) / t.y, haut)).normalized()
                ton = .98 + (1.05 if self.loin else .80) * haut + 1.05 * n.dot(JOUR) + .45 * large.dot(JOUR) + clair + .3 * noise.noise(m * 2.3 + V((g, g, 0)))
                self.face([v.co.copy() for v in f.verts], role, [ton + .12 - 1.25 * q for q in creuse])
            b.free()

    def feuilles(self, centre, taille, n, long, role="feuillage", bas=-.2, clair=.35):
        """petites pointes de feuillage qui dépassent des touffes et découpent la silhouette ; absentes de loin"""
        if self.loin:
            return
        c, t = V(centre), V(taille)
        for i in range(n):
            z = 1 - (i + self.r.random()) / n * (1 - bas)
            a, r = i * 2.39996 + self.r.uniform(-.4, .4), math.sqrt(max(0, 1 - z * z))
            d = V((math.cos(a) * r, math.sin(a) * r, z))
            p = c + V((d.x * t.x, d.y * t.y, d.z * t.z)) * self.r.uniform(.9, 1.0)
            u = d.cross(HAUT if abs(d.z) < .95 else V((1, 0, 0))).normalized()
            q = long * self.r.uniform(.7, 1.3)
            pointe = p + (d + HAUT * .35).normalized() * q
            self.face([p - u * q * .42, p + u * q * .42, pointe], role, 1.3 + d.dot(JOUR) * .9 + clair)

    # ------------------------------------------------------------ bois
    def tronc(self, ligne, rayons, role="tronc", cotes=6, pied=0., ton=None):
        """tube le long d'une ligne ; `pied` élargit la base et l'enfonce de 40 cm dans le sol"""
        L, R = [V(p) for p in ligne], list(rayons)
        if pied:
            L, R = [L[0] - HAUT * .4, L[0] + HAUT * .02, L[0].lerp(L[1], .22)] + L[1:], [R[0] * pied * 1.1, R[0] * pied, R[0] * 1.04] + R[1:]
        if self.loin:
            cotes = max(3, cotes - 2)
            if len(L) > 4:
                garde = [0, 1] + [i for i in range(3, len(L) - 1) if i % 2] + [len(L) - 1]
                L, R = [L[i] for i in garde], [R[i] for i in garde]
        anneaux = []
        for i, p in enumerate(L):
            t = (L[min(i + 1, len(L) - 1)] - L[max(i - 1, 0)]).normalized()
            u = t.cross(V((0, 1, 0)) if abs(t.y) < .9 else V((1, 0, 0))).normalized()
            w = t.cross(u)
            anneaux.append([p + (u * math.cos(TAU * k / cotes) + w * math.sin(TAU * k / cotes)) * R[i] for k in range(cotes)])
        for a, b in zip(anneaux, anneaux[1:]):
            for k in range(cotes):
                q = [a[k], a[(k + 1) % cotes], b[(k + 1) % cotes], b[k]]
                n = (q[1] - q[0]).cross(q[3] - q[0]).normalized()
                self.face(q, role, ton if ton is not None else 1 + (n.x * -.5 + n.y * -.4 + n.z > .25) + (k % 3 == 0) - (n.y > .5))
        if R[-1] > .03:
            self.face(anneaux[-1], role, 3)

    def branche(self, a, b, r0, r1, courbe=.15, role="tronc", cotes=5):
        a, b = V(a), V(b)
        m = a.lerp(b, .5) + HAUT * -(b - a).length * courbe
        self.tronc([a, m, b], [r0, (r0 + r1) * .5, r1], role, cotes)

    def marques(self, ligne, rayons, n, role="marque"):
        """anneaux sombres d'un bouleau ou d'un stipe"""
        L = [V(p) for p in ligne]
        for i in range(n):
            t = (i + .6 + self.r.uniform(-.25, .25)) / n * (len(L) - 1)
            k = min(len(L) - 2, int(t))
            p, rr = L[k].lerp(L[k + 1], t - k), (rayons[k] + (rayons[k + 1] - rayons[k]) * (t - k)) * 1.05
            a = self.r.uniform(-2.7, -.5)
            u, w = V((math.cos(a), math.sin(a), 0)), V((-math.sin(a), math.cos(a), 0))
            self.face([p + u * rr * .95 - w * rr * .8, p + u * rr * .95 + w * rr * .8, p + u * rr * .95 + w * rr * .7 + HAUT * rr * .55, p + u * rr * .95 - w * rr * .7 + HAUT * rr * .55], role, 1)

    # ------------------------------------------------------------ palmes et lames
    def palme(self, c, angle, longueur, monte, tombe, large=.34, role="palme", ton=2, seg=5):
        """palme pliée en V, bord dentelé, en simple face (la matière dessine les deux côtés)"""
        c, u = V(c), V((math.cos(angle), math.sin(angle), 0))
        w = V((-u.y, u.x, 0))
        seg = max(2, seg - 2 * self.loin)
        axe = [c + u * (longueur * t) + HAUT * longueur * (monte * math.sin(min(1, t * 1.15) * math.pi * .7) - tombe * t ** 2.3) for t in (i / seg for i in range(seg + 1))]
        prof = [large * longueur * .5 * (math.sin(math.pi * (.13 + .84 * i / seg)) ** .8) for i in range(seg + 1)]
        for i in range(seg):
            for s in (-1, 1):
                a, b = axe[i], axe[i + 1]
                d = (b - a) * .16
                la, lb = prof[i], prof[i + 1]
                A = a + w * s * la * (1.0 if i else .4) - HAUT * la * .5 + d
                B = a.lerp(b, .72) + w * s * (la * .3 + lb * .7) * .84 - HAUT * lb * .4
                if self.loin:
                    self.face([a, A, b] if s < 0 else [a, b, A], role, ton + (s < 0))
                else:
                    self.face([a, A, B, b] if s < 0 else [a, b, B, A], role, ton + (s < 0))

    def eventail(self, c, angle, longueur, pente, large, role="palme", ton=2):
        """feuille en éventail, pour les palmiers trapus"""
        c, u = V(c), V((math.cos(angle), math.sin(angle), 0))
        w = V((-u.y, u.x, 0))
        base = c + u * longueur * .16 + HAUT * longueur * pente * .16
        n = 3 if self.loin else 6
        P = []
        for i in range(n + 1):
            a = (i / n - .5) * 2.5
            r = longueur * .84 * (1 if i % 2 == 0 or self.loin else .72)
            P.append(base + (u * math.cos(a) + w * math.sin(a) * large) * r + HAUT * r * (pente * .5 * math.cos(a) - .30 * abs(math.sin(a)) - .12))
        for i in range(n):
            self.face([base, P[i], P[i + 1]], role, ton + (i % 2) - (i > n * .6))
        self.face([c + w * .02, c - w * .02, base], role, 0)

    def lame(self, p, angle, longueur, large, ouvre, courbe, role="herbe", ton=2, epais=0.):
        """feuille longue : graminée, agave, fougère"""
        p, u = V(p), V((math.cos(angle), math.sin(angle), 0))
        w = V((-u.y, u.x, 0))
        n = 1 if self.loin else 2 if not epais else 3
        axe = [p + (u * math.sin(ouvre) + HAUT * math.cos(ouvre)) * longueur * t + (u * .55 - HAUT) * longueur * courbe * t * t for t in (i / n for i in range(n + 1))]
        for i in range(n):
            a, b = large * (1 - (i / n) ** 1.6) * (.7 if i == 0 and epais else 1), large * (1 - ((i + 1) / n) ** 1.6)
            if epais:
                creux = HAUT * -epais
                for s in (-1, 1):
                    q = [axe[i] + creux * (1 - i / n), axe[i] + w * s * a, axe[i + 1] + w * s * b, axe[i + 1] + creux * (1 - (i + 1) / n)]
                    if b < .004:
                        q = q[:2] + [axe[i + 1]]
                    self.face(q if s < 0 else q[::-1], role, ton + (s < 0))
            else:
                q = [axe[i] - w * a, axe[i] + w * a, axe[i + 1] + w * b, axe[i + 1] - w * b]
                self.face(q if b > .004 else [q[0], q[1], axe[i + 1]], role, ton + i)

    def jupe(self, p, rayon, haut, chute, pointes, tour=0., role="feuillage", jeu=.16, ton=0., role_haut=None, couvre=.62):
        """Étage de conifère : un toit de rameaux en deux pentes. Le bord retombe en pointes inégales, plus claires, et l'ombre
        reste sous l'étage. `role_haut` recouvre le toit (la neige) et laisse dépasser les pointes."""
        p = V(p)
        k = max(5, pointes - 2 * self.loin)
        n = k * 2
        sommet = p + HAUT * haut
        fleche = [self.r.uniform(1 - jeu, 1 + jeu) for _ in range(pointes + 2)]
        milieu, bord = [], []
        for i in range(n):
            a = tour + TAU * i / n
            creux = i % 2
            r = rayon * (.70 if creux else fleche[i // 2])
            u = V((math.cos(a), math.sin(a), 0))
            bord.append(p + u * r + HAUT * -chute * (.30 if creux else 1.0))
            milieu.append(p + u * rayon * couvre * (.90 if creux else 1.04) + HAUT * haut * (.24 if creux else .30))
        def poser(q, r, dt, bords):
            nrm = (q[1] - q[0]).cross(q[2] - q[0]).normalized()
            self.face(q, r, [1.10 + ton + dt + nrm.dot(JOUR) * 1.05 + b for b in bords])
        for i in range(n):
            j = (i + 1) % n
            if self.loin:
                poser([sommet, bord[i], bord[j]], role_haut if role_haut and i % 2 else role, .10, (-.7, .35, .35))
                continue
            poser([sommet, milieu[i], milieu[j]], role_haut or role, .35 if role_haut else -.05, (-.5, .15, .15) if role_haut else (-1.1, .05, .05))
            poser([milieu[i], bord[i], bord[j], milieu[j]], role, .05 + .18 * (i % 2), (-.05, .60 - .5 * (i % 2), .60 - .5 * (j % 2), -.05))
        if not self.loin:
            bas = p + HAUT * haut * .10
            for i in range(0, n, 2):
                self.face([bas, bord[(i + 2) % n], bord[(i + 1) % n], bord[i]], role, 0)

    def etage(self, p, rayon, haut, chute, pointes, tour=0., role="feuillage", jeu=.18, ton=0):
        """un étage de conifère : jupe étoilée qui tombe, dessous sombre"""
        p = V(p)
        n = max(5, pointes - 2 * self.loin) * 2
        sommet = p + HAUT * haut
        bord = []
        for i in range(n):
            a = tour + TAU * i / n
            r = rayon * ((1 if i % 2 == 0 else .68) + self.r.uniform(-jeu, jeu) * (i % 2 == 0))
            bord.append(p + V((math.cos(a) * r, math.sin(a) * r, -chute * (1 if i % 2 == 0 else .25))))
        for i in range(n):
            a, b = bord[i], bord[(i + 1) % n]
            nrm = (a - sommet).cross(b - sommet).normalized()
            self.face([sommet, a, b], role, 1.6 + ton - nrm.x * .8 - nrm.y * 1.0 + (i % 2) * .5)
        if not self.loin:
            bas = p + HAUT * haut * .12
            for i in range(0, n, 2):
                self.face([bas, bord[(i + 2) % n], bord[i]], role, 0)

    # ------------------------------------------------------------ roches
    def bloc(self, centre, taille, tour=0., penche=(0., 0.), n=13, carre=.62, coupes=(), mousse=0., role="roche"):
        """masse convexe anguleuse. `coupes` : plans (normale, distance) qui la fendent et laissent une face de cassure"""
        b = bmesh.new()
        t = V(taille)
        for i in range(n):
            d = V((self.r.gauss(0, 1), self.r.gauss(0, 1), self.r.gauss(0, 1))).normalized()
            k = max(abs(d.x), abs(d.y), abs(d.z))
            d = d.lerp(d / k, carre) * self.r.uniform(.9, 1.05)
            b.verts.new((d.x * t.x, d.y * t.y, d.z * t.z))
        bmesh.ops.convex_hull(b, input=b.verts)
        bmesh.ops.delete(b, geom=[v for v in b.verts if not v.link_faces], context="VERTS")
        bmesh.ops.dissolve_limit(b, angle_limit=math.radians(17 if not self.loin else 30), verts=b.verts, edges=b.edges)
        frais = b.faces.layers.int.new("cassure")
        for normale, distance in coupes:
            avant = set(b.faces)
            q = V(normale).normalized()
            bmesh.ops.bisect_plane(b, geom=list(b.verts) + list(b.edges) + list(b.faces), plane_co=q * distance, plane_no=q, clear_outer=True)
            bords = [e for e in b.edges if e.is_boundary]
            if bords:
                for f in bmesh.ops.holes_fill(b, edges=bords, sides=0)["faces"]:
                    f[frais] = 1
        bmesh.ops.recalc_face_normals(b, faces=b.faces)
        M = Matrix.Translation(V(centre)) @ Matrix.Rotation(tour, 4, "Z") @ Matrix.Rotation(penche[0], 4, "X") @ Matrix.Rotation(penche[1], 4, "Y")
        b.transform(M)
        b.normal_update()
        for f in b.faces:
            m, nn = f.calc_center_median(), f.normal
            if m.z < -.05 and nn.z < .2 and max(v.co.z for v in f.verts) < .02:
                continue
            ton = 1.35 + nn.z * 1.35 - nn.x * .55 - nn.y * .6 + self.r.uniform(-.25, .25)
            vert = mousse and nn.z > .62 and self.r.random() < mousse
            self.face([v.co.copy() for v in f.verts], "mousse" if vert else "cassure" if f[frais] else role, ton)
        b.free()

    def rocher(self, centre, taille, tour=0., penche=(0., 0.), relief=.3, carre=.45, strates=0, coiffe=0., role="roche", fin=3, clair=0.):
        """Rocher à facettes irrégulières. `strates` : nombre de bancs qui le découpent en gradins. `coiffe` : part du dessus
        recouverte d'herbe ou de neige (rôle « mousse »), d'un seul tenant."""
        b = bmesh.new()
        t, g = V(taille), self.r.random() * 90
        bmesh.ops.create_icosphere(b, subdivisions=max(1, fin - self.loin), radius=1)
        for v in b.verts:
            d = v.co.normalized()
            k = max(abs(d.x), abs(d.y), abs(d.z))
            q = d.lerp(d / k, carre)
            r = 1 + relief * noise.noise(d * 1.25 + V((g, 0, 0))) + relief * .55 * noise.noise(d * 2.7 + V((0, g, 0)))
            z = q.z
            if strates:
                e = z * strates * .5 + noise.noise(V((d.x, d.y, 0)) * 1.4 + V((0, 0, g))) * .35
                banc = math.floor(e)
                z = z * .45 + .55 * (banc + min(1, (e - banc) * 2.4)) / (strates * .5)
                r *= 1 - .10 * (banc % 2) - .05 * max(0, banc)
            v.co = V((q.x * r * t.x, q.y * r * t.y, z * (r if not strates else 1) * t.z))
        bmesh.ops.dissolve_limit(b, angle_limit=math.radians(13 if not self.loin else 22), verts=b.verts, edges=b.edges)
        M = Matrix.Translation(V(centre)) @ Matrix.Rotation(tour, 4, "Z") @ Matrix.Rotation(penche[0], 4, "X") @ Matrix.Rotation(penche[1], 4, "Y")
        b.transform(M)
        bmesh.ops.triangulate(b, faces=[f for f in b.faces if len(f.verts) > 4])
        b.normal_update()
        haut = max(v.co.z for v in b.verts)
        base = max(0., min(v.co.z for v in b.verts))
        for f in b.faces:
            m, n = f.calc_center_median(), f.normal
            if max(v.co.z for v in f.verts) < .0:
                continue
            h = (m.z - base) / max(.01, haut - base)
            vert = coiffe and n.z > .5 and h > 1 - coiffe + .12 * noise.noise(m * 1.7 + V((g, 0, 0)))
            ton = .95 + 1.15 * n.dot(JOUR) + .75 * h + clair + .22 * noise.noise(m * 1.9 + V((0, g, 0)))
            self.face([v.co.copy() for v in f.verts], "mousse" if vert else "cassure" if n.dot(JOUR) > .82 and not vert else role, ton + .35 * bool(vert))
        b.free()

    def epi(self, p, angle, ecart, long, large, role, ton):
        """hampe fleurie : une petite pointe à trois côtés"""
        p, u = V(p), V((math.cos(angle) * math.sin(ecart), math.sin(angle) * math.sin(ecart), math.cos(ecart)))
        w = u.cross(V((0, 1, 0)) if abs(u.y) < .9 else V((1, 0, 0))).normalized()
        x, bout = u.cross(w), p + u * long
        pied = [p + u * long * .30 + (w * math.cos(TAU * k / 3) + x * math.sin(TAU * k / 3)) * large for k in range(3)]
        for k in range(3):
            a, b = pied[k], pied[(k + 1) % 3]
            n = (b - a).cross(bout - a).normalized()
            self.face([a, b, bout], role, ton + n.dot(JOUR) * .8)

    # ------------------------------------------------------------ sortie
    def finir(self):
        self._masses()
        self._houppiers()
        self.masses, self.lobes = [], []
        return self
