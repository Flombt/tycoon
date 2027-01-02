"""Audit des bâtiments par les cinq agents. Lancer depuis IDLE_GAME_FACTORY."""
import argparse
from concurrent.futures import ThreadPoolExecutor
import csv
from html import escape
import json
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import time

from .. import modeles
from ..commun import lire, ecrire, Refus
from ..chaine import JEUX, Verrou
from .declarer import coutures, declarer, perimees
from .dossier import digest, parametrer, examiner, chemin, exiger_declarations


def publier_dossier(dossier, out):
    """Un indexeur Windows peut retenir brièvement le dossier que Blender vient de fermer."""
    for pause in (.05, .1, .2, .4, .8, None):
        if out.exists():
            raise FileExistsError(f"Conserver le dossier existant · {out}")
        try:
            dossier.rename(out)
            return
        except PermissionError as exc:
            if pause is None or getattr(exc, "winerror", None) not in (5, 32):
                raise
            time.sleep(pause)


def analyser(jeu, cfg, out, images=False, *, mesures=False):
    """Conserve le diagnostic seul, ou prépare une revue sur les vues effectivement rendues."""
    if out.exists():
        raise ValueError(f"Dossier déjà présent. Conserver cette version ou fournir un nouveau dossier · {out}")
    out.parent.mkdir(parents=True, exist_ok=True)
    source = jeu/"Fabrique/Blender"/(cfg["name"]+".blend")
    with tempfile.TemporaryDirectory(dir=out.parent) as tmp:
        dossier = Path(tmp)/"audit"
        dossier.mkdir()
        copie = dossier/"copie.blend"
        shutil.copyfile(source, copie)
        ecrire(dossier/"entree.json",cfg)
        with (dossier/"blender.log").open("wb") as stream:
            res = subprocess.run([modeles.blender(),"-b","--factory-startup","--disable-autoexec",str(copie),
                                  "--python-exit-code","1","-P",str(Path(__file__).with_name("analyser.py")),
                                  "--",str(dossier),*(["--mesures"] if mesures else []),
                                  *(["--images"] if images else [])],stdout=stream,stderr=subprocess.STDOUT)
        if res.returncode:
            raise ValueError((dossier/"blender.log").read_text(encoding="utf-8",errors="replace")[-1700:])
        if digest(copie)!=cfg["sha256"] or parametrer(jeu,cfg["name"])["stamp"]!=cfg["stamp"]:
            raise ValueError("Changement pendant la mesure. Reprendre sur une copie neuve.")
        (dossier/"blender.log").unlink()
        if mesures:
            # Sauvegarder avant le cas « vues absentes » du contrôle complet.
            publier_dossier(dossier, out)
            return []
        if not (dossier/"vues.json").is_file():
            graves = [f"N{i['level']} · {i['object']} : {i['problem']}, {i['measure']}" for i in lire(dossier/"mesures.json")["issues"]
                      if i["status"]=="mesuré" and i["severity"] in ("BLOQUANT","IMPORTANT")]
            if not graves or images:
                raise ValueError(f"{cfg['name']} · vues attendues mais absentes")
            return graves
        prouver(dossier,cfg)
        bilan, _, fingerprint = examiner(dossier,cfg)
        ecrire(dossier/"vision.json",dict(stamp=fingerprint,levels={},issues=[]))
        ecrire(dossier/"chef.json",bilan)
        rapport(dossier,cfg,bilan)
        publier_dossier(dossier, out)
        return []


def verdict_reutilisable(jeu, cfg, out):
    if perimees(jeu, [cfg["name"]]):
        return False
    try:
        if not (out / "chef.json").is_file():
            return False
        bilan, _, _ = examiner(out, cfg)
        return bilan["verdict"] == "VALIDÉ" and bilan == lire(out / "chef.json")
    except (OSError, ValueError, TypeError, KeyError):
        return False


def preparer(jeu, nom):
    """Mesure sans image, puis déclaration des assemblages prouvés par la mesure. Le verdict reste à établir par analyser."""
    cfg = parametrer(jeu,nom)
    if verdict_reutilisable(jeu, cfg, chemin(jeu, cfg)):
        print(f"{nom} : preuve 3D intacte, réutilisée sans Blender", flush=True)
        return {}
    with tempfile.TemporaryDirectory() as tmp:
        dossier = Path(tmp)
        copie = dossier/"copie.blend"
        shutil.copyfile(jeu/"Fabrique/Blender"/(nom+".blend"), copie)
        # Mesurer sans les déclarations précédentes, sinon un assemblage déjà accepté disparaîtrait de la nouvelle liste.
        for q in cfg["levels"].values():
            q["exceptions"] = [e for e in q["exceptions"] if e.get("manuel")]
        ecrire(dossier/"entree.json",cfg)
        res = subprocess.run([modeles.blender(),"-b","--factory-startup","--disable-autoexec",str(copie),
                              "--python-exit-code","1","-P",str(Path(__file__).with_name("analyser.py")),
                              "--",str(dossier),"--mesures"],capture_output=True,text=True,encoding="utf-8",errors="replace")
        if res.returncode:
            raise ValueError((res.stdout+res.stderr)[-1700:])
        if digest(copie)!=cfg["sha256"] or parametrer(jeu,nom)["stamp"]!=cfg["stamp"]:
            raise ValueError("Changement pendant la mesure. Reprendre avant de déclarer les assemblages.")
        return declarer(jeu,nom,dossier,cfg)


def prouver(out, cfg):
    """Ajoute les contre-mesures que les mesures démontrent seules. Celles écrites à la main pour la même version restent."""
    _, _, stamp = examiner(out, cfg)
    ancien = lire(out/"contre-mesures.json",{})
    points = ancien.get("points",{}) if ancien.get("stamp")==stamp else {}
    vues = {n:[v["jeu"]] for n, v in lire(out/"vues.json")["views"].items()}
    geometries = {n:lire(out/f"geometrie-{n}.json") for n in cfg["levels"]}
    ecrire(out/"contre-mesures.json",dict(stamp=stamp,points=coutures(lire(out/"mesures.json")["issues"],geometries,vues) | points))


def budgets(export):
    """Les vitres, l'eau et les mobiles sont affichés à toutes les distances."""
    permanents = sum(v for k, v in export.items() if k not in ("LOD0", "LOD1"))
    return tuple(export.get(k, 0) + permanents for k in ("LOD0", "LOD1")) + (permanents,)


def rapport(out,cfg,bilan):
    mesures = lire(out/"mesures.json")
    vues = lire(out/"vues.json")["views"]
    def photo(src, label):
        src, label = escape(src),escape(label)
        return f'<a href="{src}"><img src="{src}" alt="{label}"><span>{label}</span></a>'
    html = """<!doctype html><html lang="fr"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Contrôle 3D · IDLE</title><style>
body{font:16px/1.45 system-ui;color:#16344b;max-width:1320px;margin:auto;padding:2vw;background:#f2f6f7}
header,section{padding:20px;margin:12px 0;background:white;border-radius:12px}
h1,h2{margin:8px 0}b,a{color:#006d65}header strong{padding:6px 12px;color:#fff;background:#153c51;border-radius:6px}
nav a{margin-right:20px}a{text-decoration:none}a:hover{text-decoration:underline}
.views{display:grid;grid-template-columns:repeat(4,1fr);gap:10px}
.views a:first-child{grid-column:span 2;grid-row:span 2}
.views a:last-child{grid-column:span 2}
.views a:last-child img{height:170px;object-fit:contain;background:#f0f7f7}
img{display:block;width:100%;border-radius:8px}a span,small{font-size:13px;display:block}
table{width:100%;font-size:14px;border-collapse:collapse;min-width:860px}th,td{text-align:left;padding:9px}
td{border-bottom:1px solid #d6e1e6}td img{width:86px}th{background:#183c53;color:white}
.scroll{overflow:auto}tr{break-inside:avoid}tr:nth-child(even){background:#f6fafb}
.BLOQUANT{color:#ac311d}.IMPORTANT{color:#9e4b00}.MINEUR{color:#236894}
@media(max-width:680px){.views{grid-template-columns:repeat(2,1fr)}section,header{padding:12px}}
@media print{body{padding:0;background:white}.scroll{overflow:visible}table{font-size:10px;min-width:0}td img{width:50px}section{break-before:page}}
</style>"""
    def fmt(number):
        return f"{number:,}".replace(",", " ").replace(".", ",")
    counts = "　·　".join(f"{n} point{'s' if n>1 else ''} {k.lower()}{'s' if n>1 else ''}"
                         for k,n in bilan["counts"].items())
    revue=lire(out/"vision.json",{}).get("method","")
    html+=f"""<header><b>IDLE　 /　 QUALITÉ 3D　 /　 05 AGENTS</b>
<h1>{escape(cfg['title'])}　 <strong>{bilan['verdict']}</strong></h1>
<p>{counts}　·　{bilan['deduplicated']} doublons regroupés</p>
<p>{len(vues)} niveaux et {len(cfg['neighbours'])} voisins　·　{fmt(mesures['cases'])} configurations　·　{fmt(mesures['overlaps'])} chevauchements d’enveloppes à vérifier sur les maillages.</p>
<p>Parcelle de {cfg['footprint'][0]} × {cfg['footprint'][1]} m, tolérance de {100*cfg['tolerance']:g} cm. Gabarit de circulation de {cfg['radius']*100:g} cm de rayon, hauteur d’essai de {fmt(cfg['height'])} m.
Caméra de {cfg['camera'][0]}° et cap de {fmt(cfg['camera'][1])}°. Échelle sur 486 × 864 px. Positions locales X, Y, Z en mètres. Cliquer sur une image pour l’ouvrir.</p>
<p>Les mesures priment sur les impressions visuelles. Les marges des trajets sont calculées dans Blender. Le mouvement des visiteurs et le scintillement dans Unity restent à vérifier. Aucune modification du modèle.</p>
<p>{escape(revue)}</p><nav>""" + ''.join(f'<a href="#n{k}">Niveau {k}</a>' for k in vues) + '<a href="problemes.csv">Tableau CSV</a><a href="chef.json">Détail JSON</a></nav></header>'
    cols = ["Objet","Problème","Position","Mesure","Gravité","Image","Correction"]
    with (out/"problemes.csv").open("w",encoding="utf-8-sig",newline="") as stream:
        writer=csv.writer(stream,delimiter=";")
        writer.writerow(["Niveau","ID","Agent",*cols,"État"])
        for k, view in vues.items():
            s=mesures["levels"][k]
            proche, loin, fixes = budgets(s["export"])
            rows=[r for r in bilan["issues"] if str(r["level"])==k]
            note=bilan["reviews"].get(k,{"status":"à vérifier","note":"Relecture visuelle manquante."})
            html+=f"""<section id="n{k}"><h2>Niveau {k}　·　{len(rows)} points</h2>
<p>{s['objects']} objets · {s['pairs_per_frame']} paires · {s['paths']} parcours · {s['triangles']} triangles Blender</p>
<p>Triangles visibles · {fmt(proche)} de près (LOD0) · {fmt(loin)} de loin (LOD1) · dont {fmt(fixes)} aux deux distances</p>
<div class="views">"""
            for key, title in zip(("jeu","avant","arriere","gauche","droite","dessus","echelle"),
                                  ("Vue du jeu","Avant","Arrière","Gauche","Droite","Dessus","Échelle initiale, ouvrir à 100 %")):
                html+=photo(view[key],title)
            html+=f'</div><p><b>Vision · {escape(note["status"])}</b>　{escape(note["note"])}</p>'
            html+='<div class="scroll"><table><thead><tr>'+''.join(f'<th>{x}</th>' for x in cols)+'</tr></thead><tbody>'
            for r in rows:
                pos=" / ".join(f"{z:.3f}" for z in r["position"]) if r.get("position") is not None else "Voir image"
                cells=[r['object'],r['problem'],pos,r['measure'],r['severity'],r['image'],r['correction']]
                writer.writerow([k,r['id'],r['agent'],*cells,r['status']])
                t=list(map(escape,cells))
                t[0]+='<small>'+escape(r['id']+' · '+r['agent'])+'</small>'
                t[4]=f'<b class="{t[4]}">{t[4]}</b><small>'+escape(r["status"])+'</small>'
                t[5]=photo(cells[5],"Ouvrir")
                html+='<tr>'+''.join(f'<td>{x}</td>' for x in t)+'</tr>'
            html+='</tbody></table></div></section>'
    if bilan["closed"]:
        html+='<section><h2>Contre-mesures documentées</h2>'
        for r in bilan["closed"]:
            c=r["controle"]
            html+='<p>'+escape(" · ".join([r["id"],r["object"],r["measure"],c["methode"],c["resultat"],c["justification"]]))+'</p>'
        html+='</section>'
    html+=f'<footer>Blender {escape(mesures["version"])} · Copie {cfg["sha256"][:16]} · Lot {cfg["stamp"][:16]}</footer></html>'
    (out/"Rapport.html").write_text(html,encoding="utf-8")


def planches(out, cible):
    """Un index visuel à taille native. Ne produit ni avis ni décision.

    Les zooms sont à ouvrir séparément. Tout fichier source manquant ou illisible
    interrompt la préparation. Les PNG originaux restent les preuves de référence.
    """
    from PIL import Image, ImageDraw, ImageFont
    vues = lire(out/"vues.json")
    cible.mkdir(parents=True, exist_ok=True)
    police = ImageFont.load_default(size=17)
    ordre = ("jeu", "avant", "arriere", "dessus", "gauche", "droite", "echelle")
    for k, images in vues["views"].items():
        planche = Image.new("RGB", (1958, 1472), "#133845")
        dessin = ImageDraw.Draw(planche)
        for i, cle in enumerate(ordre):
            x, y = (8 + 728*(i%2), 8 + 488*(i//2)) if i < 6 else (1464, 8)
            dessin.text((x, y), f"N{k}   {cle}", "#ffedb9", font=police)
            with Image.open(out/images[cle]) as vue:
                if vue.size != ((486, 864) if cle == "echelle" else (720, 456)):
                    raise ValueError(f"Taille de rendu inattendue · {images[cle]}")
                planche.paste(vue, (x, y+24))
        planche.save(cible/f"n{k}.png")
    for nom in sorted(set(vues["zooms"].values())):
        print(f"  Zone à relire séparément · {out / nom}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action",choices=("mesurer","declarer","analyser","planches","conclure","verifier"))
    parser.add_argument("jeu",type=Path)
    parser.add_argument("nom",help="identifiant, plusieurs séparés par des virgules, ou tous")
    parser.add_argument("--sortie",type=Path,help="dossier neuf hors production pour un seul bâtiment")
    parser.add_argument("--images",action="store_true",help="rendre les images même si un défaut est déjà mesuré")
    args = parser.parse_args()
    # un simple nom de jeu suffit, comme pour les autres commandes
    jeu = args.jeu.resolve() if (args.jeu/"Fabrique").is_dir() or args.jeu.name != str(args.jeu) else JEUX/args.jeu
    try:
        if not (jeu/"Fabrique").is_dir():
            raise ValueError("Projet de la fabrique attendu")
        if args.images and args.action != "analyser":
            raise ValueError("--images est réservé à analyser")
        if args.sortie and args.action in ("declarer", "mesurer"):
            raise ValueError("Les mesures et les déclarations sont conservées dans Fabrique.")
        noms = [n.strip() for n in args.nom.split(",")]
        if args.sortie and (args.nom=="tous" or len(noms)>1):
            raise ValueError("Une sortie spécifique exige un seul modèle")
        if args.nom=="tous":
            noms = [x["id"] for x in lire(jeu/"Fabrique/concept.json")["installations"]]
        if not noms or not all(noms) or len(noms) != len(set(noms)):
            raise ValueError("Identifiant vide ou répété dans le lot")
        ok = True
        with Verrou(jeu/"Fabrique"):
            if args.action=="declarer":
                with ThreadPoolExecutor(max_workers=modeles.paralleles()) as equipe:
                    for nom, refus in zip(noms, equipe.map(lambda n: preparer(jeu,n), noms)):
                        reste = [f"N{n} · {r}" for n, L in refus.items() for r in L]
                        print(nom,"assemblages déclarés,",len(reste),"point(s) à corriger ou à justifier",flush=True)
                        for ligne in reste:
                            print("  -",ligne,flush=True)
                return 0
            if args.action in ("conclure", "verifier"):
                exiger_declarations(jeu, noms)

            def traiter(nom):
                cfg = parametrer(jeu,nom)
                dest = args.sortie.resolve() if args.sortie else chemin(jeu,cfg)
                if args.action == "mesurer":
                    dest = jeu/"Fabrique/Mesures3D"/nom/cfg["stamp"]
                    if not dest.exists():
                        analyser(jeu,cfg,dest,mesures=True)
                    releve = lire(dest/"mesures.json")
                    if (lire(dest/"entree.json") != cfg or releve.get("stamp") != cfg["stamp"]
                            or digest(dest/"copie.blend") != cfg["sha256"]
                            or set(releve["levels"]) != set(cfg["levels"])):
                        raise ValueError("Diagnostic incomplet ou modifié")
                    nb = len(releve["issues"])
                    return nb == 0, f"{nb} signalement(s) · sans admission", dest/"mesures.json"
                if args.action=="analyser" and not dest.exists():
                    defauts = analyser(jeu,cfg,dest,images=args.images)
                    if defauts:
                        return False, "À CORRIGER, sans image", defauts
                bilan, _, _ = examiner(dest,cfg)
                if args.action == "planches":
                    if args.nom == "tous" and verdict_reutilisable(jeu, cfg, dest):
                        return True, "preuves visuelles intactes, réutilisées", dest/"Rapport.html"
                    cible = dest / "planches"
                    planches(dest, cible)
                    return True, "aide à la lecture, sans admission", cible
                if args.action=="conclure":
                    rapport(dest,cfg,bilan)
                    ecrire(dest/"chef.json",bilan)
                elif lire(dest/"chef.json") != bilan:
                    raise ValueError("Avis modifié. Relancer conclure.")
                return bilan["verdict"]=="VALIDÉ", bilan["verdict"], dest/"Rapport.html"
            # La lecture des rapports existants ne dépend pas du réglage de Blender.
            limite = modeles.paralleles() if args.action in ("mesurer", "analyser") else modeles.EN_PARALLELE
            with ThreadPoolExecutor(max_workers=limite) as equipe:
                for nom, (succes, verdict, dest) in zip(noms, equipe.map(traiter, noms)):
                    print(nom,verdict,"" if isinstance(dest,list) else dest,flush=True)
                    for ligne in dest if isinstance(dest,list) else ():
                        print("  -",ligne,flush=True)
                    ok &= succes
        return 0 if ok or args.action=="analyser" else 1
    except (OSError,ValueError,TypeError,KeyError,ImportError,Refus) as e:
        print(f"Contrôle 3D incomplet · {e}",file=sys.stderr)
        return 2


if __name__=="__main__":
    sys.exit(main())
