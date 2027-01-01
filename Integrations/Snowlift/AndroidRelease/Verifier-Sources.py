"""Read-only fallback type check and managed regression for the candidate (not a Unity build)."""
from pathlib import Path
import argparse, os, subprocess, sys
sys.stdout.reconfigure(errors="replace")
p=argparse.ArgumentParser(description=__doc__)
p.add_argument("--project",required=True,type=Path)
p.add_argument("--original-managed",required=True,type=Path)
p.add_argument("--unity-data",required=True,type=Path)
p.add_argument("--compiler",required=True,type=Path,help="Local Roslyn csc.dll")
p.add_argument("--out",required=True,type=Path)
a=p.parse_args()
project,player,unity,compiler,out=(x.resolve() for x in (a.project,a.original_managed,a.unity_data,a.compiler,a.out))
out.mkdir(parents=True,exist_ok=True)
run=out/"Run"; run.mkdir(exist_ok=True)
harness=Path(__file__).resolve().parent/"Controles"
base=[f.resolve() for f in player.glob("*.dll") if f.name not in ("Snowlift.dll","Assembly-CSharp.dll")]

def compile(name,sources,refs,defines=(),executable=False):
    target=(run if executable else out)/(name+(".exe" if executable else ".dll"))
    response=out/(name+".rsp")
    flags=["/nologo","/nostdlib+","/target:"+("exe" if executable else "library"),"/langversion:9.0","/warn:4",
           "/out:\""+str(target)+"\""]
    if defines: flags.append("/define:"+",".join(defines))
    flags += ["/reference:\""+str(f)+"\"" for f in refs]
    flags += ["\""+str(f.resolve())+"\"" for f in sources]
    response.write_text("\n".join(flags),encoding="utf-8")
    print("Compiling",name,len(sources),"source files",flush=True)
    result=subprocess.run(["dotnet",str(compiler),"@"+str(response)],capture_output=True,text=True,encoding="utf-8",errors="replace")
    (out/(name+".log")).write_text(result.stdout+result.stderr,encoding="utf-8")
    if result.returncode:
        print(result.stdout+result.stderr)
        result.check_returncode()
    return target

notify=compile("MobileTycoon.Notifications",list((project/"Assets/TycoonNotifications").glob("*.cs")),base,["UNITY_ANDROID"])
runtime=[f for f in (project/"Assets/Snowlift").rglob("*.cs") if f.relative_to(project/"Assets/Snowlift").parts[0] not in ("Editor","Tests")]
game=compile("Snowlift",runtime,base+[notify],["UNITY_ANDROID","SNOWLIFT_PUBLIC"])
editor=list((unity/"Managed").glob("UnityEditor*.dll"))+list((unity/"Managed/UnityEditor").glob("*.dll"))
compile("Snowlift.Editor",[project/"Assets/Snowlift/Editor"/n for n in ("ValleyBuild.cs","AndroidRelease.cs","SnowliftBranding.cs")],base+editor+[game,notify],["UNITY_EDITOR","UNITY_ANDROID"])
print("PASS: production C# and build editor API type check")
refs=[player/f for f in ("mscorlib.dll","netstandard.dll","System.dll")]
mobile=compile("MobileChecks",[harness/"MobileChecks.cs"],refs+[game],executable=True)
reg=compile("GameRegression",[harness/"GameRegression.cs"],refs+[player/"Snowlift.dll"],executable=True)
mono=unity/"MonoBleedingEdge/bin/mono.exe"
def run_exe(exe,paths):
    env=os.environ.copy(); env["MONO_PATH"]=os.pathsep.join(map(str,paths))
    return subprocess.check_output([str(mono),str(exe)],env=env,text=True,encoding="utf-8")
first=run_exe(mobile,[out,player]); print(first.strip()); (out/"MobileChecks.txt").write_text(first,encoding="utf-8")
original=run_exe(reg,[player]); candidate=run_exe(reg,[out,player])
(out/"Gameplay-Original.txt").write_text(original,encoding="utf-8")
(out/"Gameplay-Android.txt").write_text(candidate,encoding="utf-8")
if original!=candidate: raise RuntimeError("Managed regression differs; do not claim identical gameplay.")
print("PASS: 9000 ticks and offline return comparison byte-identical")
print("No Unity player, Android app bundle, device rendering or restore was tested.")

