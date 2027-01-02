# Le Val des Fossiles · audit final

Jeu produit le 30 décembre 2026 par l'usine, comparé à Snowlift Valley 1.3.0. Le détail des lacunes est dans le [journal](JOURNAL.md), la reconstruction dans la [notice](README.md).

## Comparaison avec Snowlift

| Axe | Ce qui est au niveau | Ce qui reste en dessous |
| --- | --- | --- |
| Graphisme | Silhouettes propres au thème : côtes géantes à l'accueil, squelette qui se complète, chevalement de la mine. Forêt de roches rouges aussi dense que les sapins de Snowlift. | Le relief est plat autour des bâtiments. Snowlift a des buttes, des traces au sol et des clôtures qui dessinent le lieu. |
| Carte | Trois quartiers reliés par des allées droites. Le premier écran montre route, parking, entrée et première activité. | Les grands parvis restent nus : le mobilier borde les allées, il n'occupe pas encore le centre des places. |
| Mouvement | Convoi avec un crâne sur la route, wagonnets, roue à godets, molette, visiteurs au travail devant les bacs. | Pas d'employé qui se déplace comme la dameuse de Snowlift. |
| Interface | Même fiche, même boutique, mêmes réglages. 54 fiches lues sur trois formats, en texte normal et agrandi. | Rien relevé. |
| Économie | Premier achat après 2 s, quartiers à 14 et 57 minutes, fin en 3 h 03. Attente la plus longue : 3 min 12. Aucun blocage sur sept profils simulés. | Aucune partie complète jouée par une personne. |
| Fluidité | 98 visiteurs, parc complet, PC au repos : 0,6 ms par image en moyenne de près, 0,8 ms au 95e centile. De loin, 0,7 et 0,8 ms. Mémoire 232 Mo. | Mesuré sur un seul PC. Quand d'autres programmes l'occupent, le 95e centile varie de 1,9 à 3,6 ms. Aucun téléphone testé. |
| Fiabilité | Aucun visiteur figé, sauvegardes relues, panne de disque simulée. | La mesure Unity des contacts entre modèles n'a pas été lancée. |
| Modularité | 435 lignes propres au jeu pour cinq bâtiments. Tout le reste vient du framework. | Un modèle original demande encore du code Blender. |
| Autonomie | De la phrase au jeu sans question posée. | La relecture des images reste faite par une IA capable de voir, et elle coûte le plus de temps. |

## Ce que cette production a changé dans le framework

| Sujet | Avant | Maintenant |
| --- | --- | --- |
| Contrôle 3D d'un parc | 769 refus à traiter à la main | Les assemblages prouvés par la mesure sont déclarés seuls, zéro refus à la fin |
| Règles de contrôle | Une boîte ouverte passait pour une toile | Refusée, et refermée par l'atelier |
| Reprise après retouche | Tout le parc à revoir | Seul le bâtiment dont la forme change |
| Images de revue | Rendues même sur un modèle déjà refusé | Rendues une fois les mesures propres |
| Couleurs | Kiosques identiques | Teinte et enseigne propres, concept refusé en cas de sosie |
| Végétation | Espèces figées, sapins dans un canyon | Espèces du thème, aussi autour du parking, avec une marge adaptée à leur envergure |
| Mobilier | Zéro banc sur les quatre jeux d'exemple | De 30 à 34 bancs selon le jeu, avec massifs et objets du thème |
| Pictogrammes | Une balançoire pour tout modèle original | Cinq nouveaux dessins, choix obligatoire |
| Contrôle de l'usine | Tests de l'atelier oubliés | Lancés par `usine controle` |
| Essai des parkings | Une seule palette par modèle | Trois palettes, 81 combinaisons sans défaut |

## Lacunes restantes, par priorité

1. **Mobilier des places.** Le centre des parvis est réservé aux files. Il faut enregistrer les passages réels pendant les épreuves, puis poser des îlots dans les vides mesurés.
2. **Relief autour des bâtiments.** Le sol commun est plat. Des buttes basses hors des chemins rapprocheraient les jeux de Snowlift.
3. **Relecture des images.** C'est l'étape la plus longue. Une comparaison automatique avec la version précédente limiterait la relecture aux vues qui changent.
4. **Téléphone.** Aucune mesure sur un appareil réel.
5. **Employés mobiles.** Un métier qui parcourt le parc donnerait la vie de la dameuse.

![Accueil, parc complet, parking et vedette](preuves/jeu.jpg)

![Six bâtiments en cinq niveaux](preuves/modeles.jpg)

## Fusion avec `main`

`main` est intégré jusqu'à `b59fd03`, rappels Android compris. Les sanitaires suivent sa version : les visiteurs longent les portes. Un seul ajustement a été nécessaire, l'arrêt devant la cuvette, reculé de 12 cm. Les douze bâtiments ont repassé la revue 3D, puis le jeu a été reproduit et revu.

La fusion apporte une ouverture plus vivante : parking aménagé, relief en fond et vue vers le haut à droite. Elle demandait un service payant dès le départ, la cantine est donc ouverte d'emblée.

## Vers une seule phrase

La chaîne fait déjà seule la carte, l'économie, les sons, l'assemblage et la revue du jeu. Deux étapes demandent encore un modèle capable de créer et de voir : dessiner deux à cinq bâtiments originaux, et relire leurs images. Les instructions, les contrôles et les refus expliqués sont dans le dépôt, donc une autre IA peut les suivre sans cette conversation.
