---
name: tycoon-interface
description: Reprendre et contrôler l'interface commune des jeux tycoon, née avec la station de ski. À appliquer pour toute création, correction ou révision d'un menu, bouton, portrait, fiche ou réglage dans un jeu de la famille.
---

# Interface commune des tycoons

## Commencer par les trois références

Regarder [la carte et sa barre de commandes](../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/ski/carte.jpg), [une fiche d'améliorations](../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/ski/fiche.jpg) et [les réglages](../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/ski/reglages.jpg). Comparer au jeu à la même résolution.

L'interface est déjà écrite et reprise par chaque jeu : `ParkHud.cs`, `ParkHud.Pages.cs` et le dossier `Interface/` de `MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Park`. Adapter les noms de métiers, les unités et les verbes au thème, dans le concept. Ne pas refaire les écrans.

## Règles des écrans

1. Échelle selon la taille de l'écran, 360 × 480, dans la zone sûre. Carte dégagée. Pièce crème en haut à droite avec le solde. En bas, à 14 unités du bord : ticket jaune Gains ×2 à gauche, Carnet crème, destination turquoise, carré des réglages à droite. Le recentrage apparaît seulement après un déplacement.
2. La fiche bleue monte du bas : poignée, onglet blanc à gauche, croix ronde à droite. Hauteur limitée à 69,5 % de l'écran utile, 72 % en texte agrandi. La scène se cadre au-dessus. Elle se ferme au toucher extérieur, par glissement ou par Échap, et retrouve sa position de lecture.
3. Vrais personnages `HudPortrait`, pictogrammes `HudIcon`, étoiles, soulignement jaune, quatre statistiques illustrées, jauge menthe, prix sous le verbe dans le bouton vert, ligne choisie bordée d'or, maximum doré. Montrer la valeur actuelle et l'effet suivant. Ne jamais acheter en défilant. Revalider le prix à chaque achat, y compris au maintien.
4. Écrire peu : un nom, une valeur, un verbe court. Garder les refus à expliquer et les conséquences irréversibles. Aucun bandeau permanent de mission, de pause ou de vitesse. **Ne jamais afficher la différence entre le prix et le solde**, ni « −123 », ni « Il manque 123 » : sans assez d'argent, bouton gris, verbe et prix.
5. Mêmes réglages, même ordre : renommer, musique 40 %, effets 70 %, mouvements réduits, texte agrandi, particules, argent illimité, tout au maximum, sauvegarde, réinitialisation confirmée, aide. **« Tout au maximum »** ouvre le jeu terminé, compteur « Max », sans jamais écrire de sauvegarde ; un second appui rend la partie intacte. L'argent illimité et la partie normale ont deux sauvegardes séparées.

## Textes déjà retirés

![Avant et après, quatre menus du ski](../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/ski/textes-parasites.jpg)

Les cadres rouges ont été supprimés dans treize menus : le résumé qui répète la ligne du dessous, le conseil « Maintiens +1 », l'effet déjà écrit sur le bouton, l'état dont personne ne se sert, « L'autre profil sera conservé ». Le style, les couleurs et l'ordre n'ont pas bougé. Appliquer le même tri à tout écran nouveau : si une phrase redit un chiffre visible, elle part.

## Vérifier

La revue de l'usine joue ces écrans en 486 × 864, 390 × 844 et 360 × 640 et garde les captures dans `Fabrique/revue`. Regarder la carte, une fiche courte et une longue, le solde insuffisant, le maximum, les réglages et le texte agrandi. Chercher les débordements, les coupures et les textes qu'on pourrait retirer.
