"""Diagnostic sur des copies avant la revue illustrée complète."""
import sys, subprocess, shutil, tempfile, json
from pathlib import Path
sys.path.insert(0,str(Path.cwd()))
from usine import modeles
from usine.qa3d.dossier import parametrer, lire
root=Path('../Futurs_jeux/karting').resolve()
for name in sys.argv[1:]:
    cfg=parametrer(root,name)
    out=Path(tempfile.mkdtemp(dir=root/'Fabrique',prefix='essai-'+name))
    (out/'entree.json').write_text(json.dumps(cfg))
    c=out/'copie.blend'
    shutil.copyfile(root/'Fabrique/Blender'/f'{name}.blend',c)
    subprocess.run([modeles.blender(),'-b','--factory-startup','--disable-autoexec',str(c),'--python-exit-code','1','-P','usine/qa3d/analyser.py','--',str(out),'--mesures'],check=True,stdout=subprocess.DEVNULL)
    print(name,out.name,flush=True)
    for r in lire(out/'mesures.json')['issues']:
        if r['code']!='G_SEAM':
            print(r['level'],r['code'],r['object'],r['measure'],r['position'],flush=True)
