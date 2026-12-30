"""Option de revue hors écran du lecteur Windows en cas de concurrence sur le bureau."""
import os
from pathlib import Path
import runpy
import subprocess
import sys
import tempfile

game=Path(__file__).resolve().parent
cache=game/'TestTemp'
cache.mkdir(exist_ok=True)
os.environ['TEMP']=os.environ['TMP']=tempfile.tempdir=str(cache)
sys.path.insert(0,str(game.parents[1]/'IDLE_GAME_FACTORY'))
from usine import unity

class Fond:
    def __getattr__(self, name):
        return getattr(subprocess,name)

    def Popen(self,args,*a,**kw):
        if '-park-review' in args and '-park-save' in args:
            if Path(args[0]).resolve() != (game/'Builds/Revue/Tycoon.exe').resolve():
                raise RuntimeError('Lecteur inattendu')
            args = [*args,'-batchmode']
        return subprocess.Popen(args,*a,**kw)

unity.subprocess=Fond()
if sys.argv[1:] == ['revue']:
    import jardin
    jardin.produire('revue')
elif sys.argv[1:] == ['minute']:
    sys.argv=['usine','comparer',str(game),'--jouer']
    runpy.run_module('usine',run_name='__main__')
else:
    sys.exit('Préciser revue ou minute')
