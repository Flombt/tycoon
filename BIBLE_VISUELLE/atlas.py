"""Recherche locale et génération des deux vues depuis index.json."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import sys
import unicodedata

ICI = Path(__file__).resolve().parent
ETAPES = "concept implantation modelisation integration animation interface finition".split()
CATEGORIES = "architecture composition environnement végétation matériaux éclairage perspective interfaces animations détails accès personnages".split()
STATUTS = ("validé", "contre-exemple")
CHAMPS = "titre projet scene prise observation principe eviter contexte controle".split()


def cle(texte):
    return "".join(c for c in unicodedata.normalize("NFD", texte.casefold())
                   if not unicodedata.combining(c))


def selection(data, requete="", theme="", etape="", categorie="", statut="validé"):
    for f in data["fiches"]:
        if statut != f["statut"]:
            continue
        if etape and cle(etape) not in map(cle, f["etapes"]):
            continue
        if categorie and cle(categorie) not in map(cle, f["categories"]):
            continue
        if theme and not all(x in cle(" ".join(f["themes"])) for x in cle(theme).split()):
            continue
        mots = cle(" ".join([f["id"], f["titre"], f["projet"], *f["categories"], *f["themes"]]))
        if all(x in mots for x in cle(requete).split()):
            yield f


def verifier_png(contenu):
    """Les champs texte de Blender peuvent contenir le chemin de la scène."""
    pos = 8
    while pos + 12 <= len(contenu):
        taille = int.from_bytes(contenu[pos:pos + 4], "big")
        nature = contenu[pos + 4:pos + 8]
        if nature in (b"tEXt", b"zTXt", b"iTXt", b"eXIf"):
            raise ValueError("Métadonnées PNG à retirer avant publication")
        pos += taille + 12
        if nature == b"IEND" and pos == len(contenu):
            return
    raise ValueError("PNG tronqué ou invalide")


def verifier(data):
    ids, empreintes, images = set(), set(), set()
    for f in data["fiches"]:
        i = f["id"]
        if not re.fullmatch("[a-z][a-z0-9-]*", i) or i in ids:
            raise ValueError(f"Identifiant invalide ou répété · {i}")
        ids.add(i)
        if f["statut"] not in STATUTS or not all(f[c].strip() for c in CHAMPS):
            raise ValueError(f"Fiche incomplète · {i}")
        for c, choix in (("categories", CATEGORIES), ("etapes", ETAPES),
                         ("themes", None), ("sources", None)):
            valeurs = f[c]
            if (not isinstance(valeurs, list) or not valeurs or len(set(valeurs)) != len(valeurs)
                    or any(not v.strip() or (choix and v not in choix) for v in valeurs)):
                raise ValueError(f"Champ incorrect · {i} / {c}")
        for nom in [f["image"], f["scene"], *f["sources"]]:
            if "\\" in nom or ":" in nom or nom.startswith("/") or ".." in nom.split("/"):
                raise ValueError(f"Chemin non portable · {nom}")
        fichier = ICI.parent / f["image"]
        if not fichier.resolve().is_relative_to(ICI.parent) or fichier.suffix not in {".jpg", ".png"}:
            raise ValueError(f"Image invalide · {i}")
        contenu = fichier.read_bytes()
        if not contenu.startswith((b"\x89PNG\r\n\x1a\n", b"\xff\xd8\xff")):
            raise ValueError(f"Format incorrect · {i}")
        if f["image"].startswith("BIBLE_VISUELLE/images/") and fichier.suffix == ".png":
            verifier_png(contenu)
        h = hashlib.sha256(contenu).hexdigest()
        if h != f["sha256"] or h in empreintes:
            raise ValueError(f"Capture modifiée ou dupliquée · {i}")
        empreintes.add(h)
        images.add(fichier)
    for titre, groupe in data["comparaisons"].items():
        if not 2 <= len(groupe) <= 3 or len(set(groupe)) != len(groupe) or set(groupe) - ids:
            raise ValueError(f"Comparaison à revoir · {titre}")
    oublis = {p for p in (ICI / "images").rglob("*") if p.is_file()} - images
    if oublis:
        raise ValueError(f"Images hors index · {oublis}")
    for c in CATEGORIES:
        if not list(selection(data, categorie=c)):
            raise ValueError(f"Catégorie sans référence · {c}")


def documents(data):
    js = json.dumps(data, ensure_ascii=False, separators=(",", ":")).replace("<", "\\u003c")
    yield "index.html", (ICI / "galerie.html.in").read_text("utf8").replace("/*INDEX*/", js)
    lignes = ["# Répertoire des prises", "", "Retour au [guide](README.md) · [Index JSON](index.json)", ""]
    for s in STATUTS:
        lignes.extend(["## " + ("Références" if s == "validé" else "Contre-exemples"), ""])
        for c in CATEGORIES:
            groupe = [f for f in data["fiches"] if f["categories"][0] == c and f["statut"] == s]
            if not groupe:
                continue
            lignes.extend(["### " + c.capitalize(), ""])
            for f in groupe:
                chemin = "../" + f["image"]
                lignes.extend([f'#### {f["id"]}', "", f'**{f["titre"]}** · {f["projet"]} · {s}', "",
                               f'[<img alt="{f["titre"]}" src="{chemin}" height="300">]({chemin})', "",
                               f'{f["observation"]}', "", f'- **À reprendre** — {f["principe"]}',
                               f'- **À éviter** — {f["eviter"]}', f'- **Usage** — {f["contexte"]}',
                               f'- **Seuil de qualité** — {f["controle"]}', "",
                               f'\x60{f["scene"]}\x60 · {f["prise"]}', "",
                               " · ".join(f'\x60{x}\x60' for x in f["sources"]), ""])
    yield "FICHES.md", "\n".join(lignes)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("recherche", nargs="?", default="")
    for arg in ("theme", "etape", "categorie"):
        parser.add_argument("--" + arg, default="")
    parser.add_argument("--contre-exemples", action="store_true")
    parser.add_argument("--json", action="store_true")
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--generer", action="store_true")
    mode.add_argument("--verifier", action="store_true")
    args = parser.parse_args()
    data = json.loads((ICI / "index.json").read_text("utf8"))
    if args.generer or args.verifier:
        verifier(data)
        for nom, texte in documents(data):
            cible = ICI / nom
            if args.generer:
                cible.write_text(texte, encoding="utf8", newline="\n")
            elif cible.read_text("utf8") != texte:
                raise ValueError(f"Relancer --generer · {nom}")
        print(len(data["fiches"]), "fiches vérifiées")
        return
    trouves = list(selection(data, args.recherche, args.theme, args.etape, args.categorie,
                             STATUTS[int(args.contre_exemples)]))
    if args.json:
        print(json.dumps(trouves, ensure_ascii=False, indent=2))
    else:
        for f in trouves:
            print(f'{f["id"]} · {f["statut"]} · {f["titre"]}\n{f["image"]}\n{f["controle"]}\n')
        if not trouves:
            print("Aucun résultat. Élargir le thème ou chercher la catégorie seule.")


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    main()
