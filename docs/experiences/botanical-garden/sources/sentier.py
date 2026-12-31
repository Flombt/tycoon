"""Blender en arrière-plan sur une copie .blend, avec une fiche et un rapport comme arguments."""
import sys
import json
from pathlib import Path
from math import ceil
import bpy
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

fiche, sortie = [Path(p) for p in sys.argv[sys.argv.index('--')+1:]]
data = json.loads(fiche.read_text(encoding="utf-8-sig"))
nom = data['id']
mesures = []
for k, niveau in data['niveaux'].items():
    # Chaque voie de ce jardin utilise la même polyligne pour toutes ses places.
    ligne = niveau['places'][0]['ride']
    assert all(p['ride']==ligne for p in niveau['places'])
    trajet = [Vector((x,y,z)) for x,z,y in zip(*[iter(ligne)]*3)]
    collection = bpy.data.collections[nom+' N'+k]
    points, faces = [], []
    for obj in collection.objects:
        if obj.type != 'MESH':
            continue
        decal = Matrix.Translation(Vector((-(int(k)-1)*({'roseraie':16,'canopee':21}[nom]+2.5),0,0)))
        start = len(points)
        points.extend(decal @ obj.matrix_world @ v.co for v in obj.data.vertices)
        faces.extend(tuple(i+start for i in p.vertices) for p in obj.data.polygons)
    bvh = BVHTree.FromPolygons(points,faces)
    # Sondes tous les 5 cm de trajet. Le sommet du tablier est sous la sonde basse.
    marge, ecart, total = 100,0,0
    pire = None
    for a,b in zip(trajet,trajet[1:]):
        n = max(1, ceil((b-a).length/.05))
        for i in range(n+1):
            pied = a.lerp(b,i/n)
            total += 1
            if nom=='canopee':
                impact = bvh.ray_cast(pied + Vector((0,0,.2)), Vector((0,0,-1)), .4)[0]
                if not impact and pied.z>.02:
                    raise RuntimeError(f'appui manquant {k} {pied}')
                ecart=max(ecart,abs(pied.z-(impact.z if impact else 0)))
            for z in (.38,.6,.82,1.04,1.26,1.45):
                h = pied+Vector((0,0,z))
                pos,_,_,d = bvh.find_nearest(h)
                if d-.22 < marge:
                    marge = d-.22
                    pire = list(pos)
    mesures.append(dict(niveau=int(k),points=total,marge_m=round(marge,4),
                        ecart_sol_m=round(ecart,4),surface=pire))
sortie.write_text(json.dumps(mesures,indent=2),encoding='utf-8')
if min(m['marge_m'] for m in mesures)<0 or max(m['ecart_sol_m'] for m in mesures)>.025:
    raise RuntimeError('Vérifier le parcours')
