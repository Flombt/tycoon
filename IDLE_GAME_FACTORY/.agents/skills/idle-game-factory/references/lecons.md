# Leçons des deux premiers jeux

Ce qui a coûté des allers-retours sur la station de ski et Via Ferrata. Lire la partie concernée avant de modifier l'usine, le squelette ou un modèle ; un jeu produit normalement les respecte déjà. Le détail de chaque bug du ski est dans les [fiches](../../../../../BUGS-ET-CORRECTIONS/README.md), ce que l'usine contrôle seule dans [defauts.json](../../../../defauts.json).

## Visiteurs et files

- **Trois choses différentes** : le rang dans la file, le droit d'avancer, la place réservée. Les confondre a causé la plupart des blocages.
- Une place se réserve dès l'affectation et se rend à toute sortie, même interrompue par une fermeture, un désistement ou un changement de niveau.
- Calculer un trajet de voiture en entier avant de le lancer. Contrôlé pas à pas, un parking plein finit toujours par un contact ou un blocage.
- Un parking plein laisse d'abord sortir : sans priorité aux départs, les arrivées les bloquent sans fin.
- Le marcheur s'arrête **avant** un croisement, jamais dedans. Quatre personnes qui s'attendent en rond ont figé un parking une partie sur soixante.
- Quand quelqu'un attend, suivre le lien vers ce qui le bloque. Si la chaîne revient au premier, la boucle est trouvée : noter ce cas court avant de corriger.
- Les arrivées et les départs ont chacun leur voie. Une sortie qui coupe sa propre file finit par se bloquer à pleine charge.
- Un groupe qui débarque ne dépend pas du débit du guichet : distinguer descendre, attendre à l'abri et faire la queue.
- Les travaux attendent la sortie du dernier usager. Personne n'est déplacé en pleine marche.
- Un blocage rare se cherche sur des dizaines de parties d'une heure et quelques parties de cinq heures, pas sur une partie de dix minutes.

## Économie

- Multiplier le prix par 1,02 à chaque niveau a rendu le jeu trop facile : un seul client remboursait l'achat. **Prix = nombre de passages × recette d'un passage**, de quelques passages au début à plusieurs dizaines à la fin.
- Simuler avec un joueur qui achète tout dès que possible. À quatre heures, le premier barème donnait dix fois trop.
- Vérifier que les visiteurs suffisent : un tapis de 63 places n'en transportait que 6 à 11. Allonger le séjour ou vendre plusieurs passages remplit les lieux mieux que baisser le prix.
- Agrandir un maillon déplace l'attente vers le suivant. Mesurer toute la chaîne avant et après.
- Compter en entiers. Une grosse partie dépasse la limite d'un entier court.

## Modèles

- **Une seule courbe** pour le rail, le câble, les poteaux et le trajet du passager. Une luge dont les virages se repliaient empiétait sur sa remontée ; l'image ne le montrait pas, la mesure oui.
- Contrôler le gabarit du passager le long du trajet sur le fichier exporté, à tous les niveaux, avec les bras et les objets portés.
- Réserver l'emprise du plus grand niveau dès le départ. Réduire une grande attraction pour qu'elle tienne réduit aussi ses portes et ses marches.
- Un niveau change la silhouette : portique, étage, second quai, toit. Pas seulement une couleur ou une taille.
- Escaliers à vraies marches, eau avec fond et bord, appuis sous les pieds et les fesses : ce sont les premiers défauts remarqués.
- Sièges modélisés vers la caméra et passagers tournés vers l'avant donnent un kart à l'envers. Un seul endroit du code fait la rotation.
- Unity ajoute un demi-tour selon l'option d'import. Comparer un repère de façade après import, à chaque lot.
- Une couleur absente de la palette donne une face noire. Ajouter les couleurs à la fin, jamais au milieu.
- Conserver l'échelle propre de chaque pièce importée : la remplacer a rendu des outils presque invisibles.
- Une enseigne cachée par un balcon, un arbre dans une entrée, un lampadaire devant un panneau : regarder chaque niveau avec la caméra du jeu, pas dans Blender.

## Caméra et lisibilité

- Le bâtiment choisi reste visible au-dessus de sa fiche, enseigne comprise. Adapter la largeur de vue à la hauteur restante.
- Les véhicules apparaissent et disparaissent hors de la vue la plus large possible. Vérifier les bornes, la couverture du paysage et le raccord de la route sans condamner un quartier latéral.
- Un personnage suivi peut passer derrière un toit : atténuer seulement ce qui le cache.
- Une grande surface unie fait croire que rien ne bouge. Deux repères discrets suffisent.

## Interface

- Le style est validé et ne se refait pas. Voir le skill `tycoon-interface`.
- Ce qui se retire : le résumé de l'amélioration déjà écrit sur la ligne, le conseil permanent, la phrase qui répète un chiffre, l'explication d'un geste, tout manque d'argent.
- Ce qui se garde : prix, travaux en cours, refus à expliquer, avertissement avant d'effacer.
- Une cible ne change pas de place quand son contenu change. Un raccourci apparu au-dessus d'un bouton a détourné des appuis.
- Un relâchement après un glissement n'est pas un appui, y compris quand on passe vite d'un bouton à l'autre.

## Sauvegarde

- Une partie rechargée suit exactement la même route que la partie continue. Le vérifier pendant un débarquement, un paiement, un trajet et des travaux.
- Une mise à jour ne change pas le sens d'un ancien champ. Sinon, nouveau dossier de sauvegarde et copie, l'ancienne partie reste intacte.
- Les essais se font sur un dossier jetable, jamais sur la partie de la personne.

## Contrôler sans se tromper

- Une image fixe peut faire croire à une collision, ou la cacher. Mesurer dans le mouvement.
- Un ancien test peut défendre un trajet devenu faux. Le relire avant de corriger le jeu pour lui plaire.
- Relancer toute la partie après une correction décale les rencontres : le défaut disparaît sans être réglé. Repartir d'une sauvegarde prise juste avant.
- Une fenêtre masquée donne des images noires et une fausse lenteur.
- Dire ce qui n'a pas été essayé.

## Économie et publicité

Appliquer le [barème initial et les cas limites](commerce.md). Pour chaque profil, contrôler la migration du solde, le refus sans perte, le dernier passager du car offert et le rappel rejoué après sauvegarde. Relire le registre des défauts de l’usine.
