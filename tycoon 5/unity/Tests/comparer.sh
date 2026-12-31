#!/bin/sh
# Joue la même partie dans le jeu web et dans la version C#, puis compare l'état complet à chaque achat.
cd "$(dirname "$0")/.." || exit 1
export DOTNET_ROOT="$HOME/.dotnet"
JSC=/System/Library/Frameworks/JavaScriptCore.framework/Versions/Current/Helpers/jsc
W=../js; OUT=$(mktemp -d)
"$JSC" $W/config/site.js $W/core/track.js $W/core/store.js $W/core/wallet.js $W/core/session.js Tests/trace.js > "$OUT/web.txt" || exit 1
"$DOTNET_ROOT/dotnet" run -c Release --project Tests -- trace > "$OUT/unity.txt" || exit 1
if cmp -s "$OUT/web.txt" "$OUT/unity.txt"; then echo "Parties identiques : $(wc -l < "$OUT/web.txt" | tr -d ' ') relevés"
else echo "Écart, fichiers dans $OUT"; diff "$OUT/web.txt" "$OUT/unity.txt" | cut -c1-300 | head -8; exit 1; fi
"$JSC" $W/config/site.js $W/ui/icons.js Tests/nombres.js > "$OUT/web2.txt" && "$DOTNET_ROOT/dotnet" run -c Release --project Tests -- nombres > "$OUT/unity2.txt" || exit 1
diff "$OUT/web2.txt" "$OUT/unity2.txt" > /dev/null && echo "Nombres écrits à l'identique : $(wc -l < "$OUT/web2.txt" | tr -d ' ') valeurs" || { echo "Nombres différents"; diff "$OUT/web2.txt" "$OUT/unity2.txt"; exit 1; }
