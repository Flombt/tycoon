"""Châssis sprint et transporteur de démonstration."""
import communs
import gabarits as G
from kit import box, tube, module


@module
def sprint(m):
    box((0,-.02,.205),(.78,1.25,.17),'anthracite',b=.05)
    box((0,-.69,.235),(.94,.24,.21),m,b=.065)
    box((0,-.53,.39),(.32,.54,.10),'ivoire',rot=(18,0,0))
    box((0,-.53,.45),(.12,.49,.032),m,rot=(18,0,0))
    box((0,.06,.42),(.55,.53,.26),'noir',b=.072)
    box((0,.38,.63),(.54,.16,.51),'nuit',rot=(-12,0,0),b=.05)
    box((0,.635,.37),(.68,.21,.23),'argent')
    for x in (-.39,.39):
        box((x,0,.32),(.19,.62,.22),m,b=.066)
        box((x,0,.445),(.14,.28,.03),'citron')
    for sign in (-1,1):
        for y in (-.50,.50):
            for a,b,r,c in ((.375,.535,.19,'noir'),(.535,.555,.108,'argent'),(.555,.56,.06,m)):
                tube([(sign*a,y,.19),(sign*b,y,.19)],r,c,12)
    tube([(0,-.39,.31),(0,-.29,.62)],.034,'argent',8)
    tube([(-.18,-.29,.62),(.18,-.29,.62)],.038,'anthracite',8)


autre = G.monture


def vehicule(sorte='cheval',m='corail',**kwargs):
    if sorte == 'kart':
        return sprint(m,**kwargs)
    return autre(sorte,m,**kwargs)


def camion():
    communs._plateau('turquoise')
    sprint('citron',at=(0,-.74,.811),yaw=180)
    for j in range(6):
        for r in range(3):
            box(((j-2.5)*.24,1.23+(r-1)*.24,2.07),(.24,.24,.04),
                'noir' if (j+r)%2 else 'ivoire',b=0)
    for side in (-1,1):
        box((side*.735,-.54,.92),(.09,2.74,.22),'corail')
        box((side*.54,1.78,2.15),(.20,.20,.20),'citron')


G.monture=vehicule
communs.ESCALES['ecurie']=camion
