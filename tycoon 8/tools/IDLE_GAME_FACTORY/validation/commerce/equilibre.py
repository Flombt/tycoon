"""Équilibrage du portefeuille : absences, échanges et cadeau quotidien.

Python standard, sans hasard ni réseau : deux lancements donnent le même texte.

    python equilibre.py                      tous les tableaux, en Markdown
    python equilibre.py --taux 23500         autre recette par minute, en centimes
    python equilibre.py --rendement 1/2      autre part versée hors ligne
    python equilibre.py --achat gems_100     un lot acheté le premier jour

Les règles recopient GuestWallet.cs et StationEconomy.cs. Tous les montants sont en
centimes de pièce, l'unité du jeu. Le rendement hors ligne (1/5) et son plafond
(2 heures) ne figurent pas dans ces deux fichiers : ce sont des paramètres.
"""
import argparse
import sys
from dataclasses import dataclass, field
from fractions import Fraction

BIENVENUE, CADEAU, JEU_REQUIS = 10, 5, 300
SEUIL = 1800
LOTS = {"gems_25": (25, 49), "gems_100": (100, 189), "gems_300": (300, 529)}
ECHANGES = ((10, 25), (30, 70), (60, 125))
ABSENCES = (29, 30, 60, 90, 120, 480)
HORIZONS = (1, 7, 30)
FENETRE = 120          # secondes de recettes observées par StandardMinute
BILLET = 2000          # forfait à 20 pièces ; le plancher du taux vaut quatre forfaits


@dataclass(frozen=True)
class Regles:
    taux: int = 8000
    rendement: Fraction = Fraction(1, 5)
    plafond: int = 7200

    def base(self, secondes):
        """Somme versée d'office au retour, tronquée au centime."""
        return int(self.taux * min(secondes, self.plafond) * self.rendement / 60)

    def minutes(self, centimes):
        return centimes / self.taux


def prix_triple(secondes):
    """TriplePrice : 5 joyaux par tranche de 12 minutes entamée, de 15 à 50."""
    return max(15, min(50, (secondes + 719) // 720 * 5)) if secondes >= SEUIL else 0


# --------------------------------------------------------------------------- joueurs

@dataclass(frozen=True)
class Profil:
    nom: str
    sessions: tuple        # (minute UTC de début, durée en minutes)
    tous_les: int = 1      # un jour de jeu sur n


PROFILS = (
    Profil("Gratuit", ((480, 8), (750, 8), (1110, 10), (1260, 10))),
    Profil("Occasionnel", ((1230, 6),), 2),
    # Les absences de la journée valent exactement 29, 30, 60, 90, 120 et 480 minutes.
    Profil("Actif", ((450, 12), (491, 12), (533, 12), (605, 12), (707, 12), (839, 12), (1331, 12))),
)
STRATEGIES = {
    "Vidéo ×2": "vidéo à chaque retour, joyaux gardés",
    "×3 dès que possible": "×3 si le solde suffit, sinon vidéo",
    "×3 longue absence": "×3 seulement à 50 joyaux, sinon vidéo",
    "×3 sans vidéo": "×3 si le solde suffit, sinon rien",
    "Vidéo + échange": "vidéo à chaque retour, échange de 60 min à 125 joyaux",
}


@dataclass
class Bilan:
    joyaux: int = BIENVENUE
    jeu: int = 0
    base: int = 0
    video: int = 0
    triple: int = 0
    echange: int = 0
    retours: int = 0
    nb_triples: int = 0
    nb_cadeaux: int = 0
    jours_triples: list = field(default_factory=list)

    @property
    def total(self):
        return self.jeu + self.base + self.video + self.triple + self.echange


def simuler(regles, profil, strategie, jours, cadeau=True, achat=None):
    b, fin = Bilan(), None
    if achat:
        b.joyaux += LOTS[achat][0]
    for jour in range(0, jours, profil.tous_les):
        actif, reclame = 0, False
        for debut, duree in profil.sessions:
            depart = (jour * 1440 + debut) * 60
            if fin is not None:
                absence = depart - fin
                gain = regles.base(absence)
                b.base += gain
                if absence >= SEUIL and gain > 0:
                    b.retours += 1
                    prix = prix_triple(absence)
                    veut = strategie.startswith("×3") and (strategie != "×3 longue absence" or prix == 50)
                    if veut and b.joyaux >= prix:
                        b.joyaux -= prix
                        b.triple += 2 * gain
                        b.nb_triples += 1
                        b.jours_triples.append(jour + 1)
                    elif strategie != "×3 sans vidéo":
                        b.video += gain
            b.jeu += regles.taux * duree
            actif += duree * 60
            if cadeau and not reclame and actif >= JEU_REQUIS:
                b.joyaux += CADEAU
                b.nb_cadeaux += 1
                reclame = True
            while strategie == "Vidéo + échange" and b.joyaux >= ECHANGES[-1][1]:
                b.joyaux -= ECHANGES[-1][1]
                b.echange += ECHANGES[-1][0] * regles.taux
            fin = depart + duree * 60
    return b


# --------------------------------------------------------------------------- contrôles

def controler(regles):
    """Contrôles exacts. Une règle modifiée arrête le script au lieu de fausser un tableau."""
    attendus = {1799: 0, 1800: 15, 2160: 15, 2161: 20, 3600: 25, 5400: 40, 6480: 45, 6481: 50, 7200: 50, 26000: 50}
    for secondes, prix in attendus.items():
        assert prix_triple(secondes) == prix, (secondes, prix_triple(secondes))
    for taux in (100, 101, 7999, regles.taux, 23544, 10 ** 12 + 7):
        r = Regles(taux, regles.rendement, regles.plafond)
        avant = 0
        for secondes in range(0, 28801, 7):
            exact = taux * min(secondes, r.plafond) * r.rendement / 60
            base = r.base(secondes)
            assert 0 <= exact - base < 1 and base >= avant
            avant = base
    prix = [prix_triple(s) for s in range(SEUIL, 86401)]
    assert prix == sorted(prix) and set(prix) == set(range(15, 51, 5))
    par_joyau = [Fraction(m, j) for m, j in ECHANGES]
    assert par_joyau == sorted(par_joyau)
    par_centime = [Fraction(j, c) for j, c in LOTS.values()]
    assert par_centime == sorted(par_centime)
    for profil in PROFILS:
        for avec in (True, False):
            b = simuler(regles, profil, "×3 dès que possible", 30, avec)
            assert b.joyaux >= 0 and b.nb_triples == len(b.jours_triples)


def meilleur_panier(joyaux):
    """Le plus grand nombre de minutes échangeables avec un solde donné."""
    mieux = [0] * (joyaux + 1)
    for solde in range(1, joyaux + 1):
        mieux[solde] = max([mieux[solde - 1]] + [mieux[solde - j] + m for m, j in ECHANGES if j <= solde])
    return mieux[joyaux]


# --------------------------------------------------------------------------- tableaux

def nombre(valeur, decimales=0):
    return f"{valeur:,.{decimales}f}".replace(",", "\u202f").replace(".", ",")


def pieces(centimes):
    return nombre(centimes / 100, 0 if centimes % 100 == 0 else 2)


def tableau(titre, entetes, lignes):
    print(f"\n### {titre}\n")
    print("| " + " | ".join(entetes) + " |")
    print("|" + "|".join(["---"] + ["---:"] * (len(entetes) - 1)) + "|")
    for ligne in lignes:
        print("| " + " | ".join(str(x) for x in ligne) + " |")


def tableau_absences(r):
    lignes = []
    for m in ABSENCES:
        s, base = m * 60, r.base(m * 60)
        prix = prix_triple(s)
        if not prix:
            lignes.append((f"{m} min", pieces(base), "aucun", "aucun", "aucun", "", ""))
            continue
        lignes.append((f"{m} min", pieces(base), "+" + pieces(base), "+" + pieces(2 * base), prix,
                       nombre(r.minutes(2 * base) / prix, 2), nombre(r.minutes(base) / prix, 2)))
    tableau("Gains au retour", ("Absence", "Base déjà créditée", "Supplément ×2", "Supplément ×3", "Prix ×3",
            "Min. par joyau, sans vidéo", "Min. par joyau, au-delà du ×2"), lignes)


def tableau_seuils(r):
    lignes = []
    for s in (1799, 1800, 2160, 2161, 2880, 2881, 3600, 3601, 5400, 6480, 6481, 7200, 28800):
        base, prix = r.base(s), prix_triple(s)
        lignes.append((f"{s // 60} min {s % 60:02d} s", pieces(base), prix or "aucun",
                       nombre(r.minutes(base) / prix, 3) if prix else ""))
    tableau("Effet des seuils", ("Absence", "Base", "Prix ×3", "Min. par joyau, au-delà du ×2"), lignes)


def tableau_echanges(r):
    tableau("Valeur des échanges", ("Échange", "Joyaux", "Pièces", "Min. par joyau", "Écart avec le premier"),
            [(f"{m} min", j, pieces(m * r.taux), nombre(m / j, 3), f"{nombre((m / j) / .4 * 100 - 100, 1)} %")
             for m, j in ECHANGES])
    tableau("Lots de joyaux", ("Lot", "Prix", "Centimes par joyau", "Minutes échangeables", "Joyaux restants"),
            [(j, f"{nombre(c / 100, 2)} €", nombre(c / j, 3), meilleur_panier(j),
              max(k for k in range(j + 1) if meilleur_panier(j - k) == meilleur_panier(j)))
             for j, c in LOTS.values()])


def tableau_frequence(r, achat):
    lignes = []
    for p in PROFILS:
        for avec, nom in ((True, "×3 dès que possible"), (True, "×3 longue absence"), (False, "×3 dès que possible")):
            bilans = [simuler(r, p, nom, h, avec, achat) for h in HORIZONS]
            premier = bilans[-1].jours_triples[:1]
            lignes.append((p.nom, "oui" if avec else "non", nom, *(f"{b.nb_triples} / {b.retours}" for b in bilans),
                           premier[0] if premier else "jamais"))
    tableau("Fréquence du ×3 (×3 utilisés / retours d'au moins 30 minutes)",
            ("Joueur", "Cadeau", "Choix", *(f"{h} j" for h in HORIZONS), "Jour du premier ×3"), lignes)


def tableau_socle(r):
    lignes = []
    for p in PROFILS:
        for h in HORIZONS:
            b = simuler(r, p, "Vidéo ×2", h)
            lignes.append((p.nom, h, pieces(b.jeu), pieces(b.base), pieces(b.video), b.nb_cadeaux * CADEAU + BIENVENUE,
                           BIENVENUE))
    tableau("Recettes de fond, identiques pour tous les choix",
            ("Joueur", "Jours", "Gagné en jeu", "Base déjà créditée", "Supplément si vidéo à chaque retour",
             "Joyaux reçus avec cadeau", "Joyaux reçus sans cadeau"), lignes)


def tableau_simulation(r, achat, detail):
    lignes = []
    for p in PROFILS:
        for avec in (True, False):
            for nom in STRATEGIES:
                if not avec and not detail and nom not in ("Vidéo ×2", "×3 sans vidéo"):
                    continue   # Sans cadeau ni achat, aucun joyau n'est dépensable : même résultat que la vidéo.
                bilans = [simuler(r, p, nom, h, avec, achat) for h in HORIZONS]
                fin = bilans[-1]
                lignes.append((p.nom, "oui" if avec else "non", nom, *(pieces(b.total) for b in bilans),
                               pieces(fin.triple), pieces(fin.echange), fin.joyaux))
    tableau("Pièces gagnées selon le choix du joueur",
            ("Joueur", "Cadeau", "Choix", *(f"Total {h} j" for h in HORIZONS), "dont suppl. ×3, 30 j",
             "dont échanges, 30 j", "Joyaux restants"), lignes)


def tableau_achats(r):
    lignes = []
    for p in PROFILS:
        sans = simuler(r, p, "×3 longue absence", 30)
        for lot, (joyaux, _) in LOTS.items():
            b = simuler(r, p, "×3 longue absence", 30, achat=lot)
            lignes.append((p.nom, joyaux, b.nb_triples - sans.nb_triples, "+" + pieces(b.total - sans.total),
                           f"+{nombre(100 * (b.total - sans.total) / sans.total, 2)} %", b.joyaux))
    tableau("Effet d'un lot acheté le premier jour, sur 30 jours (choix : ×3 longue absence)",
            ("Joueur", "Lot", "×3 en plus", "Pièces en plus", "Part du total", "Joyaux restants"), lignes)


def tableau_pointe(r):
    """Comparer la valeur brute de deux minutes au premier pas du lissage appliqué."""
    lignes = []
    for billets in (0, 10, 16, 24, 50):
        taux = r.taux + billets * BILLET * 60 // FENETRE
        lisse = min(taux, r.taux + (taux - r.taux) // 5)
        lignes.append((billets, pieces(taux), pieces(60 * taux), "×" + nombre(taux / r.taux, 2),
                       pieces(60 * lisse), pieces(int(taux * r.plafond * r.rendement / 60))))
    tableau("Pointe de recettes avant l'échange de 60 minutes",
            ("Forfaits en plus sur 2 min", "Taux par minute", "Sans lissage", "Rapport brut", "Échange appliqué",
             "Base pour 2 h d'absence"), lignes)


def tableau_ecrasement(r):
    lignes = []
    for ancienne, nouvelle in ((120, 30), (120, 60), (480, 30), (60, 30)):
        a, n = r.base(ancienne * 60), r.base(nouvelle * 60)
        conserve=max(a,n)
        lignes.append((f"{ancienne} min puis {nouvelle} min", "+" + pieces(a), "+" + pieces(n), "+" + pieces(conserve), "+" + pieces(2 * conserve)))
    tableau("Meilleur supplément après deux absences",
            ("Suite", "Première base", "Nouvelle base", "Supplément ×2 conservé", "Supplément ×3 conservé"), lignes)


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    a = argparse.ArgumentParser(description="Équilibrage du portefeuille")
    a.add_argument("--taux", type=int, default=8000, help="recette par minute, en centimes (8000 = 80 pièces)")
    a.add_argument("--rendement", type=Fraction, default=Fraction(1, 5), help="part versée hors ligne, par exemple 1/5")
    a.add_argument("--plafond", type=int, default=120, help="absence maximale payée, en minutes")
    a.add_argument("--achat", choices=LOTS, help="lot acheté une fois, le premier jour")
    a.add_argument("--detail", action="store_true", help="tous les choix, même équivalents")
    o = a.parse_args()
    if o.taux < 100 or not 0 < o.rendement <= 1 or not 30 <= o.plafond <= 1440:
        a.error("taux ≥ 100, rendement entre 0 et 1, plafond entre 30 et 1440 minutes")
    r = Regles(o.taux, o.rendement, o.plafond * 60)
    controler(r)
    print(f"Taux {pieces(r.taux)} pièces par minute, rendement hors ligne {r.rendement}, plafond {o.plafond} min, "
          f"achat {o.achat or 'aucun'}. Contrôles internes réussis.")
    tableau_absences(r)
    tableau_seuils(r)
    tableau_echanges(r)
    tableau_frequence(r, o.achat)
    tableau_socle(r)
    tableau_simulation(r, o.achat, o.detail or bool(o.achat))
    tableau_achats(r)
    tableau_pointe(r)
    tableau_ecrasement(r)


if __name__ == "__main__":
    main()
