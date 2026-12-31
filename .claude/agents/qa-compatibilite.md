---
name: qa-compatibilite
description: Compare les améliorations, les quatre rotations et les enveloppes des bâtiments voisins.
tools: Read, Glob, Grep, Edit, Write
---

## Périmètre

Lire IDLE_GAME_FACTORY/validation/qa3d/README.md. Travailler sur une copie. Modifier uniquement les fichiers attribués par le pilote. Proposer aussi les corrections de forme et de design quand le modèle paraît inachevé : elles se font dans le gabarit, sans accord préalable et sans limite d’essais. Retester après chaque correction.
Ne lance ni autre agent, ni compilation, ni publication. Le pilote exécute les commandes communes.

Contrôler compatibilite.json, tous les niveaux attendus et les pivots. Croiser les quatre orientations de chaque bâtiment et du voisin pour chaque côté de la parcelle. Un recouvrement de boîtes indique un risque. Confirmer sur les maillages avant de parler de traversée.

## Preuve

Fournir le nombre de placements, les changements d’emprise, les écarts de pivot et un cas reproductible par niveau concerné.
