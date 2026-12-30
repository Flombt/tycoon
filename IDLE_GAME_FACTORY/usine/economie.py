"""Équilibrage : le banc fait jouer le vrai moteur, ce module lit les résultats, ajuste et recommence."""
import json
import os
import subprocess

from .assemblage import assembler, duree
from .commun import CACHE, COPIE, IDLE, USINE, Refus, dire, ecrire, empreinte

MOTEUR = IDLE / "MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Core"

# Bornes tirées des deux premiers jeux : prix dérisoires, revenus incontrôlés, longues attentes et bâtiments vides ont tous existé.
REGLES = dict(premier_achat_s=20, achats_3min=8, sec_10min_s=90, sec_max_s=210, zone2_min=(3, 25), duree_h=(1.5, 6), ecart_profils=1.5,
              croissance=20, absence_min=60, occupation=(0.22, 0.95), occupation_service=(0.05, 0.97), note=(3.2, 5.0))


def compiler(moteur=MOTEUR):
    """compile le banc si le moteur ou le banc a changé"""
    lieu = CACHE / f"banc-{COPIE}"
    sortie = lieu / "bin/banc.exe"
    marque, cle = lieu / "empreinte.txt", empreinte(moteur, USINE / "banc")
    if sortie.exists() and marque.exists() and marque.read_text() == cle:
        return sortie
    r = subprocess.run(["dotnet", "build", str(USINE / "banc/banc.csproj"), "-c", "Release", "-v", "q", "--nologo", f"-p:Core={moteur}{os.sep}", f"-p:Sorties={lieu}{os.sep}"],
                       capture_output=True, text=True, encoding="utf-8", errors="replace")
    if r.returncode:
        raise Refus("Le moteur ne compile pas", sorted({l.strip() for l in r.stdout.splitlines() if "error" in l})[:8] or ["Le SDK .NET 10 manque peut-être : python -m usine poste"])
    marque.write_text(cle)
    return sortie


def banc(commande, site, *args):
    r = subprocess.run([str(compiler()), commande, str(site), *map(str, args)], capture_output=True, text=True, encoding="utf-8", errors="replace")
    if r.returncode:
        raise Refus(f"Banc « {commande} » arrêté", [l.strip() for l in r.stderr.splitlines() if "Exception" in l or "bloqu" in l][:3] or r.stderr.splitlines()[:3])
    return json.loads(r.stdout)


def juger(concept, bilans):
    """(défauts, ajustements de durée) d'après les parties jouées"""
    R, d = REGLES, []
    P = {b["profil"]: b for b in bilans}
    modes = {i["id"]: i for i in concept["installations"]}
    for b in bilans:
        n = b["profil"]
        d += [f"{n} : {e}" for e in sorted(set(b["erreurs"]))]
        if b["fin"] < 0:
            d.append(f"{n} : la partie ne se termine pas (blocage ou prix hors d'atteinte)")
        if n not in ("distrait", "absent") and b["premier"] > R["premier_achat_s"]:
            d.append(f"{n} : premier achat à {b['premier']:.0f} s")
        # tout mettre dans un seul bâtiment, ou dépenser d'un coup les gains d'une absence, fait attendre un peu plus : c'est un choix
        if b["secheresse10"] > R["sec_10min_s"] * (1.6 if n in ("obstine", "maladroit", "absent") else 1):
            d.append(f"{n} : {b['secheresse10']:.0f} s sans rien pouvoir acheter dans les dix premières minutes")
        if b["secheresse"] > R["sec_max_s"]:
            d.append(f"{n} : {b['secheresse']:.0f} s sans rien pouvoir acheter vers {b['secheresseA']} min")
        if b["gainAbsence"] > R["absence_min"]:
            d.append(f"{n} : une absence rapporte {b['gainAbsence']:.0f} min de revenus")
    a = P["actif"]
    if a["achats3"] < R["achats_3min"]:
        d.append(f"seulement {a['achats3']} achats en trois minutes")
    if not R["zone2_min"][0] <= a["zones"][1] <= R["zone2_min"][1]:
        d.append(f"deuxième zone à {a['zones'][1]} min")
    if not R["duree_h"][0] <= a["fin"] / 60 <= R["duree_h"][1]:
        d.append(f"progression complète en {a['fin'] / 60:.1f} h")
    if a["revenuFin"] > max(1, a["revenu10"]) * R["croissance"] * len(concept["zones"]):
        d.append(f"revenus multipliés par {a['revenuFin'] / max(1, a['revenu10']):.0f} après la dixième minute")
    fins = [b["fin"] for b in bilans if b["profil"] != "absent" and b["fin"] > 0]
    if fins and max(fins) / min(fins) > R["ecart_profils"]:
        d.append(f"un style de jeu va {max(fins) / min(fins):.1f} fois plus vite qu'un autre")
    if not R["note"][0] <= a["note"] <= R["note"][1]:
        d.append(f"satisfaction finale de {a['note']} étoiles")
    for k, u in _usages(concept, a["usage"]).items():
        d.append(f"{k} : " + (f"occupé à {u:.0%} seulement en fin de partie" if u < 0.5 else f"saturé ({u:.0%})"))
    return d


def _usages(concept, usage, marge=1.0):
    """installations trop vides ou saturées"""
    hors = {}
    for i in concept["installations"]:
        bas, haut = REGLES["occupation"] if i["role"] == "activity" else REGLES["occupation_service"]
        u = usage.get(i["id"], 0)
        bas *= 0.7 if i["mode"] == "groupe" else 1      # un départ groupé laisse des sièges vides entre deux séances
        if u < bas * marge or u > haut:
            hors[i["id"]] = u
    return hors


def equilibrer(concept, carte, dossier, fiches=None, heures=None, tours=None):
    """cherche des durées puis des prix qui passent toutes les règles ; écrit prix.json et Site.json"""
    heures = heures or concept.get("duree_h", 3)
    tours = tours or max(5, 4 + len(concept["zones"]))     # plus de zones, plus de réglages à accorder
    site = dossier / "Site.json"
    durees, attraits, courbe, pente, elan, meilleur = {}, {}, 1.1, 1.0, 1.0, None
    modes = {i["id"]: i["role"] for i in concept["installations"]}

    PAR_ID = {i["id"]: i for i in concept["installations"]}

    def ajuster(k, u, cible):
        """séjour plus long ou plus court ; si la durée est déjà à sa limite crédible, c'est l'envie d'y aller qui change"""
        i, n = PAR_ID[k], len(PAR_ID[k]["paliers"])
        place = (fiches or {}).get(k, {}).get(str(n), ())
        f = durees.get(k, 1)
        g = round(max(0.5, min(7, f * (0.8 if u > 0.5 else min(1.9, max(1.12, cible / max(u, 0.02)))))), 2)
        if duree(i, n, g, place) != duree(i, n, f, place):
            durees[k] = g
        else:
            attraits[k] = round(max(0.6, min(2.2, attraits.get(k, 1) * (0.88 if u > 0.5 else 1.14))), 2)

    def tarifer():
        ecrire(site, assembler(concept, carte, fiches, dict(durees=durees, attraits=attraits, pente=pente)), compact=True)
        prix = banc("tarifer", site, heures, courbe, elan)
        prix["durees"], prix["attraits"], prix["pente"] = dict(durees), dict(attraits), pente
        return prix

    # 1. les durées : un bâtiment agrandi ne doit pas rester vide
    for tour in range(14):
        ecrire(site, assembler(concept, carte, fiches, dict(durees=durees, attraits=attraits, pente=pente)), compact=True)
        usage = banc("occuper", site)
        hors = _usages(concept, usage, 1.25)
        avant = dict(durees), dict(attraits)
        for k, u in hors.items():
            ajuster(k, u, 0.36 if modes[k] == "activity" else 0.14)
        if (durees, attraits) == avant:
            break
    dire(f"  durées réglées en {tour + 1} passage(s), {usage['_marche']:.0%} du temps à marcher, {usage['_file']:.0%} en file")
    # 2. les prix, jugés par sept façons de jouer
    for tour in range(1, tours + 1):
        prix = tarifer()
        journal = prix.pop("journal")
        ecrire(site, assembler(concept, carte, fiches, prix), compact=True)
        bilans = banc("jouer", site, max(9, heures * 3))
        d = juger(concept, bilans)
        dire(f"  équilibrage {tour} : {len(d)} défaut(s)" + (f", {d[0]}" if d else ""))
        if meilleur is None or len(d) < len(meilleur[0]):
            meilleur = (d, prix, bilans, journal)
        if not d:
            break
        reglages = dict(durees), dict(attraits), courbe, heures, pente, elan
        if any("revenus multipliés" in x for x in d):
            pente = round(max(0.4, pente * 0.8), 3)
        for k, u in _usages(concept, bilans[0]["usage"]).items():
            ajuster(k, u, u * 1.3)
        debut = any("dix premières minutes" in x for x in d)
        if debut and elan > 0.5:
            elan = round(elan - 0.1, 2)      # les tout premiers prix ne dépendent ni de la courbe ni de la durée
        if any("sans rien pouvoir acheter vers" in x for x in d) or debut and reglages[-1] <= 0.5:
            courbe = max(0.6, courbe - 0.15)
            heures *= 0.93
        elif any("progression complète" in x for x in d):
            heures *= 1.15 if bilans[0]["fin"] / 60 < REGLES["duree_h"][0] else 0.85
        if (durees, attraits, courbe, heures, pente, elan) == reglages:
            break          # plus aucun réglage disponible : inutile de rejouer la même partie
    d, prix, bilans, journal = meilleur
    ecrire(dossier / "prix.json", prix)
    ecrire(site, assembler(concept, carte, fiches, prix), compact=True)
    a = next(b for b in bilans if b["profil"] == "actif")
    bilan = dict(tours=tour, defauts=d, duree_h=round(a["fin"] / 60, 2), premier_achat_s=a["premier"], achats_3min=a["achats3"], zones_min=a["zones"],
                 revenus=[a["revenu10"], a["revenuFin"]], attente_max_s=max(b["secheresse"] for b in bilans if b["profil"] != "absent"),
                 occupation=a["usage"], note=a["note"], profils={b["profil"]: round(b["fin"], 1) for b in bilans})
    ecrire(dossier / "equilibre.json", bilan)
    if d:
        raise Refus(f"Économie non validée après {tours} essais", d)
    return bilan


def eprouver(dossier):
    """blocages, réservations, sauvegarde, fichiers coupés, améliorations sans effet"""
    r = banc("eprouver", dossier / "Site.json")
    ecrire(dossier / "epreuves.json", r)
    if r["defauts"]:
        raise Refus("Simulation à corriger", r["defauts"])
    return r["mesures"]
