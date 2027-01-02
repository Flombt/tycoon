#!/bin/sh
# Contrôles sans navigateur ni installation, avec le moteur JavaScript de macOS.
#   sh tests/run.sh rules     règles du jeu (par défaut)
#   sh tests/run.sh sounds    mesure des sons
#   sh tests/run.sh debut     début de partie et arrivées, en chiffres
#   sh tests/run.sh economy   parties complètes, à 4 puis 0 frappes par seconde
cd "$(dirname "$0")/.." || exit 1
JSC=/System/Library/Frameworks/JavaScriptCore.framework/Versions/Current/Helpers/jsc
CORE="js/config/site.js js/core/base.js js/core/session.js"
case "${1:-rules}" in
  rules) exec "$JSC" $CORE tests/rules.js ;;
  sounds) exec "$JSC" js/config/site.js js/core/base.js js/audio/synth.js tests/sounds.js ;;
  debut) exec "$JSC" $CORE tests/debut.js ;;
  economy) "$JSC" $CORE tests/economy.js -- 4 && "$JSC" $CORE tests/economy.js -- 0 ;;
  *) echo "usage : sh tests/run.sh rules | sounds | debut | economy"; exit 2 ;;
esac
