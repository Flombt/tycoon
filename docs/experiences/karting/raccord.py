"""Raccorder les acteurs au changement de session, même sans pas simulé."""
from pathlib import Path
import sys

kit = Path('../MOBILE_TYCOON_FRAMEWORK')
game = Path('../Futurs_jeux/karting')
park = Path('Packages/com.flo.mobile-tycoon/Park')


def installer(name, anchor, code):
    template=(kit/park/name).read_text('utf8')
    path=game/park/name
    assert template.count(anchor)==1
    patched=template.replace(anchor,code+anchor)
    assert path.read_text('utf8') in (template,patched)
    if 'verifier' not in sys.argv:
        assert not (game/'Builds/Revue/Tycoon.exe').exists(), 'Recompiler après mise à jour'
        path.write_text(patched,'utf8')
    assert path.read_text('utf8') == patched


installer('ParkCrowd.cs','        public void Capture(ParkSession game)',"""        // Deux sessions peuvent réutiliser les mêmes identifiants de visiteurs.
        public void Rebind(ParkSession game)
        {
            actors.Clear();
            Capture(game);
        }

""")
installer('ParkWorld.cs','            crowd.Draw(t, delta, reduced, lens);',
          '            if (entered) crowd.Rebind(game);\n')
