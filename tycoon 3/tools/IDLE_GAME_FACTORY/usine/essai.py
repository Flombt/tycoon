"""Ouvrir un jeu fabriqué pour le regarder : son faible, partie à part. Le lanceur reste la version de la personne, à son volume.
`suivre` photographie la fenêtre pendant trois minutes : c'est ainsi qu'un agent voit les trajets, du début à la fin."""
import ctypes
import shutil
import subprocess
import sys
import time

from . import plateforme
from .commun import Refus, dire, ecrire, lire
from .unity import PAQUET

VOLUME = 0.08       # même valeur que ParkLoudness.Test
PHOTOS, PAS = 36, 5  # une image toutes les cinq secondes pendant trois minutes


def ouvrir(jeu, volume=None, options=(), essais=False):
    etapes = lire(jeu / "Fabrique/etat.json", {}).get("etapes", {})
    # Avant la livraison, la version de revue est la seule à jour : c'est elle que l'on suit des yeux.
    livre = etapes.get("livraison", {}).get("statut") == "faite" and etapes.get("compilation", {}).get("statut") == "faite"
    revue = jeu / plateforme.lecteur(essais=True)
    livre = livre and not essais
    exe = plateforme.programme(jeu / plateforme.lecteur() if livre or not plateforme.programme(revue).is_file() else revue)
    if not exe.is_file() or not (jeu / PAQUET / "Park/ParkLoudness.cs").is_file():
        raise Refus("Pas de version à essayer", [f"Lancer d'abord : python -m usine produire \"{jeu}\" --jusque revue"])
    v = VOLUME if volume is None else min(1, max(0, volume))
    partie = jeu / "Fabrique/essai"
    partie.mkdir(parents=True, exist_ok=True)
    p = subprocess.Popen([str(exe), *plateforme.FENETRE,
                          "-park-save", str(partie), "-park-volume", f"{v:.2f}", "-logFile", str(partie / "joueur.log"), *options])
    ecrire(partie / "trace.json", dict(compilation=etapes.get("compilation", {}).get("cle"), version=exe.parent.name))
    dire(f"Jeu ouvert (processus {p.pid}), son à {v:.0%}. Partie d'essai dans {partie} : celle de la personne n'est pas touchée.")
    return p


def _fenetre(pid):
    """la fenêtre visible de ce processus, et d'aucun autre"""
    u, trouve = ctypes.windll.user32, []

    @ctypes.WINFUNCTYPE(ctypes.c_bool, ctypes.c_void_p, ctypes.c_void_p)
    def voir(h, _):
        qui = ctypes.c_ulong()
        u.GetWindowThreadProcessId(ctypes.c_void_p(h), ctypes.byref(qui))
        if qui.value == pid and u.IsWindowVisible(ctypes.c_void_p(h)):
            trouve.append(h)
        return True
    u.EnumWindows(voir, None)
    return trouve[0] if trouve else None


def _photo(h):
    """le contenu de la fenêtre, même cachée derrière une autre"""
    from PIL import Image
    u, g, P = ctypes.windll.user32, ctypes.windll.gdi32, ctypes.c_void_p
    for f in (u.GetDC, g.CreateCompatibleDC, g.CreateCompatibleBitmap, g.SelectObject):
        f.restype = P
    u.SetThreadDpiAwarenessContext.restype = P
    u.SetThreadDpiAwarenessContext(P(-4))     # vraie taille de la fenêtre, même sur un écran agrandi à 150 %
    r = (ctypes.c_long * 4)()
    u.GetClientRect(P(h), r)
    l, q = r[2], r[3]
    if l < 100 or q < 100:
        return None
    ecran = P(u.GetDC(P(h)))
    memoire = P(g.CreateCompatibleDC(ecran))
    image = P(g.CreateCompatibleBitmap(ecran, l, q))
    avant = P(g.SelectObject(memoire, image))
    try:
        u.PrintWindow(P(h), memoire, 3)       # la zone de jeu, rendu du GPU compris
        entete = (ctypes.c_int32 * 10)(40, l, -q, 1 | 32 << 16, 0, 0, 0, 0, 0, 0)
        points = ctypes.create_string_buffer(l * q * 4)
        g.SelectObject(memoire, avant)
        g.GetDIBits(memoire, image, 0, q, points, entete, 0)
        return Image.frombuffer("RGB", (l, q), points, "raw", "BGRX", 0, 1).copy()
    finally:
        g.DeleteObject(image)
        g.DeleteDC(memoire)
        u.ReleaseDC(P(h), ecran)


def _prise(fichier, p, attente=20):
    """l'image écrite par le jeu lui-même, dès qu'elle est complète"""
    from PIL import Image
    fin = time.monotonic() + attente
    while not fichier.is_file():
        if p.poll() is not None or time.monotonic() > fin:
            return None
        time.sleep(.2)
    with Image.open(fichier) as im:
        return im.convert("RGB")


def suivre(jeu, photos=PHOTOS, pas=PAS):
    """trois minutes d'une partie neuve, photographiées sans toucher à rien"""
    mac = sys.platform == "darwin"
    if sys.platform != "win32" and not mac:
        raise Refus("Suivi impossible sur ce poste", ["Lancer « usine essayer » sous Windows ou macOS."])
    try:
        from PIL import Image
    except ImportError as exc:
        raise Refus("Pillow est nécessaire", ['python -m pip install "Pillow>=10.1"']) from exc
    ou = jeu / "Fabrique/essai"
    for d in ("suivi", "partie", "essai"):              # une partie neuve à chaque suivi
        shutil.rmtree(ou / d, ignore_errors=True)
    vues = ou / "suivi"
    vues.mkdir(parents=True)
    # Sur Mac, photographier la fenêtre d'un autre programme demande une autorisation : la version de revue se photographie elle-même.
    p = ouvrir(jeu, options=("-park-follow", str(vues)), essais=True) if mac else ouvrir(jeu)
    prises, debut, vide = [], time.monotonic(), 0
    try:
        while len(prises) < photos:
            time.sleep(max(0, debut + (len(prises) + vide + 1) * pas - time.monotonic()))
            if mac:
                im = _prise(vues / f"{len(prises) + 1:02}.png", p)
            else:
                h = _fenetre(p.pid) if p.poll() is None else None
                im = _photo(h) if h else None
            if im is None or all(a == b for a, b in im.getextrema()):
                vide += 1
                if p.poll() is not None or vide > 6:
                    raise Refus("Le jeu n'a pas pu être photographié", [f"Ne pas réduire ni fermer la fenêtre, puis relancer. Journal : {ou / 'joueur.log'}"])
                continue
            if not mac:
                im.save(vues / f"{len(prises) + 1:02}.png")
            prises.append(im)
    finally:
        if p.poll() is None:
            p.kill()                                   # seulement le programme lancé ici
            p.wait(20)
    if len({im.tobytes() for im in prises}) < photos * 2 // 3:
        raise Refus("Le jeu paraît figé", [f"Images identiques dans {vues}"])
    for k in range(0, photos, 12):
        L = [im.resize((324, 324 * im.height // im.width)) for im in prises[k:k + 12]]
        planche = Image.new("RGB", (324 * 6, max(i.height for i in L) * 2))
        for n, i in enumerate(L):
            planche.paste(i, (324 * (n % 6), i.height * (n // 6)))
        planche.save(ou / f"planche-{k // 12 + 1}.png")
    trace = lire(ou / "trace.json")
    ecrire(ou / "trace.json", trace | dict(images=len(prises)))
    dire(f"{len(prises)} images, une toutes les {pas} s, de gauche à droite dans {ou}/planche-*.png. Une image nette : suivi\\NN.png.")
    return ou
