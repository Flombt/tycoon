"""Relecture assistée des seules coutures entre volumes clos.
N'écrit une contre-mesure qu'après réception des observations de vision."""
from pathlib import Path
import json
import sys
sys.path.insert(0,str(Path.cwd()))
from usine.qa3d.dossier import chemin, examiner, parametrer
from usine.commun import lire,ecrire
from usine.chaine import Verrou

def couture(d, row, zoom):
    if (row['code'],row['severity'],row['status']) != ('G_SEAM','MINEUR','à vérifier'):
        raise ValueError(f"Signalement non traitable par cette sonde {row['id']}")
    n=row['level']
    metrics=lire(d/f'geometrie-{n}.json')['metrics']
    for state in ('source','evaluated'):
        m=metrics[state]
        o=m['objects'][row['object']]
        if any(o[k] for k in ('duplicates','degenerate','inconsistent_edges','nonmanifold_edges','boundary_edges')):
            raise ValueError('Topologie à reprendre')
        if not o['seams'] or not all(s['closed'] and s['coherent'] and s['volume_m3']>0 for s in o['shells']):
            raise ValueError('Vérifier les coques')
        if any(not (p['interface'] or p['excluded_lod0']) for p in m['coplanar']):
            raise ValueError('Contrôler le recouvrement')
    return dict(methode="Comparaison des composantes par arêtes, des volumes signés et des faces coplanaires avant et après évaluation Blender.",
                resultat=f"{len(o['seams'])} coutures entre pièces. {len(o['shells'])} volumes positifs fermés. Aucun doublon interne ni recouvrement coplanaire de même sens conservé au LOD0.",
                justification="Les coques adjacentes se rejoignent sur une interface. Les garder distinctes préserve leurs bords francs.",
                image=zoom)

def controle(root,name,review):
    cfg=parametrer(root,name)
    d=chemin(root,cfg)
    _,_,stamp=examiner(d,cfg)
    if review['stamp']!=stamp: raise ValueError("Revoir les images du lot courant")
    expected=set(cfg['levels'])
    notes=review['notes']
    if set(notes)!=expected or not all(x.strip() for x in notes.values()):
        raise ValueError("Observation attendue pour chaque niveau")
    vues=lire(d/'vues.json')
    rows=lire(d/'mesures.json')['issues']
    points={r['id']:couture(d,r,vues['zooms'][r['id']]) for r in rows}
    if points:
        ecrire(d/'contre-mesures.json',dict(stamp=stamp,points=points))
    ecrire(d/'vision.json',dict(stamp=stamp,method='Vues et zooms du lot contrôlés par le pilote et le profil vision.',
                  levels={k:dict(status='vu',note=v) for k,v in notes.items()},issues=review.get('issues',[])))
    print(name,len(points),examiner(d,cfg)[0]['verdict'])

if __name__=='__main__':
    root=Path(sys.argv[1]).resolve()
    with Verrou(root/'Fabrique'):
        for name,rev in lire(sys.argv[2]).items():
            controle(root,name,rev)
