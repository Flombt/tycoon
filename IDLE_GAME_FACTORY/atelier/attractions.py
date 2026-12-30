"""Volumes éditables et trajet commun des parcours paramétrés."""
from gabarits import V, crv, cyl, emit, garde, gabarit, part, place, poutre, s, toile, tube
from traces import GABARIT, points


@gabarit(GABARIT)
def parcours(n):
    descente = s.i["parcours"]["famille"] == "descente"
    ligne = crv(points(s.i, n), 72)
    demi = .52 if descente else .63
    bords = []
    for signe in (-1, 1):
        bord = []
        for k, point in enumerate(ligne):
            sens = ligne[min(k + 1, len(ligne) - 1)] - ligne[max(0, k - 1)]
            cote = V((sens.y, -sens.x, 0)).normalized()
            bord.append(point + cote * (demi * signe))
        bords.append(bord)
    gauche, droite = bords
    avec_sol = [*gauche, *droite]
    k = len(ligne)
    faces = [(j, j + 1, k + j + 1, k + j) for j in range(k - 1)]
    with part("Tablier" if not descente else "Piste"):
        emit(avec_sol, faces, s.C["a"] if descente else s.C["bo"],
             sens=(0, 0, 1), detail=0)
        for bord in bords:
            tube([q - V((0, 0, .055)) for q in bord], .075, s.C["bs"], 6)
            if descente:
                tube([q + V((0, 0, .10)) for q in bord], .065, s.C["b"], 6)
            else:
                garde(bord[::6], h=.88, m=s.C["bs"], m2=s.C["bm"], corde=True)
    with part("Appuis"):
        for j in range(10, k - 8, 10):
            for q in (gauche[j], droite[j]):
                poutre((q.x, q.y, 0), q - V((0, 0, .03)), .12, .12, s.C["bs"], 0)
                cyl((q.x, q.y, 0), .16, .08, "beton2", 7)
            poutre(gauche[j] - V((0, 0, .12)), droite[j] - V((0, 0, .12)),
                   .12, .12, s.C["bm"], 0)
    if n >= 3:
        with part("Abri de départ"):
            x = ligne[0].x
            for dx in (-.87, .87):
                for dy in (-.57, .57):
                    poutre((x + dx, ligne[0].y + dy, 0), (x + dx, ligne[0].y + dy, 2.45),
                           .085, .085, s.C["bs"], 0)
            toile(x - .95, x + .95, ligne[0].y - .64, ligne[0].y + .64, 2.40, 2.68, s.C["a"])
    entree = [(ligne[0].x, s.F - .45, 0), tuple(ligne[0])]
    sortie = [tuple(ligne[-1]), (ligne[-1].x, s.F - .45, 0)]
    for _ in range(s.k):
        place(ligne, entree, sortie, lane=0, pose="pilote" if descente else "marche",
              prop=s.i.get("monture", "") if descente else "", mode="piste" if descente else "jeu")
