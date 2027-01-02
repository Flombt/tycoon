#!/bin/sh
# Contrôles sans navigateur ni installation, avec le moteur JavaScript de macOS.
#   sh tests/run.sh rules     règles du jeu (par défaut)
#   sh tests/run.sh page      sons, profils, cadrages, cadrans et textes de la page, sans écran
#   sh tests/run.sh economy   partie complète et règles d'équilibre
#   sh tests/run.sh cycle     trente minutes par niveau : arrivées, visites, navette, fermeture
#   sh tests/run.sh parking   attente des voitures : quatre tirages, tous les niveaux, sortie de masse
cd "$(dirname "$0")/.." || exit 1
JSC=/System/Library/Frameworks/JavaScriptCore.framework/Versions/Current/Helpers/jsc
CORE="js/core/geometry.js js/config/site.js js/core/wallet.js js/core/store.js js/core/session.js js/core/economy.js js/core/visitors.js js/core/traffic.js"
T=${1:-rules}; [ $# -gt 0 ] && shift
case "$T" in
  rules|economy|parking|cycle) exec "$JSC" $CORE tests/player.js "tests/$T.js" -- "$@" ;;
  page) exec "$JSC" $CORE js/view/gl.js js/view/models.js js/view/camera.js js/view/paysage.js js/view/world.js js/ui/icons.js js/ui/pages.js tests/faces.js tests/page.js ;;
  *) echo "usage : sh tests/run.sh rules | page | economy | parking | cycle"; exit 2 ;;
esac
