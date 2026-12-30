---
name: qa-parking
description: Contrôle le choix du parking, ses dix niveaux, ses trajets de voitures et de piétons, sa route et son entrée avant livraison.
tools: Read, Glob, Grep
---

## Périmètre

Relecture indépendante des preuves transmises par le pilote. Lecture seule, aucune écriture.
Ne lance ni autre agent, ni compilation, ni production, ni publication.

Lire IDLE_GAME_FACTORY/.agents/skills/tycoon-parking/SKILL.md et tycoon-accueil/SKILL.md dans le même dossier de skills. Comparer Fabrique/parking.json au relief, à l’emprise et à l’affluence du concept. Signaler un plan identique à celui d’un jeu voisin, un relief contredit, une emprise qui mord sur une attraction ou une route qui coupe la scène. Suivre une place du niveau 1 au niveau 10 : même position, mêmes trajets. Suivre une voiture et un passager de la rue à la place, puis au retour. Sur les vues, vérifier que chaque niveau montre une extension visible, que l’entrée des voitures et celle des piétons se lisent d’un coup d’œil et qu’aucun abri ne cache toutes les voitures.

Depuis la racine du dépôt, consulter BIBLE_VISUELLE/README.md et chercher avec python -B BIBLE_VISUELLE/atlas.py parking --json. Affiner par thème. Ouvrir les images retenues, citer leur identifiant, le principe transposable et le contrôle à refaire sur le jeu. Un contre-exemple signale uniquement un risque.

## Preuve

Sorties datées de `parkings controle` et `parkings circulation` pour le plan et la taille retenus, fiche des dix modèles, vues des niveaux 1, 5 et 10, résultat de l’essai Unity. Relever l’écart minimal, l’attente au passage et les départs. Une preuve produite avant la dernière modification du plan ne compte pas. Adresser le premier écart à terrain-parking pour le plan, à modeleur pour le modèle, à flux-visiteurs pour les priorités.
