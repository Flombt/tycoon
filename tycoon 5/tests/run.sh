#!/bin/sh
# Contrôles sans navigateur ni installation, avec le moteur JavaScript de macOS.
#   sh tests/run.sh rules     règles du jeu (par défaut)
#   sh tests/run.sh economy   parties complètes, plusieurs façons de jouer
#   sh tests/run.sh faces     faces confondues, qui scintilleraient à l'écran
#   sh tests/run.sh gestes    gestes de l'équipe : voisins différents, calme respecté
cd "$(dirname "$0")/.." || exit 1
JSC=/System/Library/Frameworks/JavaScriptCore.framework/Versions/Current/Helpers/jsc
CORE="js/config/site.js js/core/track.js js/core/store.js js/core/wallet.js js/core/session.js"
case "${1:-rules}" in
  rules|economy) exec "$JSC" $CORE "tests/${1:-rules}.js" ;;
  faces) exec "$JSC" js/config/site.js js/core/track.js js/view/kit.js js/view/models.js js/view/station.js tests/faces.js ;;
  gestes) exec "$JSC" $CORE js/view/kit.js js/view/models.js js/view/station.js js/view/world.js tests/gestes.js ;;
  *) echo "usage : sh tests/run.sh rules | economy | faces | gestes"; exit 2 ;;
esac
