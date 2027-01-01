# Snowlift Valley — atelier final Guide V5

Lot de référence testé dans une copie Windows 1.3.0, cumulant l'accueil V1/V2, les achats séparés V3, la mise en scène V4 et la visite à pied V5. `Sources/` conserve les fichiers modifiés pertinents (chemins relatifs à Assets/Snowlift) et les métadonnées des nouveaux scripts ; `Tests/` les recettes sources. Ce n'est pas une distribution du jeu ni un patch à écraser sans comparaison. Rapprocher ces fichiers de la version cible et préserver les travaux parallèles ; vérifier les dépendances (scène, assets, moteur, shaders et API). Les versions intermédiaires, sauvegardes, fichiers générés, DLL, exécutables et journaux privés ne sont pas publiés. Les scripts QA doivent être compilés à part, jamais activés en production. La V5 utilisait SNOWLIFT_GUIDE_WALK_REVIEW pour la recette dédiée.

## Défauts et changements

- V1/V2 : joueur perdu au premier lancement ; guide volontaire, faits de simulation, progression et persistance, expiration après cinq minutes jouées.
- V3 : poste pisteurs, Bleue et téléski jaune liés par une clé d'achat. Trois commandes distinctes, prix 500 / 1200 / 1800, Bleue prérequise pour téléski ; migration V19 conservant les installations historiques sans nouveau prélèvement. Office : 14 projets, vrais tarifs en essai, catalogue et conditions, aucun achat en consultation.
- V4 : interfaces successives trop statiques ; observations sur carte, repères cliquables et caméra volontaire.
- V5 : Léa incarnée en 3D, tenue turquoise, bonnet or, gestes, marche articulée et attente. Dix-huit points, dix-sept tronçons, six arrêts. Le personnage n'entre pas dans la simulation. La caméra cède aux gestes ou fiches, peut reprendre par toucher ou repère. Le dialogue ne contient plus de portrait. Le mode réduit moteur reste statique et immédiat ; ne pas réintroduire les entrées de réglages retirées à la demande du joueur. Un défaut de glisse a été détecté par QA : Place réinitialisait la phase chaque image ; appeler Pose en continu, Place seulement au placement/snap.

## Preuves réellement obtenues

| Contrôle | Résultat |
| --- | --- |
| GuideFlow | 28 PASS |
| GuideSim | 13 PASS |
| BlueSeparate | 24 PASS |
| Graphe V5 | 36 liaisons et inverses PASS |
| Windows 486 × 864 | visite intégrale, pan/reprise, slalom, mode réduit, office, fin ; deux descentes, débit volontaire unique de 12 pièces (tick 2714, 93,6 s) |
| Windows 360 × 640 | toucher du buste après pan, reprise, salut, achat et passage ; débit unique 12 pièces (tick 953, 35 s) |

Limites : Android, 390 × 844, texte agrandi, reprise intersessions et évitement dynamique exhaustif non vérifiés pour V5. Les prix et routes de ski ne sont pas des valeurs par défaut pour les autres thèmes. La [recette commune](../../../IDLE_GAME_FACTORY/validation/premiere-partie/GUIDE-INTERACTIF.md) impose la visite adaptée dès le concept et sa preuve dans le futur lecteur. 
