"""Vérification locale du dépôt distribué. Python standard, sans réseau ni Unity."""
import argparse
from collections import Counter
import csv
import hashlib
import json
import os
from pathlib import Path
import re
import sys
import tempfile
import unicodedata
from urllib.parse import unquote

RACINE = Path(__file__).resolve().parents[2]
USINE = Path("IDLE_GAME_FACTORY")
GUIDE = USINE / ".agents/skills/idle-game-factory/references"
PREUVES = USINE / "validation/snowlift"
PAQUET = Path("MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon")
SKI = Path("Integrations/Snowlift")
SKILLS_PARC = {"tycoon-capitalisation", "tycoon-exploration", "tycoon-accueil", "tycoon-cycles",
               "tycoon-premiere-minute", "tycoon-notifications"}
CLAUDE = SKILLS_PARC | set("direction-visuelle idle-game-factory intent-engine mobile-tycoon simulation-unity tycoon-boutique tycoon-bugs tycoon-deplacements tycoon-essais tycoon-evenements tycoon-initiative tycoon-interface tycoon-parking tycoon-publicites tycoon-retour tycoon-terrain".split())
AGENTS = SKILLS_PARC | set("idle-game-factory tycoon-boutique tycoon-evenements tycoon-initiative tycoon-publicites tycoon-retour".split())


def dossiers_kit(noms):
    """Limiter l'inspection et les copies sans index aux répertoires distribués."""
    publics = {".claude", ".codex", ".github", ".githooks", "BUGS-ET-CORRECTIONS", "Futurs_jeux",
               "IDLE_GAME_FACTORY", "Integrations", "MOBILE_TYCOON_FRAMEWORK", "docs"}
    return [n for n in noms if n.startswith("KIT_") or n in publics]


def dossier_inspection(prefixe="tycoon-git-"):
    """Garder le TEMP du poste, y compris pour le nettoyage au-delà de MAX_PATH."""
    parent = tempfile.gettempdir()
    if sys.platform == "win32" and not parent.startswith(("\\\\?\\", "\\\\.\\")):
        # Le préfixe étendu doit précéder la création pour couvrir aussi rmtree.
        parent = "\\\\?\\UNC\\" + parent[2:] if parent.startswith("\\\\") else "\\\\?\\" + parent
    return tempfile.TemporaryDirectory(prefix=prefixe, dir=parent)


def lire(p):
    return p.read_text(encoding="utf-8-sig")


def empreinte(p):
    return hashlib.sha256(p.read_bytes()).hexdigest()


def signature_scripts(dossier):
    # Le tri reste identique entre Windows et Unix. Ignorer BOM et fins de ligne.
    h = hashlib.sha256()
    scripts = sorted(dossier.rglob("*.cs"), key=lambda f: f.relative_to(dossier).as_posix())
    for f in scripts:
        h.update(f.relative_to(dossier).as_posix().encode() + b"\0")
        h.update(hashlib.sha256(lire(f).encode()).digest())
    return {"fichiers": len(scripts), "sha256": h.hexdigest()}


def textes(parc):
    """Les exemples de textes refusés sont admis dans les guides, pas dans les libellés."""
    if not parc.is_dir():
        return ["Sources de l’interface introuvables · " + str(parc)]
    defauts = []
    interdits = ("joyaux disponibles", "joyaux restants", "joyaux en stock", "valeurs indicatives",
                 "au tarif du petit lot", "tes recettes habituelles", "déjà versés", "maximum 2 h",
                 "h de gains hors ligne", "min de jeu par jour", "min de gains", "il manque ",
                 "maintiens +1", "appeler un bus de 200", "≈")
    for fichier in sorted(parc.rglob("*.cs")):
        if fichier.name == "ParkReview.cs":
            continue
        for n, ligne in enumerate(lire(fichier).splitlines(), 1):
            if ligne.lstrip().startswith(("//", "*", "/*")):
                continue
            for valeur in re.findall(r'"((?:[^"\\]|\\.)*)"', ligne):
                t = " ".join(unicodedata.normalize("NFKC", valeur).casefold().split()) + " "
                if any(m in t for m in interdits) or re.match(r"^−(?:\d|\{[^}]*(?:prix|cost|balance|coins))", t):
                    defauts.append(f"{fichier.name} ligne {n} · texte à retirer ou justifier · {valeur[:90]}")
    return defauts


def verifier(racine=RACINE, station=None):
    try:
        return _analyser(racine, station)
    except (OSError, ValueError, IndexError, KeyError, TypeError, csv.Error) as e:
        return [f"Vérification impossible · {e}"], []


def _analyser(racine, station):
    racine = Path(racine).resolve()
    erreurs, bilan = [], []
    def exiger(condition, message):
        if not condition:
            erreurs.append(message)

    # Ne pas parcourir les jeux de la personne ni les caches de l'éditeur.
    fichiers, chemins = [], set()
    for ici, dossiers, noms in os.walk(racine):
        dossier = Path(ici)
        dossiers[:] = [d for d in dossiers if d not in
                       {".git", "__pycache__", "Library", "Temp", "Logs", "Builds", "bin", "obj", "UserSettings"}]
        if dossier == racine:
            dossiers[:] = dossiers_kit(dossiers)
        if dossier == racine / "docs":
            dossiers[:] = [d for d in dossiers if d == "experiences"]
        if dossier == racine / "Futurs_jeux":
            dossiers[:] = []
            noms = [n for n in noms if n == "README.md"]
        chemins.add(dossier.relative_to(racine).as_posix())
        for n in noms:
            f = dossier / n
            chemins.add(f.relative_to(racine).as_posix())
            if f.suffix == ".md":
                fichiers.append(f)
    liens, renvois, ancres = 0, [], {}
    for p in sorted(fichiers):
        document = lire(p)
        origine = p.relative_to(racine).as_posix()
        if origine.startswith("docs/experiences/"):
            cibles = re.findall(r'<a name="(constat-[^"]+|index-constats)"></a>', document)
            ancres[origine] = set(cibles)
            exiger(len(cibles) == len(ancres[origine]), f"Ancre de constat répétée · {origine}")
        for brut in re.findall(r"\]\((<[^>]+>|[^)]+)\)", document):
            chemin, _, ancre = brut.strip("<>").partition("#")
            vers = unquote(chemin)
            if vers.startswith(("https://", "http://", "mailto:")):
                continue
            cible = origine
            if vers:
                liens += 1
                cible = Path(os.path.normpath(p.parent.relative_to(racine) / vers)).as_posix()
                exiger(cible in chemins, f"Lien local manquant ou casse incorrecte · {origine} → {vers}")
            # Uniquement les ancres explicites produites par audit.py. Les titres libres
            # suivent les conventions du lecteur Markdown utilisé par le projet.
            if cible.startswith("docs/experiences/") and (ancre.startswith("constat-") or ancre == "index-constats"):
                renvois.append((origine, cible, ancre))
    for origine, cible, ancre in renvois:
        exiger(ancre in ancres.get(cible, ()), f"Renvoi de constat absent · {origine} → {cible}#{ancre}")
    bilan.append(f"{liens} liens Markdown locaux et {len(renvois)} renvois de constats")

    attendus = {Path(".claude/skills") / nom for nom in CLAUDE}
    attendus |= {USINE / ".agents/skills" / nom for nom in AGENTS}
    attendus.add(Path("MOBILE_TYCOON_FRAMEWORK/.agents/skills/mobile-tycoon"))
    for dossier in sorted(attendus):
        exiger((dossier / "SKILL.md").as_posix() in chemins, f"Skill manquant · {dossier}")
    skills = [f for f in fichiers if f.name == "SKILL.md"]
    for p in skills:
        # Contrôle des en-têtes simples utilisés par ce kit, pas un analyseur YAML général.
        m = re.match(r"\A---\n(.*?)\n---\n", lire(p), re.S)
        meta = dict(re.findall(r"^([\w-]+):\s*(.+)$", m[1], re.M)) if m else {}
        exiger(meta.get("name") == p.parent.name, f"Nom du skill absent ou incorrect · {p}")
        desc = meta.get("description", "").strip()
        exiger(bool(desc) and (": " not in desc or (desc[0] in "\"'" and desc[-1] == desc[0])),
               f"Description du skill absente ou à mettre entre guillemets · {p}")
    bilan.append(f"{len(skills)} en-têtes de skills")
    for nom in ("AGENTS.md", "CLAUDE.md"):
        exiger("MEMOIRE.md" in lire(racine / nom), f"{nom} ne renvoie plus à la mémoire")
    for p in (racine / "MEMOIRE.md", racine / GUIDE.parent / "SKILL.md", racine / ".claude/skills/tycoon-interface/SKILL.md"):
        exiger("snowlift.md" in lire(p), f"Référence visuelle absente · {p.name}")

    anciens = Counter()
    for p in (racine / "BUGS-ET-CORRECTIONS").glob("0[1-8]-*/*.md"):
        m = re.match(r"([a-h]\d\d)-", p.name)
        if m:
            ancien = m[1].upper()
            anciens[ancien] += 1
            contenu = lire(p)
            exiger(f"# {ancien} " in contenu and "## À reprendre dans un autre jeu" in contenu
                   and "## Critère de vérification" in contenu, f"Fiche incomplète · {ancien}")
    nouveaux = Counter()
    for p in (racine / USINE / "validation/commerce/corrections").glob("0*-*.md"):
        for code, corps in re.findall(r"^## (J\d\d) [^\n]*\n(.*?)(?=^## |\Z)", lire(p), re.M | re.S):
            nouveaux[code] += 1
            exiger("### Contrôle" in corps and "### Correction" in corps, f"Fiche incomplète · {code}")
    ids = {f"{lettre}{n:02}" for lettre, nombre in zip("ABCDEFGHJ", (7, 5, 6, 10, 5, 8, 6, 5, 15))
           for n in range(1, nombre + 1)}
    for code in sorted(ids):
        exiger(anciens[code] + nouveaux[code] == 1, f"Fiche absente ou dupliquée · {code}")
    bilan.append(f"{len(ids)} fiches d'origine")

    # Seules les références figées de la station sont verrouillées. Les nouveaux jeux évoluent librement.
    preuves = racine / PREUVES
    registre = json.loads(lire(preuves / "empreintes.json"))
    for nom, valeur in registre.items():
        p = racine / nom
        exiger(p.is_file() and empreinte(p) == valeur, f"Référence absente ou modifiée · {nom}")
    images = [x for x in registre if x.endswith((".png", ".jpg"))]
    exiger(len(images) >= 69, "Il manque des captures dans le registre des références")
    bilan.append(f"{len(images)} captures de référence identifiées par leur empreinte")

    def lignes(nom):
        return list(csv.reader(lire(preuves / nom).splitlines(), delimiter="\t"))[1:]
    tests = lignes("cas-unity.tsv")
    exiger(len(tests) == len({r[1] for r in tests}) == 649 and
           Counter(r[3] for r in tests) == {"FinalEdit":493, "Gameplay":88, "EnduranceA":22, "EnduranceB":22, "Non vérifié":24}
           and sum(r[2] != "Absent" for r in tests) == 630, "Inventaire des séries historiques incohérent")
    bus = lignes("passagers-130.tsv")
    exiger(len(bus) == len({r[0] for r in bus}) == 200 and sum(bool(r[2]) for r in bus) == 100
           and all(0 <= float(a) <= float(c or a) <= float(b) for _, a, c, b in bus),
           "Historique incohérent du car de 200 visiteurs")
    bilan.append("649 scénarios historiques et 200 parcours du journal")
    erreurs.extend(textes(racine / PAQUET / "Park"))
    dossier = racine / SKI
    manifeste = json.loads(lire(dossier / "sources.json"))
    patch = set(re.findall(r"^diff --git a/(.+?) b/", lire(dossier / "Station.patch"), re.M))
    exiger(patch == set(manifeste) and len(patch) == 20, "Le correctif et le manifeste de Snowlift divergent")
    versions = json.loads(lire(preuves / "versions.json"))
    exiger(versions["1.2.0"]["fichiers"] == 335 and versions["1.3.0"]["fichiers"] == 345,
           "Inventaire des sources de référence incomplet")
    if station:
        station = Path(station)
        exiger(signature_scripts(station / "Assets") == versions["1.3.0"],
               "Les scripts C# de la copie locale diffèrent de la référence Snowlift 1.3.0")
        bilan.append("345 scripts C# dans l’inventaire de référence 1.3.0")
        for chemin, valeurs in manifeste.items():
            f = station / chemin
            exiger(f.is_file() and hashlib.sha256(lire(f).encode()).hexdigest() == valeurs["result"],
                   f"Source Snowlift 1.3.0 différente · {chemin}")
        commerce = station / "Assets/Snowlift/Commerce"
        partages = {racine / PAQUET / "Core/GuestWallet.cs": commerce / "GuestWallet.cs",
                    racine / "MOBILE_TYCOON_FRAMEWORK/Tools/Commerce/PlayCommerce.cs": station / "Assets/TycoonPlay/PlayCommerce.cs"}
        for base in (racine / PAQUET / "Park/Commerce", dossier / "Heliport"):
            for f in base.rglob("*"):
                if f.is_file() and f.suffix in {".cs", ".uss", ".shader", ".bytes"} and f.name != "ReadPanel.shader":
                    partages[f] = commerce / f.relative_to(base)
        for f, cible in partages.items():
            exiger(f.is_file() and cible.is_file() and (f.read_bytes() == cible.read_bytes()
                   if f.suffix == ".bytes" else lire(f) == lire(cible)), f"Module différent · {f.name}")
        bilan.append(f"{len(manifeste)} fichiers du correctif et {len(partages)} fichiers intégrés comparés au projet local")
    return erreurs, bilan


def main():
    for stream in (sys.stdout, sys.stderr):
        if hasattr(stream, "reconfigure"):
            stream.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--station", type=Path, help="copie locale de Snowlift Valley 1.3.0 à comparer, facultative")
    args = parser.parse_args()
    erreurs, bilan = verifier(station=args.station)
    for ligne in bilan:
        print("·", ligne)
    if erreurs:
        print("\n".join(erreurs), file=sys.stderr)
        return 1
    print("Références cohérentes. Les essais Unity historiques n'ont pas été relancés.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
