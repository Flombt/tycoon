#!/bin/sh
# Contrôles sans navigateur ni installation, avec le moteur JavaScript de macOS, sinon Node.
#   sh tests/run.sh rules     règles du jeu (par défaut)
#   sh tests/run.sh economy   parties complètes, sept façons de jouer
#   sh tests/run.sh prices    barème recalculé, écrit sur la sortie
cd "$(dirname "$0")/.." || exit 1
JSC=/System/Library/Frameworks/JavaScriptCore.framework/Versions/Current/Helpers/jsc
CORE="js/config/site.js js/core/geometry.js js/core/wallet.js js/core/store.js js/core/session.js js/core/economy.js"
VUE="js/view/gl.js js/view/kit.js js/view/gestes.js js/view/models.js js/view/camera.js"
T=${1:-rules}
case "$T" in
  rules) APPEL='TF.eprouver();' ;;
  economy) APPEL='TF.banc.jouer();' ;;
  prices) APPEL='TF.banc.prix();' ;;
  *) echo "usage : sh tests/run.sh rules | economy | prices"; exit 2 ;;
esac
[ "$T" = rules ] && CORE="$CORE $VUE"
[ "$T" = prices ] || CORE="$CORE js/config/prices.js"
TOTAL=$(mktemp); trap 'rm -f "$TOTAL"' EXIT
cat $CORE tests/economy.js tests/rules.js > "$TOTAL"; echo "$APPEL" >> "$TOTAL"
if [ -x "$JSC" ]; then "$JSC" "$TOTAL"; else node "$TOTAL"; fi
