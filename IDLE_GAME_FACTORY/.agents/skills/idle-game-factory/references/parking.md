# Parking

Choisir l’implantation, la structure, les raccords et les extensions selon [tycoon-accueil](../../tycoon-accueil/SKILL.md). Les dix niveaux ci-dessous décrivent le modèle existant. Ils servent de référence de capacité et de circulation. Adapter le modèle au site avant de produire un autre jeu.

![Les dix niveaux](captures/usine/parking-dix-niveaux.jpg)

| Niveau | Modèle | Places |
| --- | --- | --- |
| 1 | Pré aux rondins | 4 |
| 2 | Gravier et clôture en bois | 8 |
| 3 | Enrobé et marquage | 12 |
| 4 | Allée arborée | 14 |
| 5 | Entrée gardée, avec guérite et barrières | 18 |
| 6 | Bornes de recharge | 20 |
| 7 | Ombrières solaires | 22 |
| 8 | Premier étage en bois, avec rampe et ascenseur | 25 |
| 9 | Jardins suspendus | 30 |
| 10 | Grandes terrasses, deux étages, fontaine et passerelle | 31 |

Pour renommer les niveaux selon le thème : `"parking": {"titre": "Parking du port", "noms": [dix noms différents]}`. Les couleurs suivent déjà la palette du jeu.

## Fonctionnement du modèle de référence

- Il est au sud de la route, en bas du premier écran. Les gens traversent au **passage piéton**, dans l'axe de l'avenue du parc.
- Les voitures entrent par l'ouest et ressortent vers l'ouest : elles ne coupent jamais le passage piéton. Seule la navette le croise.
- Une voiture se gare, sa portière s'ouvre, les passagers sortent un par un, marchent jusqu'au parc, puis reviennent **à leur voiture**, qui recule et s'en va.
- Chaque trajet est calculé en entier avant de commencer et ne part que s'il ne rencontrera personne. Les piétons attendent au bord du trottoir, les voitures attendent à leur place. Au-delà de 15 s, la voiture qui attend depuis le plus longtemps sort la première et plus personne n'entre avant elle.
- Un niveau acheté s'ouvre quand plus rien ne bouge dans le parking. Les voitures déjà garées gardent leur place.

## Où c'est

| Fichier | Contenu |
| --- | --- |
| `usine/parking.py` | places, trajets des voitures et des piétons, capacités ; sans Blender, vérifiable seul par `python usine/parking.py` |
| `atelier/grand_parking.py` | les dix modèles, construits autour de ces trajets |
| `Core/ParkSession.Traffic.cs` | la circulation dans le jeu |
| `banc/Epreuves.cs` | les dix niveaux joués en pleine affluence |

Pour changer une place ou un trajet, partir de `usine/parking.py` : le modèle, le jeu et les contrôles lisent les mêmes lignes.

## Contrôles

- `python usine/parking.py` : aucune voiture n'en touche une autre ni ne sort du sol, aucun piéton ne touche une voiture garée.
- Fabrication du modèle : des rayons suivent chaque trajet de voiture et de piéton dans le modèle fini. Un poteau, une barrière ou un buisson sur le passage arrête la production.
- Épreuves : sept minutes par niveau, arrivées forcées, travaux terminés en pleine circulation. L'écart entre deux corps ne passe jamais sous zéro, personne n'attend plus d'une minute.
- Revue : une image par niveau, `8-parking-01.png` à `8-parking-10.png`. Les regarder.
