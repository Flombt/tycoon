# Vallée des Sapins

Un tycoon de ferme de sapins de Noël. Les familles se garent, paient l'entrée, choisissent leur sapin, le coupent, le font mettre en filet et repartent avec l'arbre sur le toit de la voiture. À vous d'agrandir la vallée jusqu'au Grand Sapin et son manège en spirale.

## Jouer

Double-cliquez sur `index.html`. Il n'y a rien à installer et le jeu marche hors ligne. Il demande un navigateur avec WebGL 2.

- Glisser, pincer ou molette : regarder. Ces gestes n'achètent jamais rien.
- Toucher un bâtiment, le parking ou le panneau d'entrée : ouvrir sa fiche.
- Maintenir un bouton vert : acheter plusieurs niveaux de suite.
- Clavier : flèches, `+`, `-`, Échap.

Dans les réglages, « Argent illimité » ouvre une vallée d'essai enregistrée à part, et « Tout au maximum » montre la vallée terminée sans toucher à la partie.

## Version Unity

Le même jeu existe en application Mac, dans `unity/` : double-cliquez sur `unity/Jouer.command`. Les règles, les prix et les bâtiments sont les mêmes ; l'accueil (repère du premier achat, prochaine étape, fiche Parc complète) et le paysage y sont plus riches. La partie est enregistrée à part et ne reprend pas celle du navigateur. `unity/START_HERE.md` dit où modifier, comment reconstruire, ce qui a été vérifié et ce qui ne l'a pas été. Un changement fait dans `js/` ne se reporte pas tout seul dans `unity/`.

## Mise à jour du 1er janvier 2027

D'après la révision `74f8ed7` du dépôt, dans les deux versions. Une partie commencée avant s'ouvre et continue, chaque visiteur et chaque voiture à sa place. Les prix n'ont pas changé ; une partie neuve commence avec 70 pièces au lieu de 60.

- Une partie neuve ouvre prête et vide : la première voiture entre aussitôt, toute seule. Ceci remplace les visiteurs déjà présents du 31 décembre.
- Une visite a une fin. Son heure passée, un visiteur termine ce qu'il fait, quitte la file à pied et rentre.
- Chacun repart dans sa voiture, portière ouverte, et elle attend le dernier passager.
- Les voitures ne cessent jamais d'arriver, même quand le parc est plein de monde. La navette se fait rare et ne s'arrête plus pour personne.
- Les places de parking s'ouvrent par rangées continues depuis l'entrée.
- L'accueil est un vrai bâtiment, qui s'enrichit à chaque niveau. Le nom de la vallée se lit sur l'arche.
- Un cadran ne couvre plus l'employé ni une enseigne. Les toilettes ferment leur porte pendant l'usage. Personne n'est figé.
- Autour de la vallée : bois denses, clairières, rochers groupés, sommets au loin.

## Mise à jour du 31 décembre 2026

D'après la révision `3509947` du dépôt, dans les deux versions. Une partie commencée avant s'ouvre et continue ; les prix n'ont pas changé.

- Un chantier fini mais encore occupé affiche ce qu'il attend (« Derniers clients »), plus jamais « 100 % ».
- Les voitures prêtes sortent du parking l'une après l'autre sans se chevaucher, et celles qui attendent depuis longtemps passent d'abord.
- La navette remplit toutes ses places. Les gains ×2 déjà obtenus continuent après un nouvel hiver.
- L'ouverture et chaque fiche cadrent le bâtiment entier, sur grand comme sur petit écran (jusqu'à 360 × 640).
- Un cadran d'attente ne passe plus sous un bouton ni devant un passager.
- La fiche « Nouvel hiver » dit le bonus total et ce qui repart de zéro.
- Les sons ne sont plus joués en double après la vallée d'essai, et les bâtiments ne scintillent plus quand la carte bouge.

## Organisation

Même arborescence et mêmes noms dans tous les tycoons web du dossier.

| Dossier | Contenu |
|---|---|
| `index.html` | Le jeu, à ouvrir d'un double-clic |
| `css/style.css` | Mise en forme |
| `js/config/` | `site.js` : lieux, prix, objectifs, textes |
| `js/core/` | Règles du jeu, sans affichage : `session` (partie), `visitors`, `traffic` (voitures et piétons), `economy`, `geometry` (tracés), `wallet` (flocons), `store` (sauvegarde) |
| `js/view/` | Rendu 3D : `gl` (moteur), `models`, `world` (scène), `paysage` (bois, clairières, rochers), `camera` |
| `js/ui/` | Interface : `hud`, `pages`, `icons` |
| `js/audio/` | Sons et musique calculés |
| `js/main.js` | Boucle de jeu, gestes, sauvegarde, assemblage |
| `tests/` | Règles (aussi dans `rules.html`), affichage (`page.js`, `faces.js`), économie, parking, cycle des visiteurs, anciennes parties (`anciennes/`), `player.js` (joueur automatique), `driver.js` |

## Ce qui vient du dépôt `Flombt/tycoon`

Le dépôt fabrique des jeux Unity (C#) sous Windows. Ici, le cœur du squelette Unity est porté en JavaScript, avec les mêmes règles.

| Dépôt | Ici |
| --- | --- |
| `Core/` : partie, visiteurs, circulation, économie | `js/core/session.js`, `visitors.js`, `traffic.js`, `economy.js` |
| `Core/GuestWallet.cs`, sauvegarde à révisions | `js/core/wallet.js`, `store.js` |
| `concept.json` et la carte générée | `js/config/site.js` (bâtiments, rues, prix, objectifs) |
| Modèles Blender | `js/view/models.js` (modèles calculés) |
| `Park/` : vue, caméra | `js/view/world.js`, `camera.js`, `gl.js` |
| `Park/` : HUD et fiches | `js/ui/`, `css/style.css` |
| Bancs d'essai et règles d'économie de `usine` | `tests/` |

`js/core/` ne connaît ni l'écran ni le navigateur. La vue lit la partie et ne la modifie jamais.

## Modifier

- Prix, durées, places, objectifs : `js/config/site.js`.
- Ajouter un bâtiment : une entrée dans `site.js`, son modèle dans `BUILD` (`models.js`), son icône (`icons.js`) et sa phrase dans `T.TEXTES` (`pages.js`).

## Vérifier

Après une modification, relancez les épreuves : `tests/rules.html` dans un navigateur, ou sur Mac :

```bash
sh tests/run.sh rules
```

```bash
sh tests/run.sh page
```

```bash
sh tests/run.sh economy
```

```bash
sh tests/run.sh parking
```

```bash
sh tests/run.sh cycle
```

`page` contrôle les sons, le cadrage sur quatre tailles d'écran, les cadrans, les arbres, les faces qui scintillent, les accessoires dans le vide et les textes des fiches. `parking` mesure l'attente des voitures et des piétons : quatre tirages, plusieurs niveaux, puis 40 départs en même temps. `cycle` joue trente minutes à cinq niveaux, puis ferme les entrées : arrivées, navette, durée des visites, temps pour que tout le monde sorte.

`tests/driver.js` fait avancer le jeu à la main depuis la console du navigateur, pour vérifier l'affichage.

## Hypothèses et limites

- La demande citait à la fois les sapins de Noël et « Car Factory Tycoon ». Le thème retenu est celui des sapins ; les voitures restent présentes par le parking.
- Pas de publicité ni d'achat réel. Les flocons, la monnaie rare, se gagnent en jouant.
- La règle d'occupation minimale des bâtiments est de 15 %, contre 22 % dans le dépôt.
- La partie est gardée dans le navigateur (`localStorage`) : effacer ses données efface la vallée.
