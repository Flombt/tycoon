# Essai des parkings

Trois essais se complètent. Chacun a trouvé des défauts que les autres ne voyaient pas.

| Essai | Commande, depuis `IDLE_GAME_FACTORY` | Durée |
| --- | --- | --- |
| Plans et vrai moteur, parc plein | `python -m usine parkings controle` puis `python -m usine parkings circulation --taille grand` | 20 s, puis 2 min |
| Modèles, trois habillages par plan | `python -m usine parkings modeles` | 6 min |
| Jeu existant, ses propres dix paliers | `python -B validation/parkings/lancer.py --jeu "<jeu>" --sortie DOSSIER_NEUF` | selon le projet |
| Catalogue, triangles importés dans Unity | `python -B validation/parkings/lancer.py --sortie DOSSIER_NEUF` | 3 min |

Ajouter des plans à la fin des commandes pour n’en contrôler que quelques-uns : `souterrain/patio etages`.

## Ce que fait l’essai Unity

`lancer.py` fabrique les modèles, prépare un projet jetable et y importe les FBX avec les réglages du jeu. `EssaiParkings.cs` joue ensuite `ParkSession` pendant cinq minutes de jeu par niveau : arrivées forcées, puis départ de tous les visiteurs. À chaque pose nouvelle, la caisse de la voiture et le corps du marcheur sont testés contre les triangles du modèle proche. Un rayon vérifie aussi le sol sous les roues et sous les pieds, dans les rampes et aux étages.

Avec `--jeu`, la copie reprend le site du parc et les FBX déjà produits. Sans `--jeu`, le catalogue construit les modèles des plans choisis avec `--refs` ou un plan par famille par défaut aux niveaux 1, 5 et 10. Le projet d’essai n’a ni son, ni fenêtre, ni partie du joueur.

À **chaque palier**, un mur est ajouté sur un trajet libre et le sol est retiré sous une pose réellement appuyée. Un troisième témoin garde uniquement le sol sous le centre du véhicule. Les trois défauts doivent être détectés, même si le plan reste plat. Exiger `sondesRoues + horsRueRoues = 4 × posesVoiture` et `appuisRoues = sondesRoues`. Les échantillons côté rue sont comptés séparément. Un témoin manqué sur un seul palier fait échouer l’essai. Les compteurs `appuisVoiture` et `appuisMarcheur` doivent correspondre aux poses contrôlées hors cabines.

| Fichier | Contenu |
| --- | --- |
| `resultat.json` | par plan et par niveau : places, voitures, poses testées, écart minimal, défauts |
| `Unity.log` | journal de Unity |
| `Projet/` | projet à ouvrir pour regarder un défaut |

Limites : le marcheur n’est pas testé dans une cabine d’ascenseur, le contrôle des plans vérifie qu’elle ne barre aucune allée. Les feuillages comptent comme des obstacles pleins. Les visiteurs assis dans la navette ne sont pas suivis.

## Contrôle des appuis au sol

L’ancienne vérification ne lançait les rayons qu’à plus de 30 cm de hauteur. Son témoin global pouvait être satisfait par un seul étage. Pour détecter une régression, isoler `--refs vegetalise/verger --taille compact --niveaux 1 2 3 4 5 6 7 8 9 10`, puis relancer la sélection par défaut sur un second dossier neuf.

Le contrôle par pivot avait trouvé 6 482 poses de voiture et 12 322 de marcheur sur une scène compactée de référence. Elle ne reproduisait pas les dix fichiers du parc. Les mesures suivantes utilisent quatre points par voiture et les trois témoins.

| Cas vérifié dans Unity | Paliers | Poses de voiture | Poses de marcheur | Roues appuyées sur le modèle | Points côté rue |
| --- | ---: | ---: | ---: | ---: | ---: |
| `--jeu` sur Montgolfières du Miel | 10 | 5 464 | 11 005 | 21 710 / 21 710 | 146 |
| Neuf familles, niveaux 1, 5 et 10 | 27 | 22 416 | 38 269 | 88 736 / 88 736 | 928 |
| Stationnement en épi après correction des virages | 10 | 9 949 | 17 804 | 39 307 / 39 307 | 489 |

Le plan en épi est aussi présent dans les neuf familles. Ne pas additionner ces échantillons. Les quatre contrôles de roue avaient détecté quatre appuis manquants dans deux virages. Une fois la dalle corrigée, les trois témoins échouent comme prévu à chaque niveau et la géométrie d’origine passe.

## Résultats historiques avant les sondes de roue, 30 décembre 2026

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

Non couvert : un jeu complet compilé pour chacune des neuf familles, un téléphone réel, les tailles compacte et grande dans Unity. Mesures du 30 décembre 2026 sur la révision historique : `ferme`, `fete-foraine` et `parc-aquatique` passent l’économie et les épreuves. Pire attente pour sortir du parking : 31, 31 et 50 s. Le car d’excursion revient en 41, 44 et 44 minutes avec l’ancienne limite de 45 minutes : la marge est faible, une retouche des modèles ou des trajets peut suffire à la dépasser. Dans un parc très fréquenté, l’atrium souterrain `souterrain/patio` dépasse encore 60 s de sortie : l’épreuve le refuse alors.
