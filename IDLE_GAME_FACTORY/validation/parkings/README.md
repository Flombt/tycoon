# Essai des parkings

Trois essais se complètent. Chacun a trouvé des défauts que les autres ne voyaient pas.

| Essai | Commande, depuis `IDLE_GAME_FACTORY` | Durée |
| --- | --- | --- |
| Plans et vrai moteur, parc plein | `python -m usine parkings controle` puis `python -m usine parkings circulation --taille grand` | 20 s, puis 2 min |
| Modèles, trois habillages par plan | `python -m usine parkings modeles` | 6 min |
| Triangles importés dans Unity | `python -B validation/parkings/lancer.py --sortie DOSSIER_NEUF` | 3 min |

Ajouter des plans à la fin des commandes pour n’en contrôler que quelques-uns : `souterrain/patio etages`.

## Ce que fait l’essai Unity

`lancer.py` fabrique les modèles, prépare un projet jetable et y importe les FBX avec les réglages du jeu. `EssaiParkings.cs` joue ensuite `ParkSession` pendant cinq minutes de jeu par niveau : arrivées forcées, puis départ de tous les visiteurs. À chaque pose nouvelle, la caisse de la voiture et le corps du marcheur sont testés contre les triangles du modèle proche. Un rayon vérifie aussi le sol sous les roues et sous les pieds, dans les rampes et aux étages.

Sans `--refs`, un plan par famille est essayé, aux niveaux 1, 5 et 10. Le projet d’essai n’a ni son, ni fenêtre, ni partie du joueur.

Deux témoins rendent l’essai crédible : un mur posé sur un trajet et un sol retiré doivent être vus. S’ils sont manqués, l’essai échoue.

| Fichier | Contenu |
| --- | --- |
| `resultat.json` | par plan et par niveau : places, voitures, poses testées, écart minimal, défauts |
| `Unity.log` | journal de Unity |
| `Projet/` | projet à ouvrir pour regarder un défaut |

Limites : le marcheur n’est pas testé dans une cabine d’ascenseur, le contrôle des plans vérifie qu’elle ne barre aucune allée. Les feuillages comptent comme des obstacles pleins. Les visiteurs assis dans la navette ne sont pas suivis.

## Résultats de référence, 30 décembre 2026

Unity 6000.2.13f1 et Blender 5.3.1, sous Windows.

| Essai | Étendue | Résultat |
| --- | --- | --- |
| Plans | 27 plans, 3 tailles, 10 niveaux | aucun défaut |
| Vrai moteur, taille grande | 27 plans, 10 niveaux, travaux en pleine affluence | aucun contact, 33 s d’attente au plus au passage piéton |
| Modèles | 27 plans, 3 habillages, 10 niveaux | aucun trajet traversé, 70 000 triangles au plus |
| Trajets dans Unity | 27 plans, niveaux 1, 5 et 10 : 1 876 voitures, 67 455 poses de voiture, 114 622 poses de marcheur | aucun contact, les deux témoins sont vus |
| Jeu compilé | parc aquatique, port choisi automatiquement, revue complète | aucun défaut relevé |
| Parking classique | trois exemples, moteur modifié | aucun contact, 20 s d’attente au plus |

Défauts trouvés par l’essai Unity, puis corrigés : une cabine d’ascenseur sur l’allée du rez-de-chaussée, un garde-corps frôlé par une voiture, des pieds enfoncés de 35 cm en haut des escaliers. Le contrôle Blender les refuse ou les évite désormais.

Non couvert : un jeu complet compilé pour chacune des neuf familles, un téléphone réel, les tailles compacte et grande dans Unity. Mesures du 30 décembre 2026 sur cette révision : `ferme` passe l’économie et les épreuves. `fete-foraine` passe l’économie, mais le car d’excursion ramène 48 passagers sur 50 dans les 45 minutes de l’épreuve (39 avec l’ancien moteur). `parc-aquatique` passe les épreuves, avec 50 s d’attente au plus pour sortir du parking, mais reste refusé à l’économie : 100 s sans achat possible au début, pour 90 s permises. Dans un parc très fréquenté, l’atrium souterrain `souterrain/patio` dépasse encore 60 s de sortie : l’épreuve le refuse alors.
