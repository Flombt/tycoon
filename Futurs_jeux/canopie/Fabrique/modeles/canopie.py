"""Événement original du parc : la cordée des Aigles, atelier de harnais en bois."""
import communs
from gabarits import box, tube


def cordee_canopie():
    # La base commune fournit les harnais et les mousquetons ; le panneau et les
    # anneaux latéraux propres au parc restent modifiables dans ce fichier.
    communs.cordee()
    box((0, 1.72, .72), (1.5, .12, .55), 'bois', b=.04)
    box((0, 1.79, .72), (1.22, .035, .30), 'ivoire', b=.025)
    for q in (-1, 1):
        tube([(q * .58, 1.80, .48), (q * .58, 1.80, 1.02)], .035, 'argent', 8)
        communs._anneau(q * .58, 1.80, 1.16, .17, .035, 'corail' if q < 0 else 'turquoise', True)


communs.ESCALES['cordee-canopie'] = cordee_canopie
