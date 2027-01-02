# Clés en Main

Un tycoon d'agence immobilière en 3D, dérivé du dépôt [Flombt/tycoon](https://github.com/Flombt/tycoon) (à jour de sa révision `74f8ed7`, commit 116, 1er janvier 2027). Il tourne dans un navigateur, sans installation, dépendance ni téléchargement.

## Jouer

Double-cliquer sur `index.html`. Il faut WebGL2 (Safari 15, Chrome, Edge ou Firefox récents).

| Geste | Effet |
|---|---|
| Glisser, pincer, molette | Déplacer et zoomer la ville |
| Toucher un lieu | Ouvrir sa fiche |
| Maintenir un bouton d'achat | Enchaîner les achats |
| Toucher un passant | Le suivre dans son parcours |
| Toucher le cadran d'un client qui hésite | Négocier : dans le vert, la vente rapporte 25 % de plus |
| Échap, toucher la carte, tirer la fiche vers le bas | Fermer la fiche |
| Flèches, `+`, `-` | Se déplacer et zoomer au clavier |

## Version Unity

Le dossier `unity/` contient le même jeu porté sous Unity 6 : mêmes règles, prix, textes, modèles, interface et sons. Seuls la vue (la profondeur monte vers la droite), la campagne autour de la ville et la bulle du premier achat lui sont propres. Double-cliquer sur `unity/Jouer.command` pour y jouer, sans rien installer (Mac seulement). Sa sauvegarde est séparée de celle du navigateur.

Mode d'emploi, rangement, contrôles, écarts avec le web et points non vérifiés : `unity/START_HERE.md`.

## Le jeu

Une partie neuve s'ouvre sur une agence prête et vide ; la première voiture arrive en moins de cinq secondes. Une famille se gare, attend un conseiller, visite un bien, puis signe chez le notaire. La commission tombe à la signature. Le bien vendu est remis en vente après l'emménagement.

- **Quatre quartiers** : le Bourg, les Jardins, le Lac et les Hauteurs. La forêt recule à chaque ouverture.
- **Huit ensembles à vendre**, des maisons de ville au château. Chacun a trois axes : nombre de biens, standing (commission) et coup de cœur (chance de vente).
- **Agence, notaire, garage et parking** : l'étape la plus chargée freine toutes les autres. Le Carnet, onglet Activité, la montre.
- **Voitures de fonction** : elles emmènent les clients aux visites éloignées.
- **Vingt objectifs, six villes** : changer de ville recommence tout, avec des commissions plus élevées.
- **Gains hors ligne** jusqu'à deux heures. Les joyaux se gagnent en jouant : aucun achat réel, aucune publicité.

Les réglages contiennent aussi une partie d'essai à argent illimité et une vitrine « Tout au maximum ». Ni l'une ni l'autre ne touche à la partie normale.

## Organisation

Même arborescence et mêmes noms dans tous les tycoons web du dossier.

| Dossier | Contenu |
|---|---|
| `index.html` | Le jeu, à ouvrir d'un double-clic |
| `css/style.css` | Mise en forme |
| `js/config/` | `site.js` : quartiers, biens, objectifs ; `prices.js` : prix **calculés**, à ne pas modifier à la main |
| `js/core/` | Règles du jeu, sans affichage : `session` (la ville), `layout` (trajets), `wallet` (joyaux), `store` (sauvegarde) |
| `js/view/` | Rendu 3D : `gl` (moteur), `kit` et `models` (modèles), `world` (ville), `camera`, `overlay` (calque) |
| `js/ui/` | Interface : `hud`, `icons` |
| `js/audio/` | Sons et musique calculés |
| `js/main.js` | Boucle de jeu, gestes, sauvegarde, assemblage |
| `tests/` | Règles, économie, `prices.js` (calcul des prix), `view.js` (cadrage et décor), `old-saves.js`, `ui.js`, `view.html` |

## Ce qui vient du dépôt

Le dépôt est un projet Unity. Ses règles et son architecture sont reprises ici, son code est réécrit en JavaScript.

| Dépôt (`MOBILE_TYCOON_FRAMEWORK`) | Ici |
|---|---|
| `Core/` : simulation sans affichage, pas fixe à 30 Hz | `js/core/session.js`, `store.js` (`Cadence`) |
| Données du site séparées du moteur | `js/config/site.js`, `prices.js` |
| Trajets et circulation | `js/core/layout.js` |
| Portefeuille, joyaux, retour d'absence | `js/core/wallet.js` |
| Sauvegarde alternée sur deux emplacements, avec contrôle | `js/core/store.js` (`Archive`) |
| `Park/View` : caméra, rendu, cadran de service | `js/view/` |
| `Park/Interface` : pastilles, barre du bas, fiche bleue | `js/ui/`, `css/style.css` |
| `ParkApp` : boucle et assemblage | `js/main.js` |

La simulation décide, l'image suit : aucun fichier de `js/view` ne modifie l'état du jeu.

## Modifier

- Un lieu, un quartier, un objectif ou une ville : `js/config/site.js`.
- Les prix : ils sont **calculés** par `tests/prices.js`, qui joue la partie avec le vrai moteur. Ne pas modifier `prices.js` à la main.
- Un bâtiment ou un personnage : `js/view/models.js`.

## Vérifier

Sur Mac, sans rien installer (moteur JavaScript du système) :

```bash
sh tests/run.sh rules
```

```bash
sh tests/run.sh view
```

```bash
sh tests/all-profiles.sh 6
```

La première commande lance les 30 épreuves du moteur, dont trente minutes simulées à cinq niveaux : clients, voitures, autocar et parking ne se bloquent jamais. La deuxième fait 24 contrôles de ce que montre l'écran à quatre tailles : lieux et cadrans jamais cachés, conseillers et enseigne visibles derrière les cadrans, personne de figé, arbres stables, faces qui ne scintillent pas, panneaux visibles, passants qui ne traversent rien, première voiture à l'écran en moins de cinq secondes. La troisième fait jouer cinq profils pendant six heures de jeu simulées. `sh tests/run.sh old-saves` rouvre neuf parties écrites avant les mises à jour des 30 et 31 décembre 2026 et du 1er janvier 2027.

`tests/ui.js` parcourt toute l'interface dans le jeu ouvert (mode d'emploi en tête du fichier). `tests/view.html` affiche un endroit précis de la ville, par exemple `tests/view.html?complet=1&x=-58&z=-18&heure=.8`. Ces deux pages demandent un serveur local.

## Hypothèses

- La demande annonce une **agence immobilière**, puis parle d'automobile et de « Car Factory ». `tycoon 1` étant déjà une usine de voitures, l'immobilier est retenu. L'automobile reste présente par le parking et la flotte.
- Le jeu a d'abord été écrit pour le navigateur, faute d'Unity sur ce Mac à ce moment-là. La version Unity (dossier `unity/`) en est tirée.
- Le dépôt n'a pas de fichier de licence. À clarifier avec son auteur avant de publier un jeu qui en dérive.

## Limites

- Pas encore essayé sur un vrai téléphone : seulement aux tailles d'écran correspondantes.
- La sauvegarde reste dans le navigateur utilisé. Vider ses données l'efface.
- Les prix ont été réglés par simulation, pas par des joueurs. Une ville complète demande environ 100 minutes de jeu actif (96 à 106 selon la façon de jouer).
