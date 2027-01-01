"""Compile Snowlift's managed Windows sources and run focused Mono controls.

This is not a full Unity player build. Use a matching original player and editor.
"""
from pathlib import Path
import argparse
import os
import subprocess

p=argparse.ArgumentParser(description=__doc__)
p.add_argument('--project',required=True,type=Path)
p.add_argument('--managed',required=True,type=Path)
p.add_argument('--unity-data',required=True,type=Path)
p.add_argument('--compiler',required=True,type=Path)
p.add_argument('--out',required=True,type=Path)
a=p.parse_args()
project, managed, unity, compiler, out=(x.resolve() for x in (a.project,a.managed,a.unity_data,a.compiler,a.out))
if out.exists(): raise SystemExit('Choose a new results directory')
out.mkdir(parents=True)
root=project/'Assets/Snowlift'
runtime=sorted(f for f in root.rglob('*.cs') if f.relative_to(root).parts[0] not in ('Editor','Tests'))
refs=sorted(f for f in managed.glob('*.dll') if f.name not in ('Snowlift.dll','Assembly-CSharp.dll'))
nunit=unity/'Resources/PackageManager/BuiltInPackages/com.unity.ext.nunit/net40/unity-custom/nunit.framework.dll'


def compile(name,sources,references,exe=False):
    target=out/(name+('.exe' if exe else '.dll'))
    flags=['/nologo','/nostdlib+','/target:'+('exe' if exe else 'library'),'/langversion:9.0',
           '/define:UNITY_STANDALONE_WIN,UNITY_STANDALONE','/optimize+',f'/out:"{target}"']
    flags += [f'/reference:"{f}"' for f in references]
    flags += [f'"{f.resolve()}"' for f in sources]
    response=out/(name+'.rsp')
    response.write_text('\n'.join(flags),encoding='utf-8')
    with (out/(name+'.compile.log')).open('wb') as log:
        subprocess.run(['dotnet',str(compiler),'@'+str(response)],stdout=log,stderr=subprocess.STDOUT,check=True)
    return target


compile('Snowlift',runtime,refs)
tests=[root/'Tests/EditMode'/n for n in ('SimLayoutTests.cs','SimParkingContactTests.cs')]
harness=compile('CirculationChecks',runtime+tests+[Path(__file__).with_name('CirculationChecks.cs')],refs+[nunit],True)
env=os.environ.copy()
env['MONO_PATH']=os.pathsep.join(map(str,(managed,nunit.parent)))
with (out/'CirculationChecks.log').open('wb') as log:
    subprocess.run([str(unity/'MonoBleedingEdge/bin/mono.exe'),str(harness)],env=env,stdout=log,stderr=subprocess.STDOUT,check=True)
proof=(out/'CirculationChecks.log').read_text(encoding='utf-8',errors='replace')
checks=[line for line in proof.splitlines() if line.startswith('PASS ')]
if len(checks)!=10: raise SystemExit('Incomplete targeted checks')
print('\n'.join(checks))
print('Managed compilation and focused test run passed. Not a full Unity build.')
