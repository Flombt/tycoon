#!/bin/sh
# Contrôles sans navigateur ni installation, avec le moteur JavaScript de macOS, sinon Node.
#   sh tests/run.sh rules                      règles du jeu (par défaut)
#   sh tests/run.sh economy [profil] [heures]  partie complète d'un profil (tous : sh tests/all-profiles.sh)
#   sh tests/run.sh prices                     barème recalculé, écrit sur la sortie
#   sh tests/run.sh old-saves                  parties écrites avant les mises à jour des 30, 31 décembre 2026 et 1er janvier 2027
#   sh tests/run.sh view                       cadrage, cadrans, décor, panneaux et passants, sans écran (40 s)
cd "$(dirname "$0")/.." || exit 1
JSC=/System/Library/Frameworks/JavaScriptCore.framework/Versions/Current/Helpers/jsc
CORE="js/config/site.js ${PRIX:-js/config/prices.js} js/core/layout.js js/core/wallet.js js/core/store.js js/core/session.js"
T=${1:-rules}; [ $# -gt 0 ] && shift
[ "$T" = view ] && CORE="$CORE js/view/gl.js js/view/camera.js js/view/kit.js js/view/models.js js/view/world.js js/view/overlay.js"
case "$T" in rules|economy|prices|old-saves|view) ;; *) echo "usage : sh tests/run.sh rules | economy | prices | old-saves | view"; exit 2 ;; esac
if [ -x "$JSC" ]; then exec "$JSC" $CORE "tests/$T.js" -- "$@"; fi
TMP=$(mktemp); { echo 'globalThis.print=console.log;globalThis.readFile=f=>require("fs").readFileSync(f,"utf8");'; cat $CORE "tests/$T.js"; } > "$TMP"; node "$TMP" "$@"; R=$?; rm -f "$TMP"; exit $R
