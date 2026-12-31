"""Champs de lavande du Karting : deux parcelles en rangs, éditables dans lavande.blend.
blender -b --factory-startup --python-exit-code 3 --python lavande.py -- DOSSIER_KIT_PAYSAGE"""
from pathlib import Path
import sys
import bpy
ICI = Path(__file__).resolve().parent; JEU = ICI.parents[1]
sys.path.insert(0, str(Path(sys.argv[-1]) / 'Sources')); sys.dont_write_bytecode = True
from batir import exporter, maillage, mesures, palette
from formes import Forme


def champ(f, large, rangs, pas=1.15):
    """rangs taillés en coussin ; un rang sur trois plus clair, bouts irréguliers"""
    for k in range(rangs):
        y = (k - (rangs - 1) / 2) * pas; a = -large / 2 + f.r.uniform(0, .7); b = large / 2 - f.r.uniform(0, .7); n = max(3, round((b - a) / (1.6 if f.loin else .8))); prof = []
        for i in range(n + 1):
            x = a + (b - a) * i / n; e = .5 if i in (0, n) else f.r.uniform(.85, 1.15); dy = f.r.uniform(-.05, .05)
            prof.append([(x, y + dy - .44 * e, -.12), (x, y + dy - .40 * e, .24 * e), (x, y + dy, .52 * e), (x, y + dy + .40 * e, .24 * e), (x, y + dy + .44 * e, -.12)])
        for i in range(n):
            p, q = prof[i], prof[i + 1]; t = (0, 1, 0, 1, -1)[(i + k * 2) % 5]
            for j, (role, ton) in enumerate((('feuillage2', 1), ('couvre_sol', 2), ('couvre_sol', 3), ('feuillage2', 2))):
                f.face([p[j], q[j], q[j + 1], p[j + 1]], role, ton + (t if j in (1, 2) else 0))
        f.face(prof[0][::-1], 'couvre_sol', 1); f.face(prof[-1], 'couvre_sol', 1)


bpy.ops.wm.read_factory_settings(use_empty=True)
mat, _ = palette(); decalage = 0
for ident, large, rangs in (('lavande-champ', 13, 8), ('lavande-carre', 7.5, 6)):
    paire = []
    for loin in (False, True):
        f = Forme(41 + rangs, loin); champ(f, large, rangs); f.finir()
        o = bpy.data.objects.new(f'{ident}_LOD{int(loin)}', maillage(f'{ident}_LOD{int(loin)}', f, mat)); o.location = (decalage, -20 * loin, 0); bpy.context.scene.collection.objects.link(o); paire.append(o)
    paire[0]['strate'] = 'sol'; decalage += 18
    print(ident, mesures(paire[0].data, 'sol'), mesures(paire[1].data, 'sol')['triangles']); exporter(ident, paire, JEU / 'Assets/Jeu/Paysage/Locaux')
bpy.ops.wm.save_as_mainfile(filepath=str(ICI / 'lavande.blend'), compress=True)
