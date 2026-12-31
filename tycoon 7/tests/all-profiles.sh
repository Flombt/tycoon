#!/bin/sh
# Les cinq façons de jouer, en parallèle.
D=$(mktemp -d); cd "$(dirname "$0")" || exit 1
for p in actif econome tranquille obstine hasard; do sh run.sh economy $p "${1:-6}" > "$D/$p" 2>&1 & done; wait
cat "$D"/*; ! grep -q "REVOIR\|Exception" "$D"/*; R=$?; rm -rf "$D"; exit $R
