# Recette de la première partie

Ski Tycoon désigne ici Snowlift Valley 1.3.0. Prendre sa carte de départ et son office du tourisme comme référence de parcours. Les règles d’interface actuelles s’appliquent aux nouveaux jeux.

Depuis `IDLE_GAME_FACTORY`, `python -B -m usine comparer <jeu> --jouer` produit la planche et rejoue l’achat sur une sauvegarde temporaire normale. Le lecteur cherche la première offre abordable pendant 60 secondes simulées, vérifie le clic et le débit, puis attend le niveau obtenu. Le solde au clic et celui à la fin des éventuels travaux correspondent à deux instants distincts. Les maquettes et le plan viennent de `usine previsualiser`. [Parcours complet](../../.agents/skills/idle-game-factory/references/premier-jeu.md)

## Comparer deux jeux

1. **Même situation.** Ouvrir les deux lecteurs côte à côte en portrait 486 × 864 sur des sauvegardes neuves en partie normale. Noter la version, le profil et l’événement atteint. Capturer avant de déplacer la caméra. Le temps simulé peut avancer pendant la comparaison.
2. **Comparer les fonctions.** Repérer l’arrivée, le parking ou son équivalent, la première activité déjà ouverte, le point d’information, le solde et les commandes du bas. Vérifier que les bâtiments et les chemins se lisent sur la carte et que les commandes donnent accès aux bonnes fiches. Adapter la forme et les noms au thème.
3. **Vérifier le parcours complet.** Toucher le repère physique, choisir une installation dans Parc, revenir à la liste, puis retrouver la même fiche par la carte. Vérifier le retour et la position de défilement. Le recentrage doit ramener au cadrage de départ.
4. **Suivre une décision.** Relever le premier achat accessible, son prix et son effet. Sur un profil d’essai, défiler dans sa fiche, vérifier le solde, puis acheter une seule fois. Distinguer les recettes normales du débit de l’achat.
5. **Comparer une transition dans le temps.** Observer un visiteur, un groupe ou une rotation au début et à l’arrivée. Comparer les phases visibles à l’état de jeu. Une foule décorative et une trace de simulation ont une valeur de preuve différente.
6. **Vérifier le petit portrait.** Après la passe côte à côte, vérifier le premier écran et l’annuaire dans un petit format portrait, avec la zone sûre et les gestes tactiles sur appareil si disponible. Consigner ce qui a été réellement testé.

## Ce que les premières comparaisons ont changé

| Comparaison | Observation jouée | Règle commune |
| --- | --- | --- |
| Ski Tycoon | Le chalet fléché ouvre les chantiers et cadre le lieu. | Donner un accès physique au répertoire dès la carte de départ. |
| Clairvent Aéroport | Le terminal visible s’ouvre par le menu Terminal. La carte ne déclenche pas la fiche. Une ligne achetable ressort avec un prix clair, et le suivi de vol montre des phases réelles. | Toute installation identifiable en ouverture doit mener à sa fiche depuis la carte ou son repère. Montrer la première décision viable et l’effet d’une rotation. |
| La Belle Étoile | Parc ouvre la Porte d’embarquement. Le retour restitue la liste. La porte ouvre la même fiche sur la carte. | Réutiliser Parc et les identifiants des fiches pour le point d’information. Garder les deux accès raccordés au même état. |
| Les Lignes d’Aubier | Réseau et la carte ouvrent la même fiche de gare. La fiche donne accès à la desserte et au suivi de la rame. Les gares se trouvent sous les chantiers et la fermeture ramène à la carte. | Placer les destinations ouvertes avant les chantiers, restituer la liste au retour et relier la fiche au service actif. |
| Port d’Azur | Les trois premiers achats changent le nombre de passagers, le tarif ou l’heure du premier retour. La Gelateria affiche davantage de places après agrandissement alors que le service reste individuel. | Comparer les achats du jeu livré à un témoin sans achat. Sur les services, vérifier la capacité simultanée sous charge avant de l’afficher. |

Le point d’information emploie la palette du lieu et une enseigne lisible. Son emprise est réservée avant le mobilier et la végétation, à portée de l’entrée. Il ouvre Parc. Sur un jeu avec un HUD personnalisé, reprendre ce parcours et le vérifier dans son propre lecteur.

Un écart remonte dans la fabrique quand il change une décision, un parcours, une mesure ou la lisibilité dans plusieurs thèmes. Conserver l’habillage, la terminologie et l’économie propres au jeu dans son dossier. Pour chaque changement partagé, conserver dans la fiche le cas qui a échoué, sa cause et la vérification après correction.

Les modèles sur mesure peuvent partager un module local dans `Fabrique/modeles/`. La revue de La Belle Étoile a éprouvé cette convention en chargeant son catalogue avant d’exporter les modèles communs.

La Belle Étoile fournit aussi deux options de décor à réutiliser. `ambiance.monde.dalle` teinte le liseré d’une plateforme sur fond étoilé. `ambiance.decor.lisiere` choisit les modèles hors de la zone aménagée, par exemple des satellites. Les concepts terrestres gardent leur réglage de sol et leur lisière habituels.

Pour une carte avec des gares, des dessertes ou des véhicules qui partagent un passage, appliquer aussi la [recette des réseaux de transport](RESEAUX-DE-TRANSPORT.md).

## Contrôle ciblé de l’annuaire

La revue Windows de la fabrique couvre le point d’information au démarrage, l’ouverture de la fiche de l’entrée et le retour à l’annuaire avec le solde intact. Pour rejouer seulement ce parcours sur un lecteur de revue, indiquer un dossier de sauvegarde d’essai neuf et un dossier de résultats distinct.

```powershell
.\Builds\Revue\Tycoon.exe -park-save "C:\Temp\partie-neuve" -park-review "C:\Temp\preuve-annuaire" -park-directory-only
```

[Repères visuels du ski](../../.agents/skills/idle-game-factory/references/snowlift.md) · [Choix des essais](../../.agents/skills/idle-game-factory/references/essais.md)

## Départ des manèges et cadrans

Pour un jeu avec un manège collectif d’au moins trois places au premier niveau, depuis la racine du dépôt avec .NET 10, effectuer ce contrôle sans ouvrir Unity.

```sh
dotnet run --project IDLE_GAME_FACTORY/validation/premiere-partie/Cycles/Cycles.csproj -- "<jeu>/Fabrique/Site.json"
```

Le contrôle couvre la reprise, l’arrivée au dernier pas, le départ à plein, la caisse individuelle et le client trop éloigné pour rejoindre le groupe. Il ne modifie aucune sauvegarde. Pour les captures, ajouter `-park-exploration-only` à la commande du lecteur de revue utilisant `-park-review <sortie> -park-save <dossier-neuf> -park-volume 0`. Examiner les cadrans circulaires en gros plan et l’absence d’empilement en panorama. Vérifier la lisibilité des extensions, le raccord des voies et le zoom dans les deux sens.
