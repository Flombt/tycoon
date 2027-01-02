# Validation du paysage

Ces relevés datent du premier lot, avant les huit milieux de `compositions.py` et le resserrement des seuils : 32 % au plus pour un même arbre et 14,5 m au plus pour un vide. Les deux paysages cités ici ne passeraient plus.

Contrôles du 30 décembre 2026, sous Windows, dans deux vrais jeux compilés avec Unity 6000.2.13f1 : Les Salines du Phare et un parc d’escalade.

## Vu et mesuré dans le jeu

| Contrôle | Salines du Phare | Massif calcaire |
| --- | --- | --- |
| Plantes et rochers debout au départ | 4 598 | 10 532 |
| Modèles différents | 33 | 23 |
| Arbre le plus fréquent | 39 à 40 % des arbres | 24 à 25 % |
| Plus grand vide sans arbre, rocher ni buisson | 15,9 m de rayon | 14,8 m |
| Plus grand jeu entre un pied et le sol | 0,16 m | 0,18 m |
| Défauts | 0 | 0 |

Un défaut est une plante sur un passage, une route, un bassin ou un bâtiment, une plante qui flotte, qui en traverse une autre ou qui masque un passage, un visiteur en marche dans une plante, un arbre à plus de 45 % du total ou un vide de plus de 18 m. Un jeu sans paysage est lui-même un défaut.

- Salines : 18 états contrôlés, avec les achats dans un autre ordre et le parking du niveau 2 au niveau 10.
- Parcelle : version actuelle, nouveau décor avant achat et après achat, [au même cadrage](Vues/salines_parcelle.jpg). Même suite pour le [massif](Vues/massif_parcelle.jpg).
- Zoom [normal](Vues/salines_normal.jpg), [large](Vues/salines_large.jpg) et [quatre coins](Vues/salines_pourtour.jpg) au zoom le plus large.
- Travelling regardé image par image : aucun bord vide.
- Jeu neuf : la composition de départ des Salines, posée sur la carte du parc d’escalade, donne 0 défaut.
- Retouche à la main : 13 contrôles sur 13. Aucune des 4 295 plantes situées à plus de 28 m des gestes n’a changé.

## Coût du décor

Parc complet, 486 × 864, sur le PC de développement. Valeurs avant → après. Une autre application Unity tournait pendant ces relevés : comparer les écarts, pas les valeurs absolues.

| Vue | Rendu médian | Appels de dessin | Triangles |
| --- | --- | --- | --- |
| Salines, zoom normal | 1,96 → 2,69 ms | 81 → 151 | 565 830 → 362 461 |
| Salines, zoom large | 2,18 → 2,76 ms | 130 → 202 | 620 454 → 277 910 |
| Salines, zoom maximal | 2,65 → 3,15 ms | 135 → 204 | 1 309 554 → 457 034 |
| Massif, zoom normal | 1,88 → 2,23 ms | 63 → 107 | 331 482 → 360 645 |
| Massif, zoom maximal | 2,39 → 3,19 ms | 110 → 164 | 490 770 → 835 092 |

Les triangles baissent nettement dans les Salines, dont l’ancien palmier était lourd. Les appels de dessin augmentent partout, car il y a plus de modèles différents. Le massif coûte plus cher qu’avant au zoom le plus large.

## Limites

- Aucun essai sur téléphone. Mesurer un appareil modeste avant une sortie mobile, en commençant par le massif au zoom le plus large.
- La mémoire lue est restée constante d’un essai à l’autre : ce relevé ne permet pas de conclure.
- L’outil de retouche a été vérifié par un essai automatique dans Unity, pas à la souris.
- Le bout de rue qui attend le prochain bâtiment existait déjà. Il peut laisser deviner une direction d’agrandissement.
- Pas encore de modèles enneigés.
