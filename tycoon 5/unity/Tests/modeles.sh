#!/bin/sh
# Construit tous les maillages dans le jeu web et dans la version C#, puis compare chaque sommet (tolérance 0,03 mm).
cd "$(dirname "$0")/.." || exit 1
export DOTNET_ROOT="$HOME/.dotnet"
JSC=/System/Library/Frameworks/JavaScriptCore.framework/Versions/Current/Helpers/jsc
W=../js; OUT=$(mktemp -d)
"$JSC" $W/config/site.js $W/core/track.js $W/view/kit.js $W/view/models.js $W/view/station.js Tests/modeles.js > "$OUT/web.txt" || exit 1
"$DOTNET_ROOT/dotnet" run -c Release --project Tests -- modeles "$OUT/unity.txt" || exit 1
python3 - "$OUT/web.txt" "$OUT/unity.txt" <<'P'
import sys
def load(p):
    d={}
    with open(p) as f:
        for h in f:
            h=h.split(); n=int(h[1]); d[h[0]]=(h[1:],[tuple(map(float,next(f).split())) for _ in range(n)])
    return d
a,b=load(sys.argv[1]),load(sys.argv[2]); bad=0; worst=0; total=0
for k in sorted(set(a)|set(b)):
    if k not in a or k not in b: print('absent :',k,'web' if k not in a else 'unity'); bad+=1; continue
    if a[k][0]!=b[k][0]: print('structure :',k,a[k][0][:4],b[k][0][:4]); bad+=1; continue
    e=max((abs(x-y) for p,q in zip(a[k][1],b[k][1]) for x,y in zip(p,q)),default=0); worst=max(worst,e); total+=len(a[k][1])
    if e>3e-5: print('écart :',k,e); bad+=1
print(f'{len(a)} maillages, {total} sommets, écart maximal {worst:.6f}, {bad} différence(s)'); sys.exit(bad>0)
P
