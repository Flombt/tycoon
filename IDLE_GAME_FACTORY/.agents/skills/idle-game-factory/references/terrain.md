# Terrain et chemins

Trois demandes de la personne, valables pour tous les jeux.

En [mode Qualité](production-rapide.md), dessiner l'identité des quartiers, leurs grandes masses et les vues d'ouverture, intermédiaire et maximale avant les modèles définitifs. Préparer la recette du paysage dès ce plan ; réserver ensuite 24 à 32 minutes à la composition, aux transitions, aux variantes d'objets, aux repères et à la vie du parc. Faire les corrections visibles pendant la création, sans ajouter de contrôle formel redondant.

1. **Le terrain s'agrandit en même temps que les bâtiments.** Aucun emplacement prédéfini, aucune petite pancarte « + ». Le décor du lieu masque les futures implantations et recule à l’achat pour laisser place au bâtiment et à son accès.
2. **Le sol est d'un seul tenant, fluide à l'œil.** Jamais des bandes de chemin posées les unes sur les autres : elles clignotent, laissent des bords au milieu des carrefours et faussent les collisions.
3. **Des segments réguliers dans une carte non linéaire.** Le premier quartier reste compact. Une avenue axiale droite dessert les seuils des ailes latérales. Chaque quartier a sa boucle et sa propre promenade droite, avec des parvis nets. Garder les parcelles contiguës sur l’axe Z. Suivre [tycoon-exploration](../../tycoon-exploration/SKILL.md).

![Avant l'achat, pendant les travaux, après](captures/usine/terrain-agrandi.jpg)

## Ce qui a été refusé

| Vu | Pourquoi | À la place |
| --- | --- | --- |
| Parcelles tracées, piquets, panneau « + » | la carte montre d'avance ce qui va venir et paraît vide | rien : l'ouverture se propose dans la liste **Parc**, la prochaine en tête |
| Grande clairière vide ouverte d'un coup | un terrain nu avec des panneaux | la clairière a la taille du bâtiment et de sa file |
| Caméra qui va sur le futur emplacement à l'ouverture du devis | l'emplacement se devine | la caméra ne bouge qu'après l'achat |
| Appui sur la forêt qui ouvre une fiche | idem | la forêt ne répond pas |
| Un modèle Blender par morceau de chemin | raccords visibles, scintillement, visiteurs à côté du dessin | une seule surface calculée |
| Bordure autour de chaque chemin | un liseré coupe le carrefour en deux | la bordure suit le contour de l'ensemble |
| Rues ondulées ou promenade mal raccordée à sa boucle | « un peu bizarres, très mal fait » | une promenade rectiligne par quartier, reliée à l’avenue |
| File dessinée en ruban coloré, bout de chemin devant la sortie | un serpentin qui ne ressemble à rien | un parvis rectangulaire de la rue à la façade |
| Couleurs par case, parvis polygonal indépendant | carte découpée en carreaux | teinte continue, bords calculés à l'écran |

## Comment le squelette le fait

Vérifier sur la carte générée la diversité des parcours et la cohérence des raccords.

- `usine/carte.py` détaille les rues, promenades, parvis et les raccords du parking.
- `Core/ParkSession.Paths.cs` tient la liste des chemins ouverts : ceux qui relient l'arrivée, les bâtiments debout ou en travaux, et le premier carrefour de chaque terrain acheté. Personne ne se promène ailleurs.
- `Park/ParkGround.cs` mesure, tous les 25 cm, la distance au bord de chaque forme : clairière, allées et parvis, goudron. Il **réunit** les formes puis arrondit les angles.
- `Park/Shaders/ParkGround.shader` dessine tout sur une seule surface à partir de ces distances. Les bords restent nets à tous les zooms.
- `ParkWorld.Stands`, ou `ParkScenery.Allowed` avec un paysage composé, décide de chaque arbre : il disparaît avant que le sol n'arrive, et aucun ne pousse devant une allée. Le mobilier attend son sol.
- Un achat fait pousser les nouvelles formes en une seconde. Avec les mouvements réduits, tout apparaît d'un coup.

Les modèles de bâtiments ne contiennent donc **ni sol, ni chemin, ni dalle qui dépasse** de leur emprise. Une terrasse ou un bassin qui fait partie du bâtiment reste dans le modèle.

## Composer le paysage autour de la carte

Un seul arbre répété sur une grille, un bord nu au zoom large ou un carré de sol vide trahissent la future extension. Utiliser le [kit paysage](../../../../../KIT_PAYSAGE/README.md) : la configuration du jeu tient dans `Assets/Jeu/Donnees/Paysage.json`.

- Quatre à six **secteurs** autour du parc, chacun avec une silhouette à lui : lisière basse à l’entrée, grands arbres sur une pente, rochers au changement de relief, eau. Une plante vue partout ne signale plus aucun lieu.
- Bosquets, prairies et affleurements **traversent** les limites des futures parcelles. Aucun relief sur ce qui se construira.
- Un espace ouvert sert à quelque chose : parvis, accès, prairie, vue vers un repère. Donner aux sols naturels une teinte bien différente du sol acheté.
- À l’achat, le décor recule autour de l’emprise réelle, avec une lisière irrégulière. Le reste ne bouge pas.
- Retoucher dans Unity avec **Mobile Tycoon → Paysage**, pas en changeant la graine.
- Regarder trois vues au même cadrage (avant, avant l’achat, après l’achat), les quatre coins au zoom le plus large, puis un travelling. Relever le coût avant et après.

### Conserver une composition

Pour joindre une composition à un exemple, enregistrer `exemples/paysages/<nom-du-catalogue>.json`. La commande `usine exemple` contrôle les recettes, les secteurs et les références aux modèles livrés puis copie le fichier dans `Fabrique/Paysage.json`, même avec `--id`. Sans recette, le premier assemblage conserve le choix de départ avant la préparation de Unity.

Une fois installé, **`Assets/Jeu/Donnees/Paysage.json` fait foi**. Reporter les nouvelles retouches dans la recette du catalogue si elles doivent aussi s’appliquer aux futures copies. La reprise complète les modèles absents. Elle conserve les variantes de `Assets/Jeu/Paysage/Locaux` et les FBX déjà présents. Les vues de composition donnent les essences et les teintes par secteur. Seul le lecteur contrôle les emplacements, les reliefs et les dégagements.

## Contrôles qui l'empêchent de revenir

- Épreuves : trois ordres d'achat au hasard, chaque visiteur marche sur un chemin ouvert, un chemin ouvert ne se referme pas.
- Paysage : `essayer.py jouer` avec le scénario `commun.json` du kit refuse un jeu sans paysage, un arbre qui fait plus de 32 % des arbres, un vide de plus de 14,5 m de rayon, une plante qui flotte, qui en traverse une autre ou qui masque un passage.
- Revue en jeu : avant l'achat, le lieu est en forêt et ne répond pas au toucher ; après, la clairière et la porte sont reliées. Chaque marcheur a un chemin dessiné sous les pieds, au départ et parc complet.
- À regarder soi-même : `2-terrain-avant.png`, `2-terrain-pendant.png`, `2-terrain-apres.png`, puis `5-vue-large.png` et `5-route.png`, où la route doit quitter le parc en tournant.

## Si le jeu demande un sol particulier (neige, relief, eau)

Leçons du ski et de Via Ferrata.

- Réunir les emprises **avant** de dessiner les rives, sur une grille de 25 cm. C'est ce qui a supprimé les bords au milieu des croisements au ski.
- Sommets partagés et couleur par sommet, pas par case. Calculer les normales avec les échantillons des deux côtés d'une limite, sinon une ligne apparaît.
- Une bosse se fait en déformant le maillage du sol. Une bosse posée dessus laisse un contour ovale.
- Le sol et les pieds lisent la même hauteur. Deux calculs séparés font marcher les gens dans la neige.
- Une surface secondaire qui rejoint la principale descend de quelques centimètres sous elle, et la bordure s'interrompt à l'ouverture.
- Un motif de dallage se projette en coordonnées du monde : les joints restent alignés d'un bâtiment à l'autre.
- Le pont, les rochers et l'eau restent des volumes séparés.
- Retirer le socle plat d'un modèle importé avant de le poser : il laisse une tache d'une autre teinte.
- Contrôler le sol seul, sans personnages, en vue verticale, puis au zoom du jeu.

## Raccords entre sols et chemins

Contrôle de départ obligatoire : ouvrir une partie neuve au niveau 1, puis cadrer les deux extrémités de chaque parcours et les raccords aux stations. Ne jamais valider seulement un parc au maximum. Le revêtement praticable doit se lire comme une surface continue, plutôt que des disques, plaques ou rebords empilés ; conserver les trajets et la capacité physique. Les rives doivent correspondre aux branches actuellement ouvertes. Vérifier ensuite les variantes de capacité, les branches débloquées et le maximum. Inspecter aussi les petits éléments décoratifs en taille réelle.

Contrôler la continuité des surfaces sur la trajectoire réelle, marges du corps comprises, du parking jusqu’aux portes et sorties. Prolonger la géométrie, sans multiplier les dalles qui se recouvrent, et dégager la réserve de décor avant la génération. Si une piste ou un ruban de service rencontre un dallage, ne pas laisser son liseré former une languette ou un trait parasite sur le sol : utiliser une emprise précise et adoucir la lèvre, préserver les trajets et la neige de glisse réelle. Comparer les images du lecteur avant/après, au démarrage puis avec les accès ouverts.
