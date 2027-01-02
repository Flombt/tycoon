"""Ambiances : rôles de couleurs communs à tous les gabarits, retouches de palette et lumière du monde.
Un concept peut partir d'une ambiance et en changer des clés avec ambiance.couleurs."""
BASE = dict(a='corail', b='turquoise', c='jaune', nuit='nuit', bo='clair', bm='bois', bs='sombre', toit='corail2', toitj='corail', sol='planches', pave='creme',
            herbe='herbe', paille='panneau2', paille2='ocre', tapis='tapis', tapis2='tapis2', piste='gravier', totem='etoile', embleme='etoile', arbres=['feuillu'], arbustes=['buisson'],
            monde=dict(sol='8CC152', bord='79B046', chemin='EBD3A0', bordure='C9BDA3', route='5C6672', eau='2EC4D6', ciel='CFE8F2', soleil='FFF0D6', ombre='7F93B8', lisiere='6FA844'))
THEMES = dict(
    lagon=dict(embleme='vague', a='corail', b='turquoise', c='jaune', toit='teal', toitj='turquoise', pave='creme', totem='vague', arbres=['palmier'], arbustes=['fougere', 'hibiscus'],
               monde=dict(sol='EBD09A', bord='DDBE82', chemin='FBF0D8', bordure='D9BE8E', route='5C6672', eau='2EC4D6', ciel='BFE6EE', soleil='FFF1D2', ombre='88A2C4', lisiere='8CC152')),
    foret=dict(embleme='feuille', a='orange', b='teal', c='jaune', toit='sapin', toitj='sapin2', pave='gravier', totem='etoile', arbres=['feuillu', 'sapin'], arbustes=['fougere', 'buisson'],
               monde=dict(sol='7DB450', bord='639B45', chemin='E3CDA2', bordure='B69B6C', route='59636E', eau='2EB8C8', ciel='CDE6E2', soleil='FFEFCF', ombre='7690A8', lisiere='519542')),
    ferme=dict(embleme='epi', a='rouge', b='bleu', c='or_', toit='rouge', toitj='corail2', pave='gravier', totem='etoile', arbres=['feuillu'], arbustes=['buisson', 'herbes'],
               monde=dict(sol='9CCB5A', bord='82B548', chemin='EAD2A0', bordure='BF9F68', route='5C6672', eau='3FB6D8', ciel='D3EAF4', soleil='FFF0CC', ombre='8398B4', lisiere='79B046')),
    desert=dict(embleme='soleil', a='framboise', b='turquoise', c='or_', toit='ocre4', toitj='ocre2', pave='calcaire3', totem='etoile', arbres=['palmier', 'cactus'], arbustes=['herbes', 'buisson'],
                monde=dict(sol='EBC284', bord='D9A965', chemin='F8E5BE', bordure='C99A5A', route='655F63', eau='2EC4B6', ciel='F6E3C5', soleil='FFE9C0', ombre='A39ABF', lisiere='DDB26E')),
    fete=dict(embleme='etoile', a='framboise', b='violet', c='citron', toit='violet', toitj='rose', pave='creme', totem='etoile', arbres=['feuillu'], arbustes=['hibiscus', 'buisson'],
              monde=dict(sol='8FCB72', bord='74B45C', chemin='F6DCCB', bordure='D3A590', route='565C74', eau='4FC3E8', ciel='D9DDF6', soleil='FFEEDC', ombre='8A8CC4', lisiere='74AE50')),
    neige=dict(embleme='flocon', a='corail', b='bleu', c='jaune', toit='sombre', toitj='bois', pave='calcaire3', totem='etoile', arbres=['sapin'], arbustes=['buisson'], herbe='neige',
               monde=dict(sol='E9F1F7', bord='CBDCE8', chemin='D9C6A4', bordure='B7A27E', route='5A6675', eau='69C5DE', ciel='D4E6F3', soleil='FFF3E2', ombre='8FA9CF', lisiere='DCE8F0')))


def _rgb(valeur):
    """RRGGBB sans dièse pour le noyau Blender, y compris les triplets Unity de 0 à 1."""
    if isinstance(valeur, str):
        return valeur.removeprefix('#').upper()
    return '%02X%02X%02X' % tuple(round(255 * v) for v in valeur[:3])


OFFICES = ('chalet', 'mas', 'grange', 'paillote', 'adobe', 'pavillon', 'capsule')
FRISES = ('damier', 'rayures', 'dents', 'losanges', 'unie')


def retouches(ambiance):
    propres = {nom: _rgb(v) for nom, v in ambiance.get('palette_retouches', {}).items()}
    return {**propres, **nuances(ambiance, propres)}


def nuances(ambiance, propres):
    """chaque rôle reçoit un ton clair et un ton foncé : bardeaux, lames et volumes ne sont plus d'une seule couleur unie"""
    if __package__: from .noyau.palette import COUL, ROLES_NUANCES      # l'usine lit l'atelier comme un paquet, Blender comme un dossier
    else: from noyau.palette import COUL, ROLES_NUANCES
    c = couleurs(ambiance); teintes = {**COUL, **propres}; sortie = {}
    for role in ROLES_NUANCES:
        if c[role] not in teintes: continue      # le concept est refusé ailleurs, avec son explication
        rgb = [int(teintes[c[role]][i:i + 2], 16) for i in (0, 2, 4)]
        sortie[role + '_c'] = '%02X%02X%02X' % tuple(round(v + (255 - v) * (.35 if role == 'pave' else .20)) for v in rgb)
        sortie[role + '_f'] = '%02X%02X%02X' % tuple(round(v * (.90 if role == 'pave' else .82)) for v in rgb)
    return sortie


# seule liste des plantes : l'atelier, la finition et la revue 3D la lisent ici
PLANTES = ('palmier', 'cactus', 'feuillu', 'sapin', 'buisson', 'herbes', 'fougere')
FAMILLES = dict(boutique='kiosque')      # gabarits qui donnent la même silhouette
TOTEMS = ('cornet', 'burger', 'tasse', 'verre', 'sac', 'bouee', 'vague', 'etoile', 'gaufre', 'jus')


def totem(i):
    """Enseigne d'un kiosque ou d'une boutique, commune au concept et à la modélisation."""
    return i.get('totem', 'sac' if i['role'] == 'shop' else 'cornet' if i['role'] == 'food' else 'tasse')


def teinte(concept, i):
    """rang d'un bâtiment parmi ceux de même silhouette : deux kiosques voisins ne portent pas les mêmes couleurs"""
    if 'teinte' in i: return int(i['teinte']) % 3
    forme = lambda q: FAMILLES.get(q.get('decor3d'), q.get('decor3d'))
    return [q['id'] for q in concept['installations'] if forme(q) == forme(i)].index(i['id']) % 3


def nuancer(c, rang):
    """les trois couleurs vives du thème, tournées d'un cran par rang"""
    v = (c['a'], c['b'], c['c']); return {**c, 'a': v[rang % 3], 'b': v[(rang + 1) % 3], 'c': v[(rang + 2) % 3]}


def couleurs(ambiance):
    c = {**BASE, **THEMES.get(ambiance.get('palette'), {})}
    roles = ambiance.get('couleurs', {})
    monde = {**BASE['monde'], **c['monde'], **ambiance.get('monde', {})}
    # Le témoin orbital accepte un simple drapeau. Le shader demande la teinte des joints.
    if monde.get('dalle') is True:
        monde['dalle'] = monde['bordure']
    if not monde.get('dalle'):
        monde.pop('dalle', None)
    c.update(roles)
    # Une extension du jeu peut ajouter ses propres données au monde.
    c['monde'] = {k: _rgb(v) if k in BASE['monde'] or k == 'dalle' else v for k, v in monde.items()}
    return c


def decor(ambiance):
    """Même sélection pour le semis, le catalogue Blender et la lisière dans Unity."""
    c = couleurs(ambiance)
    # Les espèces de verdure des bâtiments et les identifiants FBX du catalogue
    # peuvent différer. Un décor explicite du projet conserve ses propres noms.
    objets = {'cactus': 'cactus-simple'}
    arbres = [objets.get(nom, nom) for nom in c['arbres']]
    familles = dict(arbre=arbres, arbuste=c['arbustes'], rocher=['rocher'],
                    fleur=['massif'], banc=['banc'], lampe=['lampadaire'],
                    poubelle=['poubelle'], objet=['jardiniere'])
    familles.update(ambiance.get('decor', {}))
    familles.setdefault('lisiere', familles['arbre'])
    propres = [m for q in ambiance.get('quartiers') or [] for L in q.values() for m in L]
    if propres: familles['quartiers'] = list(dict.fromkeys(propres))      # au catalogue, sans se mêler au semis général
    return {k: list(modeles) for k, modeles in familles.items()}
