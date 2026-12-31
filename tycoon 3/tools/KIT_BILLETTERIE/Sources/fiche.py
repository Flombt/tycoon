"""Rassemble les rapports de controles.py en une fiche de données et un rapport court. Repère Unity dans la fiche.
python fiche.py DOSSIER_DES_RAPPORTS RAPPORT_UNITY CONTRE_EPREUVE"""
import json, sys, os, re
ICI = os.path.dirname(os.path.abspath(__file__)); RAC = os.path.dirname(ICI)
lire = lambda f: json.load(open(f, encoding='utf8'))
BAT = ('Entree_Depart', 'Pavillon_Couvert', 'Grande_Entree')
R = {}; [R.update(lire(os.path.join(sys.argv[1], n + '.json'))) for n in ('pieces', *BAT)]
unity = open(sys.argv[2], encoding='utf8').read().strip().splitlines(); epreuve = next(iter(lire(sys.argv[3]).values()))
r3 = lambda v: round(v, 3) + 0.
u3 = lambda p: [r3(p[0]), r3(p[2]), r3(p[1])]
sol = lambda p: [r3(p[0]), r3(p[1])]
att = {f['nom']: f['noeuds'] for f in lire(os.path.join(ICI, 'controle/attendu.json'))['fbx']}
chemins = {f[:-4]: os.path.relpath(os.path.join(d, f), RAC).replace('\\', '/') for d, _, L in os.walk(os.path.join(RAC, 'FBX')) for f in L if f.endswith('.fbx')}
assert set(chemins) == set(att), set(chemins) ^ set(att)
fiche = dict(repere='Unity : x à droite, y en haut, z vers le parc, façade vers -z. Repères et raccords : [x, y, z, cap], cap = rotation Y en degrés. Parcours : [x, z]. Mètres.',
             trame=dict(module=2.0, travee=4.0, grille_barrieres=1.0, largeur_de_file=1.0, pas_de_file=.72), hauteurs=dict(chemin=.02, sol_guichet=.06, tablette=1.04, sous_poutre=2.96, plan_toiture=3.20, rehausse=1.20, cadre_toit=.14),
             emprise_reservee=dict(x=[-10.5, 10.5], z=[-8.0, 8.0], note='identique aux trois niveaux, même pivot'), gabarit=dict(rayon=.25, hauteur=1.80, vitesse=1.2), batiments={}, modules={}, pieces={})
for b in BAT:
    r = R[b]; o = r['orientations']['0']; rep = {k: u3(p) + [p[3]] for k, p in sorted(r['reperes'].items())}
    pire = {k: {q: min(r['orientations'][a]['trajets'][k][q] for a in r['orientations']) for q in ('file_vide', 'file_pleine')} for k in o['trajets']}
    lo, hi = u3(r['boite'][0]), u3(r['boite'][1])
    fiche['batiments'][b] = dict(fbx=chemins['KB_' + b], boite=[lo, hi], dimensions=[r3(h - l) for l, h in zip(lo, hi)], capacite=r['capacite'], triangles=r['triangles'], objets=r['objets'], maillages=r['maillages'],
        raccords={k: v for k, v in rep.items() if k.startswith(('R_Raccord', 'R_Pivot', 'R_Emprise'))}, reperes={k: v for k, v in rep.items() if not k.startswith(('R_Raccord', 'R_Pivot', 'R_Emprise'))},
        largeur_des_passages={k: min(r['orientations'][a]['passages'][k] for a in r['orientations']) for k in o['passages']},
        parcours=[dict(nom=p['nom'], sorte=p['sorte'], points=[sol(q) for q in p['points']], distance_axe_obstacle=pire[p['nom']]) for p in r['parcours']])
for n, noeuds in att.items():
    if n[3:] in BAT: continue
    m = [x for x in noeuds if x.get('triangles')]; lo = [min(x['min'][i] for x in m) for i in range(3)]; hi = [max(x['max'][i] for x in m) for i in range(3)]
    d = dict(fbx=chemins[n], boite=[[r3(v) for v in lo], [r3(v) for v in hi]], dimensions=[r3(h - l) for l, h in zip(lo, hi)], triangles=sum(x['triangles'] for x in m), raccords={x['nom']: [r3(v) for v in x['p']] + [x['cap']] for x in noeuds if x['nom'].startswith('R_')})
    if len(m) > 1: d['contenu'] = {k: sum(x['maillage'] == k for x in m) for k in sorted({x['maillage'] for x in m})}
    fiche['modules' if 'Composes' in chemins[n] else 'pieces'][n] = d
def ecrire(chemin, d):
    t = json.dumps(d, ensure_ascii=False, indent=1)
    t = re.sub(r'\[\s*([-\d.,\s]+?)\s*\]', lambda m: '[' + re.sub(r'\s+', ' ', m[1]) + ']', t)      # listes de nombres sur une ligne
    open(chemin, 'w', encoding='utf8', newline='\n').write(t + '\n')
ecrire(os.path.join(RAC, 'fiche.json'), fiche)
garde = ('capacite', 'ecart_places', 'marge_emprise', 'croisements', 'orientations', 'roulement', 'visibilite', 'reperes_deplaces', 'defauts')
ecrire(os.path.join(ICI, 'controle/rapport.json'), dict(pieces=R['pieces'], batiments={b: {k: R[b][k] for k in garde if k in R[b]} for b in BAT}, contre_epreuve=dict(defauts_detectes=len(epreuve['defauts']), extrait=epreuve['defauts'][:4]), unity=dict(total=unity[-1], ecarts=[l for l in unity if l.startswith('ECART')])))
print({b: fiche['batiments'][b]['dimensions'] for b in BAT}, len(fiche['pieces']), len(fiche['modules']), unity[-1])
