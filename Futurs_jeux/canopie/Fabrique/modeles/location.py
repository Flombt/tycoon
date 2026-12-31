"""Location de harnais : cabines éditables, sans casier dans les trajets des visiteurs."""
import gabarits as G
from gabarits import gabarit


@gabarit('location-harnais')
def location_harnais(n):
    # Les casiers du pavillon commun coupent les accès aux niveaux 3 et 4.
    # On conserve toute la structure et les places, mais on retire cet accessoire.
    casier = G.casier
    G.casier = lambda *args, **kwargs: None
    try:
        G.cabines(n)
    finally:
        G.casier = casier
