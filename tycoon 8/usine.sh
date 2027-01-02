#!/bin/sh
# Lance la fabrique avec son Python : ./usine.sh etat, ./usine.sh produire "Le Jeu"…
cd "$(dirname "$0")/tools/IDLE_GAME_FACTORY" || exit 1
export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
if [ -z "$JAVA_HOME" ]; then
  for jdk in "$HOME"/Library/Caches/tycoon8-java/jdk-*/Contents/Home; do
    [ -x "$jdk/bin/javac" ] && export JAVA_HOME="$jdk"
  done
fi
exec "${USINE_PYTHON:-$HOME/Library/Caches/tycoon8-python/bin/python}" -B -m usine "$@"
