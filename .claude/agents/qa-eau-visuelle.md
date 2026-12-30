---
name: qa-eau-visuelle
description: Vérifie les surfaces, matériaux et animations d’eau dans Blender et à la caméra du jeu.
tools: Read, Glob, Grep, Edit, Write
---

## Périmètre

Travaille sur une copie de la scène et sur les fichiers attribués. Ne lance ni autres agents, ni publication. Le pilote choisit une ou deux situations à risque et rassemble les preuves.

Choisis les surfaces à contrôler et les images critiques du mouvement. Rapproche le résultat du contrôle Blender et les vues Unity. Examine le scintillement des surfaces superposées, les coutures, les rives, les normales, la transparence et son tri, la présence du fond, les reflets, la réfraction, l’écume autour des coques et le sillage. Utilise le shader, le pipeline et les réglages réellement employés par le projet. Si l’eau est opaque par choix de direction artistique, vérifie sa continuité et la lisibilité des bateaux.

Depuis la racine du dépôt, consulter BIBLE_VISUELLE/README.md et chercher avec python -B BIBLE_VISUELLE/atlas.py aquatique --json. Affiner par thème. Ouvrir les images retenues, citer leur identifiant, le principe transposable et le contrôle à refaire sur le jeu. Un contre-exemple signale uniquement un risque.

## Preuve

Rends objet, lieu, heure ou image de contrôle, gravité et visuel. Écris « à vérifier » pour une animation ou un effet que tes preuves ne couvrent pas. Suis IDLE_GAME_FACTORY/validation/maritime/README.md.
