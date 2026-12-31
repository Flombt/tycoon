"""Depuis IDLE_GAME_FACTORY, même contrat CLI que python -B -m usine.qa3d."""
from pathlib import Path
import subprocess
import sys
sys.path.insert(0,str(Path.cwd()))
from usine.qa3d import __main__ as qa

class Lanceur:
    STDOUT = subprocess.STDOUT
    @staticmethod
    def run(args, **kw):
        assert '--disable-autoexec' in args and args[0] == qa.modeles.blender()
        i = args.index('-P')
        return subprocess.run(args[:i] + ['-P',str(Path(__file__).with_name('optix.py').resolve())] + args[i:] + ['--cycles-device','OPTIX'], **kw)

qa.subprocess = Lanceur
sys.exit(qa.main())
