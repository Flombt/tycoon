# THOCK! L’usine à claviers

Tycoon jouable dans un navigateur : une chaîne de montage assemble des claviers, et ton propre clavier fait tourner l’usine plus vite.

## Jouer

Double-clique sur `index.html`. Rien à installer, aucune connexion nécessaire, aucun fichier téléchargé. Il faut un navigateur récent avec WebGL2.

- Tape sur le clavier, ou touche les lettres à l’écran. Chaque frappe rapporte et accélère le tapis ; la lettre jaune fait avancer le mot.
- Jauge pleine : Entrée déclenche la frénésie.
- Un clavier doré ou le drone se touche pour empocher un bonus.
- Un appui sur un bouton achète une fois, un appui maintenu achète en série. « Installer » n’achète qu’une machine, même maintenu.
- Une frénésie en cours et la jauge sont gardées quand on lance une nouvelle génération ou qu’on ferme le jeu.
- Glisser déplace la vue ; molette ou pincement pour zoomer.

## Le jeu

moulage → circuit → mousse → switches → keycaps → RGB → banc de frappe → colis → vente → amélioration → nouvelle génération.

- 8 machines, paliers à ×2, 6 modèles de clavier, 15 niveaux de cadence, 3 halls.
- 16 kits de keycaps de 5 raretés. Chacun change les couleurs, le bonus et le son de la frappe.
- Une partie neuve commence avec 25 pièces : de quoi améliorer la première machine tout de suite.
- 26 objectifs, cadeau quotidien, gains pendant l’absence, 5 ateliers qui se succèdent avec les générations.
- Les coffrets s’achètent uniquement avec les joyaux gagnés en jeu. Les chances sont affichées et un légendaire est garanti au bout de 25 coffrets.

## Organisation

Même arborescence et mêmes noms dans tous les tycoons web du dossier.

| Dossier | Contenu |
|---|---|
| `index.html` | Le jeu, à ouvrir d'un double-clic |
| `css/style.css` | Mise en forme |
| `js/config/` | `site.js` : tous les réglages d'équilibre |
| `js/core/` | Règles du jeu, sans affichage : `session` (partie), `base` (pas fixe, tracé, sauvegarde, nombres) |
| `js/view/` | Rendu 3D : `gl` (moteur), `world` (usine), `deck` (grand clavier), `fx` (effets) |
| `js/ui/` | Interface : `hud` |
| `js/audio/` | `synth` (sons calculés), `sound` (mixage et musique) |
| `js/main.js` | Boucle de jeu, gestes, sauvegarde, assemblage |
| `tests/` | Règles, économie, sons |

## Ce qui vient du dépôt

| Fichier | Rôle | Équivalent dans Flombt/tycoon |
|---|---|---|
| `js/config/site.js` | tous les réglages d’équilibre | données de configuration |
| `js/core/base.js` | pas fixe 30 Hz, tracé, sauvegarde, nombres | `FixedStepper`, `RoadPath`, `RevisionStore`, `HudText` |
| `js/core/session.js` | règles du jeu, sans affichage | session et contrat devis/achat |
| `js/audio/synth.js`, `js/audio/sound.js` | sons calculés, mixage, musique | `ParkSound` |
| `js/view/gl.js`, `js/view/world.js`, `js/view/deck.js` | rendu 3D, usine, grand clavier | vues de scène |
| `js/view/fx.js`, `js/ui/hud.js`, `css/style.css` | effets et interface | HUD et fiches |
| `js/main.js` | boucle, gestes, événements vers sons et effets | `ParkGame` |

Pour changer l’équilibre, modifie seulement `js/config/site.js`.

## Vérifier

```bash
sh tests/run.sh rules
```

```bash
sh tests/run.sh sounds
```

```bash
sh tests/run.sh economy
```

```bash
sh tests/run.sh debut
```

`economy` simule des parties complètes. `debut` chiffre les trois premières minutes et trente minutes d’arrivées. Les tests utilisent le moteur JavaScript fourni avec macOS.

```bash
python3 unity/Tests/page.py /tmp/page
```

Ouvre la page dans Chrome, sans fenêtre, et joue 40 contrôles : premier affichage, achat maintenu, sons doublés, textes, étiquettes et cadrage à six tailles, dont 360 × 640 et 390 × 844.

```bash
python3 unity/Tests/textes.py
```

Mesure l’écart entre le texte de chaque bouton et ce qui l’entoure, à 486 × 864, 390 × 844 et 360 × 640, texte normal et agrandi.

## Mise à jour du 1er janvier 2027

Révision du dépôt `Flombt/tycoon` lue : `74f8ed7` (commit 116). Les 16 points ont été passés en revue ; le détail est dans `unity/START_HERE.md`.

- Une partie neuve commence vide : rien sur le tapis, aucune seconde simulée en cachette. Le premier boîtier sort à 2,4 s et se vend à 4,1 s. Une partie enregistrée reprend comme avant.
- Les pièces ne collent plus aux prix dans les boutons.
- Dans une fenêtre étroite, les boutons des halls se placent en dessous des compteurs, au lieu d’être cachés derrière.
- Un clavier se reconnaît dès le boîtier nu : chaque touche à venir a sa place dessinée.
- Au dernier palier, chaque machine garde sa couleur ; l’or va sur les garnitures.
- Les petits employés ont quatre gestes et chacun son rythme. « Mouvements réduits » les calme.
- Le web reçoit l’établi de la version Unity. Un casier de tri, des colis et, avec les halls, un clavier fini et une plaque de switches occupent le devant du bureau.

## Mise à jour du 31 décembre 2026

Révision du dépôt `Flombt/tycoon` lue : `3509947`. Les 14 nouveautés ont été passées en revue ; le détail est dans `unity/START_HERE.md`.

- Dès la première image, un clavier est déjà en route sur le tapis (remplacé le 1er janvier : une partie neuve commence vide).
- Maintenir « Installer » n’achète plus la machine suivante ni ses niveaux.
- La frénésie et la jauge passent dans la nouvelle usine, et survivent à la fermeture.
- Avant une nouvelle génération, le jeu annonce le bonus total et tout ce qui repart de zéro.
- Une jauge reste à 99 % au plus tant que l’objectif n’est pas atteint.
- Fiche ouverte, l’usine reste entière entre les compteurs et la fiche (fenêtres étroites en portrait).
- Les étiquettes s’écartent des compteurs et des boutons, et restent affichées dans une fenêtre basse.
- L’argent gagné pendant l’essai est annoncé au retour. « Tout au maximum » ne peut plus effacer la vraie partie.
- Dans une petite fenêtre, « Lancer la génération » est visible sans défiler.

## Version Unity

Le même jeu, porté dans Unity 6000.2.13f1, se trouve dans `unity/`. Les règles, les prix et les sons sont ceux de la version web. Le guidage du premier achat, la liste complète des machines et la navigation avec Tab sont propres à Unity. Détails, contrôles et limites : `unity/START_HERE.md`.

- Jouer : double-clic sur `unity/Jouer.command` (Mac).
- Recompiler : `sh unity/Tests/build.sh`.
- Le jeu n’attend plus ni l’écran ni un son en cours de calcul. Le gel vu une fois le 31 décembre n’a pas été reproduit : sa cause reste probable, pas prouvée. Mesures : `unity/START_HERE.md`, « Écarts connus ».
- Les fichiers C# de `unity/Assets/Jeu/` portent le nom de leur équivalent JavaScript : `Config/Site.cs`, `Core/Session.cs`, `Audio/Synth.cs`, `View/World.cs`, `UI/Hud.cs`, `Main.cs`.
- La partie Unity a sa propre sauvegarde : elle ne reprend pas celle du navigateur.

## Hypothèses

- Le dépôt d’origine est un projet Unity. Ce jeu en reprend l’architecture et les règles d’interface dans une version web autonome ; il ne s’ouvre pas dans Unity.
- Le thème retenu est l’usine de claviers.
- La partie est enregistrée dans le navigateur, sur cet appareil.
