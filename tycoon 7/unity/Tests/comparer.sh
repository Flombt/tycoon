#!/bin/sh
# Compare la version Unity au jeu web, sans lancer Unity : maillages octet par octet, images composées, puis pages de la fiche.
#   sh Tests/comparer.sh          (.NET 10 dans ~/.dotnet et le moteur JavaScript de macOS)
cd "$(dirname "$0")/../.." || exit 1
export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"; JSC=/System/Library/Frameworks/JavaScriptCore.framework/Versions/Current/Helpers/jsc; TMP=$(mktemp -d); R=0
JEU="js/config/site.js js/config/prices.js js/core/layout.js js/core/wallet.js js/core/store.js js/core/session.js js/view/gl.js js/view/camera.js js/view/kit.js js/view/models.js js/view/world.js js/view/overlay.js"
"$DOTNET_ROOT/dotnet" build unity/Tests -c Release -v q --nologo || exit 1
"$JSC" $JEU unity/Tests/empreintes.js > "$TMP/m-web"; "$DOTNET_ROOT/dotnet" unity/Tests/bin/Release/net10.0/Tests.dll models > "$TMP/m-unity"
"$JSC" $JEU unity/Tests/ville.js > "$TMP/v-web"; "$DOTNET_ROOT/dotnet" unity/Tests/bin/Release/net10.0/Tests.dll world > "$TMP/v-unity"
cmp "$TMP/m-web" "$TMP/m-unity" && echo "OK : $(wc -l < "$TMP/m-web" | tr -d ' ') maillages identiques" || R=1
cmp "$TMP/v-web" "$TMP/v-unity" && echo "OK : $(grep -c '^#' "$TMP/v-web") images composées identiques, cadrages et cadrans compris" || R=1
# js/main.js attend un navigateur : on lui donne de quoi se charger, sans le démarrer
{ echo 'globalThis.localStorage={setItem(){},getItem(){return null},removeItem(){}};globalThis.document={getElementById(){return null}};globalThis.setTimeout=()=>{};'; sed 's/function demarrer()/T.Jeu = Jeu; function demarrer()/' js/main.js; } > "$TMP/main.js"
"$JSC" $JEU js/ui/icons.js js/ui/hud.js "$TMP/main.js" unity/Tests/pages.js > "$TMP/p-web"; "$DOTNET_ROOT/dotnet" unity/Tests/bin/Release/net10.0/Tests.dll pages > "$TMP/p-unity"
cmp "$TMP/p-web" "$TMP/p-unity" && echo "OK : $(wc -l < "$TMP/p-web" | tr -d ' ') pages et textes identiques" || R=1
rm -rf "$TMP"; exit $R
