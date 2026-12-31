"""Kit billetterie : planches de contrôle à partir des rendus. python planches.py RENDUS IMAGES_UNITY SORTIE   (Pillow requis)"""
import sys, os
from PIL import Image, ImageDraw, ImageFont
R, U, S = sys.argv[1:4]; os.makedirs(S, exist_ok=True)
N = (('entree_depart', 'Entree_Depart', 'Entrée de départ · 1 guichet · 5 places'), ('pavillon_couvert', 'Pavillon_Couvert', 'Pavillon couvert · 2 guichets · 16 places'), ('grande_entree', 'Grande_Entree', 'Grande entrée · 4 guichets · 44 places'))
police = next((ImageFont.truetype(p, 24) for p in ('C:/Windows/Fonts/segoeuib.ttf', '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf') if os.path.exists(p)), ImageFont.load_default())
ouvre = lambda d, n: Image.open(os.path.join(d, n + '.png')).convert('RGB')
def titre(im, t):
    d = ImageDraw.Draw(im); b = d.textbbox((0, 0), t, font=police); d.rounded_rectangle((14, 14, 34 + b[2], 30 + b[3]), 8, fill='#203854'); d.text((24, 20), t, font=police, fill='white'); return im
def colle(L, sens='h', e=6):
    w = sum(i.width for i in L) + e * (len(L) - 1) if sens == 'h' else max(i.width for i in L); h = max(i.height for i in L) if sens == 'h' else sum(i.height for i in L) + e * (len(L) - 1)
    c, p = Image.new('RGB', (w, h), 'white'), 0
    for i in L: c.paste(i, (p, 0) if sens == 'h' else (0, p)); p += (i.width if sens == 'h' else i.height) + e
    return c
def large(im, w): return im.resize((w, round(im.height * w / im.width)), Image.LANCZOS)
def sauve(im, n): im.save(os.path.join(S, n + '.jpg'), quality=86, optimize=True)
sauve(colle([titre(large(ouvre(R, 'jeu_' + a), 640), t) for a, _, t in N]), 'comparaison_portrait')
for a, _, t in N:
    sauve(titre(ouvre(R, 'zoom_' + a), t), 'jeu_' + a)
    vue = ouvre(R, 'dessus_' + a); im = Image.new('RGB', (vue.width, vue.height + 128), '#203854'); im.paste(vue, (0, 64)); d = ImageDraw.Draw(im); titre(im, t)
    pas, y = (vue.width - 20) // 4, vue.height + 96        # titre et légende hors de l'image : rien ne masque un trajet
    for i, (c, l) in enumerate((('#3A9BFF', 'arrivée et file'), ('#FFA733', 'caisse vers le parc'), ('#35E070', 'sortie du parc'), ('#FFFFFF', 'emprise réservée'))):
        x = 20 + i * pas; d.rectangle((x, y - 4, x + 26, y + 4), fill=c); d.text((x + 34, y), l, font=police.font_variant(size=21), fill='white', anchor='lm')
    sauve(im, 'dessus_' + a)
sauve(colle([colle([large(ouvre(R, f'tour_{a}_{g:03d}'), 490) for g in (0, 90, 180, 270)]) for a, _, _ in N], 'v'), 'quatre_orientations')
sauve(titre(ouvre(R, 'pieces'), '53 pièces sources, dont 8 reprises du kit restauration'), 'pieces')
sauve(colle([colle([titre(ouvre(R, 'essai_guichets'), 'Travées répétées, côtés, toits et auvents échangés'), titre(ouvre(R, 'essai_file_attraction'), 'File d’attraction')]), titre(large(ouvre(R, 'modules_composes'), 2006), 'Modules composés')], 'v'), 'essais_raccords')
sauve(colle([large(ouvre(R, f'zoom_{a}_aqua'), 640) for a, _, _ in N]), 'habillage_aquatique')
sauve(colle([titre(ouvre(U, 'unity_jeu_KB_' + b), 'Unity · ' + t.split(' · ')[0]) for _, b, t in N]), 'unity_portrait')
sauve(colle([large(ouvre(U, 'unity_tour_KB_' + b), 1960) for _, b, _ in N], 'v'), 'unity_quatre_orientations')
