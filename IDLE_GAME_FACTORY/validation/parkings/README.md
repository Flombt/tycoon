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
