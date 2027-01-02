#!/bin/sh
# Joue le jeu compilé tout seul et photographie l'écran. Images et résultats dans Logs/scenario (ou le dossier donné).
#   sh Tests/scenario.sh                       les huit parties, l'une après l'autre (elles attendent leur tour d'écran)
#   sh Tests/scenario.sh Logs/large 1280 800   dans une autre taille de fenêtre
#   python3 "$TOUR" ecran env TOUR=1 sh Tests/scenario.sh   un seul tour d'écran pour les huit parties, jouées à la suite
# La partie de la personne n'est pas touchée : chaque partie jouée est rangée dans le dossier des résultats.
cd "$(dirname "$0")/.." || exit 1
D="${1:-Logs/scenario}"; W="${2:-486}"; H="${3:-864}"; case "$D" in /*) ;; *) D="$PWD/$D" ;; esac
TOUR_PRIS="$TOUR"; TOUR="../../tycoon 3/tools/PORT_UNITY/tour.py"; JEU="Builds/Mac/Tycoon.app/Contents/MacOS"; JEU="$JEU/$(ls "$JEU" | head -1)"
attendre() { if [ -n "$TOUR_PRIS" ]; then "$@"; else python3 "$TOUR" ecran "$@"; fi; }
jouer() { d="$D/$1"; shift; mkdir -p "$d"; attendre "$PWD/$JEU" -screen-fullscreen 0 -screen-width "$W" -screen-height "$H" -logFile "$d/journal.log" -capture "$d" "$@" > /dev/null; }
for p in jeu essai vitrine vues intensif ancienne parking; do rm -rf "$D/$p/partie" "$D/$p"/resultats-*.txt; done
jouer jeu -partie jeu; lancer() { if [ -n "$TOUR_PRIS" ]; then jouer "$@"; else jouer "$@" & fi; }
lancer jeu -suite
lancer essai -partie essai
lancer vitrine -partie vitrine
lancer vues -partie vues
lancer intensif -partie intensif
lancer ancienne -partie ancienne -ancienne "$PWD/Validation/mise-a-jour-2027-01-01/sauvegardes-avant/autocar.txt"
lancer parking -partie ancienne -ancienne "$PWD/Validation/mise-a-jour-2027-01-01/sauvegardes-avant/parking.txt"
wait
s=0; for f in "$D/jeu/resultats-jeu.txt" "$D/jeu/resultats-suite.txt" "$D/essai/resultats-essai.txt" "$D/vitrine/resultats-vitrine.txt" "$D/vues/resultats-vues.txt" "$D/intensif/resultats-intensif.txt" "$D/ancienne/resultats-ancienne.txt" "$D/parking/resultats-ancienne.txt"; do
  echo "== $(basename "$f" .txt)"; if [ -f "$f" ]; then cat "$f"; grep -q ' 0 ratée(s), 0 erreur' "$f" || s=1; else echo "RATÉ : pas de résultat"; s=1; fi; done
exit $s
