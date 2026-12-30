"""Ajouter la limite de mouillage avant de compiler les trajets simulés."""
from math import hypot, cos, pi


def corriger(fiches):
    count = 0
    for name in ('bains', 'riviere'):
        for index, places in fiches[name].items():
            n = int(index)
            # Une ellipse intérieure au polygone garantit un seuil mouillé.
            if name == 'bains':
                a, b, cy, sides = 3.35+.385*n, 1.69+.266*n, -.34, 40
            else:
                a, b, cy, sides = 5.5+.55*n, 3.26+.36*n, .56, 64
            for place in places:
                for key in ('access', 'leave'):
                    line = place[key]
                    for i in range(0, len(line)-3, 3):
                        dry, wet = line[i:i+3], line[i+3:i+6]
                        if key == 'leave':
                            dry, wet = wet, dry
                        if dry[1] != 0 or wet[1] >= 0:
                            continue
                        x, _, z = dry
                        dx, dz = wet[0]-x, wet[2]-z
                        limit = cos(pi/sides) - .105/min(a,b)
                        lo, hi = 0., 1.
                        for _ in range(30):
                            t = (lo+hi)/2
                            if hypot((x+t*dx)/a, (z+t*dz-cy)/b) > limit:
                                lo = t
                            else:
                                hi = t
                        assert 0 < hi < 1 and (1-hi)*hypot(dx,dz) > .32
                        line[i+3:i+3] = [round(x+hi*dx, 5), 0., round(z+hi*dz, 5)]
                        count += 1
                        break
    if count != 196:
        raise ValueError(f"{count} transitions traitées sur 196")
    return fiches
