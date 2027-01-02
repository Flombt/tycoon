"""Sons originaux, calculés ici : aucune ressource extérieure, donc aucun droit à vérifier.

Une ambiance de fond, une musique en boucle, des boucles propres aux lieux et quelques effets courts.
Le thème choisit la gamme, le tempo, l'instrument et le fond sonore ; le concept peut tout redéfinir
dans "sons" : {"tempo": 92, "gamme": "majeur", "instrument": "marimba", "fond": "mer", "volumes": {"clic": 0.3}}."""
import hashlib
import json
import wave
from pathlib import Path

import numpy as np

from .commun import Refus, ecrire, empreinte, lire

HZ = 32000
GAMMES = {"majeur": (0, 2, 4, 5, 7, 9, 11), "lydien": (0, 2, 4, 6, 7, 9, 11), "dorien": (0, 2, 3, 5, 7, 9, 10), "mixolydien": (0, 2, 4, 5, 7, 9, 10)}
THEMES = {
    "lagon": dict(tempo=96, tonique=60, gamme="majeur", instrument="marimba", fond="mer"),
    "foret": dict(tempo=84, tonique=57, gamme="dorien", instrument="guitare", fond="oiseaux"),
    "ferme": dict(tempo=100, tonique=62, gamme="mixolydien", instrument="guitare", fond="oiseaux"),
    "desert": dict(tempo=88, tonique=57, gamme="mixolydien", instrument="guitare", fond="vent"),
    "fete": dict(tempo=112, tonique=60, gamme="lydien", instrument="boite", fond="foule"),
    "neige": dict(tempo=80, tonique=62, gamme="lydien", instrument="boite", fond="vent"),
}
# clé : volume, repos minimal entre deux lectures (s), voix simultanées
REGLAGES = {
    "musique": (.34, 0, 1), "ambiance": (.30, 0, 1), "lieu-eau": (.34, 0, 1), "lieu-activite": (.26, 0, 1), "lieu-repas": (.22, 0, 1), "lieu-calme": (.12, 0, 1), "lieu-caisse": (.14, 0, 1),
    "clic": (.34, .06, 1), "achat": (.46, .10, 2), "refus": (.30, .25, 1), "ouverture": (.55, .4, 1), "objectif": (.50, .6, 1),
}


def freq(midi):
    return 440 * 2 ** ((midi - 69) / 12)


def note(midi, duree, instrument="marimba", force=1.0, hasard=None):
    n = int(duree * HZ)
    t = np.arange(n) / HZ
    f = freq(midi)
    if instrument == "guitare":              # corde pincée : boucle de retard filtrée
        g = hasard or np.random.default_rng(int(midi * 7 + n))
        p = max(8, int(HZ / f))
        ligne = g.uniform(-1, 1, p)
        ligne = np.convolve(ligne, np.ones(5) / 5, "same")
        y = np.empty(n)
        for k in range(0, n, p):
            m = min(p, n - k)
            y[k:k + m] = ligne[:m]
            ligne = .4975 * (ligne + np.roll(ligne, 1))
        y *= np.exp(-t * 1.3)
        y *= 2.0 / max(1e-9, np.abs(y).max())      # sans cela, la corde reste sous la basse et la mélodie disparaît
    elif instrument == "boite":
        y = (np.sin(2 * np.pi * f * 2 * t) * np.exp(-t * 3.2) + .35 * np.sin(2 * np.pi * f * 5.9 * t) * np.exp(-t * 9) + .16 * np.sin(2 * np.pi * f * 11.2 * t) * np.exp(-t * 18))
    else:                                    # marimba
        y = (np.sin(2 * np.pi * f * t) * np.exp(-t * 4.6) + .32 * np.sin(2 * np.pi * f * 3.93 * t) * np.exp(-t * 13) + .10 * np.sin(2 * np.pi * f * 9.2 * t) * np.exp(-t * 30))
    y[:64] *= np.linspace(0, 1, 64)
    fin = min(n, 900)
    y[-fin:] *= np.linspace(1, 0, fin)
    return y * force


def poser(piste, son, debut):
    """la fin d'un son déborde au début de la boucle : aucune coupure au raccord"""
    k = np.arange(len(son)) + int(debut * HZ)
    np.add.at(piste, k % len(piste), son)


def bruit(n, bas, haut, g):
    """bruit filtré qui boucle exactement, calculé par bandes de fréquences"""
    s = np.fft.rfft(g.standard_normal(n))
    f = np.fft.rfftfreq(n, 1 / HZ)
    s *= 1 / (1 + (bas / np.maximum(f, 1)) ** 4) / (1 + (f / haut) ** 4)
    y = np.fft.irfft(s, n)
    return y / np.abs(y).max()


def houle(n, periodes, g):
    t = np.arange(n) / n
    y = sum(np.sin(2 * np.pi * (k * t + g.random())) / (1 + i * .5) for i, k in enumerate(periodes))
    return (y - y.min()) / (y.max() - y.min())


def musique(q, g):
    temps = 60 / q["tempo"]
    mesures = 16
    n = int(mesures * 4 * temps * HZ)
    gauche, droite = np.zeros(n), np.zeros(n)
    G = GAMMES[q["gamme"]]

    def degre(d):
        return q["tonique"] + 12 * (d // 7) + G[d % 7]
    suite = [0, 4, 5, 3, 0, 4, 3, 4] if q["gamme"] in ("majeur", "lydien") else [0, 3, 0, 4, 0, 3, 6, 4]
    motifs = [[0, None, 2, 4, None, 2, None, 4], [4, None, 2, None, 0, 2, None, None], [0, 2, None, 4, None, 5, 4, None], [2, None, None, 0, None, 2, None, None]]
    for m in range(mesures):
        racine = suite[m % 8]
        d = m * 4 * temps
        for b in (0, 2):                     # basse ronde
            y = note(degre(racine) - 24 + (7 if b and m % 2 else 0), temps * 1.8, "marimba", .55)
            poser(gauche, y, d + b * temps); poser(droite, y, d + b * temps)
        for b, k in ((1, 0), (1, 2), (1, 4), (3, 0), (3, 2), (3, 4)):     # accords légers à contretemps
            y = note(degre(racine + k), temps * 1.4, q["instrument"], .15, g)
            poser(gauche, y * .8, d + b * temps + k * .008); poser(droite, y * .55, d + b * temps + k * .008)
        if m % 8 != 7:                       # la mélodie respire à la fin de chaque phrase
            for b, k in enumerate(motifs[(m + (m // 8)) % 4]):
                if k is None:
                    continue
                y = note(degre(racine + k) + 12, temps * 1.5, q["instrument"], .30 * g.uniform(.8, 1), g)
                poser(gauche, y * .55, d + b * temps / 2); poser(droite, y * .85, d + b * temps / 2)
        for b in range(8):                   # balai discret
            y = bruit(int(.06 * HZ), 3500, 9000, g) * np.exp(-np.arange(int(.06 * HZ)) / HZ * 60) * (.05 if b % 2 else .028)
            poser(gauche, y, d + b * temps / 2); poser(droite, y, d + b * temps / 2)
    return np.stack([gauche, droite], 1)


def ambiance(q, g, secondes=24):
    n = secondes * HZ
    if q["fond"] == "mer":
        y = bruit(n, 180, 1500, g) * (.25 + .75 * houle(n, (3, 5), g) ** 2) * .5 + bruit(n, 1200, 5000, g) * houle(n, (3, 7), g) ** 4 * .22
    elif q["fond"] == "vent":
        y = bruit(n, 120, 700, g) * (.3 + .7 * houle(n, (2, 3, 5), g)) * .55
    elif q["fond"] == "foule":
        y = sum(bruit(n, a, b, g) * (.35 + .65 * houle(n, (7 + i * 4, 11 + i * 3), g)) for i, (a, b) in enumerate(((250, 700), (500, 1300), (900, 2100)))) * .2
    else:
        y = bruit(n, 200, 1100, g) * (.35 + .4 * houle(n, (2, 5), g)) * .22
    if q["fond"] in ("oiseaux", "mer"):
        for _ in range(9 if q["fond"] == "oiseaux" else 4):
            base = g.uniform(2300, 3900) if q["fond"] == "oiseaux" else g.uniform(1300, 1700)
            d = g.uniform(0, secondes)
            for k in range(int(g.integers(2, 5))):
                m = int((.09 if q["fond"] == "oiseaux" else .22) * HZ); t = np.arange(m) / HZ
                pente = g.uniform(-3000, 4000) if q["fond"] == "oiseaux" else -900
                poser(y, np.sin(2 * np.pi * (base * t + pente * t * t)) * np.sin(np.pi * t * HZ / m) ** 2 * .07 * g.uniform(.5, 1), d + k * (.15 if q["fond"] == "oiseaux" else .34))
    return y


def lieu(sorte, g, secondes=10):
    n = secondes * HZ
    if sorte in ("eau", "activite"):
        y = bruit(n, 500, 3800, g) * (.55 + .45 * houle(n, (3, 7, 11), g)) * (.36 if sorte == "eau" else .12)
        for _ in range(26 if sorte == "eau" else 20):      # bulles ou éclaboussures
            m = int(g.uniform(.04, .16) * HZ); t = np.arange(m) / HZ
            f = g.uniform(500, 1500)
            poser(y, np.sin(2 * np.pi * (f * t + f * 2.2 * t * t)) * np.exp(-t * 26) * .16 * g.uniform(.4, 1), g.uniform(0, secondes))
            if sorte == "activite":
                poser(y, bruit(m * 2, 700, 5200, g) * np.exp(-np.arange(m * 2) / HZ * 14) * .22 * g.uniform(.4, 1), g.uniform(0, secondes))
    elif sorte == "repas":
        y = sum(bruit(n, a, b, g) * (.3 + .7 * houle(n, (9 + 3 * i, 13 + 2 * i), g)) for i, (a, b) in enumerate(((260, 700), (600, 1500)))) * .13
        for _ in range(16):
            t = np.arange(int(.35 * HZ)) / HZ; f = g.uniform(2400, 4300)
            poser(y, (np.sin(2 * np.pi * f * t) + .5 * np.sin(2 * np.pi * f * 2.76 * t)) * np.exp(-t * 26) * .09 * g.uniform(.3, 1), g.uniform(0, secondes))
    elif sorte == "caisse":                  # voix lointaines et articles passés un à un
        y = bruit(n, 260, 1300, g) * (.4 + .6 * houle(n, (7, 11), g)) * .16
        for debut in np.arange(.6, secondes, 1.6):
            t = np.arange(int(.09 * HZ)) / HZ
            poser(y, np.sin(2 * np.pi * 1180 * t) * np.sin(np.pi * t / .09) ** 2 * .10 * g.uniform(.5, 1), debut + g.uniform(0, .7))
    else:
        t = np.arange(n) / HZ
        y = sum(np.sin(2 * np.pi * round(freq(m) * secondes) / secondes * t) * houle(n, (1 + i, 2 + i), g) for i, m in enumerate((48, 55, 60, 64))) * .13
    return y


def effets(q):
    T, G = q["tonique"], GAMMES[q["gamme"]]
    I = q["instrument"] if q["instrument"] != "guitare" else "marimba"

    def suite(*notes, ecart=.07, duree=.5, force=.5):
        y = np.zeros(int((ecart * len(notes) + duree) * HZ))
        for i, m in enumerate(notes):
            s = note(m, duree, I, force); k = int(i * ecart * HZ); y[k:k + len(s)] += s
        return y
    return {"clic": suite(T + 12, duree=.12, force=.6), "achat": suite(T + 12, T + 12 + G[4], ecart=.06, duree=.35),
            "refus": suite(T - 5, T - 8, ecart=.08, duree=.22), "ouverture": suite(T, T + G[2], T + G[4], T + 12, T + 12 + G[2], ecart=.085, duree=.7),
            "objectif": suite(T + 12, T + 12 + G[2], T + 12 + G[4], T + 24, ecart=.10, duree=.9)}


def controler(cle, y, boucle):
    d = []
    if not np.isfinite(y).all():
        d.append(f"{cle} : valeurs invalides")
    if np.abs(y).max() > .9501:
        d.append(f"{cle} : saturation")
    if np.sqrt((y ** 2).mean()) < .004:
        d.append(f"{cle} : inaudible")
    if boucle:
        a = y if y.ndim == 1 else y.mean(1)
        saut = abs(a[0] - a[-1]); pas = np.abs(np.diff(a)).max()
        if saut > pas * 1.2 + .002:
            d.append(f"{cle} : claquement au raccord ({saut:.3f})")
    return d


def composer(concept, dossier):
    dossier = Path(dossier)
    q = {**THEMES.get(concept["ambiance"].get("palette"), THEMES["lagon"]), **concept.get("sons", {})}
    volumes = q.pop("volumes", {})
    erreurs = []
    for k, choix in (("gamme", tuple(GAMMES)), ("instrument", ("marimba", "guitare", "boite")),
                     ("fond", ("oiseaux", "vent", "mer", "foule"))):
        if q[k] not in choix:
            erreurs.append(f"sons.{k} · valeurs possibles · {', '.join(choix)}")
    for k, minimum, maximum in (("tempo", 30, 240), ("tonique", 0, 127)):
        if type(q[k]) not in (int, float) or not minimum <= q[k] <= maximum:
            erreurs.append(f"sons.{k} · nombre de {minimum} à {maximum} attendu")
    if not isinstance(volumes, dict) or any(c not in REGLAGES or type(v) not in (int, float)
                                            or not 0 <= v <= 1 for c, v in volumes.items()):
        erreurs.append("sons.volumes · clés du catalogue et volumes entre 0 et 1 attendus")
    if erreurs:
        raise Refus("Réglages sonores à corriger", erreurs)
    registre = dossier / "Fabrique" / "sons.json"
    signature = empreinte(__file__) + repr(sorted(q.items())) + repr(sorted(volumes.items())) + concept["id"]
    sortie = dossier / "Assets/Jeu/Sons"
    catalogue = dossier / "Assets/Jeu/Donnees/Sons.json"
    fichiers = [catalogue] + [sortie / f"{c}.wav" for c in REGLAGES]
    try:
        ancien = lire(registre, {})
    except (ValueError, UnicodeError):
        ancien = {}
    if (isinstance(ancien, dict) and ancien.get("signature") == signature and
            all(f.is_file() for f in fichiers) and ancien.get("contenu") == empreinte(*fichiers)
            and isinstance(ancien.get("mesures"), dict) and set(ancien["mesures"]) == set(REGLAGES)):
        return ancien["mesures"]
    # Un changement de commentaire dans le générateur ne réécrit pas la partition.
    graine = json.dumps([concept["id"], q], sort_keys=True).encode()
    g = np.random.default_rng(int.from_bytes(hashlib.sha256(graine).digest()[:8], "big"))
    sons = {"musique": musique(q, g), "ambiance": ambiance(q, g), **{"lieu-" + s: lieu(s, g) for s in ("eau", "activite", "repas", "calme")}, **effets(q)}
    sons["lieu-caisse"] = lieu("caisse", g)
    defauts, mesures = [], {}
    sortie.mkdir(parents=True, exist_ok=True)
    for cle, y in sons.items():
        y = y / max(1e-9, np.abs(y).max()) * (.82 if cle in ("musique", "ambiance") or cle.startswith("lieu-") else .9)
        defauts += controler(cle, y, cle in ("musique", "ambiance") or cle.startswith("lieu-"))
        with wave.open(str(sortie / f"{cle}.wav"), "wb") as f:
            f.setnchannels(1 if y.ndim == 1 else 2); f.setsampwidth(2); f.setframerate(HZ)
            f.writeframes((y * 32767).astype("<i2").tobytes())
        mesures[cle] = round(len(y) / HZ, 2)
    if defauts:
        raise Refus("Sons à reprendre", defauts)
    ecrire(catalogue, {"sons": [dict(cle=c, volume=volumes.get(c, v), repos=r, voix=n) for c, (v, r, n) in REGLAGES.items()]})
    ecrire(registre, dict(signature=signature, mesures=mesures, contenu=empreinte(*fichiers)))
    return mesures
