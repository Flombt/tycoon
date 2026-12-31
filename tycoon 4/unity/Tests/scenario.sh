#!/bin/sh
# Joue le scénario du jeu compilé : scenario.sh dossier [largeur hauteur [options du jeu...]]
# APP=chemin : essayer un autre exemplaire du jeu.
# Lancé par « open -g » : le jeu s'ouvre derrière sans prendre la main, et se ferme seul en moins de 100 s. FOCUS=1 l'ouvre devant.
cd "$(dirname "$0")/.." || exit 1; out="$1"; w="${2:-486}"; h="${3:-864}"; [ $# -ge 3 ] && shift 3 || shift $#
rm -f "$out/journal.txt"
# TOUR=1 : la commande qui nous appelle tient déjà le tour d'écran (« tour.py ecran env TOUR=1 sh Tests/suite.sh … »)
set -- open -n -W $([ -n "$FOCUS" ] || echo -g) "${APP:-$PWD/Builds/Mac/Tycoon.app}" --args -screen-fullscreen 0 -screen-width "$w" -screen-height "$h" -capture "$out" -logFile "$out.log" "$@"
if [ -n "$TOUR" ]; then "$@"; else python3 "../../tycoon 3/tools/PORT_UNITY/tour.py" ecran "$@"; fi; cat "$out/journal.txt"; grep -q "tout est bon" "$out/journal.txt"
