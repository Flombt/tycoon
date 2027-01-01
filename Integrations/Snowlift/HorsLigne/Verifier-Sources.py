"""Type-check the Windows, Android public and shared sources; run targeted Mono checks.
Not a Unity build or Android device test. Supply the matching Unity editor/player.
"""
from pathlib import Path
import argparse, os, subprocess, sys
sys.stdout.reconfigure(errors="replace")
p=argparse.ArgumentParser(description=__doc__)
for name in ('windows','android','framework','managed','unity-data','compiler','out'):
    p.add_argument('--'+name,required=True,type=Path)
a=p.parse_args()
windows,android,framework,managed,unity,compiler,out=(x.resolve() for x in (a.windows,a.android,a.framework,a.managed,a.unity_data,a.compiler,a.out))
if out.exists(): raise SystemExit('Choose a new results directory')
out.mkdir(parents=True)
base=sorted(f for f in managed.glob('*.dll') if f.name not in ('Snowlift.dll','Assembly-CSharp.dll'))
nunit=unity/'Resources/PackageManager/BuiltInPackages/com.unity.ext.nunit/net40/unity-custom/nunit.framework.dll'


def compile(folder,name,sources,refs,defines=(),exe=False):
    work=out/folder; work.mkdir(exist_ok=True)
    target=work/(name+('.exe' if exe else '.dll'))
    flags=['/nologo','/nostdlib+','/target:'+('exe' if exe else 'library'),'/langversion:9.0','/optimize+','/utf8output',f'/out:"{target}"']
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


def run(exe,count):
    env=os.environ.copy(); env['MONO_PATH']=os.pathsep.join(map(str,(managed,nunit.parent,exe.parent)))
    result=subprocess.run([str(unity/'MonoBleedingEdge/bin/mono.exe'),str(exe)],env=env,capture_output=True,text=True,encoding='utf-8',errors='replace')
    (exe.parent/(exe.stem+'.log')).write_text(result.stdout+result.stderr,encoding='utf-8')
    print('\n'.join(line for line in result.stdout.splitlines() if line.startswith(('PASS ', 'SPAWN_', 'PARK_'))),flush=True)
    if result.returncode: print(result.stderr,flush=True)
    result.check_returncode()
    if sum(s.startswith('PASS ') for s in result.stdout.splitlines()) != count: raise RuntimeError('Incomplete controls')


def runtime(project):
    r=project/'Assets/Snowlift'; return sorted(f for f in r.rglob('*.cs') if f.relative_to(r).parts[0] not in ('Editor','Tests'))

win_defs=('UNITY_STANDALONE_WIN','UNITY_STANDALONE')
compile('Windows','Snowlift',runtime(windows),base,win_defs)
root=windows/'Assets/Snowlift'
loop=Path(__file__).parent.parent/'Circulation'/'CirculationChecks.cs'
tests=[root/'Tests/EditMode'/n for n in ('SimLayoutTests.cs','SimParkingContactTests.cs')]
run(compile('Windows','CirculationChecks',runtime(windows)+tests+[loop],base+[nunit],win_defs,True),10)
notify=compile('Android','MobileTycoon.Notifications',list((android/'Assets/TycoonNotifications').glob('*.cs')),base,('UNITY_ANDROID',))
compile('Android','Snowlift',runtime(android),base+[notify],('UNITY_ANDROID','SNOWLIFT_PUBLIC'))
run(compile('Windows','PacingChecks',runtime(windows)+[Path(__file__).with_name('PacingChecks.cs')],base,win_defs,True),12)
run(compile('Android','PacingChecks',runtime(android)+[Path(__file__).with_name('PacingChecks.cs')],base+[notify],('UNITY_ANDROID','SNOWLIFT_PUBLIC'),True),12)
for folder,wallet in [('Windows',root/'Commerce/GuestWallet.cs'),('Android',android/'Assets/Snowlift/Commerce/GuestWallet.cs'),('Common',framework/'Core/GuestWallet.cs')]:
    run(compile(folder,'RewardChecks',[wallet,Path(__file__).with_name('RewardChecks.cs')],base,exe=True),13)
core=sorted(f for f in (framework/'Core').rglob('*.cs') if 'Notifications' not in f.relative_to(framework/'Core').parts)
notify=compile('Common','MobileTycoon.Notifications',list((framework/'Core/Notifications').glob('*.cs')),base,win_defs)
core_dll=compile('Common','MobileTycoon.Core',core,[f for f in base if not f.name.startswith('Unity')])
runtime_dll=compile('Common','MobileTycoon',list((framework/'Runtime').rglob('*.cs')),base,win_defs)
compile('Common','MobileTycoon.Park',list((framework/'Park').rglob('*.cs')),base+[notify,core_dll,runtime_dll],win_defs)
print('Managed compilation and focused controls OK. Not a complete Unity build.')
