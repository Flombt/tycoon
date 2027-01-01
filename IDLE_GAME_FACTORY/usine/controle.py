"""L'usine se contrôle elle-même, sans toucher à un jeu : à lancer après toute modification de l'usine ou du framework."""
import copy
import json
import os
import subprocess
import sys
import tempfile
import threading
import time
from pathlib import Path

from . import carte, conception, economie, equipe, modeles, parking, references, unity
from .commun import CACHE, SOCLE, USINE, Refus, dire, ecrire, lire


def code():
    """compile le C# du paquet en quelques secondes, avec le compilateur d'Unity, sans ouvrir Unity"""
    e = unity.editeur().parent / "Data"
    csc = [str(e / "DotNetSdkRoslyn/csc.exe")] if (e / "DotNetSdkRoslyn/csc.exe").exists() else ["dotnet", str(e / "DotNetSdkRoslyn/csc.dll")]
    entree = unity.bibliotheque_entree()
    paquet = SOCLE / unity.PAQUET
    with tempfile.TemporaryDirectory() as t:
        t = Path(t)
        base = ["-nologo", "-target:library", "-langversion:9", "-nostdlib+", "-nowarn:0649,1701,1702,0169,0414"]
        base += [f'-r:"{d}"' for d in [*(e / "NetStandard/ref/2.1.0").glob("*.dll"), *(e / "Managed/UnityEngine").glob("*.dll"), entree]]
        defauts = []
        for nom, dossier, garde, refs, plus in (("Core", "Core", "", (), ""), ("Runtime", "Runtime", "", (), ""), ("Park", "Park", "", ("Core", "Runtime"), ",PARK_REVIEW"),
                                                ("Editor", "Editor", "", ("Core", "Runtime", "Park"), ",UNITY_EDITOR")):
            fichiers = [f for f in (paquet / dossier).rglob("*.cs") if garde in f.name]
            rsp = t / f"{nom}.rsp"
            rsp.write_text("\n".join([*base, f"-define:UNITY_STANDALONE,UNITY_STANDALONE_WIN,UNITY_6000_0_OR_NEWER{plus}", f'-out:"{t / nom}.dll"', *(f'-r:"{t / r}.dll"' for r in refs), *(f'"{f}"' for f in fichiers)]), encoding="utf-8")
            r = subprocess.run([*csc, f"@{rsp}"], capture_output=True, text=True, encoding="utf-8", errors="replace")
            diagnostic = (r.stdout + "\n" + r.stderr).strip()
            defauts += sorted({l.split("com.flo.mobile-tycoon")[-1].strip("\\/")[:220] for l in diagnostic.splitlines() if "error" in l})
            if not defauts and (r.returncode or not (t / f"{nom}.dll").is_file()):
                defauts.append(f"{nom} · compilateur arrêté avec le code {r.returncode} · {diagnostic[-300:]}")
            if defauts:
                break
        return defauts[:20]


def concepts():
    """chaque exemple passe ; chaque faute glissée exprès est refusée"""
    from .premier_jeu import paysage_exemple, sources_exemple
    d = []
    for f in sorted((USINE / "exemples").glob("*.json")):
        c = lire(f)
        erreurs = conception.controler(c)
        if erreurs:
            d += [f"{f.name} : {x}" for x in erreurs]
            continue
        try:
            sources_exemple(c, f.parent)
            paysage_exemple(f)
        except Refus as e:
            d += [f"{f.name} · {e.titre} · {x}" for x in e.defauts]
        sans_service = copy.deepcopy(c)
        for i in sans_service["installations"]:
            if i["role"] in conception.SERVICES:
                i.pop("ouvert", None)
        if not any("service payant" in m for m in conception.controler(sans_service)):
            d.append(f"{f.name} · activité seule acceptée")
        if conception.controler(conception.ouverture(sans_service)):
            d.append(f"{f.name} · le service de départ reste inaccessible")
        fautes = {"zone sans nouveauté": lambda x: x["zones"][1].pop("nouveaute"), "palier identique": lambda x: x["installations"][2]["paliers"][2].update({k: x["installations"][2]["paliers"][1][k] for k in ("places", "file", "duree")}),
                  "deux entrées": lambda x: x["installations"][1].update(role="entrance"), "durée impossible": lambda x: x["installations"][2]["paliers"][0].update(duree=9999),
                  "petit parking": lambda x: x["parking"].update(paliers=[dict(nom="Bord de route", places=4)])}
        for nom, faute in fautes.items():
            x = copy.deepcopy(c)
            faute(x)
            if not conception.controler(x):
                d.append(f"{f.name} : la faute « {nom} » passe le contrôle")
    return d


def cartes():
    from . import maquettes, previsualisation

    d = []
    for f in sorted((USINE / "exemples").glob("*.json")):
        c = lire(f)
        try:
            k = carte.generer(c, essais=120)
            d += [f"{f.name} : {x}" for x in carte.verifier_decor(k)]
            if sum(q["m"] == "point-information" for q in k["decor"]) != 1:
                d.append(f"{f.name} · office absent ou répété")
            for w, h in ((486, 864), (360, 640), (390, 844)):
                for complet in (False, True):
                    previsualisation.verifier_orientation(maquettes.Cadrage(c, k, complet, (w, h)))
                if carte.premier_ecran(c, k, w/h) > .0001:
                    d.append(f"{f.name} · départ hors écran en {w} × {h}")
        except Refus as e:
            d += [f"{f.name} : {x}" for x in e.defauts]
    return d


def _evenements(exemples):
    """Un thème inédit peut avoir son propre moyen de transport."""
    from atelier.escales import choix, defauts
    d = []
    fixture = dict(theme="jardin botanique", evenement=dict(titre="Foire aux orchidées", modele="triporteur-orchidees",
                   icone="flower", raison="La pépiniériste achète les jeunes orchidées de la serre."))
    d.extend(defauts(fixture))
    for change in (dict(icone="inconnu"), dict(modele="parade"), dict(raison=""), dict(titre="x"*22)):
        if not defauts(dict(fixture, evenement={**fixture["evenement"],**change})):
            d.append("Événement invalide accepté · " + str(change))
    if not defauts(dict(theme="jardin botanique")):
        d.append("Un nouveau thème reçoit un événement arbitraire")
    volcan = dict(fixture["evenement"], titre="Fête du volcan", raison="Les bénévoles mesurent la lave du volcan.", icone="flight")
    if not defauts(dict(theme="île volcanique", evenement=volcan)):
        d.append("« volcan » passe pour un vol")
    vol = dict(titre="Baptême de l’air", modele="biplan", icone="flight",
               raison="Le club réserve la piste pour les premiers vols des élèves.")
    for erreur in defauts(dict(theme="École de pilotage", evenement=vol)):
        d.append("École de pilotage · " + erreur)
    for exemple in exemples:
        c = lire(exemple)
        reference = choix({"theme": c.get("theme")})
        if reference and reference["icone"] != "flight":
            essai = dict(c, evenement=dict(reference, icone="flight"))
            if not defauts(essai):
                d.append(exemple.name + " reçoit un hélicoptère sans lien")
    return d


def commerce():
    """Contrôle les exemples, les commandes, les pictogrammes et la reprise des paiements."""
    import sys
    from atelier.escales import ICONES
    d = []
    package = SOCLE / unity.PAQUET / "Park/Commerce"
    pages = (package / "TradePages.cs").read_text(encoding="utf-8")
    panel = (package / "TradePanel.cs").read_text(encoding="utf-8")
    icons = (package / "TradeArt.cs").read_text(encoding="utf-8")
    styles = (package / "Resources/TycoonCommerce/Market.uss").read_text(encoding="utf-8")
    for term in ("Caption(", "Equivalent(", "joyaux disponibles", "Valeurs indicatives", "min de gains", "Déjà versés", "≈", "market-caption",
                 "maximum 2 h", "au tarif du petit lot", "tes recettes habituelles", "min de jeu par jour",
                 "h de gains hors ligne", "joyaux restants", "joyaux en stock"):
        if term.casefold() in (pages + panel + styles).casefold():
            d.append("Texte redondant dans le parcours de boutique · " + term)
    for symbol in ("gem", "gift", *ICONES):
        if f'case "{symbol}":' not in icons:
            d.append("Pictogramme sans dessin · " + symbol)
    for name in ("absence-simple", "absence-double", "absence-triple", "payer-triple", "annuler-video", "voir-escale", "valider-change", "valider-achat"):
        if f'"{name}"' not in pages:
            d.append("Action absente · " + name)
    offre = pages.split("public void OpenOffer()", 1)[-1].split("void Watch(", 1)[0]
    if "passer-escale" in offre or offre.count('Command(content,"voir-escale"') != 1 or "market-offer-gain" not in offre:
        d.append("Récompense : un seul bouton vidéo avec le gain, sans Passer")
    if "chip.style.right=7" not in panel or "chip.style.left=StyleKeyword.Auto" not in panel or "market-offer-card" not in styles:
        d.append("Récompense : raccourci à droite et carte compacte obligatoire")
    if "TycoonCommerce/Offers/" not in icons or "ScaleMode.ScaleToFit" not in icons:
        d.append("Récompense : illustrations locales thématiques manquantes")
    fiches = (package.parent / "ParkHud.Pages.cs").read_text(encoding="utf-8")
    hud = (package.parent.parent / "Runtime/TycoonHud.cs").read_text(encoding="utf-8")
    for term in ("En ligne", "Modèle du niv.", "Améliorer +1", "Il manque", "Appeler un bus de 200 visiteurs", ' + " pl."'):
        if term in fiches or term in hud:
            d.append("Texte interdit dans les commandes et fiches · " + term)
    if 'Metrics(("Place", HudSymbol.Car)' not in fiches or 'offer.Available || poor' not in hud:
        d.append("Capacité Place ou prix grisé absent")
    d.extend(_evenements((USINE / "exemples").glob("*.json")))
    tests = SOCLE / "Tools/Commerce/serveur"
    result = subprocess.run([sys.executable, "-B", "-m", "unittest", "-q", "test_service"], cwd=tests,
                            capture_output=True, encoding="utf-8", errors="replace", timeout=40)
    if result.returncode:
        d.append("Reprise des achats · " + result.stderr[-400:])
    result = subprocess.run([sys.executable, "-B", "-X", "utf8", "test_installer.py", "-q"], cwd=tests.parent,
                            capture_output=True, encoding="utf-8", errors="replace", timeout=40)
    if result.returncode:
        d.append("Préparation du magasin · " + result.stderr[-400:])
    suite = USINE / "validation/commerce"
    for script in ("test_retours.py","equilibre.py"):
        result = subprocess.run([sys.executable, "-B", "-X", "utf8", script], cwd=suite, capture_output=True,
                                encoding="utf-8", errors="replace", timeout=60)
        if result.returncode:
            d.append(script + " · " + result.stderr[-400:])
    return d


def ecritures():
    """vingt écritures simultanées puis une lecture : jamais un fichier coupé"""
    with tempfile.TemporaryDirectory() as t:
        p, d, verrou = Path(t) / "e.json", [], threading.Lock()

        def un(k):
            for n in range(20):
                with verrou:
                    ecrire(p, {"k": k, "n": n, "x": "é" * 500})
                try:
                    with verrou:
                        lire(p)
                except (ValueError, OSError) as e:
                    d.append(str(e))
        L = [threading.Thread(target=un, args=(k,)) for k in range(6)]
        [x.start() for x in L]
        [x.join() for x in L]
        return d


def sons():
    from . import audio  # Garder le contrôle des exemples indépendant de NumPy.
    d = []
    with tempfile.TemporaryDirectory() as t:
        for palette in ("lagon", "foret", "fete"):
            try:
                audio.composer({"id": "essai-" + palette, "ambiance": {"palette": palette}}, Path(t) / palette)
            except Refus as e:
                d += [f"{palette} : {x}" for x in e.defauts]
    return d


def registre():
    r = json.loads((USINE / "defauts.json").read_text(encoding="utf-8"))["defauts"]
    return [f"défaut incomplet : {x.get('vu', '?')}" for x in r if any(not x.get(k) for k in ("vu", "cause", "prevention", "controle"))]


def liens():
    """chaque lien du skill mène à un fichier réel : un skill déplacé par la personne se voit tout de suite"""
    import re
    from urllib.parse import unquote
    d = []
    for f in [*(USINE / ".agents").rglob("*.md"), *USINE.glob("*.md")]:
        for cible in map(unquote, re.findall(r"\]\(([^)#\s]+)", f.read_text(encoding="utf-8"))):
            if not cible.startswith("http") and not (Path(cible) if re.match(r"[A-Za-z]:", cible) else f.parent / cible).exists():
                d.append(f"{f.name} : lien mort {cible}")
    return d


def controle_references():
    # Dans l’atelier les fiches publiques ne sont assemblées qu’à la publication.
    if (USINE / "depot").is_dir():
        return references.textes(SOCLE / unity.PAQUET / "Park")
    return references.verifier(USINE.parent)[0]


def notifications():
    """Vérifie les règles et l’outil de rejeu sur le poste, sans installer d’APK."""
    suite = USINE / "validation/notifications"
    result = subprocess.run(
        [sys.executable, "-B", "-X", "utf8", "-m", "unittest", "discover", "-s", str(suite), "-v"],
        cwd=USINE, capture_output=True, encoding="utf-8", errors="replace", timeout=60,
    )
    if result.returncode:
        return [(result.stderr or result.stdout)[-1500:].strip()]
    for line in result.stderr.splitlines():
        if " ... skipped " in line:
            dire(f"    Rappels Android · {line.split(' ... skipped ', 1)[1]}")
    return []


def plans_parkings():
    from .parkings import controle as plans
    return plans.controler()


def tests_atelier():
    """les tests des règles 3D et de l'atelier. Sans Blender, ils ne prouvent rien : le dire, au lieu de les sauter en silence"""
    try:
        modeles.blender()
    except Refus as e:
        return [f"atelier non vérifié : {e}"]
    # Un processus par lot : les plus longs, dans Blender, avancent ensemble.
    long = "test_finition.Finition.test_exemples"
    lots = [[long], ["test_finition", "-k", "*.test_[!e]*"],
            ["test_declarer", "test_modeles_propres", "test_reperes", "test_reprise", "test_vol"]]
    lances = [subprocess.Popen([sys.executable, "-B", "-m", "unittest", "-q", *lot], cwd=USINE / "validation/equipe", stdout=subprocess.DEVNULL,
                               stderr=subprocess.PIPE, encoding="utf-8", errors="replace") for lot in lots]
    defauts = []
    for lot, p in zip(lots, lances):
        try:
            texte = p.communicate(timeout=1200)[1]
        except subprocess.TimeoutExpired:
            p.kill()
            defauts.append(f"{lot[0]} · plus de vingt minutes : PC trop chargé, relancer seul")
            continue
        if p.returncode:
            defauts += [l for l in texte.splitlines() if "Error" in l or l.startswith("FAIL")][:6] or [f"{lot[0]} en échec"]
    return defauts


def tout():
    import concurrent.futures as cf
    from . import premiere_image
    economie.compiler()
    essais = {"équipe": equipe.controle, "références et libellés": controle_references, "code C#": code, "atelier 3D": tests_atelier, "boutique et retours": commerce, "parking": parking.controler, "bibliothèque de parkings": plans_parkings, "concepts": concepts, "cartes": cartes, "écritures": ecritures, "sons": sons, "registre": registre, "liens": liens}
    essais["rappels Android"] = notifications
    essais["première image"] = premiere_image.controle
    t, defauts = time.time(), []
    with cf.ThreadPoolExecutor(4) as x:
        for nom, a in {n: x.submit(f) for n, f in essais.items()}.items():
            r = a.result()
            dire(f"  {'✓' if not r else '✗'} {nom}")
            defauts += [f"{nom} : {y}" for y in r]
    dire(f"  {time.time() - t:.0f} s")
    if defauts:
        raise Refus("L'usine a des défauts", defauts)
    dire("Usine saine. Les contrôles du jeu se vérifient séparément sur le projet concerné.")
