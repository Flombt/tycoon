# Parking

L’étape `concept` choisit un parking dans la bibliothèque, puis le fige dans `Fabrique/parking.json`. Le [skill Parking](../../tycoon-parking/SKILL.md) dit comment orienter ce choix, imposer un plan ou en ajouter un. L’arrivée complète suit [tycoon-accueil](../../tycoon-accueil/SKILL.md).

![Une configuration par famille, au niveau 10](captures/parkings/familles.jpg)

## Neuf familles, 28 configurations

Mesures en taille moyenne, route comprise. Les tailles compacte et grande changent le nombre de places et l’emprise.

| Configuration | Places, du niveau 1 au niveau 10 | Emprise | Vue |
| --- | --- | --- | --- |
| Parking étendu · Grand mail (`etendu/grand-mail`) | 8 à 43 | 42 × 24 m | [planche](captures/parkings/etendu.jpg) |
| Parking étendu · Mail droit (`etendu/mail-droit`) | 8 à 42 | 32 × 33 m | trois allées face à face, contour rectangulaire à chaque niveau |
| Parking étendu · Boucle en épis (`etendu/epis`) | 8 à 43 | 43 × 26 m | [planche](captures/parkings/etendu.jpg) |
| Parking étendu · Quartiers décalés (`etendu/quartiers`) | 8 à 40 | 46 × 24 m | [planche](captures/parkings/etendu.jpg) |
| Parking souterrain · Cour basse (`souterrain/cour-basse`) | 8 à 40 | 43 × 38 m | [planche](captures/parkings/souterrain.jpg) |
| Parking souterrain · Patio rond (`souterrain/patio`) | 8 à 42 | 59 × 39 m | [planche](captures/parkings/souterrain.jpg) |
| Parking souterrain · Faille plantée (`souterrain/faille`) | 8 à 40 | 42 × 42 m | [planche](captures/parkings/souterrain.jpg) |
| Parking à étages · Tour hélice (`etages/helice`) | 8 à 42 | 39 × 14 m | [planche](captures/parkings/etages.jpg) |
| Parking à étages · Plateau en gradins (`etages/gradins`) | 8 à 42 | 42 × 26 m | [planche](captures/parkings/etages.jpg) |
| Parking à étages · Double couronne (`etages/colisee`) | 8 à 43 | 53 × 28 m | [planche](captures/parkings/etages.jpg) |
| Parking en terrasses · Restanques (`terrasses/restanques`) | 8 à 42 | 44 × 28 m | [planche](captures/parkings/terrasses.jpg) |
| Parking en terrasses · Amphithéâtre (`terrasses/amphitheatre`) | 8 à 43 | 42 × 36 m | [planche](captures/parkings/terrasses.jpg) |
| Parking en terrasses · Demi-niveaux (`terrasses/espalier`) | 8 à 42 | 48 × 28 m | [planche](captures/parkings/terrasses.jpg) |
| Parking de montagne · Lacets (`montagnard/lacets`) | 8 à 42 | 49 × 25 m | [planche](captures/parkings/montagnard.jpg) |
| Parking de montagne · Galeries pare-neige (`montagnard/paravalanche`) | 8 à 41 | 43 × 38 m | [planche](captures/parkings/montagnard.jpg) |
| Parking de montagne · Tour du piton (`montagnard/piton`) | 8 à 41 | 57 × 29 m | [planche](captures/parkings/montagnard.jpg) |
| Parking du port · Quais parallèles (`portuaire/quais`) | 8 à 40 | 44 × 31 m | [planche](captures/parkings/portuaire.jpg) |
| Parking du port · Jetées (`portuaire/jetees`) | 8 à 42 | 46 × 36 m | [planche](captures/parkings/portuaire.jpg) |
| Parking du port · Tour du bassin (`portuaire/bassin`) | 8 à 43 | 55 × 32 m | [planche](captures/parkings/portuaire.jpg) |
| Parking futuriste · Anneaux (`futuriste/anneaux`) | 8 à 42 | 51 × 43 m | [planche](captures/parkings/futuriste.jpg) |
| Parking futuriste · Alvéoles (`futuriste/alveoles`) | 8 à 42 | 51 × 43 m | [planche](captures/parkings/futuriste.jpg) |
| Parking futuriste · Aile delta (`futuriste/delta`) | 8 à 42 | 43 × 34 m | [planche](captures/parkings/futuriste.jpg) |
| Docks orbitaux · Couronne (`orbital/couronne`) | 8 à 42 | 57 × 33 m | [planche](captures/parkings/orbital.jpg) |
| Docks orbitaux · Bras d’amarrage (`orbital/bras`) | 8 à 41 | 41 × 42 m | [planche](captures/parkings/orbital.jpg) |
| Docks orbitaux · Étoile (`orbital/etoile`) | 8 à 43 | 51 × 38 m | [planche](captures/parkings/orbital.jpg) |
| Parking végétalisé · Verger (`vegetalise/verger`) | 8 à 41 | 49 × 32 m | [planche](captures/parkings/vegetalise.jpg) |
| Parking végétalisé · Clairières (`vegetalise/clairieres`) | 8 à 42 | 54 × 45 m | [planche](captures/parkings/vegetalise.jpg) |
| Parking végétalisé · Canopée (`vegetalise/canopee`) | 8 à 42 | 36 × 44 m | [planche](captures/parkings/vegetalise.jpg) |

Chaque planche montre les niveaux 1, 3, 5, 7 et 10. Chaque niveau ajoute des places, un tronçon de voie ou un équipement visible : portail, couvertures, guérite, bornes, repère de la famille, plantations.

Pour nommer les niveaux selon le thème : `"parking": {"titre": "Parking du port", "noms": [dix noms différents]}`. Les couleurs suivent la palette du jeu.

## Comment le choix se fait

Le relief écarte les familles impossibles. L’espace disponible fixe la taille, et un plan qui déborde est refusé. L’affluence fixe le nombre de places, environ une pour sept visiteurs en plus d’un socle de douze. Le thème départage, puis les plans déjà pris par les jeux voisins perdent des points. `python -m usine parkings choisir JEU` affiche le résultat, ses raisons et les trois suivants.

Sans `parking.terrain`, le relief se déduit des mots du thème. Un relief écrit dans le concept l’emporte.

## Ce que le parking apporte au reste du parc

- La carte réserve l’emprise finale dès le premier niveau, sans l’annoncer à l’écran.
- La route se courbe de part et d’autre, à distance des bâtiments. Sa partie droite couvre le parking et l’arrêt de la navette.
- Un parking souterrain ou portuaire ouvre le sol du décor dans ses `fosses`. Le modèle y pose ses murs, son fond ou son eau.
- Les visiteurs traversent au passage piéton, dans l’axe de l’avenue. Les voitures ne coupent jamais ce passage, seule la navette le croise.

## Circulation

- Une voiture se gare, sa portière s’ouvre, les passagers marchent jusqu’au parc, puis reviennent à leur voiture.
- Un trajet se calcule en entier et ne part que s’il ne rencontre personne. Un piéton qui attend depuis 20 s passe avant les voitures qui n’ont pas démarré.
- Une place garde son emplacement et ses trajets à tous les niveaux suivants. Une extension s’ouvre donc sans arrêter la circulation. Si des trajets changent, comme dans le parking classique, le moteur attend que tout s’arrête.

## Parking classique

Les jeux déjà fabriqués gardent le leur : `"modele": "classique"`. Il compte dix modèles, de 4 à 31 places, avec deux étages.

![Les dix niveaux du parking classique](captures/usine/parking-dix-niveaux.jpg)

## Où c’est

| Fichier | Contenu |
| --- | --- |
| `usine/parkings/catalogue.py` | plans, niveaux et tailles des 28 configurations |
| `usine/parkings/trace.py` | voies, places, manœuvres et marche réelle, sans Blender |
| `usine/parkings/selection.py` | choix et allure selon le concept |
| `usine/parkings/controle.py`, `circulation.py` | contrôle des plans, essai dans le vrai moteur |
| `atelier/parkings3d.py` | modèles Blender construits autour des plans |
| `usine/parking.py`, `atelier/grand_parking.py` | parking classique |
| `Core/ParkSession.Traffic.cs` | circulation dans le jeu |

## Contrôles

| Contrôle | Commande | Ce qu’il prouve |
| --- | --- | --- |
| Plans | `python -m usine parkings controle` | pentes, virages, hauteurs, manœuvres, stabilité des places, différence entre les plans |
| Circulation | `python -m usine parkings circulation --taille grand` | le vrai moteur, parc plein, dix niveaux et travaux en pleine affluence : aucun contact |
| Modèles | à chaque fabrication, et `python -m usine parkings modeles` pour trois habillages par plan | des rayons suivent chaque trajet dans le modèle fini, le sol est là dessous, chaque niveau se distingue du précédent, moins de 70 000 triangles |
| Unity | [essai des parkings](../../../../validation/parkings/README.md) | les mêmes trajets contre les triangles importés |
| Revue du jeu | `8-parking-01.png` à `8-parking-10.png` | ce que voit le joueur. Les regarder |

Les résultats de référence sont dans l’[essai des parkings](../../../../validation/parkings/README.md).
