# Orbitri

Tycoon d'une station de tri de déchets spatiaux. Ouvrir `index.html` d'un double-clic : ni installation, ni serveur, ni réseau. Il faut un navigateur avec WebGL 2.

## Jouer

Les barges apportent des débris, le Portique les identifie, sept lignes les recyclent, les fusées emportent les produits et rapportent l'argent. Ce qui n'est pas trié finit à l'Incinérateur, pour presque rien.

- **Toucher un débris coloré** sur le tapis : il est sauvé à la main, au même prix qu'en machine.
- **Toucher une machine** : sa fiche et ses améliorations. Garder le doigt sur le bouton vert enchaîne les achats.
- **Usine** : nouvelles lignes et nouveaux modules. **Carnet** : objectifs et 16 trouvailles (+1 % de gains chacune).
- Glisser, pincer ou molette pour la vue ; flèches, `+`, `-` et Échap au clavier.
- Plus on trie, plus la brume se lève sur la planète. Quand les sept lignes sont au niveau 3, une nouvelle orbite s'ouvre (+50 % de gains).

Une partie complète dure environ 2 h 40 en jouant activement, 4 h 10 en jouant peu (simulations).

## Version Unity

`unity/Jouer.command` lance le même jeu compilé avec Unity 6000.2.13f1 : mêmes règles, prix, textes, modèles et sons, avec sa propre sauvegarde. La version web reste la référence. Compilation, contrôles et ce qui n'a pas été vérifié : `unity/START_HERE.md`.

## Mise à jour du 01/01/2027

Points du dépôt `Flombt/tycoon` jusqu'à la révision `74f8ed7` (commit 116), revus et corrigés à l'identique dans les deux versions :

- **Départ** : la station est prête et vide, rien n'est simulé avant la première image (40 secondes l'étaient). La première barge est à quai en 3,8 s, puis les arrivées sont irrégulières : 13 s en moyenne, plus espacées quand le tapis se remplit.
- **Premier achat** : il fait toujours brûler moins de débris et en fait trier plus que l'attente.
- **Barges** : chacune garde son couloir, à l'aller comme au retour. Elles se traversaient (410 croisements relevés en 15 minutes, Quai au niveau 10, aucun maintenant). Jamais plus de 31 s sans arrivée sur les 30 minutes simulées aux niveaux 1, 2, 3, 5 et 10.
- **Enseigne** : le nom de la station est écrit sur l'entrée, accents compris, et suit le nom choisi dans les réglages. Rien ne le cache.
- **Bâtiments** : la tour et l'Incinérateur ont un soubassement, des angles, des menuiseries et deux teintes ; la tour a une porte vitrée sous auvent. Un emplacement réservé marque chaque ligne à venir.
- **Équipe** : sept gestes, chacun avec son rythme ; deux voisins à l'arrêt avaient la même pose 54 % du temps, moins de 1 % maintenant. « Réduire les animations » divise leurs mouvements par trois ; il n'y changeait rien.
- **Espace** : groupes d'astéroïdes, satellite abandonné, stations en ruine et bancs de débris, du départ au niveau maximal.
- **Boutons** : « Carnet » touchait presque le bord (3 px en texte agrandi) et « 100 % » touchait son anneau. Aux trois tailles contrôlées, les textes restent à 7,5 px au moins du bord et à 2 px au moins de l'anneau.

La durée totale change de 1,7 % au plus. Les parties du 30/12, du 31/12 et du 01/01 s'ouvrent et continuent (`tests/partie-avant.txt`, `-2`, `-3`).

## Mise à jour du 31/12/2026

Points du dépôt `Flombt/tycoon` jusqu'à la révision `3509947`, revus et corrigés à l'identique dans les deux versions :

- **Débits affichés** : la fiche annonce ce qui est vraiment livré, à 3 % près, pour le Quai (10 niveaux), le Portique, les sept lignes et l'Envol. Aux niveaux 9 et 10, le Quai affichait 146 et 150 objets par minute pour 123 et 129 livrés ; il en annonce et en livre maintenant 152 et 160. Le tapis et le Portique sont plus rapides, et les prix du Quai et des lignes sont ajustés : la durée totale change de 1,3 % en moyenne, 3,2 % au plus.
- **Travaux** : la fiche dit le temps qui reste, et le cadran ne se ferme qu'à l'ouverture.
- **Nouvelle orbite** : les gains ×2 en cours sont conservés ; le texte donne le bonus total, ce qui repart de zéro et ce qui reste.
- **Vue** : au départ, tout ce qui est ouvert tient à l'écran, même en 360 × 640. Une fiche ouverte laisse voir le bâtiment entier, pièces mobiles comprises. Aucun cadran ne passe sous un bouton ou un compteur.
- **Décor** : l'équipe traversait des lampadaires, des bacs et des caisses ; elle les contourne. Les faces confondues, qui scintillaient sur seize modèles, sont séparées.
- **Icônes** : barge, tapis, machine et flamme ont chacune la leur.

Les parties du 30/12 et du 31/12 s'ouvrent et continuent (`tests/partie-avant.txt`, `tests/partie-avant-2.txt`).

## Mise à jour du 30/12/2026

Points du dépôt `Flombt/tycoon` (révision `4c1342a`) vérifiés et corrigés, à l'identique dans les deux versions :

- **Barges** : à partir de trois barges, celles d'amont remplissaient le tapis et la première ne posait presque plus rien. Agrandir le Quai aux niveaux 8 et 10 n'apportait aucun objet de plus, et une épave mettait plus de 7 minutes à se vider au niveau 10. Les barges posent maintenant au pas du tapis, et une barge qui attend plus de 3 s passe devant. L'épave se vide en moins de 2 minutes.
- **Solde de départ** : 20 pièces au lieu de 12, le prix de la première amélioration de la Presse.
- **Fiche du Portique** : « 40 par min » s'affiche en entier.

Les parties enregistrées avant cette date s'ouvrent et continuent (`tests/partie-avant.txt` sert à le vérifier). La durée totale baisse de 2 à 5 % selon la façon de jouer.

## Organisation

Même arborescence et mêmes noms dans tous les tycoons web du dossier.

| Dossier | Contenu |
|---|---|
| `index.html` | Le jeu, à ouvrir d'un double-clic |
| `css/style.css` | Mise en forme |
| `js/config/` | `site.js` : lignes, prix, objectifs, trouvailles, plan du sol |
| `js/core/` | Règles du jeu, sans affichage : `session` (partie), `wallet` (joyaux, cadeau, absence), `store` (sauvegarde), `track` (tapis) |
| `js/view/` | Rendu 3D : `gl` (moteur), `kit` et `models` (modèles), `station` (sol, tapis), `world` (scène), `camera`, `overlay` (calque) |
| `js/ui/` | Interface : `hud`, `pages`, `icons` |
| `js/audio/` | Sons et musique calculés |
| `js/main.js` | Boucle de jeu, gestes, sauvegarde, assemblage |
| `tests/` | Règles, économie, faces confondues, gestes |

Les scripts sont classiques, pas des modules ES, car un navigateur refuse les modules ouverts depuis le disque.

## Ce qui vient du dépôt `Flombt/tycoon`

Le dépôt décrit une fabrique de jeux Unity/C#. L'architecture et les règles d'interface sont reprises ; le code est écrit à neuf.

| Dépôt | Ici |
|---|---|
| `ParkSession`, simulation à 30 Hz | `core/session.js` |
| `GuestWallet` | `core/wallet.js` |
| `RevisionStore` | `core/store.js` : deux emplacements alternés, reprise du précédent si le dernier est abîmé |
| `FixedStepper` | boucle de `main.js`, 8 pas de rattrapage au plus |
| `ParkHud`, feuille basse | `ui/hud.js`, `ui/pages.js` |

## Vérifier

```sh
sh tests/run.sh rules
sh tests/run.sh economy
sh tests/run.sh faces
sh tests/run.sh gestes
```

Les tests utilisent le moteur JavaScript de macOS ; rien à installer.

## Hypothèses

- La demande mêlait déchets spatiaux et restes d'un thème automobile : seul le thème spatial est retenu.
- Format web plutôt qu'Unity, pour un jeu jouable tout de suite. Le cœur étant séparé de l'affichage, il peut être porté en C#.
- Deux bornes d'équilibrage du dépôt sont élargies : écart entre façons de jouer 1,8 (au lieu de 1,5), et attente maximale de 260 s pour les joueurs passifs (au lieu de 210).

## Limites

- Ni achat réel ni publicité : les joyaux se gagnent en jeu.
- La sauvegarde vit dans le navigateur (`localStorage`) : effacer ses données l'efface aussi, et elle ne suit pas d'un appareil à l'autre.
- Le dépôt d'origine ne porte pas de licence : à clarifier avec son auteur avant toute diffusion.
