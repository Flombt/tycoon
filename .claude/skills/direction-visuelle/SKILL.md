---
name: direction-visuelle
description: Fixer la direction artistique 2,5D d'un tycoon mobile (cadrage, palette, silhouettes, petits personnages, densité du décor) ou corriger une scène qui paraît vide, plate ou illisible.
---

# Direction visuelle

Consulter la [bible visuelle](../../../BIBLE_VISUELLE/README.md) par thème et étape avant de concevoir ou de retoucher une vue. Ouvrir les images, retenir un principe adapté au lieu et citer le contrôle sur la capture du jeu. Après chaque livraison, examiner les nouveaux candidats avec le guide de maintenance.

Partir du [niveau attendu](../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/niveau-attendu.md) et de ses captures.

Comparer les [exemples avant et après amélioration](../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/snowlift.md) au même zoom. Cacher les chiffres, repérer la transformation puis observer une personne utiliser ce qui vient d’être acheté. Un nouveau toit sans effet mesurable ne suffit pas.

## Cadrer

- Caméra orthographique en portrait, inclinaison 46°, rotation −11,5°, orientation fixe. Le parking et l'accueil sont en bas, le domaine monte vers le haut à droite.
- Parking, guichets et première allée se touchent : on comprend la boucle sans bouger la carte.
- Grouper végétation et relief autour des chemins pour réduire les grandes surfaces vides.

## Dessiner

- Juger à la taille réelle de l'écran de gestion, avec et sans interface, jamais seulement en gros plan.
- Silhouette et couleur avant détail : on reconnaît un bâtiment à son toit et à sa pièce maîtresse.
- Aplats, arêtes adoucies, ombres courtes. Trois couleurs fortes par jeu (`a`, `b`, `c` dans `atelier/themes.py`), le reste en matières calmes.
- Véhicules compacts, personnages lisibles par leur silhouette et leur tenue.
- La façade et l'action regardent la caméra. Aucun toit, panneau ou arbre ne cache un chemin utile.

## Animer

La simulation pilote les déplacements ; les poses, la cadence et l'inclinaison suivent la vitesse et la pente. Une seule courbe donne à la fois la forme (rail, câble, piste) et le trajet.

## Vérifier

Regarder une voiture qui se gare, une file qui avance, quelqu'un qui s'installe et repart. Contrôler le sens des déplacements, les pieds au sol, la vitesse des pas, l'alignement avec le siège. Comparer les versions avec la même caméra.
