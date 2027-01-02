#!/bin/sh
# Le contrôle complet dans le jeu compilé : scénario, relance après fermeture, retour après 95 minutes d'absence,
# nouveautés de la version Unity (dossier -ajouts), corrections du 31 décembre (dossier -corrections) et parties des versions précédentes (dossiers -ancienne-…).
# suite.sh dossier [largeur hauteur]
d="$(cd "$(dirname "$0")" && pwd)"; out="${1:?dossier}"; w="${2:-486}"; h="${3:-864}"; r=0
# une partie laissée par un essai précédent fausserait les contrôles : on repart toujours de zéro
for o in "$out" "$out-ajouts" "$out-corrections" "$out-ancienne-mise-a-jour" "$out-ancienne-mise-a-jour-2026-12-31" "$out-ancienne-mise-a-jour-2027-01-01" "$out-neuf" "$out-textes"; do rm -f "${o:?}"/sauvegarde/thock.*.sav "${o:?}/etat.txt"; done
for s in jeu reprise retour; do echo "== $s"; sh "$d/scenario.sh" "$out" "$w" "$h" -suite $s; grep -q "tout est bon" "$out/journal.txt" || r=1; [ $s = jeu ] && [ ! -f "$out/etat.txt" ] && { cp "$out.log" "$out/unity-$s.log"; echo "scénario interrompu : reprise et retour non joués"; exit 1; }; cp "$out/journal.txt" "$out/journal-$s.txt"; cp "$out.log" "$out/unity-$s.log"; done
echo "== ajouts"; sh "$d/scenario.sh" "$out-ajouts" "$w" "$h" -suite ajouts || r=1
echo "== corrections"; sh "$d/scenario.sh" "$out-corrections" "$w" "$h" -suite corrections || r=1
for s in neuf textes; do echo "== $s"; sh "$d/scenario.sh" "$out-$s" "$w" "$h" -suite $s || r=1; done
# une partie de chaque version précédente : celle d'avant le 30 décembre, celle d'avant le 31, celle d'avant le 1er janvier
for v in mise-a-jour mise-a-jour-2026-12-31 mise-a-jour-2027-01-01; do echo "== ancienne sauvegarde ($v)"; mkdir -p "$out-ancienne-$v/sauvegarde"; cp "$d/../Validation/$v/ancienne-sauvegarde/"*.sav "$out-ancienne-$v/sauvegarde/"; sh "$d/scenario.sh" "$out-ancienne-$v" "$w" "$h" -suite ancienne || r=1; done
exit $r
