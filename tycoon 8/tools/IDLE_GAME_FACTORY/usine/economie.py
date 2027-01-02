"""Équilibrage : le banc fait jouer le vrai moteur, ce module lit les résultats, ajuste et recommence."""
import hashlib
from copy import deepcopy
import json
import math
import os
from pathlib import Path
import re
import subprocess

from . import plateforme
from .assemblage import NAVETTE, assembler, cout_choix, duree
from .commun import CACHE, COPIE, SOCLE, USINE, Refus, dire, ecrire, empreinte, lire
from .unity import PAQUET, paquet_jeu

MOTEUR = SOCLE / PAQUET / "Core"

# Bornes tirées des deux premiers jeux : prix dérisoires, revenus incontrôlés, longues attentes et bâtiments vides ont tous existé.
REGLES = dict(premier_achat_s=60, achats_3min=8, sec_10min_s=90, sec_max_s=210, zone2_min=(3, 25), duree_h=(1.5, 6), ecart_profils=1.5,
              croissance=20, absence_min=60, occupation=(0.22, 0.95), occupation_service=(0.05, 0.97),
              note=(3.56, 5.0))  # 64 % de satisfaction, comme avant, sur l’échelle de 1 à 5 de l’interface

# Tous doivent finir. Le premier achat du distrait est cadencé à 40 s et le
# profil absent vérifie aussi le retour après sauvegarde. Ces deux cas ne
# sont pas soumis au seuil de 60 s du premier achat. Le parc ouvre vide : la première
# voiture se gare, ses passagers marchent et paient avant que l'on puisse acheter.
CHRONOMETRES = ("actif", "rentable", "batisseur", "obstine", "maladroit")
SURETE = ("distrait", "absent")


# Deux propriétés utilisées uniquement par les épreuves des paquets récents.
# Une erreur dans le moteur, le tarif ou tout autre membre bloque le banc entier.
_ANCIEN = re.compile(r"\bEpreuves\.cs\(\d+,\d+\).*\bCS(?:0117|1061)\b.*\bParkSession\b.*\b(?:ArrivalsClosed|ParkingBuildProgress)\b")
_CACHE_REDUIT = "economie"
_PORTEE_REDUITE = dict(mode_banc="economie_seule", ouverture_approximative=True, epreuves_disponibles=False)
_CACHE_PANORAMA = "economie-panorama"
_PORTEE_PANORAMA = dict(_PORTEE_REDUITE, ouverture_approximative=False, ouverture_panorama=True)
_OUVERTURE = USINE / "banc/archives/ParkSession.Opening.cs"
# ParkGame.cs de d4f514e, après _instructions. Start appelle Enter et seule
# une sauvegarde chargée peut y remplacer le panorama. Une autre révision
# demande une nouvelle comparaison avec le lecteur avant de la reconnaître.
_LECTEUR_PANORAMA = "6e1a2ce6a2f66eafb43016fc199cc9b5ee1226834ed578a0f201536a2f782e06"


def sources_banc(moteur):
    """Mêmes dépendances pour l'exécutable en cache et les étapes de la chaîne."""
    sources = (USINE / "banc", moteur)
    if moteur == MOTEUR:
        return sources
    parc = moteur.parent / "Park"
    return (*sources, _OUVERTURE, parc / "ParkPanorama.cs", parc / "ParkGame.cs", parc / "ParkCatalog.cs")


# Reconnaître uniquement la forme du lecteur historique. On ne compile jamais
# le code du panorama. Les littéraux sont indivisibles, y compris leurs espaces.
_MOTS_CS = re.compile(r"""//[^\n]*|"(?:\\.|[^"\\\n])*"|'(?:\\.|[^'\\\n])*'|\w+|==|!=|=>|>=|<=|\?\?|\|\||&&|\+\+|--|\S""")


def _instructions(chemin):
    source = chemin.read_text("utf-8-sig")
    # Deux blocs de débogage du lecteur Windows sont absents en partie normale.
    # Une directive inconnue ou un littéral complexe laisse l'amorce approximative.
    if chemin.name == "ParkGame.cs":
        source = re.sub(r"(?m)^#if UNITY_EDITOR \|\| PARK_REVIEW\n[^#]*^#endif[ \t]*$", "", source)
    if any(s in source for s in ('/*', '@"', '"""')):
        raise ValueError
    mots = []
    for mot in _MOTS_CS.findall(source):
        if mot.startswith("//"):
            continue
        if mot in ('"', "'", "#"):
            raise ValueError
        # Une accolade ou un appel écrit dans une chaîne ne doit rien déclencher.
        mots.append("@" + mot.encode().hex() if mot[0] in ('"', "'") else mot)
    code = " ".join(mots)
    if re.search(r"\busing \w+ = ", code):
        raise ValueError
    return code


def _corps(code, signature):
    signature = " " + " ".join(_MOTS_CS.findall(signature + " {")) + " "
    code = " " + code + " "
    if code.count(signature) != 1:
        raise ValueError
    suite = code.split(signature)[1].strip()
    profondeur = 1
    for i, mot in enumerate(suite):
        profondeur += (mot == "{") - (mot == "}")
        if not profondeur:
            return suite[:i].strip()
    raise ValueError


def _empreinte_lecteur(chemin):
    return hashlib.sha256(_instructions(chemin).encode("utf-8")).hexdigest()


def _classe(chemin, signature):
    return _corps(_corps(_instructions(chemin), "namespace MobileTycoon.Park"), signature)


def _panorama_equivalent(moteur):
    """Autoriser la seule passerelle dont le code d'ouverture actif concorde."""
    try:
        if any("OpenForVisitors" in p.read_text("utf-8-sig") for p in moteur.glob("Park*.cs")):
            return False
        _classe(moteur / "ParkSpec.cs", "public sealed class ParkSpec")
        _classe(moteur / "ParkSession.cs", "public sealed partial class ParkSession")
        parc = moteur.parent / "Park"
        if _empreinte_lecteur(parc / "ParkGame.cs") != _LECTEUR_PANORAMA:
            return False
        catalogue = _classe(parc / "ParkCatalog.cs", "public static class ParkTools")
        if catalogue.count("static Vector3 V ( this P3 p ) => new Vector3 ( p . x , p . y , p . z ) ;") != 1:
            return False
        actuel = _classe(_OUVERTURE, "public sealed partial class ParkSession")
        ancien = _classe(parc / "ParkPanorama.cs", "internal sealed class ParkPanorama")
        ouverture = _corps(ancien, "internal static ParkSession Open(ParkSpec s)")
        garde = "if ( warm <= 0 || warm > 180 ) return new ParkSession ( s ) ; "
        if not ouverture.startswith("float cadence = s . arrival . carSeconds ; int warm = s . warmSeconds ; " + garde):
            return False
        signature = "static bool Prime(ParkSpec s)"

        def comparer(code):
            return code.replace("Mathf . ", "Math . ").replace("ParkSession . Hz", "Hz").replace(". At . V ( ) . x", ". At . x")

        return (comparer(ouverture.replace(garde, "", 1)) == _corps(actuel, "internal static ParkSession OpenForVisitors(ParkSpec s)")
                and comparer(_corps(ancien, signature)) == _corps(actuel, signature))
    except (OSError, ValueError):
        return False


def _construire(moteur, lieu, cle, *, economie_seule=False, panorama=False):
    args = [plateforme.dotnet() or "dotnet", "build", str(USINE / "banc/banc.csproj"), "-c", "Release", "-v", "q", "--nologo",
            f"-p:Core={moteur}{os.sep}", f"-p:Sorties={lieu}{os.sep}",
            f"-p:PaquetFige={str(moteur != MOTEUR).lower()}",
            f"-p:EconomieSeule={str(economie_seule).lower()}", f"-p:OuverturePanorama={str(panorama).lower()}"]
    r = subprocess.run(args, env=plateforme.milieu(), capture_output=True, text=True, encoding="utf-8", errors="replace")
    if r.returncode:
        lignes = (r.stdout + "\n" + r.stderr).splitlines()
        erreurs = list(dict.fromkeys(l.strip() for l in lignes if re.search(r"\b(?:error|erreur)\b(?!\()", l, re.I)))
        return erreurs or ["Le SDK .NET 10 manque peut-être : python -m usine poste"]
    (lieu / "empreinte.txt").write_text(cle)
    return []


def compiler(moteur=MOTEUR, *, commande=None):
    """Le banc complet reste prioritaire, y compris pour un paquet figé."""
    if not moteur.is_dir():
        raise Refus("Moteur de simulation introuvable", ["Restaurer le dossier Core du paquet du jeu."])
    cle = empreinte(*sources_banc(moteur))
    lieu = CACHE / f"banc-{COPIE}" / cle
    repli = moteur != MOTEUR and commande in ("tarifer", "occuper", "jouer", "minute", "charge", "achats")
    panorama = repli and _panorama_equivalent(moteur)
    reduit = lieu / (_CACHE_PANORAMA if panorama else _CACHE_REDUIT)
    for dossier in ((lieu, reduit) if repli else (lieu,)):
        sortie = dossier / "bin" / plateforme.BANC
        marque = dossier / "empreinte.txt"
        if sortie.is_file() and marque.is_file() and marque.read_text() == cle:
            return sortie
    erreurs = _construire(moteur, lieu, cle)
    if erreurs and moteur != MOTEUR and all(_ANCIEN.search(e) for e in erreurs):
        if not repli:
            raise _SondesAbsentes("Paquet figé incompatible avec les épreuves actuelles", [
                "Conserver le jeu original et paquet_fige dans Fabrique/etat.json.",
                "Sur une copie du jeu, rapprocher les modifications du paquet du socle actuel puis rejouer les épreuves.",
                *erreurs[:8]])
        dire("Paquet figé ancien. Simulations économiques et relevé de charge partiel disponibles.")
        lieu = reduit
        erreurs = _construire(moteur, lieu, cle, economie_seule=True, panorama=panorama)
    if erreurs:
        raise Refus("Le moteur ne compile pas", erreurs[:8])
    return lieu / "bin" / plateforme.BANC


def _mesure(texte):
    valeur = float(texte)
    if not math.isfinite(valeur):
        raise ValueError(f"mesure non finie · {texte}")
    return valeur


def banc(commande, site, *args):
    fabrique = Path(site).resolve().parent
    fige = lire(fabrique / "etat.json", {}).get("paquet_fige", False)
    moteur = paquet_jeu(fabrique.parent, fige) / "Core"
    exe = compiler(moteur, commande=commande)
    r = subprocess.run([str(exe), commande, str(site), *map(str, args)], env=plateforme.milieu(), capture_output=True, text=True, encoding="utf-8", errors="replace")
    if r.returncode:
        raise Refus(f"Banc « {commande} » arrêté", [l.strip() for l in r.stderr.splitlines() if "Exception" in l or "bloqu" in l][:3] or r.stderr.splitlines()[:3])
    # NaN échappe aux deux bornes, même lorsque celles-ci sont obligatoires.
    try:
        resultat = json.loads(r.stdout, parse_float=_mesure, parse_constant=_mesure)
    except ValueError as exc:
        raise Refus(f"Banc « {commande} » illisible", [str(exc)]) from exc
    # Les profils et la première minute publient la portée de l'ouverture.
    # Le sondage interne des achats ne publie qu'un nombre, sans verdict.
    # Le binaire réduit peut être réutilisé sans repasser par la compilation.
    mode = Path(exe).parent.parent.name
    if fige and commande in ("jouer", "minute") and mode in (_CACHE_REDUIT, _CACHE_PANORAMA):
        for mesure in (resultat if commande == "jouer" else [resultat]):
            mesure.update(_PORTEE_PANORAMA if mode == _CACHE_PANORAMA else _PORTEE_REDUITE)
    return resultat


def _bornes_occupation(installation, marge=1.0):
    cle = "occupation" if installation["role"] == "activity" else "occupation_service"
    bas, haut = REGLES[cle]
    # Un départ groupé laisse des sièges vides entre deux séances.
    return bas * (0.7 if installation["mode"] == "groupe" else 1) * marge, haut


def _sondage_coherent(concept, profil):
    """Un relevé facultatif ne décrit le dernier niveau que si tout le parc est ouvert."""
    s = profil.get("sondageOccupation")
    fin, usage = profil.get("etatFinal"), profil.get("usage")
    lieux = {i["id"] for i in concept["installations"]}
    if (not isinstance(s, dict) or not isinstance(fin, dict) or not isinstance(usage, dict)
            or type(profil.get("fin")) not in (int, float) or not 0 <= profil["fin"] < math.inf
            or fin.get("tousAchats") is not True or profil.get("erreurs")
            or type(fin.get("ouverts")) is not int or fin["ouverts"] != len(lieux)
            or not lieux or len(lieux) != len(concept["installations"])
            or set(usage) - {"_marche", "_file"} != lieux):
        return False
    for cle, attendu in (("prechauffage_s", 600), ("duree_s", 480), ("releves", 240)):
        if type(s.get(cle)) is not int or s[cle] != attendu:
            return False
    mesures = s.get("installations")
    if not isinstance(mesures, dict) or set(mesures) != lieux:
        return False
    for i in concept["installations"]:
        m, u = mesures[i["id"]], usage[i["id"]]
        paliers = i.get("paliers")
        if (not isinstance(m, dict) or not isinstance(paliers, list) or not paliers
                or not isinstance(paliers[-1], dict) or type(paliers[-1].get("places")) is not int
                or type(m.get("places")) is not int or m["places"] <= 0 or m["places"] != paliers[-1]["places"]
                or type(m.get("services")) is not int or m["services"] < 0
                or type(m.get("somme_actifs")) is not int
                or type(u) not in (int, float) or not 0 <= u <= 1 or round(u, 2) != u):
            return False
        capacite = m["places"] * s["releves"]
        # Le banc arrondit une somme de fractions. À mi-chemin, les deux
        # centièmes voisins sont possibles selon les erreurs d'addition.
        if (not 0 <= m["somme_actifs"] <= capacite
                or abs(100 * m["somme_actifs"] - round(100 * u) * capacite) * 2 > capacite):
            return False
    return all(type(s.get(cle)) is int and 0 <= s[cle] <= 2_147_483_647
               and s[cle] == sum(m[cle] for m in mesures.values())
               for cle in ("services", "somme_actifs"))


def _charge_occupation(sondage, diagnostic):
    """Comparer des places occupées en moyenne, sans déduire une durée des services terminés."""
    m = sondage["installations"][diagnostic["installation"]]
    moyenne = m["somme_actifs"] / sondage["releves"]
    cible = m["places"] * diagnostic["seuil"] / 100
    return dict(places=m["places"], services=m["services"], somme_actifs=m["somme_actifs"],
                releves=sondage["releves"], duree_s=sondage["duree_s"], moyenne=round(moyenne, 6),
                cible=round(cible, 6), ecart=round(moyenne - cible, 6))


def _comparer_occupation(installation, profils):
    """Profils du même essai, après contrôle des sondages. Seul l'actif décide."""
    k = installation["id"]
    bas, haut = _bornes_occupation(installation)

    def position(taux):
        return "sous_minimum" if taux < bas else "au_dessus" if taux > haut else "dans_cible"

    bruts = dict(sous_minimum=0, dans_cible=0, au_dessus=0)
    arrondis = bruts.copy()
    effets = {}
    servis = 0
    for b in profils:
        sondage = b["sondageOccupation"]
        ligne = sondage["installations"][k]
        if ligne["services"]:
            servis += 1
        # Ne pas recréer le taux du banc à partir de la somme des présences.
        # Les arrondis proches de la demi-unité peuvent différer.
        brut = ligne["somme_actifs"] / (ligne["places"] * sondage["releves"])
        arrondi = b["usage"][k]
        avant, apres = position(brut), position(arrondi)
        bruts[avant] += 1
        arrondis[apres] += 1
        if avant != apres:
            effets[b["profil"]] = dict(brut_pct=round(100 * brut, 6), arrondi_pct=round(100 * arrondi, 6))
    return dict(profils=len(profils), avec_service=servis, brut=bruts, arrondi=arrondis, effets_arrondi=effets)


def _expliquer_charge(diagnostic):
    c = diagnostic["charge"]
    services = c["services"]
    bilan = ("aucun service terminé" if not services else
             "1 service terminé" if services == 1 else f"{services} services terminés")
    borne = "minimum" if diagnostic["ecart"] < 0 else "maximum"
    texte = (f"{diagnostic['installation']} · {bilan} en {c['duree_s'] // 60} min. "
             f"Sur {c['releves']} relevés, la charge moyenne est de {c['moyenne']:g} sur {c['places']} places "
             f"pour un {borne} de {c['cible']:g} (écart {c['ecart']:+g}).")
    if c["ecart"] * diagnostic["ecart"] <= 0:
        texte += " Le refus vient de l’arrondi de l’occupation au centième."
    elif not diagnostic["mesure"] and c["somme_actifs"]:
        texte += " L’occupation positive est arrondie à 0 %."
    elif not c["somme_actifs"] and services:
        texte += " Aucun relevé ne montre de place occupée malgré les services terminés."
    if not services and c["somme_actifs"]:
        texte += " Une présence a été observée sans fin de service pendant la mesure."
    comparaison = diagnostic.get("comparaison_profils")
    if comparaison:
        n = comparaison["profils"]
        texte += (f" Profils comparables avec au moins un service terminé · {comparaison['avec_service']}/{n}."
                  f" Dans la cible avant arrondi · {comparaison['brut']['dans_cible']}/{n}."
                  f" Après arrondi · {comparaison['arrondi']['dans_cible']}/{n}. Seul le taux arrondi du profil actif décide.")
    return texte


def juger(concept, bilans, *, controles=None):
    """Les défauts et leur diagnostic chiffré proviennent des mêmes comparaisons."""
    R, d = REGLES, []
    P = {b["profil"]: b for b in bilans}
    if len(P) != len(bilans) or set(P) != set(CHRONOMETRES + SURETE):
        raise Refus("Profils de progression incomplets", ["Profils reçus · " + ", ".join(b["profil"] for b in bilans)])

    def verifier(regle, profil, valeur, unite, bornes, message, *, installation=None, origine=None):
        bas, haut = bornes
        seuil = None
        if valeur is not None:
            if bas is not None and valeur < bas:
                seuil = bas
            elif haut is not None and valeur > haut:
                seuil = haut
        conforme = valeur is not None and seuil is None
        if not conforme:
            d.append(message)
        if controles is None:
            return
        facteur = 100 if unite == "%" else 1
        mesure = None if valeur is None else round(valeur * facteur, 6)
        c = dict(regle=regle, profil=profil, mesure=mesure, unite=unite, conforme=conforme)
        if installation:
            c["installation"] = installation
        if not conforme:
            c["motif"] = message
            if seuil is not None:
                c.update(seuil=round(seuil * facteur, 6), ecart=round((valeur - seuil) * facteur, 6))
            if origine:
                c["origine"] = origine
        controles[(regle, profil, installation)] = c

    for b in bilans:
        n = b["profil"]
        for e in sorted(set(b["erreurs"])):
            d.append(f"{n} : {e}")
            if controles is not None:
                controles[("moteur", n, e)] = dict(regle="moteur", profil=n, conforme=False, motif=d[-1])
        verifier("fin", n, b["fin"] if b["fin"] >= 0 else None, "min", (None, None),
                 f"{n} : la partie ne se termine pas (blocage ou prix hors d'atteinte)")
        verifier("premier_achat_s", n, b["premier"] if b["premier"] >= 0 else None, "s",
                 (None, R["premier_achat_s"] if n in CHRONOMETRES else None),
                 f"{n} : aucun achat effectué" if b["premier"] < 0 else f"{n} : premier achat à {b['premier']:.0f} s")
        # Accepter une attente un peu plus longue pour ces trois styles de jeu.
        debut = R["sec_10min_s"] * (1.6 if n in ("obstine", "maladroit", "absent") else 1)
        verifier("sec_10min_s", n, b["secheresse10"], "s", (None, debut),
                 f"{n} : {b['secheresse10']:.0f} s sans rien pouvoir acheter dans les dix premières minutes",
                 origine=b.get("attenteMax10"))
        verifier("sec_max_s", n, b["secheresse"], "s", (None, R["sec_max_s"]),
                 f"{n} : {b['secheresse']:.0f} s sans rien pouvoir acheter vers {b.get('secheresseA', '?')} min",
                 origine=b.get("attenteMax"))
        verifier("absence_min", n, b["gainAbsence"], "min", (None, R["absence_min"]),
                 f"{n} : une absence rapporte {b['gainAbsence']:.0f} min de revenus")
    a = P["actif"]
    verifier("achats_3min", "actif", a["achats3"], "achats", (R["achats_3min"], None),
             f"seulement {a['achats3']} achats en trois minutes")
    zone = a["zones"][1]
    verifier("zone2_min", "actif", zone if zone >= 0 else None, "min", R["zone2_min"],
             f"deuxième zone à {zone} min" if zone >= 0 else "deuxième zone non atteinte")
    verifier("duree_h", "actif", a["fin"] / 60 if a["fin"] >= 0 else None, "h", R["duree_h"],
             f"progression complète en {a['fin'] / 60:.1f} h" if a["fin"] >= 0 else "progression complète non atteinte")
    base = max(1, a["revenu10"])
    verifier("croissance", "actif", a["revenuFin"], "pièces/min", (None, base * R["croissance"] * len(concept["zones"])),
             f"revenus multipliés par {a['revenuFin'] / base:.0f} après la dixième minute")
    fins = [b["fin"] for b in bilans if b["profil"] != "absent" and b["fin"] > 0]
    if fins:
        rapport = max(fins) / min(fins)
        verifier("ecart_profils", "hors absence", rapport, "fois", (None, R["ecart_profils"]),
                 f"un style de jeu va {rapport:.1f} fois plus vite qu'un autre")
    verifier("note", "actif", a["note"], "étoiles", R["note"], f"satisfaction finale de {a['note']} étoiles")
    for i in concept["installations"]:
        k = i["id"]
        u = a["usage"].get(k, 0)
        verifier("occupation", "actif", u, "%", _bornes_occupation(i),
                 f"{k} : " + (f"occupé à {u:.0%} seulement en fin de partie" if u < 0.5 else f"saturé ({u:.0%})"),
                 installation=k)
    return d


def _usages(concept, usage, marge=1.0):
    """Installations trop vides ou saturées."""
    hors = {}
    for i in concept["installations"]:
        bas, haut = _bornes_occupation(i, marge)
        u = usage.get(i["id"], 0)
        if u < bas or u > haut:
            hors[i["id"]] = u
    return hors


def premier_choix(concept, prix):
    """Conserver le choix du témoin dans les tarifs réels, si le concept le demande.

    On laisse les projets antérieurs, les niveaux acquis et les autres zones intacts.
    L'offre suivante doit coûter davantage, même après un arrondi du banc.
    """
    choix = concept.get("premier_choix")
    if choix is None:
        return
    double = choix.get("guichet") == "places"
    cout = cout_choix(concept)
    prix["depart"] = 0
    # La vente qui atteint le prix peut le dépasser : aucune autre offre ne doit devenir payable au même instant.
    ecart = max([1] + [i.get("prix") or 0 for i in concept["installations"] if i["zone"] == 0 and i.get("ouvert")])

    def reserver(liste, debut, prioritaire=False):
        if prioritaire:
            liste[debut] = cout
            debut += 1
        plancher = cout + ecart
        for n in range(debut, len(liste)):
            if liste[n] >= plancher:
                break
            liste[n] = plancher
            plancher += 1

    for i in concept["installations"]:
        if i["zone"] != 0:
            continue
        offre = prix["installations"][i["id"]]
        guichet = i["role"] == "entrance"
        reserver(offre["niveaux"], i.get("ouvert", 0), i["id"] == choix["capacite"] or (guichet and double))
        reserver(offre["vitesse"], 0, guichet and not double)
        if i.get("prix") != 0:
            reserver(offre["tarif"], 0)
    reserver(prix["parking"], 1)
    reserver(prix["zones"], 1)


def _prix_amorce(concept, prix, facteur):
    """Essayer un premier cran moins cher, jamais une remise sur les places ni sur les billets."""
    if facteur == 1:
        return {}
    avant = {}
    for i in concept["installations"]:
        if not i.get("ouvert") or i["zone"] != 0:
            continue
        offre = prix["installations"][i["id"]]
        for axe in ("vitesse", "tarif"):
            valeurs = offre[axe]
            if not valeurs or valeurs[0] <= 0 or (axe == "tarif" and i.get("prix") == 0):
                continue
            avant[i["id"], axe] = valeurs[0]
            valeurs[0] = max(1, round(valeurs[0] * facteur))
    # Rétablir les deux offres prioritaires et le plancher des offres concurrentes.
    premier_choix(concept, prix)
    return {f"{nom}.{axe}": [cout, prix["installations"][nom][axe][0]]
            for (nom, axe), cout in avant.items() if prix["installations"][nom][axe][0] != cout}


def _ventes_ouverture(concept, minute):
    """Repérer avant Unity une première vente impossible dans la branche sans achat."""
    if minute.get("ouverture_approximative"):
        return []  # le lecteur ancien n'a pas la même préparation
    installations = minute.get("suite", {}).get("sansAchat", {}).get("installations", {})
    erreurs = []
    for i in concept["installations"]:
        if not i.get("ouvert") or not i.get("prix"):
            continue
        vente = installations.get(i["id"], {}).get("premiereVente_s")
        if type(vente) not in (int, float) or not 0 < vente <= 180:
            erreurs.append(f"{i['id']} · aucune vente dans les 180 premières secondes sans achat. "
                           "Vérifier le débit de la billetterie, la file et le parcours vers ce service.")
    return erreurs


def verifier_choix(concept, minute):
    """Les deux achats voulus sont-ils vraiment disponibles et appliqués dans le lecteur ?"""
    choix = concept.get("premier_choix")
    if not choix:
        return []
    cible = choix["capacite"]
    caisse = next(i["id"] for i in concept["installations"] if i["role"] == "entrance")
    attendu = {(caisse, "Level" if choix.get("guichet") == "places" else "Speed"), (cible, "Level")}
    cout = cout_choix(concept)
    erreurs = []
    for r in (minute, minute["suite"]):
        offres = r["choix"]
        if (len(offres) != 2 or {(p["cible"], p["type"]) for p in offres} != attendu
                or any(p["prix"] != cout or p["debit"] != cout for p in offres)):
            erreurs.append(f"premier choix à {r['duree_s']} s · les deux options de {cout} pièces ne sont pas disponibles")
            continue
        if r["duree_s"] == 180:
            for p in offres:
                cle = p["cible"]
                attribut = "places" if p["type"] == "Level" else "debitTheoriqueParMin"
                if p["installations"][cle][attribut] <= r["sansAchat"]["installations"][cle][attribut]:
                    erreurs.append(f"premier choix sans effet sur {attribut} · {cle}")
                # Trois minutes plus tard, l'achat a rapporté ou raccourci la file. Sinon la personne a payé pour rien.
                solde, file = "solde", "secondesPersonnesEnFileDepuisChoix"
                temoin = r["sansAchat"]
                if all(k in x for x in (p, temoin) for k in (solde, file)) and p[solde] - temoin[solde] <= -p["debit"] and p[file] >= temoin[file]:
                    erreurs.append(f"premier choix perdant · {cle} · ni recette ni file plus courte après 180 s : agrandir les places ou choisir guichet « places »")
    return erreurs


def _changements(avant, apres):
    """Comparer les coefficients utilisés par deux passages effectivement simulés."""
    if avant is None:
        return {}
    return {k: [avant.get(k, 1), v] for k, v in apres.items() if avant.get(k, 1) != v}


def _effets_choix(minute):
    """Écart observé face à la branche sans achat au même instant."""
    effets = []
    types = dict(Level="niveau", Speed="vitesse", Fare="tarif", Zone="quartier", Parking="parking")
    attente = "secondesPersonnesEnFileDepuisChoix"
    for r in (minute, minute.get("suite", {})):
        temoin = r.get("sansAchat", {})
        for achat in r.get("choix", []):
            if not all("solde" in x and attente in x for x in (temoin, achat)):
                continue  # Les rapports anciens sans témoin ne permettent pas cette comparaison.
            solde = achat["solde"] - temoin["solde"]
            file = round(achat[attente] - temoin[attente], 3)
            nature = types.get(achat["type"], achat["type"])
            effets.append(dict(duree_s=r["duree_s"], cible=achat["cible"], type=achat["type"],
                                debit=achat["debit"], ecart_solde=solde, ecart_attente_s=file,
                                explication=f"{achat['cible']} ({nature}) à {r['duree_s']} s · "
                                            f"{solde:+} pièces et {file:+g} secondes-personnes en file face au témoin sans achat."))
    return effets


def _piste(diagnostic):
    """Un contrôle à rejouer, sans attribuer à un seul réglage l'effet des changements simultanés."""
    regle = diagnostic["regle"]
    origine = diagnostic.get("origine", {})
    if regle in ("sec_10min_s", "sec_max_s"):
        cible = origine.get("cible") or "l’offre la plus proche"
        if origine.get("raison") == "Travaux en cours":
            return f"Examiner la fin du chantier et les offres concurrentes autour de {cible}."
        return f"Comparer au début de l’attente le prix de {cible}, le solde et les recettes."
    if regle == "occupation":
        cible = diagnostic["installation"]
        comparaison = diagnostic.get("comparaison_profils")
        if diagnostic.get("charge", {}).get("services") == 0:
            if comparaison and comparaison["avec_service"]:
                return f"Pour « {cible} », le service se termine chez d’autres profils. Comparer leurs accès et leur attente avec ceux du profil actif."
            return f"Vérifier l’accès à {cible}, les arrivées et les services encore en cours."
        if comparaison and comparaison["brut"]["sous_minimum"] == comparaison["profils"]:
            return f"Pour « {cible} », tous les profils comparables restent sous le minimum avant arrondi. Examiner la fréquentation, la durée et les places offertes."
        return f"Comparer durée, capacité et fréquentation de {cible} au dernier niveau."
    if regle in ("premier_achat_s", "zone2_min", "achats_3min"):
        return "Rejouer les premières ventes et vérifier les prix et les conditions de déblocage."
    if regle in ("duree_h", "croissance", "ecart_profils"):
        return "Comparer les durées, les tarifs et les recettes des profils aux mêmes jalons."
    if regle == "absence_min":
        return "Comparer la récompense avec les recettes actives et le plafond hors ligne."
    if regle == "note":
        return "Examiner les files et les refus aux heures de pointe."
    return "Rejouer le profil en échec et vérifier le dernier achat possible."


def _expliquer(tentatives, retenu, arret, minute, erreurs_minute):
    """La sélection du tarif le moins défectueux n'est pas une validation du jeu."""
    choix = tentatives[retenu - 1]
    if choix["defauts"]:
        issue = arret
        raison = f"Minimum de {len(choix['defauts'])} défaut(s) sur les profils, premier essai en cas d’égalité."
    elif erreurs_minute:
        issue = "première minute refusée"
        raison = "Les sept profils passent, puis la comparaison des achats échoue."
    else:
        issue = "validé"
        raison = "Les sept profils et la première minute respectent les règles du banc."
    texte = f"Essai {retenu} sur {len(tentatives)} · {issue}. {raison}"
    if minute.get("ouverture_approximative"):
        texte += " Ouverture approximative du paquet figé. La charge reste à vérifier."
    elif minute.get("ouverture_panorama"):
        texte += " Amorce conforme au panorama du paquet figé. Les épreuves de charge restent indisponibles."
    if erreurs_minute:
        texte += " " + " · ".join(erreurs_minute)
    premier = tentatives[0]["duree_actif_min"]
    duree = choix["duree_actif_min"]
    delta = None
    if premier >= 0 and duree >= 0:
        delta = round(duree - premier, 2)
        if retenu > 1:
            texte += f" Profil actif de {premier:g} à {duree:g} min ({delta:+g} min)."
        else:
            texte += f" Profil actif en {duree:g} min."

    for essai in tentatives:
        decision = "écarté" if essai is not choix else "accepté" if issue == "validé" else "refusé"
        essai["decision"] = decision
        lignes = [f"Essai {essai['tour']} {decision}."]
        for diag in essai["diagnostics"]:
            phrase = diag["motif"]
            if "seuil" in diag:
                unite = diag["unite"]
                ecart = "points" if unite == "%" else unite
                phrase += f" · seuil {diag['seuil']:g} {unite} · écart {diag['ecart']:+g} {ecart}"
                suite = diag.get("suivant")
                if suite and suite["mesure"] is not None:
                    phrase += f" · essai suivant {suite['mesure']:g} {unite}"
            lignes.append(phrase + ".")
            if "charge" in diag:
                lignes.append(_expliquer_charge(diag))
            if not diag.get("suivant", {}).get("conforme"):
                diag["piste"] = _piste(diag)
                lignes.append(diag["piste"])
        if essai is choix:
            lignes.append(raison)
        if essai["changements"]:
            valeurs = [f"{k} de {a:g} à {b:g}" for k, (a, b) in essai["changements"].items()]
            lignes.append("Réglages modifiés depuis le précédent essai · " + ", ".join(valeurs) + ".")
        if essai.get("prix_amorce"):
            valeurs = [f"{k} de {a} à {b}" for k, (a, b) in essai["prix_amorce"].items()]
            lignes.append("Premières améliorations avant et après ajustement · " + ", ".join(valeurs) + " pièces.")
        essai["explication"] = " ".join(lignes)
    return dict(issue=issue, explication=texte, ecart_duree_actif_min=delta,
                effets_choix=[] if erreurs_minute else _effets_choix(minute))


def stagnation(tentatives):
    def ecarts(t):
        return {(c["regle"], c["profil"], c.get("installation"), c.get("seuil"),
                 c.get("motif") if c["regle"] == "moteur" else None):
                abs(c["ecart"]) if isinstance(c.get("ecart"), (int, float)) else 0
                for c in t["diagnostics"]}
    a, b, c = map(ecarts, tentatives)
    return bool(a) and a.keys() == b.keys() == c.keys() and all(a[k] <= b[k] <= c[k] for k in a)


def equilibrer(concept, carte, dossier, fiches=None, heures=None, tours=None):
    """cherche des durées puis des prix qui passent toutes les règles ; écrit prix.json et Site.json"""
    heures = heures or concept.get("duree_h", 3)
    objectif_h = heures
    tours = tours or max(5, 4 + len(concept["zones"]))     # plus de zones, plus de réglages à accorder
    site = dossier / "Site.json"
    durees, attraits, courbe, pente, elan, meilleur = {}, {}, 1.1, 1.0, 1.0, None
    amorce, candidat = 1.0, None
    sondages = []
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
        premier_choix(concept, prix)
        prix["durees"], prix["attraits"], prix["pente"] = dict(durees), dict(attraits), pente
        return prix

    def coefficients():
        return {f"{nom}.{cle}": v for nom, table in (("durees", durees), ("attraits", attraits))
                for cle, v in table.items()}

    # 1. les durées : un bâtiment agrandi ne doit pas rester vide
    passages, precedent = [], None
    for tour in range(3):
        ecrire(site, assembler(concept, carte, fiches, dict(durees=durees, attraits=attraits, pente=pente)), compact=True)
        # Sondage court à parc maximal ; les profils complets ci-dessous
        # confirment l'occupation après stabilisation longue.
        usage = banc("occuper", site, 120, 180)
        hors = _usages(concept, usage, 1.25)
        courant = coefficients()
        passages.append(dict(passage=tour + 1, changements=_changements(precedent, courant),
                             hors_cible={k: dict(mesure=u, bornes=_bornes_occupation(PAR_ID[k], 1.25))
                                         for k, u in hors.items()}))
        precedent = courant
        avant = dict(durees), dict(attraits)
        for k, u in hors.items():
            ajuster(k, u, 0.36 if modes[k] == "activity" else 0.14)
        if (durees, attraits) == avant:
            break
    dire(f"  occupation après {tour + 1} passage(s) · {len(hors)} hors cible préparatoire, "
         f"{usage['_marche']:.0%} du temps à marcher, {usage['_file']:.0%} en file")
    # 2. les prix, jugés par sept façons de jouer
    tentatives, precedent = [], None
    minutes = {}     # chaque mesure est liée au candidat exact
    arret = "limite d’essais"
    for tour in range(1, tours + 1):
        if candidat is None:
            prix = tarifer()
            journal = prix.pop("journal")
            ajustements = _prix_amorce(concept, prix, amorce)
        else:
            prix, ajustements = candidat
            candidat = None
        ecrire(site, assembler(concept, carte, fiches, prix), compact=True)
        # Avant les sept profils, vérifier le choix initial du nouveau parc
        # au vrai moteur, sur les mêmes prix que ceux qui seront simulés.
        if concept.get("premier_choix"):
            sonde = banc("minute", site)
            minutes[tour] = sonde
            erreurs = sonde["defauts"] + verifier_choix(concept, sonde) + _ventes_ouverture(concept, sonde)
            if erreurs:
                ecrire(dossier / "diagnostic-minute.json", dict(tour=tour, defauts=erreurs, premiere_minute=sonde))
                if meilleur is None:
                    raise Refus("Première minute à corriger avant calibrage", erreurs)
                arret = "première minute refusée après ajustement"
                break
        bilans = banc("jouer", site, max(9, heures * 3))
        controles = {}
        d = juger(concept, bilans, controles=controles)
        diagnostics = [c for c in controles.values() if not c["conforme"]]
        if tentatives:
            for c in tentatives[-1]["diagnostics"]:
                cle = c["regle"], c["profil"], c.get("installation")
                if cle in controles:
                    resultat = controles[cle]
                    c["suivant"] = dict(mesure=resultat["mesure"], conforme=resultat["conforme"])
        parametres = dict(cible_h=round(heures, 3), courbe=round(courbe, 3), pente=pente, elan=elan)
        if amorce < 1:
            parametres.update(amorce=amorce)
        courant = {**parametres, **coefficients()}
        actif = next(b for b in bilans if b["profil"] == "actif")
        # L'usage arrondi reste seul décisionnaire. Une archive sans compteurs
        # ou un relevé incohérent conserve le diagnostic historique.
        for b in bilans:
            if "sondageOccupation" in b and not _sondage_coherent(concept, b):
                del b["sondageOccupation"]
        if "sondageOccupation" in actif:
            comparables = [b for b in bilans if "sondageOccupation" in b]
            for diag in diagnostics:
                if diag["regle"] == "occupation":
                    diag["charge"] = _charge_occupation(actif["sondageOccupation"], diag)
                    if len(comparables) > 1:
                        diag["comparaison_profils"] = _comparer_occupation(PAR_ID[diag["installation"]], comparables)
        tentatives.append(dict(tour=tour, **parametres,
                               duree_actif_min=round(actif["fin"], 2), defauts=d,
                               changements=_changements(precedent, courant), diagnostics=diagnostics,
                               attentes_10min={b["profil"]: dict(duree_s=b["secheresse10"],
                                                               origine=b.get("attenteMax10")) for b in bilans}))
        if ajustements:
            tentatives[-1]["prix_amorce"] = ajustements
        precedent = courant
        dire(f"  équilibrage {tour} : {len(d)} défaut(s)" + (f", {d[0]}" if d else ""))
        if meilleur is None or len(d) < len(meilleur[0]):
            meilleur = (d, prix, bilans, journal, tour)
        if not d:
            break
        # Trois mêmes familles de diagnostics sans diminution de l'écart :
        # les réglages successifs ne convergent pas. Garder les mesures,
        # laisser l'agent corriger les places, les trajets ou la structure.
        if tour < tours and len(tentatives) >= 3 and stagnation(tentatives[-3:]):
            arret = "trois essais sans progrès"
            break
        regles = {c["regle"] for c in diagnostics}
        # Le prix global suit les revenus simulés et ne résout pas toujours une ouverture lente.
        # Isoler ce seul écart avant de retoucher les premières offres. Le banc rejoue tout.
        if regles == {"achats_3min"} and amorce == 1 and tour < tours:
            # Un pas par achat visé, sans passer sous la moitié du prix de départ.
            # Même joueur, même ouverture et même limite stricte de 180 s que le profil long.
            cible = REGLES["achats_3min"]
            deja = []
            for pas in range(1, cible // 2 + 1):
                facteur = 1 - pas / cible
                variante = deepcopy(prix)
                rabais = _prix_amorce(concept, variante, facteur)
                if not rabais or rabais in deja:
                    continue
                deja.append(rabais)
                ecrire(site, assembler(concept, carte, fiches, variante), compact=True)
                nombre = banc("achats", site)
                if type(nombre) is not int or nombre < 0:
                    raise Refus("Sondage des achats illisible", ["Nombre entier positif ou nul attendu."])
                sondages.append(dict(apres=tour, facteur=facteur, achats_3min=nombre, prix_amorce=rabais))
                if nombre >= cible:
                    amorce, candidat = facteur, (variante, rabais)
                    break
            if candidat is not None:
                continue
            arret = ("aucun tarif sondé n’atteint la cible" if deja
                     else "prix d’ouverture inchangés après arrondi ou plancher")
            break
        reglages = dict(durees), dict(attraits), courbe, heures, pente, elan
        if "croissance" in regles:
            pente = round(max(0.4, pente * 0.8), 3)
        for k, u in _usages(concept, actif["usage"]).items():
            ajuster(k, u, u * 1.3)
        debut = "sec_10min_s" in regles
        if debut and elan > 0.5:
            elan = round(elan - 0.1, 2)      # les tout premiers prix ne dépendent ni de la courbe ni de la durée
        if "sec_max_s" in regles or debut and reglages[-1] <= 0.5:
            courbe = max(0.6, courbe - 0.15)
            heures *= 0.93
        elif "duree_h" in regles:
            heures *= 1.15 if actif["fin"] / 60 < REGLES["duree_h"][0] else 0.85
        if (durees, attraits, courbe, heures, pente, elan) == reglages:
            arret = "réglages inchangés"
            break          # plus aucun réglage disponible : inutile de rejouer la même partie
    d, prix, bilans, journal, retenu = meilleur
    ecrire(dossier / "prix.json", prix)
    ecrire(site, assembler(concept, carte, fiches, prix), compact=True)
    a = next(b for b in bilans if b["profil"] == "actif")
    minute = minutes.get(retenu)
    if minute is None:
        minute = banc("minute", site)
    erreurs_minute = minute["defauts"] + verifier_choix(concept, minute) + _ventes_ouverture(concept, minute)
    d = d + erreurs_minute
    calibration = _expliquer(tentatives, retenu, arret, minute, erreurs_minute)
    calibration["occupation"] = passages
    if sondages:
        calibration["sondages_achats"] = sondages
    lent = max((b for b in bilans if b["fin"] >= 0), key=lambda b: b["fin"], default=None)
    attente = max((b for b in bilans if b["profil"] != "absent"), key=lambda b: b["secheresse"])
    ouverture = "même ouverture que le joueur"
    if minute.get("ouverture_approximative"):
        ouverture = "ouverture approximative sans les ajustements de préparation et d’arrivée du lecteur figé"
        dire(f"  Banc économique · {ouverture}. Épreuves de charge indisponibles.")
    elif minute.get("ouverture_panorama"):
        ouverture = "même amorce que le panorama du lecteur figé, sans épreuves de charge"
    bilan = dict(tours=len(tentatives), defauts=d, duree_h=round(a["fin"] / 60, 2), premier_achat_s=a["premier"], achats_3min=a["achats3"], zones_min=a["zones"],
                 revenus=[a["revenu10"], a["revenuFin"]], attente_max_s=attente["secheresse"],
                 occupation=a["usage"], note=a["note"], profils={b["profil"]: round(b["fin"], 1) for b in bilans},
                 objectif_h=objectif_h, tour_retenu=retenu, tentatives=tentatives, journal_tarification=journal,
                 calibration=calibration,
                 premiere_minute=minute, profils_chronometres=CHRONOMETRES, profils_surete=SURETE,
                 profil_le_plus_lent=lent["profil"] if lent else None, profil_attente_max=attente["profil"],
                 mesures_par_profil={b["profil"]: b for b in bilans},
                 unites=dict(fin="minutes actives jusqu’à tous les achats, -1 si inachevé", zones="minutes actives",
                             journal_tarification="simulation avant réglage du premier choix et des améliorations initiales, prix définitifs dans prix.json",
                             premiere_minute=f"{ouverture} à 60 et 180 s, première vente par métier, un achat au plus, attente cumulée en secondes-personnes depuis le choix",
                             premier="secondes actives", secheresse="secondes sans offre accessible",
                             secheresseA="fin de l’attente en minutes actives", gainAbsence="minutes de recettes",
                             usage="fractions mesurées pendant 8 min après 10 min de stabilisation",
                             courbe=["minute active", "pièces/min", "solde", "visiteurs dans le parc"]))
    if minute.get("mode_banc") == "economie_seule":
        bilan.update(_PORTEE_PANORAMA if minute.get("ouverture_panorama") else _PORTEE_REDUITE)
    ecrire(dossier / "equilibre.json", bilan)
    dire("  " + calibration["explication"])
    if d:
        for piste in dict.fromkeys(c["piste"] for c in tentatives[retenu - 1]["diagnostics"] if "piste" in c):
            dire("  " + piste)
        raise Refus(f"Économie non validée après {len(tentatives)} essai(s)", d)
    if concept.get("premier_choix"):
        for effet in calibration["effets_choix"]:
            dire("  " + effet["explication"])
    dire(f"  {len(bilans)} profils terminés · actif {bilan['duree_h']:.2f} h · plus lent {lent['profil']} {lent['fin']:.1f} min"
         f" · attente maximale hors absences {attente['secheresse']} s ({attente['profil']})"
         f" · {len(minute['choix'])} choix comparés à la partie sans achat")
    return bilan


class _SondesAbsentes(Refus):
    """Refus spécifique des anciens moteurs sans les deux sondes connues."""


def _entrees_banc(dossier, *, fige=False):
    moteur = paquet_jeu(dossier.parent, fige) / "Core"
    return dict(site=empreinte(dossier / "Site.json"), moteur=empreinte(moteur), banc=empreinte(*sources_banc(moteur)))


def _entrees_charge(dossier):
    if not lire(dossier / "etat.json", {}).get("paquet_fige"):
        raise Refus("Diagnostic réservé à une archive", ["Le paquet du jeu doit être figé."])
    return _entrees_banc(dossier, fige=True)


def _verifier_charge(dossier, rapport):
    """Une mesure comparable au calcul d'occupation ne suffit jamais à valider le jeu."""
    if (not isinstance(rapport, dict) or rapport.get("charge_partielle") is not True
            or rapport.get("epreuves_completes") is not False
            or not isinstance(rapport.get("mesures"), dict) or not isinstance(rapport.get("defauts"), list)
            or rapport.get("entrees") != _entrees_charge(dossier)):
        raise Refus("Diagnostic d’archive invalide", ["Moteur, banc, site ou structure du relevé différents."])
    m = rapport["mesures"]
    defauts = list(rapport["defauts"])
    if (m.get("charge_partielle") is not True or m.get("prechauffage_s") != 600
            or m.get("duree_s") != 480 or m.get("releves") != 240):
        defauts.append("Fenêtre d’observation incomplète.")
    pic = m.get("visiteurs_pic")
    if (type(pic) is not int or pic < 1 or any(type(m.get(k)) is not int or not 0 <= m[k] <= pic
                                              for k in ("file_pic", "reservations_pic"))):
        defauts.append("Comptages de visiteurs incohérents.")
    lieux = {f["id"] for f in lire(dossier / "Site.json")["facilities"]}
    services = m.get("services")
    if (not lieux or not isinstance(services, dict) or set(services) != lieux
            or any(type(v) is not int or v < 1 for v in services.values())):
        defauts.append("Installation absente ou sans service pendant la mesure.")
    usage = m.get("occupation")
    if (not isinstance(usage, dict) or set(usage) != lieux | {"_marche", "_file"}
            or any(type(v) not in (int, float) or not 0 <= v <= 1 for v in usage.values())):
        defauts.append("Mesures d’occupation incohérentes.")
    if defauts:
        raise Refus("Charge partielle à examiner", [str(v) for v in defauts[:8]])


def charge_archive(dossier, *, relire=False):
    cible = dossier / "charge-archive.json"
    if relire:
        rapport = lire(cible)
    else:
        entrees = _entrees_charge(dossier)
        rapport = banc("charge", dossier / "Site.json")
        if not isinstance(rapport, dict):
            raise Refus("Diagnostic d’archive invalide", ["Rapport de charge illisible."])
        rapport["entrees"] = entrees
        rapport["epreuves_completes"] = False
        _verifier_charge(dossier, rapport)
        ecrire(cible, rapport)
        rapport = lire(cible)
    _verifier_charge(dossier, rapport)
    return rapport["mesures"]


def eprouver(dossier):
    """blocages, réservations, sauvegarde, fichiers coupés, améliorations sans effet"""
    try:
        r = banc("eprouver", dossier / "Site.json")
    except _SondesAbsentes as absence:
        try:
            charge_archive(dossier)
            precision = "Relevé de charge partiel conservé dans charge-archive.json. Les épreuves restent bloquées."
        except Refus as erreur:
            precision = "Diagnostic de charge indisponible · " + str(erreur)
        raise Refus(absence.titre, [precision, *absence.defauts]) from absence
    if not isinstance(r, dict) or "charge_partielle" in r or (
            isinstance(r.get("mesures"), dict) and "charge_partielle" in r["mesures"]):
        raise Refus("Épreuves du parc incomplètes", ["Un diagnostic partiel ne vaut pas validation."])
    ecrire(dossier / "epreuves.json", r)
    if r["defauts"]:
        raise Refus("Simulation à corriger", r["defauts"])
    return dict(r["mesures"], **circuler(dossier))


def reprise_circulation(dossier, *, entrees=None):
    """Le rapport approfondi séparé impose-t-il une reprise ? Lecture seule, sans lancer le banc."""
    annexe = dossier / "circulation-complete.json"
    if not annexe.exists():
        return False
    try:
        etat = lire(dossier / "etat.json", {})
        if not isinstance(etat, dict):
            return True
        if etat.get("paquet_fige"):
            return False
        rapport = lire(annexe)
        # Une correction du site ou du banc ne prouve pas que le cas refusé passe.
        # Cela couvre aussi les anciens diagnostics, dépourvus d'empreintes.
        if (not isinstance(rapport, dict) or "a_reprendre" in rapport or rapport.get("defauts") != []
                or rapport.get("mode") != "complet"):
            return True
        # Un succès antérieur sur d'autres entrées reste un diagnostic historique.
        if "entrees" in rapport:
            trace = rapport["entrees"]
            if not isinstance(trace, dict) or any(not isinstance(trace.get(k), str) or not trace[k]
                                                  for k in ("site", "moteur", "banc")):
                return True
            if trace != (entrees or _entrees_banc(dossier)):
                # Un autre site peut avoir d'autres capacités. Vérifier tout de
                # même que les trente cas annoncés ont bien été enregistrés.
                bilan_circulation(rapport, complet=True)
                return False
        bilan_circulation(rapport, lire(dossier / "Site.json"), complet=True)
    except (Refus, ValueError, OSError):
        return True
    return False


def circuler(dossier, *, complet=False):
    """Trente minutes à chaque âge du parking, une graine fixe et une seconde
    au parc complet. Mode approfondi : toutes les graines à tous les âges."""
    if lire(dossier / "etat.json", {}).get("paquet_fige"):
        dire("Paquet figé : la circulation d'origine est conservée, sans l'épreuve des trente minutes.")
        return {}
    entrees = _entrees_banc(dossier)
    moteur = entrees["moteur"]
    precedent = lire(dossier / "circulation.json", {})
    if not isinstance(precedent, dict):
        raise Refus("Rapport de circulation illisible", ["Revoir circulation.json avant de choisir la portée des essais."])
    # Un essai complet en échec ne doit pas se transformer en essai court
    # au deuxième passage simplement parce que la nouvelle clé a été écrite.
    reprise = not complet and reprise_circulation(dossier, entrees=entrees)
    approfondir = (complet or reprise or bool(precedent.get("moteur") and precedent["moteur"] != moteur)
                   or precedent.get("a_reprendre") == "complet"
                   or precedent.get("mode") == "complet" and bool(precedent.get("defauts")))
    annexe = dossier / "circulation-complete.json"
    sortie = annexe if complet else dossier / "circulation.json"
    if approfondir:
        # Même une interruption avant la réponse du banc doit préserver la portée.
        ecrire(sortie, dict(moteur=moteur, entrees=entrees, a_reprendre="complet",
                           defauts=["Essai approfondi interrompu ou en cours."]))
    r = None
    try:
        r = banc("circuler", dossier / "Site.json", *(["complet"] if approfondir else []))
        bilan = bilan_circulation(r, lire(dossier / "Site.json"), complet=approfondir)
        if entrees != _entrees_banc(dossier):
            raise Refus("Circulation à reprendre", ["Site, moteur ou banc modifié pendant les essais."])
    except Refus as erreur:
        diagnostic = dict(r) if isinstance(r, dict) else {}
        diagnostic.update(moteur=moteur, entrees=entrees, defauts=erreur.defauts or [erreur.titre],
                          a_reprendre="complet" if approfondir else "cible")
        ecrire(sortie, diagnostic)
        raise
    rapport = dict(r, moteur=moteur, entrees=entrees)
    ecrire(sortie, rapport)
    if reprise:
        # Le même passage complet valide les deux rapports sans rejouer les trente cas.
        ecrire(annexe, rapport)
    return bilan


# Contrat lu indépendamment du rapport. Un fichier raccourci ou une limite
# assouplie dans le JSON ne peut pas valider le banc de trente minutes.
_FLUX = dict(duree_s=1800, sans_arrivee_s=45, premiere_voiture_s=5, sejour_max_s=900, plein_sans_depart_s=75,
             plein_part=.5, sejour_median_s=600, cycle_depart_s=300, retours_max=2, promenades_max=3,
             graines=[2463534242, 7919, 104729, 1299709, 15485863])
# Flux.CycleCourt contrôle la première admission et les suivantes à la décision
# de départ. Flux.Tout accorde une seconde d'écart aux fins d'arrêt observées.
_ADMISSION_NAVETTE_S = 180
_CYCLE_VISITEURS_S = 720
_MARGE_QUAI_S = 15
_COMPTAGES = ("places arrivees arrivees_navette arrets_navette arrets_vides passages_sans_arret descentes montees "
              "departs visiteurs visiteurs_max sejours promenades_max retours_max visiteurs_fermeture voitures_fermeture "
              "passagers_navette_fermeture deposes_voitures_fermeture visiteurs_restants voitures_restantes").split()
_MESURES_FLUX = ("intervalle_navette_min_s sans_arrivee_s sans_arrivee_a sans_voiture_s plein_part plein_sans_depart_s sejour_median_s sejour_max_s "
                 "cycle_voiture_s pas_apres_30_min_s").split()


def _anomalie_cycle(cycle, premiere, niveaux):
    """Relire les témoins de début et fin de progression fournis par Flux.CycleCourt."""
    if (not isinstance(cycle, dict) or cycle.get("defauts") != [] or not isinstance(cycle.get("niveaux"), list)
            or type(cycle.get("premiere_voiture_s")) not in (int, float) or cycle["premiere_voiture_s"] != premiere):
        return "Cycle des visiteurs absent, en échec ou incompatible avec la première voiture"
    attendus = {n for n in (2, len(niveaux)) if 1 < n <= len(niveaux)}
    for cas in cycle["niveaux"]:
        if not isinstance(cas, dict) or type(cas.get("niveau")) is not int or cas["niveau"] not in attendus:
            return "Cycle des visiteurs · niveau inconnu ou répété"
        n = cas["niveau"]
        attendus.remove(n)
        for cle in ("admissions_navette", "passages_retour", "attente_max_quai_s"):
            if type(cas.get(cle)) is not int or not 0 <= cas[cle] <= 2**31 - 1:
                return f"Cycle des visiteurs N{n} · mesure absente ou invalide · {cle}"
        palier = niveaux[n - 1]
        places, periode = NAVETTE[n - 1] if palier is None else (palier["shuttleSeats"], palier.get("shuttleSeconds", 0))
        if type(periode) not in (int, float) or not 0 <= periode < math.inf or places and not periode:
            return f"Cycle des visiteurs N{n} · période de navette invalide"
        admissions = cas["admissions_navette"]
        if (bool(admissions) != bool(places) or admissions * _ADMISSION_NAVETTE_S > _CYCLE_VISITEURS_S
                or not places and (cas["passages_retour"] or cas["attente_max_quai_s"])):
            return f"Cycle des visiteurs N{n} · admissions ou retours de navette incohérents"
        if cas["attente_max_quai_s"] > min(_CYCLE_VISITEURS_S, 2 * periode + _MARGE_QUAI_S):
            return f"Cycle des visiteurs N{n} · attente au quai au-delà de deux rotations et de la marge"
    if attendus:
        return f"Cycle des visiteurs · niveaux manquants {sorted(attendus)}"


def _anomalie_flux(x, niveau, plafond, *, historique=False):
    """Un relevé par graine et niveau, y compris les déposes encore en route à la fermeture."""
    for k in _COMPTAGES:
        if type(x.get(k)) is not int or not 0 <= x[k] <= 2**31 - 1:
            return f"comptage absent ou invalide · {k}"
    for k in _MESURES_FLUX:
        if historique and k == "intervalle_navette_min_s":
            continue
        if type(x.get(k)) not in (int, float) or not 0 <= x[k] <= _FLUX["duree_s"]:
            return f"mesure absente ou invalide · {k}"
    for k in ("sans_arrivee_s", "plein_part", "plein_sans_depart_s", "sejour_median_s",
              "sejour_max_s", "retours_max", "promenades_max"):
        if x[k] > _FLUX[k]:
            return f"limite dépassée · {k}"
    # La durée d'un silence est arrondie au dixième. Le dernier pas de la visite
    # apparaît dans la médiane des séjours terminés mais pas dans la présence maximale.
    if (x["sans_arrivee_a"] + x["sans_arrivee_s"] > _FLUX["duree_s"] + .05
            or x["sejour_median_s"] > x["sejour_max_s"] + .100001):
        return "chronologie de la visite incohérente"
    if x["niveau"] == 1 and x["cycle_voiture_s"] > _FLUX["cycle_depart_s"]:
        return "premier stationnement trop long"
    if not 0 < x["departs"] <= x["arrivees"] <= 2 * x["departs"] or not x["places"]:
        return "arrivées ou départs de voitures incohérents"
    if not (0 < x["sejours"] <= x["visiteurs"] and 0 < x["visiteurs_max"] <= x["visiteurs"]):
        return "comptage de visiteurs incohérent"
    admissions = x["arrivees_navette"]
    if bool(admissions) != bool(x["descentes"]):
        return "admissions de navette incohérentes"
    if not historique:
        intervalle = x["intervalle_navette_min_s"]
        if (admissions <= 1 and intervalle != 0 or admissions > 1 and intervalle < _ADMISSION_NAVETTE_S - 1
                or (admissions - 1) * intervalle > _FLUX["duree_s"]):
            return "intervalle des admissions de navette incohérent"
    if niveau is not None:
        if x["places"] != niveau["stalls"] or plafond < 240 and x["visiteurs_max"] >= plafond:
            return "places ou affluence incompatibles avec le site"
        # Le dernier arrêt peut être encore en cours à la fin des trente minutes.
        # Seuls les arrêts terminés contribuent aux montées et aux descentes.
        places = niveau["shuttleSeats"]
        if (bool(places) != bool(x["arrets_navette"])
                or x["descentes"] > places * x["arrivees_navette"] or x["montees"] > places * x["arrets_navette"]
                or abs(x["passagers_navette_fermeture"] - (x["descentes"] - x["montees"])) > places):
            return "service de navette incompatible avec le site"
    if (x["arrets_vides"] or x["arrivees_navette"] > min(x["descentes"], x["arrets_navette"])
            or x["arrets_navette"] > x["descentes"] + x["montees"]
            or not x["montees"] <= x["descentes"] <= x["visiteurs"] or x["montees"] > x["sejours"]
            or not x["arrets_navette"] and (x["montees"] or x["descentes"] or x["passagers_navette_fermeture"])):
        return "arrêts et passagers de navette incohérents"
    if (x["visiteurs_fermeture"] != x["visiteurs"] - x["sejours"]
            or not x["passagers_navette_fermeture"] <= x["visiteurs_fermeture"] <= x["visiteurs_max"]
            or not x["arrivees"] - x["departs"] <= x["voitures_fermeture"] <= x["arrivees"]
            or x["deposes_voitures_fermeture"] and not x["voitures_fermeture"]
            or x["pas_apres_30_min_s"] > _FLUX["sejour_max_s"] or x["visiteurs_restants"] or x["voitures_restantes"]):
        return "fermeture incomplète ou incohérente"


def bilan_circulation(r, site=None, *, complet=None):
    """Relire les essais avant de reprendre les chiffres dans l'état ou les preuves de livraison."""
    return _relire_circulation(r, site, complet=complet, historique=False)


def _relire_circulation(r, site, *, complet, historique):
    def refuser(message):
        raise Refus("Rapport de circulation invalide", [message])

    if not isinstance(r, dict) or not isinstance(r.get("defauts"), list):
        refuser("Rapport absent ou illisible")
    if r["defauts"]:
        raise Refus("Circulation à corriger", [str(d) for d in r["defauts"]])
    if "a_reprendre" in r or r.get("mode") not in ("complet", "cible"):
        refuser("Mode de circulation absent ou inconnu")
    long = r["mode"] == "complet"
    if complet is not None and long != complet:
        refuser("Mode de circulation différent de celui demandé")
    graines = _FLUX["graines"] if long else _FLUX["graines"][:2]
    if r.get("seuils") != (_FLUX | {"graines": graines}):
        refuser("Seuils, durée ou graines différents du protocole")
    premiere = r.get("premiere_voiture_s")
    if type(premiere) not in (int, float) or not 0 < premiere <= _FLUX["premiere_voiture_s"]:
        refuser("Première voiture absente ou hors délai")
    niveaux, plafond = [None] * len(NAVETTE), None
    if site is not None:
        parking = site.get("parking") if isinstance(site, dict) else None
        niveaux = parking.get("levels") if isinstance(parking, dict) else None
        if not isinstance(niveaux, list) or not niveaux or any(
                not isinstance(p, dict) or type(p.get("stalls")) is not int or p["stalls"] < 1
                or type(p.get("shuttleSeats")) is not int or p["shuttleSeats"] < 0 for p in niveaux):
            refuser("Capacités du parking ou de la navette absentes")
        plafond = site.get("maxVisitors")
        if type(plafond) is not int or plafond < 20:
            refuser("Plafond de visiteurs absent ou invalide")

    if not historique:
        anomalie = _anomalie_cycle(r.get("cycle_visiteurs"), premiere, niveaux)
        if anomalie:
            refuser(anomalie)
    cas = {n: f"parking N{n}" for n in (1, 2, 3, 5, 10) if n <= len(niveaux)}
    cas[len(niveaux) + 1] = "parc complet"
    attendus = {(n, g) for n in cas for g in (graines if long else graines[:1])}
    if not long:
        attendus.add((len(niveaux) + 1, graines[1]))
    releves = r.get("releves")
    if (type(r.get("cas")) is not int or r["cas"] != len(attendus)
            or not isinstance(releves, list) or len(releves) != len(attendus)):
        refuser(f"{len(attendus)} relevés attendus, un par cas et par graine")
    for x in releves:
        if not isinstance(x, dict) or type(x.get("niveau")) is not int or type(x.get("graine")) is not int:
            refuser("Niveau ou graine absent")
        n, g = x["niveau"], x["graine"]
        if (n, g) not in attendus or x.get("cas") != cas[n]:
            refuser(f"Cas inconnu ou répété · niveau {n}, graine {g}")
        attendus.remove((n, g))
        anomalie = _anomalie_flux(x, niveaux[min(n, len(niveaux)) - 1], plafond, historique=historique)
        if anomalie:
            refuser(f"{cas[n]}, graine {g} · {anomalie}")
    return dict(premiere_voiture_s=premiere, sans_arrivee_max_s=max(x["sans_arrivee_s"] for x in releves),
                arrets_vides=sum(x["arrets_vides"] for x in releves), sejour_max_s=max(x["sejour_max_s"] for x in releves),
                parking_plein_max=max(x["plein_part"] for x in releves), cas_circulation=len(releves),
                fermeture_max_s=max(x["pas_apres_30_min_s"] for x in releves))


# Les mesures sont comparées scénario par scénario. Les deux séries restent
# intactes, et ce diagnostic ne peut pas valider une étape de production.
_INDICATEURS = {
    "visiteurs": "Visiteurs",
    "arrivees": "Arrivées de voitures",
    "arrivees_navette": "Arrêts avec descente",
    "descentes": "Passagers déposés",
    "cycle_voiture_s": "Voiture avant départ (s)",
    "sejour_median_s": "Séjour des visiteurs (s)",
    "visiteurs_max": "Pic de fréquentation",
    "sans_arrivee_s": "Plus long silence (s)",
    "plein_part": "Part du temps où le parking est plein",
    "pas_apres_30_min_s": "Évacuation après fermeture (s)",
}


def _lire_essai(chemin, archives):
    from .conception import identifiant
    fichier = Path(chemin)
    if fichier.is_dir():
        f = fichier / "Fabrique" if (fichier / "Fabrique").is_dir() else fichier
        fichier = f / "circulation-complete.json"
    plan = fichier.with_name("Site.json")
    try:
        # Lire la même version du site pour le contrôle et pour les chiffres.
        donnees = plan.read_bytes()
        site = json.loads(donnees.decode("utf-8-sig"))
        rapport = lire(fichier)
        cle_site = empreinte(plan)
        if plan.read_bytes() != donnees:
            raise Refus("Comparaison interrompue", ["Le site a changé pendant la lecture."])
    except (OSError, ValueError) as exc:
        raise Refus("Comparaison impossible", ["Joindre le rapport lisible et son Site.json dans le même dossier."]) from exc
    if not isinstance(site, dict) or not identifiant(site.get("id")) or not isinstance(rapport, dict):
        raise Refus("Comparaison impossible", ["Site sans identifiant ou rapport invalide."])
    moteur = rapport.get("moteur")
    if not isinstance(moteur, str) or not re.fullmatch("[0-9a-f]{16}", moteur):
        raise Refus("Comparaison impossible", ["Version du moteur absente."])
    lie = "entrees" in rapport
    if lie:
        marque = rapport["entrees"]
        if (not isinstance(marque, dict) or marque.get("moteur") != moteur
                or not isinstance(marque.get("banc"), str) or not re.fullmatch("[0-9a-f]{16}", marque["banc"])
                or marque.get("site") != cle_site):
            raise Refus("Comparaison impossible", ["Le site ou la version du moteur ne correspond pas au relevé."])
    elif not archives:
        raise Refus("Ancien relevé non lié au site", ["Utiliser --archives uniquement pour une comparaison historique."])
    lignes = rapport.get("releves")
    ancien = (not lie and "cycle_visiteurs" not in rapport and isinstance(lignes, list)
              and all(isinstance(x, dict) and "intervalle_navette_min_s" not in x for x in lignes))
    _relire_circulation(rapport, site, complet=None, historique=ancien)
    meta = dict(jeu=site["id"], moteur=moteur, mode=rapport["mode"], site_lie=lie, ancien_protocole=ancien)
    return meta, {(x["niveau"], x["graine"]): x for x in lignes}


def comparer_flux(avant, apres, *, archives=False):
    """Comparer deux mesures du même parc en lecture seule, sans modifier la simulation."""
    from statistics import mean
    a, gauche = _lire_essai(avant, archives)
    b, droite = _lire_essai(apres, archives)
    if (a["jeu"] != b["jeu"] or a["mode"] != b["mode"] or gauche.keys() != droite.keys()
            or any(gauche[i]["cas"] != droite[i]["cas"] for i in gauche)):
        raise Refus("Essais non comparables", ["Choisir le même jeu, les mêmes cas et les mêmes graines."])
    groupes = []
    for n in sorted({i for i, _ in gauche}):
        cles = sorted(k for k in gauche if k[0] == n)
        mesures = {}
        for cle in _INDICATEURS:
            valeurs = [gauche[k][cle] for k in cles]
            recentes = [droite[k][cle] for k in cles]
            variations = [y - x for x, y in zip(valeurs, recentes)]
            # Flux.cs donne les fractions au millième. La moyenne de cinq
            # graines peut valoir 0,0002, soit 0,02 % de la durée observée.
            dec = 4 if cle == "plein_part" else 2
            mesures[cle] = dict(avant=round(mean(valeurs), dec), apres=round(mean(recentes), dec),
                                ecart=round(mean(variations), dec), minimum=round(min(variations), dec),
                                maximum=round(max(variations), dec))
        groupes.append(dict(cas=gauche[cles[0]]["cas"], graines=[k[1] for k in cles], mesures=mesures))
    return dict(avant=a, apres=b, paires=len(gauche), duree_s=_FLUX["duree_s"], groupes=groupes)


def afficher_flux(resultat):
    a, b = resultat["avant"], resultat["apres"]
    dire(f"{a['jeu']} · {resultat['paires']} paires de 30 minutes · {a['moteur']} → {b['moteur']}")
    if not (a["site_lie"] and b["site_lie"]):
        dire("Archives sans empreinte de site. Comparaison descriptive hors validation.")
    if a["ancien_protocole"] or b["ancien_protocole"]:
        dire("Ancien protocole sans suivi du cycle des visiteurs ni de l’intervalle entre admissions.")
    dire("Moyennes par scénario. Les durées de séjour et de voiture sont les moyennes des médianes de chaque essai.")
    dire("Le cycle voiture va de sa première présence au début du départ et inclut le stationnement.")
    dire("Un arrêt avec descente compte une fois, quel que soit le nombre de passagers déposés.")
    dire("Les écarts ne permettent pas d’isoler la cause des variations.")
    for g in resultat["groupes"]:
        dire(f"\n{g['cas']} · {len(g['graines'])} paire(s)")
        for cle, nom in _INDICATEURS.items():
            r = g["mesures"][cle]
            if cle == "plein_part":
                points = r["ecart"] * 100
                unite = "points" if abs(points) >= 2 else "point"
                dire(f"  {nom:<34} {r['avant'] * 100:>6.2f} % → {r['apres'] * 100:>6.2f} %   "
                     f"{points:+8.2f} {unite} de pourcentage".replace(".", ","))
            else:
                dire(f"  {nom:<34} {r['avant']:>8.2f} → {r['apres']:>8.2f}   {r['ecart']:+8.2f}".replace(".", ","))
