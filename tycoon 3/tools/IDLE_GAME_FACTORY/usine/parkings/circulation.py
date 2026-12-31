"""Essai de circulation : le vrai moteur, parc plein, aux dix niveaux de chaque parking.

Le banc lance `ParkSession` avec les voitures, la navette, les départs groupés et les travaux en pleine affluence. Il
mesure à chaque instant la distance entre tout ce qui bouge. C'est le même essai que l'étape « epreuves » d'un jeu."""
import copy
import json
import tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from .. import carte, economie
from ..assemblage import assembler
from ..commun import USINE, lire
from . import catalogue

THEMES = {"portuaire": "parc-aquatique", "souterrain": "fete-foraine", "etages": "fete-foraine"}


def concept(ref, taille="moyen", exemple=None):
    c = lire(USINE / "exemples" / f"{exemple or THEMES.get(ref.split('/')[0], 'ferme')}.json")
    c = copy.deepcopy(c)
    c["parking"] = dict(c["parking"], modele=ref, taille=taille)
    if ref.startswith("orbital"):
        c["ambiance"]["monde"] = dict(c["ambiance"].get("monde") or {}, sol="3A4270", dalle=True)
    return c


def essayer(ref, taille="moyen"):
    """(défauts, mesures) d'un parking dans un parc complet"""
    c = concept(ref, taille)
    with tempfile.TemporaryDirectory() as t:
        k = carte.generer(c, essais=120)
        Path(t, "Site.json").write_text(json.dumps(assembler(c, k), ensure_ascii=False), encoding="utf-8")
        r = economie.banc("eprouver", Path(t, "Site.json"))
    return carte.verifier_decor(k) + r["defauts"], r["mesures"]


def controler(refs=None, taille="moyen", dire=None):
    economie.compiler()
    refs, d, mesures = list(refs or catalogue.CONFIGS), [], {}

    def un(ref):
        try:
            return ref, *essayer(ref, taille)
        except Exception as x:
            return ref, [f"{type(x).__name__} {x} {getattr(x, 'defauts', '')}"], {}
    with ThreadPoolExecutor(6) as x:
        for ref, defauts, m in x.map(un, refs):
            mesures[ref] = m
            d += [f"{ref} : {q}" for q in defauts]
            if dire:
                dire(f"  {'✗' if defauts else '✓'} {ref} · {m.get('departs_de_voitures', 0)} départs, écart minimal {m.get('jeu_minimal_m', '?')} m, "
                     f"attente au passage {m.get('attente_au_passage_s', '?')} s, pour sortir {m.get('attente_pour_sortir_s', '?')} s")
    return d, mesures
