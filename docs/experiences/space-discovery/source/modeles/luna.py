"""Luna : piste annulaire et camp de prospection. Coordonnées en mètres."""
import math
import communs
from gabarits import gabarit, part, s, emit, box, boule, tube, cyl, employe, place


def _relief(x, y, couches, dessus, faces=20):
    """Coque continue. Chaque section définit le parement jusqu'à la suivante."""
    pts, polys, couleurs = [], [], []
    for i, (z, rx, ry, teinte) in enumerate(couches):
        for k in range(faces):
            a = math.tau * k / faces
            pts.append((x + rx * math.cos(a), y + ry * math.sin(a), z))
            if i + 1 < len(couches):
                p = i * faces + k
                q = i * faces + (k + 1) % faces
                polys.append((p, q, q + faces, p + faces))
                couleurs.append(teinte if isinstance(teinte, str) else teinte[k % len(teinte)])
    polys.extend([tuple(reversed(range(faces))), tuple(range(len(pts) - faces, len(pts)))])
    emit(pts, polys, couleurs + ['nuit', dessus], detail=0)


def _piste(n):
    """Les bandes de couleur et le trajet partagent les mêmes sections."""
    pts, polys, couleurs, voie = [], [], [], []
    N = 72
    for i in range(N):
        a = -math.pi / 2 - math.tau * i / N
        u, v = math.cos(a), math.sin(a)
        x, y = 6.4 * u, .75 + 4.8 * v
        m = min(1., max(0., (v + .74) / 1.48))
        z = .008 + m * m * (3 - 2 * m) * (.55 + .52 * n)
        voie.append((x, y, z))
        dx, dy = u / 6.4, v / 4.8
        norm = math.hypot(dx, dy)
        bande = 'orange' if (i // 3) % 2 else 'ivoire'
        seuil = 'chaud' if n == 5 and i % 3 == 0 else 'turquoise'
        profil = [(-1.04, 0, 'nuit'), (-1.04, z, bande), (-.88, z, 'nuit'),
                  (-.76, z, 'ardoise'), (.76, z, 'nuit'), (.88, z, seuil),
                  (1.04, z, 'turquoise'), (1.04, 0, 'nuit')]
        for j, (d, h, teinte) in enumerate(profil):
            pts.append((x + d * dx / norm, y + d * dy / norm, h))
            p, q = i * 8 + j, i * 8 + (j + 1) % 8
            polys.append((p, q, (q + 8) % (8*N), (p + 8) % (8*N)))
            couleurs.append(teinte)
    emit(pts, polys, couleurs, detail=0)
    return voie[4:-3]


@gabarit('luna')
def luna(n):
    with part('Anneau de régolithe'):
        voie = _piste(n)
    a, b = voie[0], voie[-1]
    for _ in range(s.k):
        place(voie, [(a[0], s.F + 1.2, 0)], [(b[0], s.F + 1.2, 0)],
              lane=0, pose='pilote', mode='piste', prop=s.i['monture'])
    employe(0, s.F + .85)
    h = .32 + .38 * n
    with part('Cratère des cadets'):
        _relief(0, .75, [
            (0, 4.62, 3.14, ['acier', 'ardoise', 'acier', 'argent']),
            (h, 3.97, 2.71, ['neige', 'argent', 'calcaire3']),
            (h+.34, 3.74, 2.53, 'beton3'),
            (h+.34, 3.25, 2.14, 'ardoise'),
            (h, 3.02, 1.91, 'nuit')], 'acier', 24)
        # Capsule de la base et sa verrière panoramique
        r = .69 + .14 * n
        _relief(0, .75, [
            (h, r, r, 'nuit'), (h+.23, r+.06, r+.06, 'orange'),
            (h+.37, r+.06, r+.06, 'ivoire'),
            (h+.65, r, r, ['cobalt', 'nuit', 'nuit', 'turquoise', 'ivoire']),
            (h+1.16, r, r, 'ivoire'), (h+1.36, r+.08, r+.08, 'nuit')],
            'nuit')
        boule((0, .75, h+1.36), r-.05, 'onde2', 16, 5, (1, 1, .74), True)
        if n >= 2:
            _relief(-2.14, .75, [
                (h, .43, .43, 'orange'), (h+.35, .29, .29, 'nuit'),
                (h+.35, .12, .12, 'argent'), (h+2, .12, .12, 'nuit'),
                (h+2.55, .82, .82, 'orange'), (h+2.65, .82, .82, 'ivoire'),
                (h+2.65, .74, .74, 'ivoire'), (h+2.14, .09, .09, 'nuit')],
                'turquoise', 16)
        if n >= 3:
            _relief(2.12, .75, [
                (h, .56, .56, 'nuit'), (h+.22, .58, .58, 'ivoire'),
                (h+1.25, .53, .53, 'orange'), (h+1.48, .55, .55, 'nuit'),
                (h+1.61, .48, .48, 'nuit')], 'ivoire', 12)
            boule((2.12, .75, h+1.61), .36, 'lueur', 12, 4, demi=True)
    if n >= 4:
        with part('Portique de contrôle'):
            y = s.F + .78
            haut = 2.85 + .48 * (n-4)
            for x in (-5.53, 5.53):
                box((x, y, haut/2), (.48, .69, haut), 'orange', b=.07)
            box((0, y, haut+.24), (11.98, 1.12, .48), 'ivoire', b=.12)
            for i in range(-4, 5):
                box((1.12*i, y, haut+.54), (1.02, .78, .12),
                    'turquoise' if i % 2 else 'nuit', b=.02)
    if n == 5:
        with part('Balises de course'):
            for x in (-6.62, 6.62):
                for y in (-4.65, 5.96):
                    cyl((x,y,0), .25, 2.45, 'orange', 10, r2=.14)
                    cyl((x,y,2.45), .32, .5, 'lueur', 12)
                    cyl((x,y,2.95), .34, .11, 'nuit', 12)


def retour_sonde():
    """Rover à six roues, nez +Y, coffre minéral et mât de télémétrie."""
    box((0, 0, .53), (1.36, 4.12, .42), 'nuit', b=.07)
    box((0, 0, .86), (1.68, 4.52, .24), 'ivoire', b=.06)
    for sg in (-1, 1):
        for y in (-1.54, 0, 1.54):
            def roue(x1, x2, rayon, mat):
                tube([(sg*x1, y, .36), (sg*x2, y, .36)], rayon, mat, 16, False)
            roue(.68, .92, .36, 'noir')
            roue(.92, .96, .24, 'orange')
            roue(.96, .99, .11, 'argent')
        box((sg*.54, 2.29, .86), (.28, .06, .13), 'lueur')
    box((0, 1.35, 1.14), (1.51, 1.54, .32), 'orange', b=.08)
    box((0, 1.35, 1.64), (1.42, 1.43, .68), 'turquoise', b=.13)
    box((0, 1.35, 2.06), (1.55, 1.54, .16), 'ivoire', b=.05)
    for x in (-.41, .41):
        box((x, 1.35, 2.18), (.64, 1.16, .08), 'cobalt')
    _relief(0, -.92, [(.98, .73, .86, 'nuit'), (1.2, .81, .95, 'or_'),
                      (1.42, .78, .92, 'ardoise'), (1.87, .7, .82, 'or_'),
                      (2.03, .61, .77, ['acier', 'beton3', 'nuit']),
                      (2.58, .21, .24, 'nuit')], 'or_', 7)
    cyl((-.51, .33, .98), .06, 1.93, 'argent', 8)
    cyl((-.51, .33, 2.91), .13, .22, 'lueur', 8)


communs.ESCALES['sonde'] = retour_sonde
