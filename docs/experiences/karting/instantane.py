"""Revue du lot sur un instantané, sans écriture sur la version produite."""
import os, sys, shutil, subprocess
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
sys.path.insert(0,str(Path.cwd()))
from usine.qa3d.__main__ import analyser, chemin, parametrer, examiner, Verrou, lire
from usine.qa3d import __main__ as qa
root=Path('../Futurs_jeux/karting').resolve()
f=root/'Fabrique'
snap=f/'lot-homologue'
if 'preparer' in sys.argv:
    with Verrou(f):
        for d in ['Fabrique/Blender','Fabrique/fiches','Assets/Jeu/Modeles']:
            shutil.copytree(root/d,snap/d)
        for k in ['concept','parking','carte']:
            shutil.copyfile(f/(k+'.json'),snap/'Fabrique'/(k+'.json'))
if 'optix' in sys.argv:
    class Render:
        STDOUT=subprocess.STDOUT
        @staticmethod
        def run(args,**kw):
            # Conserver échantillonnage et rebonds. Confier aussi le débruitage au GPU.
            pre="""import bpy
prefs=bpy.context.preferences.addons['cycles'].preferences
prefs.compute_device_type='OPTIX'
prefs.get_devices()
for gpu in prefs.devices:
    gpu.use=(gpu.type=='OPTIX')
def rendu(scene,*args):
    scene.cycles.device='GPU'
    scene.cycles.denoiser='OPTIX'
bpy.app.handlers.render_pre.append(rendu)
"""
            k=args.index('-P')
            return subprocess.run([*args[:k],'--python-expr',pre,*args[k:],'--cycles-device','OPTIX'],**kw)
    qa.subprocess=Render
def run(n):
    cfg=parametrer(snap,n)
    out=chemin(snap,cfg)
    if not out.exists(): analyser(snap,cfg,out)
    print(n,examiner(out,cfg)[0]['counts'],flush=True)
names=[x['id'] for x in lire(snap/'Fabrique/concept.json')['installations']]
priority=['sanitaires','tables','viaduc','soda']
names.sort(key=lambda x:priority.index(x) if x in priority else len(priority))
if 'integrer' in sys.argv:
    with Verrou(f):
        for n in names:
            cfg=parametrer(root,n)
            src=chemin(snap,cfg)
            examiner(src,cfg)
            dst=chemin(root,cfg)
            if not dst.exists(): shutil.copytree(src,dst)
            examiner(dst,cfg)
else:
    with Verrou(snap/'Fabrique'), ThreadPoolExecutor(2) as pool:
        list(pool.map(run,names))
