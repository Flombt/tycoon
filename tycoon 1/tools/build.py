"""Réunit index.html, la feuille de style et les scripts dans dist/car-factory.html : un seul fichier à envoyer ou à ouvrir.

Usage : python3 tools/build.py
"""
import pathlib
import re

RACINE = pathlib.Path(__file__).resolve().parent.parent


def lire(chemin):
    return (RACINE / chemin).read_text(encoding="utf-8")


def script(m):
    corps = lire(m[1])
    if "</script" in corps.lower():
        raise SystemExit(f"{m[1]} : balise de fin de script dans le code")
    return f"<script>\n{corps}</script>"


page = lire("index.html")
page = re.sub(r'<link rel="stylesheet" href="([^"]+)">', lambda m: f"<style>\n{lire(m[1])}</style>", page)
page = re.sub(r'<script src="([^"]+)"></script>', script, page)
sortie = RACINE / "dist" / "car-factory.html"
sortie.parent.mkdir(exist_ok=True)
note = "<!-- Fichier assemblé par tools/build.py : modifier les sources, pas ce fichier. -->"
sortie.write_text(page.replace('<html lang="fr">', f'<html lang="fr">\n{note}', 1), encoding="utf-8")
print(f"{sortie.name} : {sortie.stat().st_size // 1024} Ko")
