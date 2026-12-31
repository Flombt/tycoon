#!/bin/sh
# Contrôles sans navigateur ni installation, avec le moteur JavaScript de macOS.
#   sh tests/run.sh rules [groupe]   règles du jeu (par défaut)
#   sh tests/run.sh economy          parties complètes, plusieurs façons de jouer
#   sh tests/run.sh prices           barème recalculé, écrit sur la sortie
cd "$(dirname "$0")/.." || exit 1
JSC=/System/Library/Frameworks/JavaScriptCore.framework/Versions/Current/Helpers/jsc
T=${1:-rules}; [ $# -gt 0 ] && shift
case "$T" in
  rules) exec "$JSC" tests/rules.js -- "$@" ;;
  economy) exec "$JSC" tests/economy.js -- juger "$@" ;;
  prices) exec "$JSC" tests/economy.js -- tarifer "$@" ;;
  *) echo "usage : sh tests/run.sh rules | economy | prices"; exit 2 ;;
esac
