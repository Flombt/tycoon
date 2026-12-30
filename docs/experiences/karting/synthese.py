"""Depuis IDLE_GAME_FACTORY, vérifier les résultats écrits et extraire le résumé 3D."""
import csv
from html.parser import HTMLParser
import json
from pathlib import Path
import sys
sys.path.insert(0,str(Path.cwd()))
from usine.qa3d.dossier import chemin, examiner, parametrer, lire

root=Path('../Futurs_jeux/karting').resolve()
data={}


class Rapport(HTMLParser):
    def handle_starttag(self, tag, attrs):
        if tag == 'img':
            assert (d/dict(attrs)['src']).is_file()
    def handle_data(self, text):
        if 'VALIDÉ' in text:
            self.valide=True


for item in lire(root/'Fabrique/concept.json')['installations']:
    name=item['id']
    cfg=parametrer(root,name)
    d=chemin(root,cfg)
    avis,vues,stamp=examiner(d,cfg)
    assert avis==lire(d/'chef.json') and avis['verdict']=='VALIDÉ'
    rapport=Rapport()
    rapport.feed((d/'Rapport.html').read_text('utf8'))
    assert rapport.valide
    with (d/'problemes.csv').open(encoding='utf-8-sig') as f:
        rows=list(csv.reader(f))
        assert rows and len(rows)==1
    compat=lire(d/'compatibilite.json')['metrics']
    levels=[lire(d/f'geometrie-{k}.json')['metrics']['evaluated'] for k in sorted(vues)]
    trajets=[lire(d/f'collisions-{k}.json')['metrics'] for k in sorted(vues)]
    data[name]=dict(avis=avis['verdict'],empreinte=stamp,
        vues=len(set.union(*vues.values())),coutures=len(avis['closed']),
        triangles=[m['triangles'] for m in levels],
        lod0=[m['lod0_estimate'] for m in levels],
        trajets=sum(t['paths'] for t in trajets),
        segments=sum(t['segments'] for t in trajets),
        cas=compat['cases'],superpositions=compat['overlaps'])
out=root/'Fabrique/bilan3d.json'
out.write_text(json.dumps(data,ensure_ascii=False,indent=2),'utf8')
print(len(data),sum(e['vues'] for e in data.values()),out.name)
