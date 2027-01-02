"""Générer le brief de création utilisé par le site et les agents du dépôt."""
import argparse
import json
from pathlib import Path
import re
import sys
import unicodedata


def lire_donnees():
    source = Path(__file__).with_suffix(".js").read_text(encoding="utf-8")
    # La page lit le même objet JSON dans le script.
    declaration = "const donneesPrompt = "
    if not source.startswith(declaration):
        raise ValueError("Déclaration de donneesPrompt introuvable dans prompt.js.")
    donnees, _ = json.JSONDecoder().raw_decode(source[len(declaration):])
    return donnees


def mots_normalises(phrase):
    return re.sub(r"[\u0300-\u036f]", "", unicodedata.normalize("NFD", " ".join(phrase.lower().split())))


def correspondances(phrase, donnees):
    mots = mots_normalises(phrase)
    return [m for m in donnees["mecaniques"] if re.search(m["motif"], mots, re.ASCII)]


def choisir_mecanique(phrase):
    choix = correspondances(phrase, lire_donnees())
    return choix[0]["id"] if len(choix) == 1 else None


def creer_prompt(phrase):
    donnees = lire_donnees()
    idee = " ".join(phrase.split())
    sujet = idee or donnees["universExemple"]
    entree, *suite = donnees["paragraphes"]
    blocs = [entree.replace("{univers}", sujet, 1)]
    mots = mots_normalises(idee)
    choix = correspondances(idee, donnees)
    if len(choix) == 1:
        mecanique = choix[0]
        blocs.append(
            mecanique["texte"] + "\nDepuis IDLE_GAME_FACTORY, lance python -B -m usine premiere-minute --mecanique "
            + mecanique["id"] + " puis reprends la liste des repères, la boucle et les contrôles pertinents du catalogue.\n"
            "https://github.com/Flombt/tycoon/tree/main/IDLE_GAME_FACTORY/mecaniques"
        )
    pistes = [
        piste["texte"] for piste in donnees["pistes"]
        if re.search(piste["motif"], mots, re.ASCII)
    ]
    if pistes:
        blocs.append("\n".join(["Si utile pour mon idée, tiens compte de ces pistes.", *pistes]))
    return "\n\n".join([*blocs, *suite])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("idee", nargs="?", help="L’idée ou la demande d’origine.")
    parser.add_argument("--stdin", action="store_true", help="Lire l’idée en UTF-8 sur l’entrée standard.")
    args = parser.parse_args()
    if args.stdin and args.idee is not None:
        parser.error("Passer l’idée en argument ou sur l’entrée standard.")

    sys.stdout.reconfigure(encoding="utf-8")
    if args.stdin:
        sys.stdin.reconfigure(encoding="utf-8-sig")
        idee = sys.stdin.read()
    else:
        idee = args.idee or ""
    print(creer_prompt(idee))


if __name__ == "__main__":
    main()
