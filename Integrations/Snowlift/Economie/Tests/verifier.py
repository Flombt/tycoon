"""Type-check the Windows, Android public and shared sources; run targeted Mono checks.
Not a Unity build or Android device test. Supply the matching Unity editor/player.
"""
from pathlib import Path
import argparse, shutil, os, subprocess, sys
sys.stdout.reconfigure(errors="replace")
p=argparse.ArgumentParser(description=__doc__)
for name in ('windows','android','managed','unity-data','compiler','out'):
    p.add_argument('--'+name,required=True,type=Path)
p.add_argument('--minutes',type=int,default=5)
p.add_argument('--actives',type=int,default=60)
p.add_argument('--captures',action='store_true')
a=p.parse_args()
here=Path(__file__).resolve().parent
for platform,project in [('Windows',a.windows),('Android',a.android)]:
    subprocess.run([sys.executable,'-B',str(here.parent/'appliquer.py'),str(project),'--platform',platform,'--verify-installed'],check=True)
windows,android,managed,unity,compiler,out=(x.resolve() for x in (a.windows,a.android,a.managed,a.unity_data,a.compiler,a.out))
if out.exists() or any(p in out.parents for p in (windows,android,managed.parent.parent)): raise SystemExit('Choose a new results directory')
out.mkdir(parents=True)
base=sorted(f for f in managed.glob('*.dll') if f.name not in ('Snowlift.dll','Assembly-CSharp.dll'))
nunit=unity/'Resources/PackageManager/BuiltInPackages/com.unity.ext.nunit/net40/unity-custom/nunit.framework.dll'


def compile(folder,name,sources,refs,defines=(),exe=False):
    work=out/folder; work.mkdir(exist_ok=True)
    target=work/(name+('.exe' if exe else '.dll'))
    flags=['/nologo','/nostdlib+','/target:'+('exe' if exe else 'library'),'/langversion:9.0','/deterministic+','/optimize+','/utf8output',f'/out:"{target}"']
    if defines: flags.append('/define:'+','.join(defines))
    flags.extend(f'/reference:"{f}"' for f in refs)
    flags.extend(f'"{f.resolve()}"' for f in sources)
    response=work/(name+'.rsp'); response.write_text('\n'.join(flags),encoding='utf-8')
    result=subprocess.run(['dotnet',str(compiler),'@'+str(response)],capture_output=True,text=True,encoding='utf-8',errors='replace')
    (work/(name+'.compile.log')).write_text(result.stdout+result.stderr,encoding='utf-8')
    if result.returncode:
        print(result.stdout+result.stderr); result.check_returncode()
    print('PASS compile '+folder+'/'+name,flush=True)
    return target


def run(exe,args):
    env=os.environ.copy(); env['MONO_PATH']=os.pathsep.join(map(str,(managed,nunit.parent,exe.parent)))
    result=subprocess.run([str(unity/'MonoBleedingEdge/bin/mono.exe'),str(exe),*map(str,args)],env=env,capture_output=True,text=True,encoding='utf-8',errors='replace')
    (exe.parent/(exe.stem+'.log')).write_text(result.stdout+result.stderr,encoding='utf-8')
    print(result.stdout.splitlines()[0] if result.stdout else exe.stem,flush=True)
    if result.returncode: print(result.stderr,flush=True)
    result.check_returncode()


def runtime(project):
    r=project/'Assets/Snowlift'; return sorted(f for f in r.rglob('*.cs') if f.relative_to(r).parts[0] not in ('Editor','Tests'))

win_defs=('UNITY_STANDALONE_WIN','UNITY_STANDALONE')
compile('Windows','Snowlift',runtime(windows),base,win_defs)
notify=compile('Android','MobileTycoon.Notifications',list((android/'Assets/TycoonNotifications').glob('*.cs')),base,('UNITY_ANDROID',))
compile('Android','Snowlift',runtime(android),base+[notify],('UNITY_ANDROID','SNOWLIFT_PUBLIC'))
for name in ('Chairs','Fiches','Transactions','Profils'):
    exe=compile('Windows',name,runtime(windows)+[here/(name+'.cs')],base,win_defs,True)
    run(exe,[a.minutes,out/'Mesures','all',a.actives] if name=='Profils' else [])

if a.captures:
    # Only the separate test player includes the coroutine and synthetic station.
    entry=windows/'Assets/Snowlift/StationEntrance.cs'
    source=entry.read_text(encoding='utf-8-sig')
    marker='clockOrigin=Time.frameCount+1;'
    if source.count(marker)!=1: raise SystemExit('Missing or ambiguous entry point')
    staged=out/'StationEntrance.cs'
    staged.write_text(source.replace(marker,marker+' StartCoroutine(AlpineShots());'),encoding='utf-8')
    files=runtime(windows)
    files[files.index(entry)]=staged
    dll=compile('Recette','Snowlift',files+[here/'Captures.cs'],base,win_defs)
    player=out/'Lecteur'
    shutil.copytree(managed.parent.parent,player)
    shutil.copyfile(dll,player/managed.parent.name/'Managed/Snowlift.dll')
