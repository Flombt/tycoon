"""Compose les vues livrées à partir des rendus. python planches.py RENDUS IMAGES_UNITY"""
import sys, os, json
from PIL import Image, ImageDraw, ImageFont
R, U = sys.argv[1:3]; RAC = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); D = os.path.join(RAC, 'Vues'); os.makedirs(D, exist_ok=True)
F = lambda t: ImageFont.truetype('arialbd.ttf', t)
BAT, HAB = ('kiosque', 'restaurant', 'halle'), ('refuge', 'aqua')
NOM = {'kiosque': 'Kiosque', 'restaurant': 'Restaurant', 'halle': 'Halle', 'refuge': 'refuge', 'aqua': 'parc aquatique'}
fiche = json.load(open(os.path.join(RAC, 'fiche.json'), encoding='utf8'))['assemblages']
im = lambda n: Image.open(os.path.join(R, n + '.png')).convert('RGB')
def etiquette(d, x, y, t, fond, f=F(17), ancre='mm'):
    b = d.textbbox((x, y), t, font=f, anchor=ancre); d.rounded_rectangle((b[0] - 7, b[1] - 5, b[2] + 7, b[3] + 5), 7, fill=fond); d.text((x, y), t, font=f, fill='white', anchor=ancre)
def garder(i, n): i.save(os.path.join(D, n + '.jpg'), quality=90, optimize=True, subsampling=0)
P = Image.new('RGB', (3000, 1800))
for j, h in enumerate(HAB):
    for i, b in enumerate(BAT):
        a = im(f'jeu_{b}_{h}'); garder(a, f'jeu_{b}_{h}'); d = ImageDraw.Draw(a)
        n = fiche[f'{b.title()}_{h.title()}']['assises']; etiquette(d, 24, 860, f'{NOM[b]} · {NOM[h]} · {n} places', '#203854', F(26), 'lm'); P.paste(a, (1000 * i, 900 * j))
garder(P.resize((2250, 1350), Image.LANCZOS), 'comparaison_six_batiments')
for b in BAT:
    for h in HAB:
        a = im(f'dessus_{b}_{h}'); d = ImageDraw.Draw(a); f = fiche[f'{b.title()}_{h.title()}']; k = 900 / 15.4
        px = lambda x, z: (450 + x * k, 540 - z * k); rep = f['reperes']
        for n, p in rep.items():
            x, y = px(p[0], p[2])
            if n.startswith('R_Entree') and (n.endswith('01') or f['files'] == 2): etiquette(d, x, y + 14, 'Entrée ' + n[-1], '#1F6FD6')
            elif n.startswith('R_Entree'): etiquette(d, x, y + 14, 'Entrée 2 réservée', '#6B7A72', F(14))
            elif n.startswith('R_Sortie'): etiquette(d, x, y + 14, 'Sortie', '#1E9E4A')
            elif n.startswith('R_Commande'): etiquette(d, x, y - 58, 'Commande ' + n[-1], '#203854', F(15))
            elif n.endswith('_Debut'): etiquette(d, x, y + 30, 'Début de file ' + n[8], '#203854', F(13))
        T = {}
        for s, v in f['sieges'].items(): T.setdefault(s[:3], []).append(px(v['pose'][0], v['pose'][2]))
        for t, q in T.items(): etiquette(d, sum(p[0] for p in q) / len(q), sum(p[1] for p in q) / len(q), t, '#5C3620', F(15))
        d.rounded_rectangle((8, 6, 892, 40), 8, fill='#203854'); d.text((20, 23), f"{NOM[b]} · {NOM[h]} · {f['assises']} places", font=F(17), fill='white', anchor='lm')
        x = 420
        for c, t in (('#4DA3FF', 'file'), ('#FFA63A', 'vers les tables'), ('#3EDC78', 'sortie'), ('#FFFFFF', 'emprise réservée')):
            d.line((x, 23, x + 24, 23), fill=c, width=6); d.text((x + 30, 23), t, font=F(14), fill='white', anchor='lm'); x += 48 + d.textlength(t, font=F(14))
        garder(a, f'dessus_{b}_{h}')
E_ = Image.new('RGB', (2000, 1240))
for i, (n, t) in enumerate((('repetition_refuge', 'Quatre travées, façades échangées, une verrière à la place du toit'), ('repetition_aqua', 'Même ossature, habillage aquatique'), ('noue_refuge', 'Deux rangs, chéneau dans la noue'), ('noue_aqua', 'Deux rangs, chéneau entre les toiles'))):
    a = im('essai_' + n); etiquette(ImageDraw.Draw(a), 20, 590, t, '#203854', F(20), 'lm'); E_.paste(a, (1000 * (i % 2), 620 * (i // 2)))
garder(E_, 'essais_raccords')
for n in ('pieces_batiment', 'pieces_terrasse_service'): garder(im(n), n)
N = [f'KR_{b.title()}_{h.title()}' for h in HAB for b in BAT]; I = [Image.open(os.path.join(U, n + '.png')).convert('RGB') for n in N]
q = Image.new('RGB', (I[0].width, sum(i.height for i in I))); y = 0
for i, n in zip(I, N): q.paste(i, (0, y)); etiquette(ImageDraw.Draw(q), 16, y + 24, 'Unity · ' + n + ' · 0, 90, 180 et 270 degrés', '#203854', F(20), 'lm'); y += i.height
garder(q.resize((1680, int(1680 * q.height / q.width)), Image.LANCZOS), 'unity_quatre_orientations')
