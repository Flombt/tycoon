#!/bin/sh
# Compare le C# au jeu web d'origine : prix, tracé, nombres, parties simulées et sons, avec les mêmes tirages.
cd "$(dirname "$0")" || exit 1
WEB=../../js; OUT=${1:-../Logs/compare}; mkdir -p "$OUT"
JSC=/System/Library/Frameworks/JavaScriptCore.framework/Versions/Current/Helpers/jsc
export DOTNET_ROOT="$HOME/.dotnet" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
CORE="$WEB/config/site.js $WEB/core/base.js $WEB/core/session.js"
"$DOTNET_ROOT/dotnet" build -v q -c Release >"$OUT/build.txt" 2>&1 || { cat "$OUT/build.txt"; exit 1; }
RUN="$DOTNET_ROOT/dotnet ../obj/Tests/bin/net10.0/Tests.dll"; [ -f ../obj/Tests/bin/net10.0/Tests.dll ] || RUN="$DOTNET_ROOT/dotnet ../obj/Tests/bin/Tests.dll"
"$JSC" $CORE $WEB/audio/synth.js compare.js -- costs >"$OUT/costs.web"; $RUN costs >"$OUT/costs.cs"
"$JSC" $CORE $WEB/audio/synth.js compare.js -- samples >"$OUT/samples.web"; $RUN samples "$OUT/samples.cs"
sed 's/^print(kps/finish(s); &/' ../../tests/economy.js >"$OUT/economy.js"
for k in 4 0; do "$JSC" $CORE seed.js "$OUT/economy.js" -- $k; done | awk '/^état/{e=$0;next}{print}/^attente/{print e}' >"$OUT/economy.web"; $RUN economy 99 >"$OUT/economy.cs"
python3 - "$OUT" <<'P'
import sys
o=sys.argv[1]; bad=0
def lines(n): return open(f'{o}/{n}',encoding='utf8').read().rstrip('\n').split('\n')
def num(t):
    try: return float(t)
    except ValueError: return None
for name,tol in (('costs',1e-12),('economy',0)):
    a,b=lines(name+'.web'),lines(name+'.cs'); diff=[]
    if len(a)!=len(b): diff.append(('longueur',len(a),len(b)))
    for x,y in zip(a,b):
        if x!=y:
            X,Y=x.split(),y.split()
            if len(X)!=len(Y) or any(p!=q and (num(p) is None or num(q) is None or abs(num(p)-num(q))>tol*max(1,abs(num(p)))) for p,q in zip(X,Y)): diff.append((x,y))
    print(f'{name} : {len(a)} lignes, {len(diff)} écart(s)'); bad+=len(diff)
    for d in diff[:8]: print('  ',*d,sep='  |  ')
a,b=lines('samples.web'),lines('samples.cs'); worst=0; n=0; names=0
if len(a)!=len(b): print('samples : longueurs',len(a),len(b)); bad+=1
for x,y in zip(a,b):
    if x[0]=='#': names+=1; bad+=x!=y; continue
    n+=1; worst=max(worst,abs(int(x)-int(y)))
print(f'sons : {names} sons, {n} échantillons, plus grand écart {worst} millionième(s)'); bad+=worst>5
sys.exit(bool(bad))
P
