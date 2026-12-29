"""L'usine se contrôle elle-même, sans toucher à un jeu : à lancer après toute modification de l'usine ou du framework."""
import copy
import json
import os
import subprocess
import tempfile
import threading
import time
from pathlib import Path

from . import audio, carte, conception, economie, parking, unity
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
                                                ("Editor", "Editor", "Park", ("Core", "Runtime", "Park"), ",UNITY_EDITOR")):
            fichiers = [f for f in (paquet / dossier).rglob("*.cs") if garde in f.name]
            rsp = t / f"{nom}.rsp"
            rsp.write_text("\n".join([*base, f"-define:UNITY_STANDALONE,UNITY_STANDALONE_WIN,UNITY_6000_0_OR_NEWER{plus}", f'-out:"{t / nom}.dll"', *(f'-r:"{t / r}.dll"' for r in refs), *(f'"{f}"' for f in fichiers)]), encoding="utf-8")
            r = subprocess.run([*csc, f"@{rsp}"], capture_output=True, text=True, encoding="utf-8", errors="replace")
            defauts += sorted({l.split("com.flo.mobile-tycoon")[-1].strip("\\/")[:220] for l in r.stdout.splitlines() if "error" in l})
            if defauts:
                break
        return defauts[:20]


def concepts():
    """chaque exemple passe ; chaque faute glissée exprès est refusée"""
    d = []
    for f in sorted((USINE / "exemples").glob("*.json")):
        c = lire(f)
        d += [f"{f.name} : {x}" for x in conception.controler(c)]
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
    d = []
    for f in sorted((USINE / "exemples").glob("*.json")):
        c = lire(f)
        try:
            k = carte.generer(c, essais=120)
            d += [f"{f.name} : {x}" for x in carte.verifier_decor(k)]
        except Refus as e:
            d += [f"{f.name} : {x}" for x in e.defauts]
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


def tout():
    import concurrent.futures as cf
    economie.compiler()
    essais = {"code C#": code, "parking": parking.controler, "concepts": concepts, "cartes": cartes, "écritures": ecritures, "sons": sons, "registre": registre, "liens": liens}
    t, defauts = time.time(), []
    with cf.ThreadPoolExecutor(4) as x:
        for nom, a in {n: x.submit(f) for n, f in essais.items()}.items():
            r = a.result()
            dire(f"  {'✓' if not r else '✗'} {nom}")
            defauts += [f"{nom} : {y}" for y in r]
    dire(f"  {time.time() - t:.0f} s")
    if defauts:
        raise Refus("L'usine a des défauts", defauts)
    dire("Usine saine. Pour l'éprouver jusqu'au jeu compilé : python -m usine produire <jeu d'essai> --jusque revue")
