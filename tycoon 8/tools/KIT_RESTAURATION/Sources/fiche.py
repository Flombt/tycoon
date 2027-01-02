"""Rassemble les rapports de controles.py en une fiche de données et un rapport court.
python fiche.py DOSSIER_DES_RAPPORTS [RAPPORT_UNITY]"""
import json, sys, os, glob
ICI = os.path.dirname(os.path.abspath(__file__)); RAC = os.path.dirname(ICI)
R = {}
for f in glob.glob(os.path.join(sys.argv[1], '*.json')):
    R.update(json.load(open(f, encoding='utf8')))
BAT = [f'{b}_{h}' for b in ('Kiosque', 'Restaurant', 'Halle') for h in ('Refuge', 'Aqua')]
u3 = lambda p: [round(p[0], 2) + 0., round(p[2], 2) + 0., round(p[1], 2) + 0.]
sol = lambda p: [round(p[0], 2) + 0., round(p[1], 2) + 0.]
att = {f['nom']: f['noeuds'] for f in json.load(open(os.path.join(ICI, 'controle/attendu.json'), encoding='utf8'))['fbx']}
fiche = {'repere': 'Unity : x à droite, y en haut, z vers le fond, façade vers -z. [x, y, z, cap], cap = rotation Y. Trajets et approches : [x, z]',
         'trame': 4.0, 'demi_trame': 2.0, 'sol_fini': .06, 'chemin': .02, 'plan_toiture': 3.20, 'rehausse': 1.20, 'pas_file': .72,
         'emprise_reservee': {'x': [-7, 7], 'z': [-8.5, 8.5]}, 'gabarit': {'rayon': .25, 'hauteur': 1.80}, 'assemblages': {}, 'pieces': {}}
for b in BAT:
    r = R[b]; rep = {k: u3(p) + [p[3]] for k, p in sorted(r['reperes'].items())}
    fiche['assemblages'][b] = dict(fbx=f'FBX/Assemblages/KR_{b}.fbx', boite=[u3(p) for p in r['boite']], files=r['files'], places_par_file=8, assises=r['assises'], triangles=r['triangles'], objets=r['objets'], maillages=r['maillages'],
        reperes={k: v for k, v in rep.items() if not k.startswith('R_Assise')},
        sieges={k[9:]: dict(pose=v, approche=r['acces'][k[9:]]['approche']) for k, v in rep.items() if k.startswith('R_Assise')},
        passages=r['orientations']['0']['passages'], parcours=[dict(nom=p['nom'], sorte=p['sorte'], points=[sol(q) for q in p['points']]) for p in r['parcours']])
for n, noeuds in att.items():
    if n[3:] in BAT: continue
    m = [x for x in noeuds if x.get('triangles')]
    fiche['pieces'][n] = dict(min=[round(min(x['min'][i] for x in m), 2) for i in range(3)], max=[round(max(x['max'][i] for x in m), 2) for i in range(3)], triangles=sum(x['triangles'] for x in m),
        raccords={x['nom']: [round(v, 2) for v in x['p']] + [round(x['cap'])] for x in noeuds if x['nom'].startswith('R_')})
def lignes(o, n=0):
    """JSON lisible : une ligne par entrée de second niveau."""
    if n == 3 or not isinstance(o, dict): return json.dumps(o, ensure_ascii=False)
    t = '  ' * (n + 1); return '{\n' + ',\n'.join(f'{t}{json.dumps(k, ensure_ascii=False)}: {lignes(v, n + 1)}' for k, v in o.items()) + '\n' + '  ' * n + '}'
open(os.path.join(RAC, 'fiche.json'), 'w', encoding='utf8', newline='\n').write(lignes(fiche) + '\n')
stable = {}
for b in BAT:
    for k, v in fiche['assemblages'][b]['sieges'].items():
        assert stable.setdefault(k, v['pose']) == v['pose'], ('assise déplacée', k)
    for k in ('R_Entree_01', 'R_Entree_02', 'R_Sortie_01', 'R_Commande_01', 'R_File_01_Debut'):
        assert stable.setdefault(k, fiche['assemblages'][b]['reperes'][k]) == fiche['assemblages'][b]['reperes'][k], k
rapport = {'defauts': sum(len(R[b]['defauts']) for b in BAT) + len(R['pieces']['defauts']), 'pieces': R['pieces'],
           'assemblages': {b: dict(defauts=R[b]['defauts'], croisements=R[b]['croisements'], orientations=R[b]['orientations']) for b in BAT}, 'assises_et_acces_stables': len(stable)}
if len(sys.argv) > 2:
    rapport['unity'] = open(sys.argv[2], encoding='utf8').read().strip().splitlines()[-1]
json.dump(rapport, open(os.path.join(ICI, 'controle/rapport.json'), 'w', encoding='utf8', newline='\n'), ensure_ascii=False, indent=1)
print('défauts', rapport['defauts'], '| stables', len(stable), '|', rapport.get('unity'))
for b in BAT: print(b, {k: fiche['assemblages'][b][k] for k in ('boite', 'assises', 'files', 'triangles', 'objets', 'maillages')})
