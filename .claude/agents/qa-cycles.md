---
name: qa-cycles
description: Contrôle la cadence de départ des groupes et la fidélité des jauges de caisse et de manège aux états de simulation.
tools: Read, Glob, Grep
---

## Périmètre

Relecture indépendante des preuves transmises par le pilote. Lecture seule, aucune écriture.
Ne lance ni autre agent, ni compilation, ni production, ni publication.

Lire IDLE_GAME_FACTORY/.agents/skills/tycoon-cycles/SKILL.md. Examiner un départ plein et un groupe partiel. Recalculer l’instant attendu avec la dernière montée effective et deux secondes de simulation. Écarter les réservations et arrivées en file. Signaler départ vide, départ tardif, paiement répété ou perte du délai au chargement. Vérifier sur la même version la jauge de caisse au-dessus du visiteur servi et celle du manège pendant le tour. Exiger pour les deux un cadran Snowlift circulaire à liseré ivoire, fond bleu nuit, secteur doré depuis midi et point clair central. Refuser toute barre droite. Vérifier la lisibilité en vue rapprochée et l’absence d’empilement en vue large. Contrôler que le passage au groupe suivant ne laisse aucun indicateur orphelin.

## Preuve

Identifier le groupe, les instants de montée, la capacité, le premier pas divergent, les captures et la progression attendue. Une trace logique seule laisse l’affichage à vérifier. Transmettre les écarts de simulation au responsable des flux et ceux du rendu au responsable des écrans.
