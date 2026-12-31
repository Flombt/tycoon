"""Contrôles préalables optionnels, sans moteur ni écriture de profil."""
from pathlib import Path
import ast
import json
import re
import sys

from PIL import Image, ImageStat

ROOT = next(p for p in Path(__file__).resolve().parents if (p/'MEMOIRE.md').exists())


def vegetaux():
    # Lire les mots-clés du catalogue de massifs sans importer bpy.
    path = ROOT/'IDLE_GAME_FACTORY/atelier/gabarits.py'
    for stmt in ast.parse(path.read_text(encoding='utf-8-sig')).body:
        if isinstance(stmt, ast.Assign) and any(
                isinstance(t, ast.Name) and t.id=='VEGETAUX' for t in stmt.targets):
            if isinstance(stmt.value, ast.Call) and getattr(stmt.value.func, 'id', '') == 'dict':
                return {kv.arg for kv in stmt.value.keywords}
    raise ValueError('Catalogue de plantations à examiner')


def concept(data):
    a = data['ambiance']
    palette = vegetaux()
    erreurs = []
    for key in ('sol','ciel','chemin','bordure','route','eau','soleil','ombre','lisiere','bord'):
        v = a.get('monde', {}).get(key)
        if v is not None and not re.fullmatch(r'#[0-9A-Fa-f]{6}', str(v)):
            erreurs.append('monde.' + key)
    # Les clés des instances de décor et les clés du générateur de massifs diffèrent.
    for key in ('arbres','arbustes'):
        for item in a.get('couleurs', {}).get(key, []):
            if item not in palette:
                erreurs.append('couleurs.' + key + '.' + item)
    return erreurs


def image(im):
    sample = im.convert('RGB').resize((64,96))
    count = sum(r>230 and g<32 and b>230 for r,g,b in (sample.get_flattened_data() if hasattr(sample, "get_flattened_data") else sample.getdata()))
    return dict(magenta=count, a_revoir=count>60 or ImageStat.Stat(im.convert('L')).stddev[0] < 8)


def test():
    ok = {'ambiance':{'decor':{'arbre':['feuillu-rond']},
                      'monde':{'sol':'#99C96D'},'couleurs':{'arbres':['feuillu']}}}
    assert not concept(ok)
    ok['ambiance']['monde']['sol']='99C96D'
    ok['ambiance']['couleurs']['arbres'].append('feuillu-rond')
    assert concept(ok)==['monde.sol','couleurs.arbres.feuillu-rond']
    bad = Image.new('RGB',(64,96),'#ff00ff')
    bad.paste('#441133',(0,0,64,16))
    assert image(bad)['a_revoir'] and ImageStat.Stat(bad.convert('L')).stddev[0]>8
    good = Image.new('RGB',(64,96),'#fcccbc')
    good.paste('#227733',(0,0,64,65))
    assert not image(good)['a_revoir']
    print('Quatre témoins conformes')


if __name__ == '__main__':
    test()
    for arg in sys.argv[1:]:
        path = Path(arg)
        if path.suffix=='.json':
            result = concept(json.loads(path.read_text(encoding='utf-8-sig')))
            if result:
                sys.exit(', '.join(result))
            print(path.name, 'conforme')
        else:
            with Image.open(path) as im:
                print(path.name, image(im))
