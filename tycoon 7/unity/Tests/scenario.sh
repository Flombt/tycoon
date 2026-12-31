#!/bin/sh
# Joue le jeu compilé tout seul et photographie l'écran. Images et résultats dans Logs/scenario (ou le dossier donné).
#   sh Tests/scenario.sh                       les sept parties, l'une après l'autre (elles attendent leur tour d'écran)
#   sh Tests/scenario.sh Logs/large 1280 800   dans une autre taille de fenêtre
# La partie de la personne n'est pas touchée : chaque partie jouée est rangée dans le dossier des résultats.
cd "$(dirname "$0")/.." || exit 1
D="${1:-Logs/scenario}"; W="${2:-486}"; H="${3:-864}"; case "$D" in /*) ;; *) D="$PWD/$D" ;; esac
TOUR="../../tycoon 3/tools/PORT_UNITY/tour.py"; JEU="Builds/Mac/Tycoon.app/Contents/MacOS"; JEU="$JEU/$(ls "$JEU" | head -1)"
jouer() { d="$D/$1"; shift; mkdir -p "$d"; python3 "$TOUR" ecran "$PWD/$JEU" -screen-fullscreen 0 -screen-width "$W" -screen-height "$H" -logFile "$d/journal.log" -capture "$d" "$@" > /dev/null; }
for p in jeu essai vitrine vues intensif ancienne; do rm -rf "$D/$p/partie" "$D/$p"/resultats-*.txt; done
jouer jeu -partie jeu; jouer jeu -suite & jouer essai -partie essai & jouer vitrine -partie vitrine & jouer vues -partie vues & jouer intensif -partie intensif & jouer ancienne -partie ancienne -ancienne "$PWD/Validation/mise-a-jour-2026-12-31/sauvegardes-avant/autocar.txt" & wait
s=0; for f in "$D/jeu/resultats-jeu.txt" "$D/jeu/resultats-suite.txt" "$D/essai/resultats-essai.txt" "$D/vitrine/resultats-vitrine.txt" "$D/vues/resultats-vues.txt" "$D/intensif/resultats-intensif.txt" "$D/ancienne/resultats-ancienne.txt"; do
  echo "== $(basename "$f" .txt)"; if [ -f "$f" ]; then cat "$f"; grep -q ' 0 ratée(s), 0 erreur' "$f" || s=1; else echo "RATÉ : pas de résultat"; s=1; fi; done
exit $s
