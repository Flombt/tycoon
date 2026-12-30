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

from .. import modeles
from ..commun import lire, ecrire, Refus
from ..chaine import Verrou
from .declarer import coutures, declarer
from .dossier import digest, signature, parametrer, examiner, chemin

EN_PARALLELE = 4      # comme la fabrique des modèles : au-delà, Blender sature la mémoire du poste


def analyser(jeu, cfg, out, images=False):
    """Mesure, puis rend les images. Renvoie les défauts mesurés quand ils rendent les images inutiles."""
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
                                  "--",str(dossier),*(["--images"] if images else [])],stdout=stream,stderr=subprocess.STDOUT)
        if res.returncode:
            raise ValueError((dossier/"blender.log").read_text(encoding="utf-8",errors="replace")[-1700:])
        if digest(copie)!=cfg["sha256"] or parametrer(jeu,cfg["name"])["stamp"]!=cfg["stamp"]:
            raise ValueError("Changement pendant la mesure. Reprendre sur une copie neuve.")
        if not (dossier/"vues.json").is_file():
            return [f"N{i['level']} · {i['object']} : {i['problem']}, {i['measure']}" for i in lire(dossier/"mesures.json")["issues"]
                    if i["status"]=="mesuré" and i["severity"] in ("BLOQUANT","IMPORTANT")]
        (dossier/"blender.log").unlink()
        prouver(dossier,cfg)
        bilan, _, fingerprint = examiner(dossier,cfg)
        ecrire(dossier/"vision.json",dict(stamp=fingerprint,levels={},issues=[]))
        ecrire(dossier/"chef.json",bilan)
        rapport(dossier,cfg,bilan)
        dossier.rename(out)
        return []


def preparer(jeu, nom):
    """Mesure sans image, puis déclaration des assemblages prouvés par la mesure. Le verdict reste à établir par analyser."""
    cfg = parametrer(jeu,nom)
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
        return declarer(jeu,nom,dossier,cfg)


def prouver(out, cfg):
    """Ajoute les contre-mesures que les mesures démontrent seules. Celles écrites à la main pour la même version restent."""
    _, _, stamp = examiner(out, cfg)
    ancien = lire(out/"contre-mesures.json",{})
    points = ancien.get("points",{}) if ancien.get("stamp")==stamp else {}
    vues = {n:[v["jeu"]] for n, v in lire(out/"vues.json")["views"].items()}
    geometries = {n:lire(out/f"geometrie-{n}.json") for n in cfg["levels"]}
    ecrire(out/"contre-mesures.json",dict(stamp=stamp,points=coutures(lire(out/"mesures.json")["issues"],geometries,vues) | points))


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
            rows=[r for r in bilan["issues"] if str(r["level"])==k]
            note=bilan["reviews"].get(k,{"status":"à vérifier","note":"Relecture visuelle manquante."})
            html+=f"""<section id="n{k}"><h2>Niveau {k}　·　{len(rows)} points</h2>
<p>{s['objects']} objets · {s['pairs_per_frame']} paires · {s['paths']} parcours · {s['triangles']} triangles Blender · {s['export'].get('LOD0','?')} triangles exportés au LOD0</p>
<div class="views">"""
            for key, title in zip(("jeu","avant","arriere","gauche","droite","dessus","echelle"),
                                  ("Vue du jeu","Avant","Arrière","Gauche","Droite","Dessus","Échelle initiale, ouvrir à 100 %")):
                html+=photo(view[key],title)
            html+=f'</div><p><b>Vision · {escape(note["status"])}</b>　{escape(note["note"])}</p>'
            html+='<div class="scroll"><table><thead><tr>'+''.join(f'<th>{x}</th>' for x in cols)+'</tr></thead><tbody>'
            for r in rows:
                pos=" / ".join(f"{z:.3f}" for z in r["position"]) if r["position"] is not None else "À vérifier"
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


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action",choices=("declarer","analyser","conclure","verifier"))
    parser.add_argument("jeu",type=Path)
    parser.add_argument("nom",help="identifiant, plusieurs séparés par des virgules, ou tous")
    parser.add_argument("--sortie",type=Path,help="dossier neuf hors production pour un seul bâtiment")
    parser.add_argument("--images",action="store_true",help="rendre les images même si un défaut est déjà mesuré")
    args = parser.parse_args()
    jeu = args.jeu.resolve()
    try:
        if not (jeu/"Fabrique").is_dir():
            raise ValueError("Projet de la fabrique attendu")
        noms = args.nom.split(",")
        if args.sortie and (args.nom=="tous" or len(noms)>1):
            raise ValueError("Une sortie spécifique exige un seul modèle")
        if args.nom=="tous":
            noms = [x["id"] for x in lire(jeu/"Fabrique/concept.json")["installations"]]
        ok = True
        with Verrou(jeu/"Fabrique"):
            if args.action=="declarer":
                with ThreadPoolExecutor(EN_PARALLELE) as equipe:
                    for nom, refus in zip(noms, equipe.map(lambda n: preparer(jeu,n), noms)):
                        reste = [f"N{n} · {r}" for n, L in refus.items() for r in L]
                        print(nom,"assemblages déclarés,",len(reste),"point(s) à corriger ou à justifier",flush=True)
                        for ligne in reste:
                            print("  -",ligne,flush=True)
                return 0
            def traiter(nom):
                cfg = parametrer(jeu,nom)
                dest = args.sortie.resolve() if args.sortie else chemin(jeu,cfg)
                if args.action=="analyser" and not dest.exists():
                    defauts = analyser(jeu,cfg,dest,args.images)
                    if defauts:
                        return "À CORRIGER, sans image", defauts
                bilan, _, _ = examiner(dest,cfg)
                if args.action=="conclure":
                    rapport(dest,cfg,bilan)
                    ecrire(dest/"chef.json",bilan)
                elif lire(dest/"chef.json") != bilan:
                    raise ValueError("Avis modifié. Relancer conclure.")
                return bilan["verdict"], dest
            # Chaque bâtiment a sa copie et son dossier : seule la mémoire limite le nombre de Blender ouverts.
            with ThreadPoolExecutor(EN_PARALLELE) as equipe:
                for nom, (verdict, dest) in zip(noms, equipe.map(traiter, noms)):
                    print(nom,verdict,"" if isinstance(dest,list) else dest/"Rapport.html",flush=True)
                    for ligne in dest if isinstance(dest,list) else ():
                        print("  -",ligne,flush=True)
                    ok &= verdict=="VALIDÉ"
        return 0 if ok or args.action=="analyser" else 1
    except (OSError,ValueError,TypeError,KeyError,Refus) as e:
        print(f"Contrôle 3D incomplet · {e}",file=sys.stderr)
        return 2


if __name__=="__main__":
    sys.exit(main())
