"""Témoin autonome de la différence Pillow / palette Blender du kit."""
import ast
from pathlib import Path
import re
from PIL import Image

factory = Path(__file__).resolve().parents[4] / 'IDLE_GAME_FACTORY'
source, = list(factory.rglob('atelier/noyau/vf.py'))
lin, = (n for n in ast.parse(source.read_text('utf8')).body
        if isinstance(n, ast.FunctionDef) and n.name == 'lin')
env = {}
exec(compile(ast.Module(body=[lin], type_ignores=[]), '<lin>', 'exec'), env)
shader = env['lin']


def rgb(c, pour_image):
    if not isinstance(c, str) or not re.fullmatch('#?[a-fA-F0-9]{6}', c):
        raise ValueError('Couleur RVB à six chiffres attendue')
    return ('#' if pour_image else '') + c.lstrip('#')


def pixel(c):
    return Image.new('RGB', (1, 1), c).getpixel((0, 0))


def rejette(f, c):
    try:
        f(c)
    except ValueError:
        return
    raise AssertionError((f, c))


if __name__ == '__main__':
    rejette(shader, '#888888')
    rejette(pixel, '888888')
    for s in ('888888', '#888888', 'Ae48c4', '#Ae48c4'):
        assert pixel(rgb(s, True)) == tuple(bytes.fromhex(s.lstrip('#')))
        assert shader(rgb(s, False)) == shader(s.lstrip('#'))
    for c in (True, False, 'f00', '##888888', None):
        rejette(lambda x: rgb(x, True), c)
    print("Deux incompatibilités reproduites, quatre entrées normalisées, cinq entrées refusées.")
