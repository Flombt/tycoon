# Recette de la première partie

Ski Tycoon désigne ici Snowlift Valley 1.3.0. Prendre sa carte de départ et son office du tourisme comme référence de parcours. Les règles d’interface actuelles s’appliquent aux nouveaux jeux.

## Visite guidée incarnée

La [recette de visite interactive](GUIDE-INTERACTIF.md) est obligatoire pour les futurs tycoons. Vérifier le personnage dans le lecteur, ses déplacements et le contrôle de caméra, en plus de la provenance des mouvements et transactions.

## Contrôle de l’ouverture

Depuis le dossier de l’usine, exécuter `python -B validation/premiere-partie/test_ouverture.py` puis `python -B -m usine controle`. Les cas couvrent le service fermé, gratuit, sans palier ou bloqué, le vestiaire obligatoire, l’office unique et le cadrage en 486 × 864, 360 × 640 et 390 × 844.

Sur le lecteur de revue du paquet Park, utiliser `-park-save <profil-vide> -park-review <sortie> -park-arrival-only`. Conserver `1-accueil.png`, `2-office.png` et `revue.json`. Le parcours touche le bâtiment, vérifie le répertoire et les fiches visibles, puis compte les passages sur 180 secondes simulées. Rejouer l’achat séparément avec `-park-first-minute-only` et un autre profil. Une capacité affichée ne prouve pas une vente. Vérifier les temps d’attente si le service est peu fréquenté.

Pour les trois mini-tests, utiliser `python -B -m usine premiere-minute --tout`. Examiner la carte, l’office et le café. Les places y sont décoratives. Comparer les ventes du café et les recettes du transport avant et après amélioration. Pour les jeux à moteur propre, utiliser leurs scénarios Windows. Les constats historiques ci-dessous décrivent les anciennes versions.

## Comparaison et premier achat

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

## Comparer les images du lecteur

Les revues Windows du paquet Park, du premier achat et des trois mini-tests produisent `premiere-image.html` et `premiere-image.json` à côté de la capture. Pour une autre scène ou un contrôle ciblé, lancer `python -B -m usine.premiere_image chemin/1-accueil.png`. Ajouter `--mini` pour une scène avec panneau de commande bas. Utiliser le Python de l’usine avec Pillow.

Comparer le haut, le centre et le bas hors des commandes. Le quadrillage repère des cases presque uniformes, sans noter le style. Une capture inutilisable, horizontale ou quasiment unie échoue. Examiner visuellement les silhouettes coupées, les terrains en attente, les collisions avec les parcours et la lisibilité des cibles. Rejouer avec puis sans animation réduite. La vue `1-ouverture` montre un parc neuf, prêt et vide. Vérifier dans `1-accueil`, prise plus tard, le mouvement de la circulation et de l’activité. Les ventes sur 180 secondes restent un test séparé. Sur les mini-tests, vérifier les cinq captures et les recettes distinctes du transport et du café.

Les trois mini-tests de transport (marina, trains, aéroport) chargent le premier trajet en cours. Un jeu fabriqué ouvre toujours vide. Dans chaque rapport, contrôler que openingMoving et openingWaiting sont positifs et que openingCoins vaut 24. Le compteur de la minute démarre à la première vue jouable. La préparation du scénario ne rapporte aucune pièce. Les contrôles unitaires des trajets restent à leur origine temporelle.

## Direction et envie de continuer

Du bas de l’écran vers le fond du parc, la carte monte vers le haut à droite comme dans Snowlift. Rejeter une montée verticale ou vers la gauche, y compris dans les entraînements, les mini-tests et les vues de reprise. Sur le paquet Park, utiliser `OpeningView` en projection orthographique à 46° et −11,5°. Mesurer à l’écran le sens de l’axe de profondeur au sol après ouverture, recentrage et dézoom. La cible est de 28 pixels à droite pour 100 de montée. Dans une capture PNG, cela signifie que x augmente et que y diminue. Le sens de circulation d’un véhicule ne définit pas la perspective.

Conserver aussi `3-agrandissement.png` si un agrandissement est accessible. Vérifier le gain indiqué sur la carte, l’ouverture de la fiche sans débit, le changement de capacité et le projet présenté dans `2-office.png`. Sur une partie distincte, vérifier le débit unique, puis le passage au niveau suivant après les travaux et la sortie des visiteurs déjà à bord. Par exemple, un bassin occupé pendant 26 secondes peut encore fonctionner à l’ancien niveau après 20 secondes. Sur les trois réseaux, le champ `rightPerRise` de `proof.json` garde la pente projetée.

Montrer la carte sans explication à une personne qui découvre le jeu. Recueillir ses réponses à « Que se passe-t-il ici ? », « Que changerais-tu en premier ? » et « Qu’aimerais-tu ouvrir ensuite ? ». Conserver les observations séparément des résultats de simulation.
