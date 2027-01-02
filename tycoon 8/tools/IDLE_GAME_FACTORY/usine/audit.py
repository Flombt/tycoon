"""Bilan de production fondé sur les tentatives enregistrées et les constatations vérifiées."""
from collections import Counter
from html import escape, unescape
from pathlib import Path
import json
import re
import unicodedata
from urllib.parse import quote, unquote

from .commun import Refus, ecrire, lire


DOMAINES = {
    "direction": "Direction artistique et identité",
    "carte": "Carte et quartiers",
    "circulation": "Implantation et circulation",
    "modeles": "Modèles, matériaux et textures",
    "camera": "Caméra, lumière et environnement",
    "interface": "Interface et gestes",
    "economie": "Règles, économie et progression",
    "animation": "Animations et interactions",
    "performance": "Optimisation et performances",
    "livraison": "Validation et exportation",
}
NIVEAUX = ("non évalué", "absent", "partiel", "complet")
RUBRIQUES = ("contexte", "cause", "impact", "depannage", "correction", "futurs", "preuve")
TITRES = ("Contexte", "Cause", "Impact", "Dépannage", "Correction durable", "Projets concernés", "Preuve ou vérification attendue")
STATUTS = ("ouvert", "à vérifier", "vérifié")


def base():
    return dict(schema=1, couverture={k: dict(avant=NIVEAUX[0], apres=NIVEAUX[0], limites="", operations=[])
                                     for k in DOMAINES}, observations=[])


def verifier(audit):
    """Le succès d'un compilateur ne prouve ni la lisibilité ni l'intérêt d'un jeu."""
    if (not isinstance(audit, dict) or audit.get("schema") != 1
            or not isinstance(audit.get("couverture"), dict) or not isinstance(audit.get("observations"), list)):
        raise Refus("Audit illisible", ["Utiliser le modèle de la commande audit."])
    erreurs, ids = [], set()
    for k, v in audit["couverture"].items():
        if (k not in DOMAINES or not isinstance(v, dict) or not isinstance(v.get("limites"), str)
                or any(v.get(q) not in NIVEAUX for q in ("avant", "apres"))):
            erreurs.append(f"{k} · domaine ou niveau de couverture inconnu")
            continue
        operations = v.get("operations", [])
        if not isinstance(operations, list):
            erreurs.append(f"{k} · liste d’opérations attendue")
            continue
        vus = set()
        for op in operations:
            if (not isinstance(op, dict)
                    or any(not isinstance(op.get(c), str) or not op[c].strip() for c in ("nom", "preuve"))
                    or any(op.get(c) not in NIVEAUX for c in ("avant", "apres"))):
                erreurs.append(f"{k} · nom, preuve et niveaux de l’opération attendus")
                continue
            nom = _canonique(op["nom"])
            if nom in vus:
                erreurs.append(f"{k} · opération en double · {nom}")
            vus.add(nom)
    for n, o in enumerate(audit["observations"], 1):
        if not isinstance(o, dict):
            erreurs.append(f"Observation {n} · objet attendu")
            continue
        cle = o.get("id")
        if not isinstance(cle, str) or not cle.strip() or cle in ids:
            erreurs.append(f"Observation {n} · identifiant manquant ou répété")
        else:
            ids.add(cle)
        if not isinstance(o.get("domaine"), str) or o["domaine"] not in DOMAINES:
            erreurs.append(f"Observation {n} · indiquer un domaine connu")
        if o.get("statut") not in STATUTS:
            erreurs.append(f"Observation {n} · statut ouvert, à vérifier ou vérifié attendu")
        sources = o.get("sources", [])
        if (not isinstance(sources, list)
                or any(not isinstance(n, str) or not n.strip() or "\n" in n or "\r" in n or "`" in n for n in sources)
                or len(sources) != len(set(sources))):
            erreurs.append(f"Observation {n} · liste de fichiers sources distincts attendue")
        for rub in RUBRIQUES:
            if not isinstance(o.get(rub), str) or not o[rub].strip():
                erreurs.append(f"Observation {n} · renseigner {rub}")
    if erreurs:
        raise Refus("Audit à compléter", erreurs)


def tentatives(fabrique):
    journal = fabrique / "historique.jsonl"
    if not journal.exists():
        return [], []
    lignes, incidents = [], []
    for n, ligne in enumerate(journal.read_bytes().splitlines(), 1):
        try:
            q = json.loads(ligne.decode("utf-8-sig"))
            if isinstance(q, dict) and isinstance(q.get("etape"), str) and isinstance(q.get("statut"), str):
                lignes.append(q)
                continue
        except ValueError:
            pass
        incidents.append(f"Ligne {n} incomplète du journal. Vérifier la dernière interruption.")
    return lignes, incidents


def _bilan(p, audit):
    """Les deux éditions doivent refléter les mêmes notes et la même lecture du journal."""
    verifier(audit)
    essais, alertes = tentatives(p.f)
    operations = [(nom, op) for k, nom in DOMAINES.items()
                  for op in audit["couverture"].get(k, {}).get("operations", [])]
    avant, apres = (sum(op[champ] == "complet" for _, op in operations) for champ in ("avant", "apres"))
    etapes = []
    for nom, info in p.etat["etapes"].items():
        t = [q for q in essais if q["etape"] == nom]
        departs = sum(q["statut"] == "en cours" for q in t)
        echecs = sum(q["statut"] == "à corriger" for q in t)
        duree = sum(q["secondes"] for q in t if isinstance(q.get("secondes"), (int, float)))
        etapes.append((nom, departs, echecs, duree, info.get("statut", "?")))
    for e in essais:
        if e["statut"] == "à corriger":
            alertes.append(f"{e.get('date', '?')} · {e['etape']} · {e.get('titre', 'à qualifier')}")
    return operations, avant, apres, etapes, alertes


def rapport(p, audit):
    return _markdown(p, audit, _bilan(p, audit))


def chiffres(audit):
    """L'édition automatique n'introduit aucun texte du projet, même encodé dans un identifiant."""
    verifier(audit)
    lignes = ["# Couverture de la production", "",
              "Les colonnes comptent les opérations de chaque domaine. Les deux dernières comptent les constats. "
              "Cette édition ne contient aucun texte libre, titre, chemin, identifiant ou extrait du journal.", "",
              "| Domaine | Périmètre | Complètes avant | Complètes après | Partielles après | Absentes après "
              "| Non évaluées après | Vérifiés | À suivre |", "| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |"]
    total = [0] * 8
    for k, domaine in DOMAINES.items():
        ops = audit["couverture"].get(k, {}).get("operations", [])
        apres = Counter(o["apres"] for o in ops)
        constats = Counter(o["statut"] for o in audit["observations"] if o["domaine"] == k)
        valeurs = [len(ops), sum(o["avant"] == "complet" for o in ops), apres["complet"], apres["partiel"],
                   apres["absent"], apres["non évalué"], constats["vérifié"], constats["ouvert"] + constats["à vérifier"]]
        total = [a + b for a, b in zip(total, valeurs)]
        lignes.append("| " + domaine + " | " + " | ".join(map(str, valeurs)) + " |")
    lignes += ["| **Total** | " + " | ".join(map(str, total)) + " |", "",
               "Les opérations ont des coûts différents. Une opération non évaluée reste distincte d’une opération absente."]
    return "\n".join(lignes) + "\n"


_LOCAL = re.compile(r"(?:\b[A-Z]:[/\\]|[/\\]{2}[^/\\\s]|(?:^|[\s('\"=])(?:~/|/(?:home|Users|var|private|tmp|mnt)/)"
                    r"|\b(?:file:(?:[/\\]|[A-Z]:[/\\])|mailto:)|(?:^|[/\\\s])Futurs_jeux[/\\]|%USERPROFILE%|\$HOME\b)", re.I)
_COURRIEL = re.compile(r"[\w.+~-]+@[\w-]+(?:\.[\w-]+)+")


def _verifier_partage(titre, audit):
    """Signaler la rubrique à relire sans recopier la valeur privée dans le diagnostic."""
    def champs():
        yield "Titre", titre
        for k, domaine in audit["couverture"].items():
            yield k + " · limites", domaine["limites"]
            for i, op in enumerate(domaine.get("operations", []), 1):
                for cle in ("nom", "preuve"):
                    yield f"{k} · opération {i} · {cle}", op[cle]
        for i, o in enumerate(audit["observations"], 1):
            for cle in ("id", *RUBRIQUES):
                yield f"Observation {i} · {cle}", o[cle]
            for source in o.get("sources", []):
                yield f"Observation {i} · source", source

    incidents = []
    for champ, texte in champs():
        if not isinstance(texte, str):
            incidents.append(f"{champ} · texte attendu")
            continue
        valeur = unicodedata.normalize("NFKC", unquote(unescape(texte)))
        valeur = "".join(c for c in valeur if unicodedata.category(c) != "Cf")
        if _COURRIEL.search(valeur):
            incidents.append(f"{champ} · adresse de contact")
        elif re.search(r"!\[|\]\s*\(|https?://", valeur, re.I):
            incidents.append(f"{champ} · lien libre, citer les fichiers dans sources")
        elif _LOCAL.search(valeur):
            incidents.append(f"{champ} · chemin du poste ou référence locale")
    if incidents:
        raise Refus("Brouillon de partage à corriger", incidents)


def _guide_public(racine, nom):
    """Seuls le guide de production et ses renvois directs dans le kit sont citables."""
    dossier = racine / "IDLE_GAME_FACTORY/.agents/skills"
    guide = dossier / "idle-game-factory/SKILL.md"
    if not re.fullmatch(r"(?:[a-z0-9-]+/SKILL|idle-game-factory/references/[a-z0-9-]+)\.md", nom):
        return False
    if guide.resolve() != guide or not guide.is_file():
        return False
    from . import skills
    fichier = dossier / nom
    return fichier == guide or fichier in skills.references(guide)


def _source_publique(nom):
    # Le document est préparé localement pour docs/experiences/<jeu>/.
    # Aucune copie ni opération Git n'est effectuée ici.
    from . import equipe
    racine = equipe.RACINE.resolve()
    try:
        prefixe = "IDLE_GAME_FACTORY/.agents/skills/"
        if not (nom.startswith(prefixe) and _guide_public(racine, nom[len(prefixe):])):
            equipe.responsable(nom)
        fichier = (racine / nom).resolve()
        relatif = fichier.relative_to(racine)
        if (relatif.as_posix() != nom or not fichier.is_file()
                or relatif.parts[0].casefold() == "futurs_jeux"):
            raise ValueError(nom)
    except (OSError, RuntimeError, ValueError) as exc:
        raise Refus("Source absente ou hors du kit", [nom]) from exc
    return f"[`{nom}`](../../../{quote(nom)})"


def _fragment(cle):
    # Même lien direct dans les éditions HTML et Markdown, même après un tri.
    return "constat-" + (cle if re.fullmatch(r"[a-zA-Z0-9._-]+", cle) else "~" + cle.encode().hex())


def _sommaire(observations):
    """Laisser les longs relevés consultables sur GitHub sans script ni fichier annexe."""
    lignes = ['<a name="index-constats"></a>', "", "## Retrouver un constat", ""]
    for cle, domaine in DOMAINES.items():
        groupe = [o for o in observations if o["domaine"] == cle]
        if not groupe:
            continue
        ouverts = sum(o["statut"] != "vérifié" for o in groupe)
        bilan = f" · {ouverts} à suivre" if ouverts else ""
        lignes += [f"<details><summary>{domaine} · {len(groupe)}{bilan}</summary>", ""]
        for o in groupe:
            # L'index reprend du texte libre, qui ne doit pas introduire un lien ou fermer le sommaire.
            resume = " ".join(o["contexte"].split())
            if len(resume) > 140:
                resume = resume[:140].rsplit(" ", 1)[0].rstrip(".,") + "…"
            statut = "" if o["statut"] == "vérifié" else f" · **{o['statut']}**"
            texte = escape(f"{o['id']} · {resume}", quote=False)
            texte = re.sub(r"([\\\[\]*_~`])", r"\\\1", texte)
            lignes.append(f"- [{texte}](#{_fragment(o['id'])}){statut}")
        lignes += ["", "</details>", ""]
    return lignes


def _markdown(p, audit, bilan, *, partage=False):
    operations, avant, apres, etapes, alertes = bilan
    obs = audit["observations"]
    a_faire = [o["id"] for o in obs if o["statut"] != "vérifié"]
    titre = p.concept.get("titre", "la production" if partage else p.d.name)
    if partage:
        _verifier_partage(titre, audit)

    def texte_libre(s):
        return " ".join(escape(s, quote=False).split()) if partage else s

    lignes = [f"# Audit de {texte_libre(titre)}", "",
              "Les appréciations de couverture sont renseignées par le responsable de la revue. "
              + ("Cette édition omet le journal local et ses incidents." if partage else
                 "Les tentatives et les durées proviennent du journal de production."), "",
              f"{len(obs)} constats. " + ("À traiter ou vérifier · " + ", ".join(map(texte_libre, a_faire)) if a_faire else "Aucun constat laissé ouvert dans ce relevé."), "",
              *(["[Consulter les constats par domaine](#index-constats)", ""] if obs else []),
              "| Domaine | Avant | Après | Intervention restante |", "| --- | --- | --- | --- |"]
    for k, nom in DOMAINES.items():
        v = audit["couverture"].get(k, base()["couverture"][k])
        limites = texte_libre(v["limites"]).replace("|", " / ").replace("\n", " ")
        lignes.append(f"| {nom} | {v['avant']} | {v['apres']} | {limites or 'À examiner'} |")
    if operations:
        def cellule(texte):
            return " ".join(texte_libre(texte).replace("|", " / ").split())

        lignes += ["", "## Opérations documentées", "",
                   f"Couverture complète avant travaux · {avant}/{len(operations)}. "
                   f"Après vérification · {apres}/{len(operations)}. Les opérations ne sont pas pondérées. "
                   "Ce relevé ne mesure ni la part de travail économisée ni la qualité du jeu.", "",
                   "| Domaine | Opération | Avant | Après | Preuve et portée |", "| --- | --- | --- | --- | --- |"]
        for nom, op in operations:
            lignes.append(f"| {nom} | {cellule(op['nom'])} | {op['avant']} | {op['apres']} | {cellule(op['preuve'])} |")
    if not partage:
        lignes += ["", "## Étapes enregistrées", "", "| Étape | Départs | Échecs | Temps cumulé | Dernier état |",
                   "| --- | ---: | ---: | ---: | --- |"]
        for nom, departs, echecs, duree, statut in etapes:
            lignes.append(f"| {nom} | {departs} | {echecs} | {duree:.1f} s | {statut} |")
        lignes += ["", "Les temps de tâches simultanées se recouvrent. Une étape enregistrée peut être à refaire. "
                   "La commande `etat` vérifie les empreintes.", "", "## Incidents du journal", ""]
        lignes += ["- " + a for a in alertes] or ["Aucun incident enregistré."]
    if obs:
        lignes += [""] + _sommaire(obs)
    for o in obs:
        lignes += ["", f'<a name="{_fragment(o["id"])}"></a>', "",
                   f"## {texte_libre(o['id'])} · {DOMAINES[o['domaine']]} · {o['statut']}", ""]
        lignes += [f"- **{titre}** · {texte_libre(o[cle])}" for titre, cle in zip(TITRES, RUBRIQUES)]
        if o.get("sources"):
            liens = [_source_publique(nom) if partage else f"`{nom}`" for nom in o["sources"]]
            lignes.append("- **Sources du dépôt** · " + " · ".join(liens))
        lignes += ["", "[Retour aux constats par domaine](#index-constats)"]
    return "\n".join(lignes) + "\n"


_STYLE = """
*{box-sizing:border-box}
:root{--encre:#132f32;--doux:#4d6264;--trait:#d7dfdc;--vert:#006961;--page:#f5f6f1;--papier:#fff}
body{margin:0 auto;padding:0 clamp(16px,5vw,68px);max-width:1260px;background:var(--page);color:var(--encre);
  font:16px/1.5 "Segoe UI",system-ui,sans-serif;overflow-wrap:anywhere;font-variant-numeric:tabular-nums}
[hidden]{display:none!important}
.lecteur{position:absolute;width:1px;height:1px;overflow:hidden;clip-path:inset(50%);white-space:nowrap}
a{color:var(--vert);text-underline-offset:.2em}
button,input,select{min-width:0;background:var(--papier);color:var(--encre);font:inherit;
  border:1px solid #aebeba;border-radius:9px;padding:8px 13px;min-height:44px}
button,summary,select{cursor:pointer}
button{color:var(--vert);font-weight:600;font-size:.9rem}
button:hover,summary:hover{background:#edf6f3}
:focus-visible{outline:3px solid #0773b8;outline-offset:2px}
header,footer,nav,.entete,.mesures,.totaux,.marque{display:flex;align-items:center;gap:1rem}
header,footer{font-size:.92rem;padding:16px 0}
header{border-bottom:1px solid var(--trait)}
footer{border-top:1px solid var(--trait);justify-content:space-between;color:var(--doux);margin-top:60px}
header a{color:var(--encre);font-weight:600;text-decoration:none}
nav{margin-left:auto;gap:clamp(16px,3vw,36px)}
nav a:hover{text-decoration:underline}
.marque{font-size:1.2rem;letter-spacing:-.03em;gap:.7em}
.marque:before{content:"";width:22px;height:8px;background:#1f8879;transform:skewY(-18deg);
  box-shadow:0 -8px var(--encre),0 8px #f6b954;border-radius:1px}
.intro{display:grid;grid-template-columns:1.5fr 1fr;gap:36px;align-items:center;padding-top:clamp(30px,5vw,65px)}
.rubrique,.numero{font:600 .82rem/1.5 Consolas,monospace;color:var(--vert);letter-spacing:.1em;text-transform:uppercase}
h1,h2,h3,p,ul{margin:0}
h1{font-size:clamp(2.4rem,5vw,4.1rem);letter-spacing:-.05em;line-height:1.04;margin:12px 0 24px}
h2{font-size:clamp(1.55rem,3vw,2rem);line-height:1.15;letter-spacing:-.035em}
h2 span{font-size:.7em;color:var(--doux);font-weight:500;vertical-align:middle}
h3{font-size:1rem;margin:20px 0 4px}
p{color:var(--doux)}
.totaux{list-style:none;padding:0;color:var(--doux);font-size:.92rem;gap:clamp(20px,4vw,48px)}
.totaux b{display:block;font-size:1.6rem;line-height:1.25;color:var(--encre)}
aside{background:#103b3b;color:white;padding:25px 30px;border-radius:20px}
aside h2{font-size:1.15rem;letter-spacing:-.015em}
aside p{font-size:.9rem;color:#c3dfda;margin-top:12px}
.mesures{margin-top:19px;color:#d4e6e3}
.mesures div{flex:1}
.mesures div+div{border-left:1px solid #57817e;padding-left:28px}
.mesures b{font-size:2.6rem;line-height:1.15;color:white;letter-spacing:-.04em}
.mesures div+div b{color:#ffd17e}
section{margin-top:clamp(36px,5vw,60px);scroll-margin-top:16px}
.entete{justify-content:space-between}
.entete button{flex:none}
section>p{margin-top:8px}
.groupe{border:1px solid var(--trait);background:var(--papier);border-radius:16px;margin-top:18px}
.groupe>p{padding:24px}
details{scroll-margin-top:12px}
details+details{border-top:1px solid var(--trait)}
details:target{box-shadow:0 0 0 3px var(--vert);border-radius:12px}
summary{display:grid;align-items:center;gap:14px;padding:17px 22px;list-style:none;border-radius:14px}
summary::-webkit-details-marker{display:none}
summary:after{content:"";width:8px;height:8px;border:solid var(--vert);border-width:0 2px 2px 0;
  transform:rotate(45deg);justify-self:center;grid-column:-2;grid-row:1}
details[open] summary:after{transform:rotate(225deg)}
.domaine summary{grid-template-columns:28px 1fr 8em auto 20px}
.quantite,.fiche summary>span:nth-child(2){font-size:.9rem;color:var(--doux)}
.comparaison{display:inline-grid;grid-template-columns:6.5rem auto 6.5rem;align-items:center;gap:9px;color:var(--doux)}
.badge{padding:5px 9px;border-radius:20px;font-size:.83rem;font-weight:600;text-align:center;line-height:1.4}
.badge:first-letter{text-transform:uppercase}
.niveau-0{color:#465862;background:#edf0f2}
.niveau-1,.etat-0{color:#93382a;background:#ffe8df}
.niveau-2,.etat-1{color:#7b5103;background:#fff0c8}
.niveau-3,.etat-2{color:#006053;background:#d7f3e7}
.contenu{margin:0 24px;padding:0 0 24px}
.note{white-space:pre-line}
.domaine ul{list-style:none;padding:0}
.domaine li{display:grid;grid-template-columns:1fr auto;align-items:center;gap:6px 14px;
  padding:15px 32px 12px 0;border-top:1px solid var(--trait)}
.domaine li p,.fiche summary .note{grid-column:1/-1}
form{display:grid;align-items:end;grid-template-columns:1.3fr 1fr .75fr auto;gap:12px;margin:17px 0}
label,output{color:var(--doux);font-size:.9rem}
input,select{display:block;width:100%;margin-top:4px;font-size:1rem}
output{grid-column:1/-1}
.fiche summary{grid-template-columns:1fr auto auto 20px}
.fiche summary strong{color:var(--vert)}
.fiche summary .note{font-weight:500}
dl{display:grid;grid-template-columns:minmax(150px,22%) 1fr;margin:0 0 14px}
dt,dd{padding:12px 0;border-top:1px solid var(--trait)}
dt{font-weight:600;padding-right:15px}
dd{color:var(--doux);margin:0}
table{width:100%;border-collapse:collapse;text-align:left;font-size:.93rem}
td,th{padding:10px 16px}
td,tbody th{border-top:1px solid var(--trait)}
thead th{color:var(--doux)}
#journal ul{padding-left:22px}
@media(max-width:850px){
  .intro{grid-template-columns:1fr 1fr;gap:20px}
  aside{padding:20px}
  .domaine summary{grid-template-columns:24px 1fr auto 20px}
  .quantite{grid-column:2;grid-row:2}
  form{grid-template-columns:1fr 1fr}
  .fiche summary{grid-template-columns:1fr auto 20px}
  .fiche summary>span:nth-child(2){grid-column:1/-1;grid-row:2}
  td,th{padding:9px}
}
@media(max-width:680px){
  header{flex-wrap:wrap;justify-content:space-between;gap:8px}
  nav{order:1;width:100%;justify-content:space-between}
  nav a{padding:11px 0}
  .intro,form,.domaine li{grid-template-columns:1fr}
  .totaux{justify-content:space-between}
  .mesures b{font-size:2rem}
  summary{gap:9px;padding:15px}
  .domaine summary{grid-template-columns:22px 1fr 18px}
  .domaine summary .comparaison{grid-column:1/-1}
  .comparaison{grid-template-columns:1fr auto 1fr}
  .domaine li{padding-right:0}
  .contenu{margin:0 15px}
  .fiche summary{grid-template-columns:1fr 18px}
  .fiche summary .badge{justify-self:start}
  dl{display:block}
  dt{padding-bottom:0}
  dd{border:0;padding-top:4px}
  table{font-size:.78rem;table-layout:fixed}
  td,th{padding:7px 3px}
  .entete{flex-wrap:wrap;gap:10px}
}
@media print{
  body{padding:0;background:white;font-size:10pt;color:black}
  header,footer,form,button,.contenu a,summary:after{display:none!important}
  .intro{padding-top:0}
  h1{font-size:22pt}
  h2{font-size:16pt}
  aside,aside p,.mesures,.mesures b,.mesures div+div b{background:white;color:black}
  details:target{box-shadow:none}
  section{margin-top:20px}
  .groupe{border:none}
  h2,h3,summary,dt{break-after:avoid}
  .domaine li,dd,tr,aside{break-inside:avoid}
  summary,.contenu{padding:8px 0;margin:0}
  .badge{padding:0;background:white;color:black}
}
"""


_SCRIPT = r"""
"use strict";
const id = nom => document.getElementById(nom);
const formulaire = document.querySelector("form");
const dossiers = [...document.querySelectorAll("details")];
const fiches = dossiers.filter(d => d.classList.contains("fiche"));
const commandes = [...document.querySelectorAll("[data-plier]")];
const normaliser = t => t.normalize("NFD").replace(/[\u0300-\u036f]/g,"").toLowerCase().trim();
const index = fiches.map(f => normaliser(f.textContent).replace(/\s+/g," "));
const visibles = bouton => dossiers.filter(d => !d.hidden && d.matches(bouton.dataset.plier));
function boutons() {
  for (const bouton of commandes) {
    const groupe = visibles(bouton);
    bouton.hidden = !groupe.length;
    bouton.textContent = groupe.every(d => d.open) ? "Tout replier" : "Tout déplier";
  }
}
function filtrer() {
  const mots = normaliser(id("recherche").value).split(/\s+/);
  const domaine = id("domaine").value, statut = id("statut").value;
  let n = 0;
  fiches.forEach((f,i) => {
    f.hidden = (domaine && domaine !== f.dataset.domaine) || (statut && statut !== f.dataset.statut)
      || !mots.every(m => index[i].includes(m));
    if (!f.hidden) n++;
  });
  id("resultats").textContent = n ? n + " sur " + fiches.length + (n === 1 ? " · constat affiché" : " · constats affichés")
    : "Aucun constat ne correspond. Modifiez la recherche ou effacez les filtres.";
  boutons();
}
function atteindre() {
  const cible = id(location.hash.slice(1));
  if (!cible || !dossiers.includes(cible)) return;
  if (cible.hidden) { formulaire.reset(); filtrer(); }
  cible.open = true;
  cible.querySelector("summary").focus({preventScroll:true});
  cible.scrollIntoView();
}
for (const d of dossiers) {
  d.open = false;
  d.addEventListener("toggle", boutons);
}
for (const bouton of commandes) {
  bouton.onclick = () => {
    const groupe = visibles(bouton);
    const ouvrir = groupe.some(d => !d.open);
    groupe.forEach(d => d.open = ouvrir);
    boutons();
  };
}
formulaire.hidden = !fiches.length;
formulaire.oninput = filtrer;
formulaire.onchange = filtrer;
formulaire.onsubmit = e => { e.preventDefault(); filtrer(); };
// Lors d'un clic réel, le navigateur peut exécuter une microtâche avant
// d'avoir rétabli les valeurs initiales. Restaurer les champs explicitement.
formulaire.onreset = e => {
  e.preventDefault();
  for (const nom of ["recherche", "domaine", "statut"]) id(nom).value = "";
  filtrer();
};
window.addEventListener("hashchange", atteindre);
filtrer();
atteindre();

// L'impression inclut aussi les constats filtrés. Restaurer la lecture même après annulation.
let etat;
window.addEventListener("beforeprint", () => {
  if (etat) return;
  etat = dossiers.map(d => [d.hidden, d.open]);
  dossiers.forEach(d => { d.hidden = false; d.open = true; });
});
window.addEventListener("afterprint", () => {
  if (!etat) return;
  dossiers.forEach((d,i) => { [d.hidden, d.open] = etat[i]; });
  etat = null;
  boutons();
});
id("impression").hidden = false;
id("impression").onclick = () => window.print();
"""


def _e(texte):
    return escape(str(texte))


def _niveaux(valeurs):
    def badge(cle, libelle):
        valeur = valeurs[cle]
        return (f'<span class="badge niveau-{NIVEAUX.index(valeur)}">'
                f'<span class="lecteur">{libelle} </span>{_e(valeur)}</span>')

    return (f'<span class="comparaison">{badge("avant", "Avant")}'
            f'<span aria-hidden="true">→</span>{badge("apres", "Après")}</span>')


def _domaine(numero, cle, valeurs):
    operations = valeurs.get("operations", [])
    nombre = len(operations)
    if nombre:
        avant, apres = (sum(op[champ] == "complet" for op in operations) for champ in ("avant", "apres"))
        evolution = (f'<span class="lecteur">Opérations entièrement couvertes, avant puis après </span>'
                     f'<b>{avant} → {apres}</b> sur {nombre}')
    else:
        evolution = "Non détaillé"
    lignes = "".join(
        f'<li><strong>{_e(op["nom"])}</strong>{_niveaux(op)}'
        f'<p class="note">{_e(op["preuve"])}</p></li>' for op in operations)
    liste = (f'<h3>Opérations et preuves</h3><ul>{lignes}</ul>' if lignes
             else '<p>Aucune opération documentée.</p>')
    return f"""<details class="domaine" open id="domaine-{cle}">
<summary><span class="numero">{numero:02}</span><strong>{_e(DOMAINES[cle])}</strong>
<span class="quantite">{evolution}</span>{_niveaux(valeurs)}</summary>
<div class="contenu"><h3>Intervention restante</h3>
<p class="note">{_e(valeurs['limites'].strip() or 'À examiner')}</p>{liste}</div></details>"""


def _fiche(o):
    cle = o["id"]
    fragment = _fragment(cle)
    statut = o["statut"]
    champs = "".join(f'<dt>{titre}</dt><dd class="note">{_e(o[champ])}</dd>'
                     for titre, champ in zip(TITRES[1:], RUBRIQUES[1:]))
    if o.get("sources"):
        chemins = "<br>".join(f"<code>{_e(nom)}</code>" for nom in o["sources"])
        champs += f'<dt>Sources du dépôt</dt><dd class="note">{chemins}</dd>'
    return f"""<details class="fiche" open id="{fragment}" data-domaine="{_e(o['domaine'])}" data-statut="{_e(statut)}">
<summary><strong>{_e(cle)}</strong><span>{_e(DOMAINES[o['domaine']])}</span>
<span class="badge etat-{STATUTS.index(statut)}">{_e(statut)}</span>
<span class="note"><span class="lecteur">Contexte </span>{_e(o['contexte'])}</span></summary>
<div class="contenu"><dl>{champs}</dl>
<a href="#{fragment}">Lien direct vers {_e(cle)}</a></div></details>"""


def _html(p, audit, bilan, *, partage=False):
    operations, avant, apres, etapes, alertes = bilan
    titre = _e(p.concept.get("titre", "la production" if partage else p.d.name))
    obs = audit["observations"]
    if operations:
        mesures = "".join(f'<div>{libelle}<br><b>{n}</b> / {len(operations)}</div>'
                          for libelle, n in (("Avant", avant), ("Après", apres)))
        comparaison = (f'<div class="mesures">{mesures}</div><p>Chaque opération documentée compte une fois, '
                       'quel que soit l’effort nécessaire.</p>')
    else:
        comparaison = '<p>La comparaison sera disponible dès la première opération documentée.</p>'
    compteurs = ""
    for statut in STATUTS:
        n = sum(o["statut"] == statut for o in obs)
        pluriel = "s" if n > 1 and statut != "à vérifier" else ""
        compteurs += f'<li><b>{n}</b> {_e(statut.capitalize())}{pluriel}</li>'
    couverture = base()["couverture"] | audit["couverture"]
    domaines = "\n".join(_domaine(n, cle, couverture[cle]) for n, cle in enumerate(DOMAINES, 1))
    choix = "".join(f'<option value="{cle}">{_e(nom)}</option>' for cle, nom in DOMAINES.items())
    statuts = "".join(f'<option value="{_e(s)}">{_e(s.capitalize())}</option>' for s in STATUTS)
    fiches = "\n".join(map(_fiche, obs)) or '<p>Aucun constat enregistré.</p>'
    lignes = "".join(
        f'<tr><th scope="row">{_e(nom)}</th><td>{departs}</td><td>{echecs}</td>'
        f'<td>{duree:.1f} s</td><td>{_e(statut)}</td></tr>' for nom, departs, echecs, duree, statut in etapes)
    incidents = ("<ul>" + "".join(f'<li class="note">{_e(a)}</li>' for a in alertes) + "</ul>"
                 if alertes else "<p>Aucun incident enregistré.</p>")
    onglet = '' if partage else '<a href="#journal">Journal</a>'
    mention = "Rapport à partager · Sans journal de production" if partage else "Rapport local · Usage interne"
    journal = "" if partage else f"""<section id="journal"><h2>Journal de production</h2>
<p>Les durées des tâches simultanées se recouvrent. La commande <code>etat</code> vérifie si une étape doit être reprise.</p>
<div class="groupe"><table aria-label="Étapes enregistrées"><thead><tr>
<th scope="col">Étape</th><th scope="col">Départs</th><th scope="col">Échecs</th>
<th scope="col">Temps cumulé</th><th scope="col">Dernier état</th></tr></thead><tbody>{lignes}</tbody>
</table></div><h3>Incidents du journal</h3>{incidents}</section>"""
    return f"""<!doctype html>
<html lang="fr"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{titre} · Audit de production</title><style>{_STYLE}</style></head>
<body id="debut"><header><a class="marque" href="#debut">Fabrique</a>
<nav aria-label="Sommaire"><a href="#couverture">Couverture</a><a href="#constats">Constats</a>
{onglet}</nav><button hidden id="impression">Tout imprimer</button></header>
<main><div class="intro"><div><div class="rubrique">Audit de production</div><h1>{titre}</h1>
<ul class="totaux" aria-label="Répartition des constats">{compteurs}</ul></div>
<aside><h2>Opérations entièrement couvertes</h2>{comparaison}</aside></div>
<section id="couverture"><div class="entete"><h2>Couverture du framework</h2>
<button hidden data-plier=".domaine">Tout déplier</button></div>
<p>Les chiffres comparent les opérations entièrement couvertes avant et après les travaux. Les pastilles évaluent le domaine entier. Ouvrez une ligne pour lire les preuves et les limites.</p>
<div class="groupe">{domaines}</div></section>
<section id="constats"><div class="entete"><h2>Constats <span>{len(obs)}</span></h2>
<button hidden data-plier=".fiche">Tout déplier</button></div>
<form hidden role="search" aria-label="Filtrer les constats">
<label>Recherche<input type="search" id="recherche" placeholder="Identifiant, cause, correction…"></label>
<label>Domaine<select id="domaine"><option value="">Tous les domaines</option>{choix}</select></label>
<label>Statut<select id="statut"><option value="">Tous les statuts</option>{statuts}</select></label>
<button type="reset">Effacer</button><output aria-live="polite" id="resultats"></output></form>
<div class="groupe">{fiches}</div></section>
{journal}</main>
<footer>{mention} <a href="#debut">Retour en haut ↑</a></footer>
<script>{_SCRIPT}</script></body></html>
"""


_A_REVOIR = "À vérifier dans cette production."


def _canonique(texte):
    """Ignorer les différences de casse, d'espacement et de composition Unicode."""
    return " ".join(unicodedata.normalize("NFKC", texte).casefold().split())


def _inventaire(audit):
    verifier(audit)
    operations = {}
    for k in DOMAINES:
        for i, op in enumerate(audit["couverture"].get(k, {}).get("operations", []), 1):
            cle = k, _canonique(op["nom"])
            if cle in operations:
                raise Refus("Comparaison ambiguë", [f"{k} · opération {i} répétée après normalisation"])
            operations[cle] = op
    if not operations:
        raise Refus("Comparaison sans opération", ["Renseigner les opérations de la grille de référence."])
    return operations


def reprendre(reference):
    """Reprendre les questions et les niveaux antérieurs, jamais les conclusions du projet."""
    suivant = base()
    for (k, _), op in _inventaire(reference).items():
        domaine = suivant["couverture"][k]
        domaine["avant"] = reference["couverture"][k]["apres"]
        domaine["operations"].append(dict(nom=op["nom"], avant=op["apres"], apres=NIVEAUX[0], preuve=_A_REVOIR))
    return suivant


def progression(reference, audit):
    """Comparer un périmètre fixe. Seuls les libellés de la grille commune et les comptes sortent."""
    ancien, actuel = _inventaire(reference), _inventaire(audit)
    erreurs = []
    for k in DOMAINES:
        perdu = sum(cle[0] == k for cle in ancien.keys() - actuel.keys())
        nouveau = sum(cle[0] == k for cle in actuel.keys() - ancien.keys())
        if perdu or nouveau:
            erreurs.append(f"{k} · {perdu} opération(s) manquante(s) et {nouveau} ajoutée(s). "
                           "Vérifier le domaine et le nom, ou établir une nouvelle grille.")
    compte = {k: Counter() for k in DOMAINES}
    etapes = [Counter() for _ in range(3)]
    transitions = Counter()
    for numero, (cle, op) in enumerate(actuel.items(), 1):
        if cle not in ancien:
            continue
        k = cle[0]
        avant = ancien[cle]
        a, b, c = avant["avant"], avant["apres"], op["apres"]
        if op["avant"] != b:
            erreurs.append(f"{k} · opération {numero} · le départ diffère du dernier état de référence")
        preuve = _canonique(op["preuve"])
        if c != NIVEAUX[0] and (preuve == _canonique(_A_REVOIR)
                                 or (b != c and preuve == _canonique(avant["preuve"]))):
            erreurs.append(f"{k} · opération {numero} · fournir une preuve actualisée")
        for table, etat in zip(etapes, (a, b, c)):
            table[etat] += 1
        transitions[b, c] += 1
        detail = compte[k]
        detail["perimetre"] += 1
        for debut, etat in zip(("origine", "reference", "actuel"), (a, b, c)):
            detail[debut] += etat == "complet"
        if c == NIVEAUX[0]:
            detail["a_revoir"] += 1
        elif b == NIVEAUX[0]:
            detail["evaluees"] += 1
        elif NIVEAUX.index(c) > NIVEAUX.index(b):
            detail["progres"] += 1
        elif b != c:
            detail["reculs"] += 1
        else:
            detail["stables"] += 1
    if erreurs:
        raise Refus("Grilles non comparables", erreurs)

    def ligne(cases):
        return "| " + " | ".join(map(str, cases)) + " |"

    lignes = ["# Évolution de la couverture", "",
              f"Les trois relevés portent sur les mêmes {len(ancien)} opérations. "
              "La couverture stricte compte les opérations complètes, sans pondération. "
              "Elle ne mesure ni le temps gagné ni la qualité du jeu.", "",
              "| Relevé | Complètes | Partielles | Absentes | Non évaluées | Couverture stricte |",
              "| --- | ---: | ---: | ---: | ---: | ---: |"]
    for nom, table in zip(("Origine", "Référence", "Actuel"), etapes):
        taux = f"{100 * table['complet'] / len(ancien):.1f} %".replace(".", ",")
        lignes.append(ligne([nom, *(table[e] for e in reversed(NIVEAUX)), taux]))
    lignes += ["", "## Par domaine", "",
               "Les trois colonnes de relevés comptent les opérations complètes. Les cinq dernières "
               "décrivent le passage de la référence à la grille actuelle. Un point à revoir reste "
               "non évalué. Une première évaluation ne compte ni comme gain ni comme recul.", "",
               "| Domaine | Périmètre | Origine | Référence | Actuel | Progrès | Stables | Reculs | Premières évaluations | À revoir |",
               "| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |"]
    colonnes = "perimetre origine reference actuel progres stables reculs evaluees a_revoir".split()
    domaines = [(DOMAINES[k], v) for k, v in compte.items()]
    for nom, info in domaines + [("**Total**", sum(compte.values(), Counter()))]:
        lignes.append(ligne([nom, *(info[k] for k in colonnes)]))
    lignes += ["", "## Transitions", "", "Chaque ligne correspond au niveau de référence et chaque colonne au niveau actuel.", "",
               "| Référence | Complet | Partiel | Absent | Non évalué |",
               "| --- | ---: | ---: | ---: | ---: |"]
    for b in reversed(NIVEAUX):
        lignes.append(ligne([b.capitalize(), *(transitions[b, c] for c in reversed(NIVEAUX))]))
    return "\n".join(lignes) + "\n"


def _grille_publique(audit):
    """Référence transférable. Ne pas propager les champs locaux ni les fiches privées."""
    grille = base()
    for nom, d in audit["couverture"].items():
        cible = grille["couverture"][nom]
        cible.update(avant=d["avant"], apres=d["apres"], limites=d["limites"])
        cible["operations"] = [{k: op[k] for k in ("nom", "avant", "apres", "preuve")}
                               for op in d.get("operations", [])]
    return json.dumps(grille, ensure_ascii=False, indent=2) + "\n"


def generer(p, *, partage=False, reference=None):
    source = p.f / "audit.json"
    auto = p.f / "audit-reference.json"
    grille = p.f / "AUDIT-grille.json"
    if reference is None and auto.exists():
        reference = auto
    precedent = None
    if reference is not None:
        try:
            chemin = Path(reference)
            if (chemin.suffix.lower() != ".json" or (source.exists() and chemin.samefile(source))
                    or (partage and grille.exists() and chemin.samefile(grille))):
                raise ValueError
            precedent = lire(chemin)
            verifier(precedent)
        except (ValueError, OSError, Refus) as exc:
            raise Refus("Référence d’audit invalide", ["Choisir un fichier JSON d’audit distinct, lisible et valide."]) from exc
    try:
        audit = lire(source, base())
        initialiser = not source.exists()
        if precedent is not None and audit == base():
            audit = reprendre(precedent)
            initialiser = True
        bilan = _bilan(p, audit)
        texte = _markdown(p, audit, bilan)
        page = _html(p, audit, bilan)
    except ValueError as exc:
        raise Refus("Audit JSON illisible", [str(exc)]) from exc
    sortie = p.f / "AUDIT.md"
    fichiers = [(sortie, texte), (sortie.with_suffix(".html"), page),
                (p.f / "AUDIT-chiffres.md", chiffres(audit))]
    if precedent is not None:
        fichiers.append((p.f / "AUDIT-progression.md", progression(precedent, audit)))
    if partage:
        from .garde_git import trace_personnelle
        extrait = _markdown(p, audit, bilan, partage=True)
        publics = [(p.f / "AUDIT-partage.md", extrait),
                   (p.f / "AUDIT-partage.html", _html(p, audit, bilan, partage=True)),
                   (grille, _grille_publique(audit))]
        if any(trace_personnelle(contenu.encode("utf-8")) for _, contenu in publics):
            raise Refus("Chemin personnel dans les notes", ["Retirer les chemins du poste avant de préparer le partage."])
        fichiers.extend(publics)
    if initialiser:
        ecrire(source, audit)
    for fichier, contenu in fichiers:
        temp = fichier.with_suffix(fichier.suffix + ".tmp")
        temp.write_text(contenu, encoding="utf-8", newline="\n")
        temp.replace(fichier)
    return sortie
