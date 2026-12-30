"""python -m usine atelier [mots…] : les briques de modélisation, une ligne chacune, lues dans le code.

Sans mot, seulement les noms. Avec un mot, les signatures, le module et la première ligne d'explication."""
import ast
from pathlib import Path

ATELIER = Path(__file__).resolve().parents[1] / "atelier"
SOURCES = {"Briques": "noyau/vf.py", "Objets finis": "noyau/kit.py", "Bâtiments et trajets": "gabarits.py", "Décors communs": "communs.py", "Tracés": "traces.py"}


def briques():
    """[(groupe, module, signature, explication)] des fonctions publiques"""
    L = []
    for groupe, f in SOURCES.items():
        source = ATELIER / f
        if not source.is_file():
            continue
        for n in ast.parse(source.read_text(encoding="utf-8-sig")).body:
            if isinstance(n, ast.FunctionDef) and not n.name.startswith("_"):
                doc = (ast.get_docstring(n) or "").split("\n")[0]
                L.append((groupe, f, f"{n.name}({ast.unparse(n.args)})", doc))
    return L


def texte(mots=()):
    L = briques()
    if mots:
        L = [b for b in L if any(m.lower() in " ".join(b).lower() for m in mots)]
        return "\n".join(f"{s}" + (f"\n    {d}" if d else "") + f"\n    atelier/{f}" for _, f, s, d in L) or "Aucune brique ne correspond."
    sortie = []
    for g in SOURCES:
        noms = [s.split("(")[0] for h, _, s, _ in L if h == g]
        if noms:
            sortie.append(f"{g} : {', '.join(noms)}")
    return "\n".join(sortie + ["Détail : python -m usine atelier <mot>"])
