# Snowlift Valley 1.3.0 — hors ligne, offres et démarrage progressif

> **Version à jour :** après HorsLigne puis OffresPremium, appliquer [Interface30](../Interface30/README.md). Les anciennes quantités et commandes ci-dessous sont historiques ; les nouvelles offres sont de 30 visiteurs après achat et ouverture de l’arrêt, sans commande publique de 200 visiteurs.

Correctif sur copies de projets, sans écrasement des carrières ni des sources initiales. Le paquet versionné contient des deltas texte avec empreintes SHA-256, pas les projets Unity, les exécutables ou les sauvegardes.

## Appliquer

- Windows : source complète après [Circulation](../Circulation/README.md).
- Android : source complète SnowliftValley-Android-1.3.0 (édition publique), avant ce correctif.

```text
python -B Integrations/Snowlift/HorsLigne/appliquer.py SOURCE DESTINATION --platform Windows
python -B Integrations/Snowlift/HorsLigne/appliquer.py SOURCE DESTINATION --platform Android
```

Utiliser une destination neuve. Ajouter `--verify-only` à la commande avec la source seule pour vérifier les empreintes sans écriture (15 fichiers Windows, 27 Android). Compiler avec la version Unity correspondante. Le lecteur Windows peut utiliser la DLL managée recompilée avec le lecteur d'origine compatible ; ce n'est pas une nouvelle compilation des ressources Unity.

## Règles

- Carrière neuve à 100 €, parking vide ; première voiture au tick 11, vitesse et voie droite inchangées.
- Après stationnement, les délais de démarrage pour les voitures 2 à 8 sont 5, 27, 29, 31, 31, 31 et 30 s. Ensuite 12, 8, 5 s puis cadence normale de 2,8 s. Les extensions achevées réduisent le supplément et les évolutions de vitesse conservent leur coefficient. La règle est persistée dans les nouvelles carrières ; aucune modification rétroactive des anciens profils.
- Sauvegarde locale toutes les cinq secondes de jeu (150 ticks), enregistrement des décisions importantes, suspension et fermeture. Écritures atomiques, copie de reprise, reprise d'écriture après erreur. Si l'archive ne peut pas être ouverte, avertir de la session provisoire. Retirer la commande manuelle.
- Une offre vidéo illustrée à la fois, somme ou 50 visiteurs, compte à rebours. Cinq minutes de visibilité réelle, puis cinq minutes de repos commun après refus, expiration ou collecte. Le portefeuille conserve cette échéance et alterne les événements éligibles. Les fenêtres et approches ne consomment pas la visibilité. Le joueur peut masquer les offres.
- Démo Windows explicite ; édition publique Android sans provider configuré : aucune publicité fictive. Jeu et données nécessaires locaux.

## Validation

- Compilation C# des scripts Windows, Android avec `SNOWLIFT_PUBLIC`, et framework commun : réussite. Ce n'est pas une compilation Unity complète ni un AAB.
- Contrôles Mono : 10 contrôles circulation, 12 contrôles du démarrage par variante et 13 contrôles des offres par variante Windows, Android et portefeuille commun (73 contrôles). Première apparition 11, stationnements aux ticks 200, 575, 1598, 2681, 3812, 4931, 6062, 7187 ; 8 places en 239,57 s (3 min 59,6 s) sans départ ni achat. Reprise pendant le délai entre deuxième et troisième voiture.
- Lecteur Windows : capture d'ouverture à 100 €, parking vide ; captures cartes hélicoptère et car (car sur banque de recette synthétique, pas une attribution publicitaire). Vérification des dimensions et libellés, sans requête réseau de publicité.
- Recette sauvegarde : révisions durables à 0, 150, 300, 450, 600, 725 et 875 ticks (une transition d'offre synchrone à 725). CRC valide. Arrêt forcé **de la seule instance de recette**, relance au tick 875 avec exactement 160 €, enregistrement ensuite au tick 1025 puis fermeture. Les quelques dernières secondes non encore écrites peuvent être perdues lors d'un arrêt violent.
- Tests Unity PlayMode ajoutés/actualisés (cadence, erreur disque, achats, réglages sans bouton), non exécutés. La licence/chaîne de build Unity complète n'a pas été validée ici. Pas de test physique du mode avion Android ni de produit publicitaire réel, à réaliser sur appareil avant publication magasin. Les liens web facultatifs ne doivent pas empêcher de jouer.

Les règles communes sont inscrites dans les skills retour, événements, publicités, accueil et interface, ainsi que dans le portefeuille et les contrôleurs partagés. Voir le [registre des défauts](../../../IDLE_GAME_FACTORY/defauts.json).
