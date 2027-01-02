"""Tracé d'un parking à partir d'un arbre de voies : places, manœuvres, marche à pied et sols viennent des mêmes lignes.

Repère du modèle : x vers l'est, y vers le nord (la route en y = BORD), z vers le haut. Une voie part d'une autre voie et
s'en éloigne. Voie en impasse : on ressort par le même chemin. Voie à sens unique : on fait la boucle et on ressort plus loin.
Rien ici ne dépend de Blender : l'atelier modèle ces places, le moteur suit ces trajets, le contrôle relit les deux."""
import math

from .. import parking as base

BORD, SOL, ETAGE, LONG, LARGE = base.BORD, base.SOL, base.ETAGE, base.LONG, base.LARGE
AXE, PIETONS = -4.1, base.PIETONS            # la rampe d'accès et le passage piéton ne bougent jamais
# le moteur garde 1,07 m entre l'axe d'une voiture et un marcheur, qui s'écarte lui-même de 20 cm : QUAI - .2 - FILET doit rester au-dessus,
# sinon chaque piéton arrête toutes les voitures de sa voie
PAS, RANG, QUAI, FILET = 2.05, 3.37, 1.43, 0.08      # entraxe de deux places, recul d'une place, marche au bord de la voie, conduite à droite
DOUBLE, SIMPLE = 2.05, 1.8                   # demi-largeur d'une voie à deux files, d'une voie simple
RECUL, BOUT = 1.5, 3.2                       # marche arrière, longueur de voie utile après la dernière place
DEPART, MINI = 8, 3                          # places de la première rangée : huit suffisent pour qu'une voiture arrive toutes les trente secondes ; une rangée n'ouvre jamais avec moins de trois places


def dist(a, b):
    return math.hypot(a[0] - b[0], a[1] - b[1])


def arc(cx, cy, r, a0, a1, z0=SOL, z1=None, pas=12):
    """points d'un arc, angles en degrés, montée régulière de z0 à z1"""
    z1 = z0 if z1 is None else z1
    n = max(2, math.ceil(abs(a1 - a0) / pas))
    return [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cy + r * math.sin(math.radians(a0 + (a1 - a0) * i / n)), z0 + (z1 - z0) * i / n) for i in range(n + 1)]


class Ligne:
    """polyligne au sol ; distances mesurées à plat"""

    def __init__(self, pts):
        self.p = [tuple(p) if len(p) == 3 else (*p, SOL) for p in pts]
        self.c = [0.0]
        for a, b in zip(self.p, self.p[1:]):
            self.c.append(self.c[-1] + dist(a, b))
        self.l = self.c[-1]

    def seg(self, t):
        t = min(max(t, 0), self.l)
        for k in range(1, len(self.c)):
            if t <= self.c[k] + 1e-9 and self.c[k] - self.c[k - 1] > 1e-9:
                return k, (t - self.c[k - 1]) / (self.c[k] - self.c[k - 1])
        return len(self.c) - 1, 1.0

    def a(self, t):
        k, u = self.seg(t)
        return tuple(self.p[k - 1][i] + (self.p[k][i] - self.p[k - 1][i]) * u for i in range(3))

    def cap(self, t):
        """direction moyenne autour de t : une place sur un arc regarde le centre, pas le côté d'une facette"""
        a, b = self.a(t - .35), self.a(t + .35)
        h = dist(a, b) or 1
        return (b[0] - a[0]) / h, (b[1] - a[1]) / h

    def bout(self, t0, t1):
        """portion de t0 à t1, dans le sens demandé"""
        if t1 < t0:
            return self.bout(t1, t0)[::-1]
        return [self.a(t0)] + [p for p, c in zip(self.p, self.c) if t0 + 1e-6 < c < t1 - 1e-6] + [self.a(t1)]

    def proche(self, x, y):
        """(distance, abscisse) du point le plus proche"""
        r = (1e9, 0)
        for a, b, c in zip(self.p, self.p[1:], self.c):
            dx, dy = b[0] - a[0], b[1] - a[1]
            n = dx * dx + dy * dy
            if n < 1e-9:
                continue
            u = max(0, min(1, ((x - a[0]) * dx + (y - a[1]) * dy) / n))
            r = min(r, (math.hypot(x - a[0] - dx * u, y - a[1] - dy * u), c + math.sqrt(n) * u))
        return r


def decaler(pts, ecarts):
    """la même ligne, à droite de chaque segment ; les coins restent francs, le moteur les arrondit"""
    P = [pts[0]]
    E = []
    for a, b, e in zip(pts, pts[1:], ecarts):
        if dist(a, b) > 1e-4:
            P.append(b)
            E.append(e)
    U = [((b[0] - a[0]) / dist(a, b), (b[1] - a[1]) / dist(a, b)) for a, b in zip(P, P[1:])]
    r = [(P[0][0] + U[0][1] * E[0], P[0][1] - U[0][0] * E[0], P[0][2])]
    for p, u, v, e, f in zip(P[1:], U, U[1:], E, E[1:]):
        a, b = (p[0] + u[1] * e, p[1] - u[0] * e), (p[0] + v[1] * f, p[1] - v[0] * f)
        x = u[0] * v[1] - u[1] * v[0]
        if abs(x) > (.05 if abs(e - f) < .01 else .6):
            t = ((b[0] - a[0]) * v[1] - (b[1] - a[1]) * v[0]) / x
            r.append((a[0] + u[0] * t, a[1] + u[1] * t, p[2]))
        else:
            r.append(((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, p[2]))
    r.append((P[-1][0] + U[-1][1] * E[-1], P[-1][1] - U[-1][0] * E[-1], P[-1][2]))
    return r


class Voie:
    """cotes : 'g', 'd' ou 'gd' (côtés garnis de places en s'éloignant de l'entrée). angle : 90 = bataille, 60 = épi.
    quai : ligne suivie à pied ; pied : [(abscisse sur le quai, chemin jusqu'à la route)]. saute : un îlot planté toutes les n places.
    libre : cheminements qu'aucune place ne peut border de près ; par défaut, tous les chemins de `pied`.
    relais : au-delà de cette abscisse, les places ouvrent après la voie suivante. Une longue allée sans issue met trop de temps à se vider."""

    def __init__(self, nom, pts, parent=None, entre=None, sort=None, cotes="gd", unique=False, double=False, rang=0, angle=90,
                 quai=None, pied=(), saute=0, debut=0.0, places=True, relais=math.inf, libre=None):
        self.nom, self.ligne, self.parent, self.unique, self.double = nom, Ligne(pts), parent, unique, double
        self.entre = entre if entre is not None else (parent.ligne.l if parent else 0)
        self.sort = sort if sort is not None else self.entre
        self.cotes, self.rang, self.angle, self.pied, self.saute, self.debut = cotes if places else "", rang, angle, list(pied), saute, debut
        self.libre = [suite for _, suite in pied] if libre is None else libre
        self.relais = relais
        self.quai = Ligne(quai) if quai else self.ligne
        self.demi = DOUBLE if double else SIMPLE

    def aller(self, t):
        """[(point, écart à droite du segment qui y mène)] depuis la route"""
        l = self.parent.aller(self.entre) if self.parent else []
        q = self.ligne.bout(0, t)
        e = 1.0 if self.double else FILET
        return l + [(p, e) for p in (q[1:] if l and dist(l[-1][0], q[0]) < .6 else q)]

    def retour(self, t):
        """depuis l'abscisse t jusqu'à la route"""
        e = 1.0 if self.double else FILET
        q = self.ligne.bout(t, self.ligne.l) if self.unique else self.ligne.bout(t, 0)
        l = [(p, e) for p in q]
        if not self.parent:
            return l
        m = self.parent.retour(self.sort)
        return l + (m[1:] if dist(l[-1][0], m[0][0]) < .6 else m)


def _chemin(l):
    return decaler([p for p, _ in l], [e for _, e in l[1:]])


class Place:
    __slots__ = ("id", "x", "y", "z", "ax", "ay", "voie", "t", "cote", "k", "ordre", "poteau", "rangee")

    def __init__(self, id_, s, a, voie, t, cote, k):
        self.id, (self.x, self.y, self.z), (self.ax, self.ay) = id_, s, a
        self.voie, self.t, self.cote, self.k, self.ordre, self.poteau, self.rangee = voie, t, cote, k, 0, False, 0

    @property
    def coins(self):
        return base._coins(self.x, self.y, self.ax, self.ay)

    @property
    def cap(self):
        """degrés boussole : 0 = nord, 90 = est"""
        return math.degrees(math.atan2(self.ax, self.ay))


def _place(v, cote, t):
    """(place à l'abscisse t de ce côté de la voie, entraxe jusqu'à la suivante), ou (None, entraxe) si le sol ou le virage l'interdit"""
    L, th = v.ligne, math.radians(v.angle)
    prof = QUAI + .44 + LONG / 2 * math.sin(th) + LARGE / 2 * abs(math.cos(th)) if v.angle != 90 else RANG
    s = 1 if cote == "g" else -1
    f, u = L.a(t), L.cap(t)
    avant, apres = L.cap(t - .8), L.cap(t + .8)
    tour = abs(math.degrees(math.asin(max(-1, min(1, avant[0] * apres[1] - avant[1] * apres[0])))))
    plat = abs(L.a(t - 1.7)[2] - L.a(t + 1.7)[2]) < .02
    pas = PAS / math.sin(th) * (1.11 if v.angle != 90 and cote == "d" else 1)      # en épi à droite, la voiture coupe plus large
    if tour > 2:                                 # sur un arc, les places s'écartent en éventail : l'entraxe se mesure là où elles sont le plus serrées
        rayon = 1.6 / math.radians(tour)
        gauche = avant[0] * apres[1] > avant[1] * apres[0]
        serre = rayon - s * prof * 1.0 - 1.48 if (s > 0) == gauche else rayon + prof - 1.48
        pas = max(PAS * .92, 1.9 * rayon / serre) if serre > 1.5 else 99
    if t < v.debut or not plat or pas > 9:
        return None, pas
    n = (-u[1] * s, u[0] * s)
    a = (n[0] * math.sin(th) + u[0] * math.cos(th), n[1] * math.sin(th) + u[1] * math.cos(th))
    d = prof / math.sin(th)
    return Place(0, (f[0] + a[0] * d, f[1] + a[1] * d, f[2]), a, v, t, s, 0), pas


def _serre(p, q):
    """voisines trop proches pour ouvrir une portière et reculer : 2 m d'axe en axe dans une rangée droite, 1,9 m au plus étroit d'un éventail"""
    m = .26 if p.ax * q.ax + p.ay * q.ay > math.cos(math.radians(6)) else .21
    return base.se_touchent(base._coins(p.x, p.y, p.ax, p.ay, m), base._coins(q.x, q.y, q.ax, q.ay, m))


def _tourne(p, q):
    return dist((p.x, p.y), (q.x, q.y)) > 3.25 or p.ax * q.ax + p.ay * q.ay < math.cos(math.radians(32))


def _files(v, cote, libre, grille=None):
    """rangées possibles d'un côté d'une voie : chacune commence contre l'obstacle précédent et se remplit sans trou. Une grille
    commune met les places d'en face dans le même alignement. `saute` laisse un îlot planté toutes les n places."""
    fin = v.ligne.l - (1.2 if v.unique else BOUT)
    R, t, vide, attendu = [], v.debut, True, 0
    while t <= fin + 1e-6:
        if vide and grille is not None:
            t = max(t, grille + math.ceil((t - grille) / PAS - 1e-6) * PAS)
            if t > fin + 1e-6:
                break
        p, pas = _place(v, cote, t)
        if p is None or not libre(p) or R and any(_serre(p, q) for q in R[-1][-2:]):
            t += PAS if vide and grille is not None else .1
            vide = vide or t - attendu > .5              # un petit décalage reste dans la rangée, un vrai trou en ouvre une autre
            continue
        if vide or _tourne(p, R[-1][-1]):        # au coin d'une boucle, le côté suivant est une autre rangée
            R.append([])
        R[-1].append(p)
        t += pas
        vide, attendu = False, t
        if v.saute and len(R[-1]) == v.saute:
            t, vide = t + PAS, True
    return [r for r in R if len(r) >= MINI]


def droite(places):
    """toutes les voitures regardent-elles du même côté ?"""
    return all(p.ax * places[0].ax + p.ay * places[0].ay > math.cos(math.radians(8)) for p in places)


def trajets(p):
    """(arrivée, marche arrière, départ, piéton) d'une place"""
    v, L = p.voie, p.voie.ligne
    f, u = L.a(p.t), L.cap(p.t)
    e = 1.0 if v.double else FILET
    direct = v.parent and p.t < 2.2 and p.ax * v.parent.ligne.cap(v.entre)[0] + p.ay * v.parent.ligne.cap(v.entre)[1] > .7
    if direct:                                   # la place est en face de l'accès : on y entre tout droit
        va = _chemin(v.parent.aller(max(.5, v.entre - 1.5)))
    else:
        va = _chemin(v.aller(max(.05, p.t - (1.0 if v.angle == 90 else .3))))
    va += [(f[0] + p.ax, f[1] + p.ay, f[2]), (p.x, p.y, p.z)]
    if v.unique:                                 # nez dans le sens de la boucle : on recule vers l'arrière puis on continue
        w, t1 = (-u[0], -u[1]), max(.02, p.t - RECUL)
        droite = (u[1] * e, -u[0] * e)
    else:
        w, t1 = u, p.t + RECUL
        droite = (-u[1] * e, u[0] * e)
    part = _chemin(v.retour(t1))
    q = part[0]
    recule = [(p.x, p.y, p.z), (f[0] + droite[0], f[1] + droite[1], f[2]), q]
    return _net(va), _net(recule), _net(part), pieton(p)


def pieton(p):
    v, Q = p.voie, p.voie.quai
    dx, dy = (p.ay, -p.ax) if not p.poteau else (-p.ay, p.ax)       # portière de droite, sauf si un poteau est là
    ecart = 1.025 if v.angle == 90 else 1.15                          # en épi, la voiture finit son virage en se garant
    porte = (p.x + dx * ecart - p.ax * .55, p.y + dy * ecart - p.ay * .55)
    d, t = Q.proche(*porte)
    f, u = Q.a(t), Q.cap(t)
    s = 1 if (porte[0] - f[0]) * -u[1] + (porte[1] - f[1]) * u[0] > 0 else -1
    # on suit l'axe de la voiture jusqu'au bord de la voie
    k = max(0, (d - QUAI) / max(.3, abs(p.ax * -u[1] * s + p.ay * u[0] * s)))
    r = [(*porte, p.z), (porte[0] - p.ax * k, porte[1] - p.ay * k, p.z)]
    t0 = Q.proche(r[1][0], r[1][1])[1]
    choix = []
    for tp, suite in v.pied:
        choix.append((abs(tp - t0) + Ligne(suite).l, tp, suite))
    _, tp, suite = min(choix, key=lambda c: c[0])
    if abs(tp - t0) > .05:
        q = Q.bout(t0, tp)
        r += [(x, y, z) for x, y, z in decaler(q, [-s * QUAI if tp > t0 else s * QUAI] * (len(q) - 1))]
    return _net(r + list(suite), .12)


def _net(l, mini=.05):
    r = [l[0]]
    for p in l[1:]:
        if dist(p, r[-1]) > mini or abs(p[2] - r[-1][2]) > .05:
            r.append(p)
        elif p is l[-1]:
            r[-1] = p
    return [tuple(round(c, 3) for c in p) for p in r]


# -------------------------------------------------------------------- choix des places
def _coin_dans(p, l, demi, z=True):
    """le rectangle de la place mord-il sur le couloir de cette ligne ?"""
    C = base._coins(p.x, p.y, p.ax, p.ay, .06)
    essais = C + [((C[i][0] + C[(i + 1) % 4][0]) / 2, (C[i][1] + C[(i + 1) % 4][1]) / 2) for i in range(4)] + [(p.x, p.y)]
    for x, y in essais:
        d, t = l.proche(x, y)
        if d < demi and (not z or abs(l.a(t)[2] - p.z) < 1.7):
            return True
    return False


def _gene(p, q):
    if abs(p.z - q.z) > 1.7 or math.hypot(p.x - q.x, p.y - q.y) > 3.6:
        return False
    return base.se_touchent(base._coins(p.x, p.y, p.ax, p.ay, .09), base._coins(q.x, q.y, q.ax, q.ay, .09))


def retenir(voies):
    """rangées compatibles entre elles, avec les voies et les cheminements, puis avec toutes les manœuvres, dans leur ordre d'ouverture.

    Le parking se remplit rangée après rangée : la première est droite, d'un seul tenant et proche du passage piéton. Chaque place
    porte son rang d'ouverture, donc un niveau ne fait jamais que compléter une rangée ou en commencer une autre à côté."""
    marches = [Ligne(suite) for v in voies for suite in v.libre]
    rangees = []
    for no, v in enumerate(voies):
        def libre(p):
            return (p.y + 1.5 * abs(p.ay) + .75 * abs(p.ax) <= BORD - .35 and v.ligne.proche(p.x, p.y)[0] >= 2.4
                    and not any(_coin_dans(p, w.ligne, w.demi - .08) for w in voies if w is not v) and not any(_coin_dans(p, m, .82) for m in marches)
                    and not any(_gene(p, q) for r in rangees for q in r))
        essais = {c: _files(v, c, libre) for c in v.cotes}
        longue = max((r for R in essais.values() for r in R), key=len, default=None)
        for c in v.cotes:
            R = essais[c]
            if longue and longue not in R and v.angle == 90 and len(v.ligne.p) == 2:
                aligne = _files(v, c, libre, longue[0].t % PAS)
                R = aligne if sum(map(len, aligne)) >= sum(map(len, R)) else R
            for r in R:
                rangees += [r]
        k = 0
        for r in rangees:
            if r[0].voie is v:
                for p in r:
                    p.k, p.id = k, (no + 1) * 1000 + k * 2 + (p.cote < 0)
                    k += 1
                k += 1
    # une place qui gêne la manœuvre d'une autre s'en va, en rognant de préférence le bout d'une rangée
    P = [p for r in rangees for p in r]
    touche = {p.id: heurts(p, P) for p in P}
    par = {p.id: p for p in P}
    while any(touche.values()):
        gene = {}
        for i, q in touche.items():
            for j in q:
                gene.setdefault(j, set()).add(i)
                gene.setdefault(i, set())

        def bout(i):
            r = next(r for r in rangees if par[i] in r)
            return min(r.index(par[i]), len(r) - 1 - r.index(par[i]))
        pire = max(gene, key=lambda i: (len(gene[i]) - .6 * bout(i), i))
        del touche[pire]
        for q in touche.values():
            q.discard(pire)
        rangees = [m for r in rangees for m in _couper(r, par[pire]) if m]
        for r in [r for r in rangees if len(r) < MINI]:
            for p in r:
                touche.pop(p.id, None)
                for q in touche.values():
                    q.discard(p.id)
        rangees = [r for r in rangees if len(r) >= MINI]
    return _ordonner(rangees)


def _couper(r, p):
    if p not in r:
        return [r]
    i = r.index(p)
    return [r[:i], r[i + 1:]]


def _ordonner(rangees):
    """rangées dans l'ordre d'ouverture ; chacune part du bout le plus proche du passage piéton"""
    marche = {p.id: Ligne(pieton(p)).l for r in rangees for p in r}
    R = []
    for r in rangees:
        v = r[0].voie
        loin = [p for p in r if p.t > v.relais]
        for q, retard in ((r[:len(r) - len(loin)], 0), (loin, 1.5)) if len(loin) >= MINI and len(r) - len(loin) >= MINI else ((r, 0),):
            q = q if marche[q[0].id] <= marche[q[-1].id] else q[::-1]
            R.append((v.rang + retard, marche[q[0].id], q))
    R.sort(key=lambda e: (e[0], round(e[1], 2), e[2][0].id))
    depart = next((e for e in R if len(e[2]) >= DEPART and droite(e[2][:DEPART])), None)
    if depart:
        R.remove(depart)
        R.insert(0, depart)
    P = [p for _, _, r in R for p in r]
    for k, p in enumerate(P):
        p.ordre = k
    for n, (_, _, r) in enumerate(R):
        for p in r:
            p.rangee = n
    return P


def heurts(p, P):
    """identifiants des voitures garées que cette place ferait toucher, à pied ou au volant"""
    va, recule, part, pied = trajets(p)
    r = set()
    autres = [(q, q.coins) for q in P if q is not p]
    for l in (va, recule, part):
        for x, y, z, ux, uy in base.conduite(l, .1):      # à 30 cm, le coin d'une voiture qui tourne passait inaperçu
            pres = [(q, c) for q, c in autres if abs(q.z - z) < 1.3 and abs(q.x - x) + abs(q.y - y) < 4.7 and q.id not in r]
            if pres:
                c0 = base._coins(x, y, ux, uy, .03)
                r |= {q.id for q, c in pres if base.se_touchent(c0, c)}
    for x, y, z in marcheurs(pied):
        for q in P:
            if abs(q.z - z) < 1.35 and q.id not in r and base.distance_voiture(x, y, q.x, q.y, q.ax, q.ay) < CORPS + .03:
                r.add(q.id)
    return r


CORPS = .17                    # demi-largeur d'un visiteur


def marcheurs(pied, grain=.1):
    """où passent vraiment les visiteurs, à l'aller puis au retour : comme `Trail` dans le moteur, chacun tient sa droite à 20 cm
    de l'axe dès qu'il s'est éloigné de sa voiture, et le regard, lissé sur un mètre, lui fait couper les virages"""
    r = []
    for l, retour in ((pied, False), (pied[::-1], True)):
        L = Ligne(l)
        n = math.ceil(L.l / grain) + 2
        cote, cap = [], []
        for i in range(n):
            d = min(i * grain, L.l)
            a, b = L.a(min(L.l, i * grain + .5)), L.a(max(0, min(L.l, i * grain - .5)))
            h = math.hypot(a[0] - b[0], a[1] - b[1])
            p, q, s = L.a(max(0, d - .4)), L.a(d), L.a(min(L.l, d + .4))
            u, v = (q[0] - p[0], q[1] - p[1]), (s[0] - q[0], s[1] - q[1])
            retourne = u[0] * v[0] + u[1] * v[1] < -.3 * math.hypot(*u) * math.hypot(*v) and math.hypot(*u) * math.hypot(*v) > 0
            cote.append(0 if retourne or abs(a[2] - b[2]) > .05 or (L.l - i * grain if retour else i * grain) < 1.6 else .06 if L.a(d)[2] > 1 else .2)
            cap.append(((a[0] - b[0]) / h, (a[1] - b[1]) / h) if h > .1 else cap[-1] if cap else (0, 1))
        for i in range(1, n):
            cote[i] = min(cote[i], cote[i - 1] + .025)
        for i in range(n - 2, -1, -1):
            cote[i] = min(cote[i], cote[i + 1] + .025)
        for i in range(n):
            x, y, z = L.a(min(i * grain, L.l))
            r.append((x + cap[i][1] * cote[i], y - cap[i][0] * cote[i], z))
    return r
