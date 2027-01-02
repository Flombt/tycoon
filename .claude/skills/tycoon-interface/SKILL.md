---
name: tycoon-interface
description: Reprendre et contrôler l'interface commune des jeux tycoon, née avec la station de ski. À appliquer pour toute création, correction ou révision d'un menu, bouton, portrait, fiche ou réglage dans un jeu de la famille.
---

# Interface commune des tycoons

## Commencer par les trois références

Ouvrir le [guide illustré](../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/snowlift.md). Comparer [la carte avec le joyau](../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/snowlift-130/carte.png), [la fiche d’achat](../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/snowlift-130/billetterie.png) et [les options du parc](../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/snowlift-130/option-parc.png) à la même résolution. Les commandes de test du ski restent dans le ski.

L'interface est déjà écrite et reprise par chaque jeu : `ParkHud.cs`, `ParkHud.Pages.cs` et le dossier `Interface/` de `MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Park`. Adapter les noms de métiers, les unités et les verbes au thème, dans le concept. Ne pas refaire les écrans.

## Chargement au premier lancement

Pour chaque nouveau jeu et toute reprise du chargement, utiliser la [recette commune](../../../IDLE_GAME_FACTORY/validation/premiere-partie/CHARGEMENT.md). Cadrer une capture Unity du lieu réel, reprendre le titre et la palette du jeu, puis vérifier la transition vers la carte dans le lecteur.

## Règles des écrans

1. Échelle selon la taille de l'écran, 360 × 480, dans la zone sûre. Carte dégagée. Pièce crème en haut à droite avec le solde. En bas, à 14 unités du bord : ticket jaune Gains ×2 à gauche, Carnet crème, destination turquoise, carré des réglages à droite. Le recentrage apparaît seulement après un déplacement.
2. La fiche bleue monte du bas : poignée, onglet blanc à gauche, croix ronde à droite. Hauteur limitée à 69,5 % de l'écran utile, 72 % en texte agrandi. La scène se cadre au-dessus. Elle se ferme au toucher extérieur, par glissement ou par Échap, et retrouve sa position de lecture.
3. Vrais personnages `HudPortrait`, pictogrammes `HudIcon`, étoiles, soulignement jaune, quatre statistiques illustrées, jauge menthe, prix sous le verbe dans le bouton vert, ligne choisie bordée d'or, maximum doré. Montrer la valeur actuelle et l'effet suivant. Ne jamais acheter en défilant. Revalider le prix à chaque achat, y compris au maintien.
4. Écrire peu : un nom, une valeur, un verbe court. Garder les refus à expliquer et les conséquences irréversibles. Aucun bandeau permanent de mission, de pause ou de vitesse. **Ne jamais afficher la différence entre le prix et le solde**, ni « −123 », ni « Il manque 123 » : sans assez d'argent, bouton gris, verbe et prix.
5. Mêmes réglages, même ordre : renommer, musique 40 %, effets 70 %, mouvements réduits, texte agrandi, particules, argent illimité, offres sur la carte si disponibles, tout au maximum, réinitialisation confirmée, aide. **« Tout au maximum »** ouvre le jeu terminé, compteur « Max », sans jamais écrire de sauvegarde ; un second appui rend la partie intacte. L'argent illimité et la partie normale ont deux sauvegardes séparées.

## Textes déjà retirés

![Avant et après, quatre menus du ski](../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/ski/textes-parasites.jpg)

Les cadres rouges ont été supprimés dans treize menus : le résumé qui répète la ligne du dessous, le conseil « Maintiens +1 », l'effet déjà écrit sur le bouton, l'état dont personne ne se sert, « L'autre profil sera conservé ». Le style, les couleurs et l'ordre n'ont pas bougé. Appliquer le même tri à tout écran nouveau : si une phrase redit un chiffre visible, elle part.

## Le texte d'un bouton respire

Dans les fiches de capacité, afficher « Place » au-dessus du nombre seul (pas de « En ligne », « pl. » ni de suffixe). Supprimer les sous-titres de modèle/niveau et toute indication monétaire de manque. Le bouton porte « Améliorer », jamais « Améliorer +1 » ; prix exact visible même grisé. Aucun bouton public ou de réglages pour appeler un bus de 200 visiteurs.

Aucun texte de bouton ne touche une icône, un bord ou une décoration. Laisser la largeur suivre le texte et réserver la place de l'icône et du pointillé, jamais une largeur fixe choisie pour un seul libellé. Le ticket « Gains ×2 » garde ses deux lignes centrées dans l'espace qui lui reste. La revue mesure ces écarts dans les trois formats, texte normal et agrandi, bonus actif et inactif, et garde les captures `8-ticket-*`. Un contact bloque la livraison.

## Vérifier

La revue de l'usine joue ces écrans en 486 × 864, 390 × 844 et 360 × 640 et garde les captures dans `Fabrique/revue`. Regarder la carte, une fiche courte et une longue, le solde insuffisant, le maximum, les réglages et le texte agrandi. Chercher les débordements, les coupures et les textes qu'on pourrait retirer.

Pour un HUD Unity personnalisé, rejouer au moins un achat par les événements d’entrée du lecteur Windows. Un appui puis un relâchement sur la même cible produit un seul débit. Un passage au-dessus d’une autre cible, une molette, un glissement ou une perte du focus ramène la commande à l’état normal sans achat. Une invocation directe du gestionnaire vérifie sa décision et peut manquer un relâchement consommé avant de l’atteindre. [Cas du port](../../../IDLE_GAME_FACTORY/validation/maritime/PORT-AZUR.md)

Quand la confirmation de réinitialisation vise la progression, vérifier sur une copie que le texte agrandi, les mouvements réduits et les réglages sonores sont conservés au rechargement. Comparer aussi l’autre profil avant et après.

## Boutique, retours et boutons sur la carte

Appliquer le même contrôle aux écrans nouveaux et existants, y compris les onglets, confirmations, pubs, notifications et erreurs. Pour chaque chaîne visible, déterminer quelle décision elle change. Garder le produit, le prix exact de l'action, la quantité reçue, l'action et le moyen de refuser. Éliminer les sous-titres explicatifs ou décoratifs, le détail du calcul, les conditions déjà évidentes, les équivalences en euros approximatives et tout solde répété.

- Sur la carte, réunir le solde de joyaux et l'accès à la boutique dans un bouton à côté des pièces. Garder la zone centrale libre et limiter les offres latérales à une seule. Les retirer pendant le suivi ou une fiche. Un bouton atteint au moins 44 unités après arrondi.
- Reprendre le cristal turquoise de `TradeArt.cs`, avec une facette claire, un contour bleu foncé et le reflet blanc. Contrôler sa silhouette à 20, 26 et 34 unités. Employer le même pictogramme dans le portefeuille et les boutons de dépense.
- Boutique en deux onglets. Une ligne contient un montant et un prix unique. Garder le prix réel du magasin sur la vente de joyaux. Présenter le cadeau avec un pictogramme et son compte à rebours. La disponibilité du cadeau et le solde se lisent sans paragraphe.
- Au retour, montrer un seul montant de base et les totaux ×2 ou ×3 avec leur contrepartie. Une confirmation de dépense suffit. Aucune note sous la somme ni sous les boutons. Indiquer clairement tout essai, toute action payante et les choix de confidentialité requis.
- Contrôler la capture au format normal et agrandi sur 360 × 640, 390 × 844 et 486 × 864. Tester les contacts réels, le glissement annulé, les montants longs, la fermeture hors carte et le retour sans dépense. Un exemple ancien ne justifie jamais de rétablir les textes retirés.

Comparer aux [captures de référence](../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/commerce.md).

## Cibles et textes sur les trois tailles

Le lecteur contrôle les fiches et la carte à 486 × 864, 390 × 844 et 360 × 640, avec texte normal et agrandi. Pour chaque commande active examinée, il interroge le panneau au centre puis à 18 unités du centre dans les quatre directions. Une cible hors de la zone de défilement doit pouvoir être ramenée dans la vue. La sonde de ciblage ne déclenche aucun achat.

Contrôler `commandes_*` dans `Fabrique/revue/revue.json`. Exiger cinq points par cible, six combinaisons de format et de texte, au moins une commande rejointe par défilement et des libellés dans les deux réglages. Vérifier séparément les gestes, les noms longs, la hiérarchie visuelle et le contraste à taille réelle.

La sonde bascule le vrai réglage « Texte agrandi » sur le profil temporaire. Elle lit son état et la taille effective du libellé témoin sur chaque format. Les mesures `commandes_texte_*_agrandi` doivent dépasser leurs équivalents `*_normal`. Les totaux cumulent les observations sur les différents écrans. Un bouton revu dans plusieurs tailles compte plusieurs fois.

Pour les tickets et la barre du bas, tester aussi avec la boutique chargée. Les sélecteurs de `Market.uss` peuvent remplacer les espacements de `Hud.uss`. Garder la marge entre le symbole et le nom du menu dans une seule feuille. Examiner les trois formats dans les états actif, inactif et en fin de bonus, y compris les libellés de droite après défilement. Les écarts contrôlés sont ceux du texte rendu dans le bouton.

## Cartes d'offres et sauvegarde

Ne plus afficher « Sauvegarder la partie » : la sauvegarde automatique est le comportement de base, avec un état d'erreur seulement en cas de problème. Illustrer chaque carte de récompense avec un visuel propre à l'événement, gain exact, mention de publicité (ou démo clairement identifiée) et un compte à rebours. Une seule carte à la fois avec un délai de disponibilité et un repos global de cinq minutes. Aucun bouton d'offre si la vidéo est indisponible sur l'édition publique. Vérifier la lisibilité sur la carte en portrait et avec le texte agrandi.
