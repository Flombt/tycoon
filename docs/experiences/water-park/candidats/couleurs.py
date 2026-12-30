"""Contrat de bord pour la couleur de sol du prévisualiseur et de Blender."""
from pathlib import Path
import re
import sys


def hex6(value):
    if not isinstance(value, str) or not re.fullmatch(r'#[0-9a-fA-F]{6}|[0-9a-fA-F]{6}', value):
        raise ValueError(value)
    return value.removeprefix('#').upper()


if __name__ == '__main__':
    if 'bpy' in sys.modules:
        sys.path.insert(0, str(Path(__file__).resolve().parents[4] / 'IDLE_GAME_FACTORY/atelier/noyau'))
        from vf import lin
        convert = lambda value: lin(hex6(value))
        assert convert('#edb899') == lin('EDB899')
    else:
        from PIL import Image
        convert = lambda value: Image.new('RGB', (1, 1), '#' + hex6(value)).getpixel((0, 0))
        assert convert('EDB899') == (237,184,153)
    assert convert('EDB899') == convert('#EDB899')
    for bad in ['##EDB899','0xEDB899','EDB89','EDB899FF','magenta',None]:
        try:
            convert(bad)
        except ValueError:
            continue
        raise AssertionError(bad)
    print('Couleurs OK', convert('#EDB899'))
