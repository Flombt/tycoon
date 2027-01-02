# Concevoir et vérifier le premier jeu à partir d’une phrase

Compléments aux étapes 1, 3, 4 et 8 du [skill](../SKILL.md), qui fixe seul l’ordre et les preuves. Toutes les commandes ci-dessous partent de `IDLE_GAME_FACTORY`. Claude Code et Codex suivent le même parcours.

## 1. Démarrer avec des références

```powershell
python -B -m usine demarrer -- "Crée un tycoon de descente en forêt"
```

Le brief inclut la phrase d’origine, les pistes déjà utilisées par le générateur du site, les décisions à prendre et les captures à ouvrir. Choisir au besoin `--reference ski`, `--reference via-ferrata` ou `--reference espace`. L’option `--stdin` lit la demande en UTF-8.

Ouvrir les références, consulter les fiches liées aux mécaniques du thème et choisir un ou deux essais prioritaires. Avant d’écrire [le concept](concept.md), décider du premier geste, du premier achat jouable et de son effet, de l’attraction qui identifie le lieu à l’ouverture et de la vedette du parc développé. Choisir les détails délégués dans le même chat.

Pour rejouer un exemple de référence, lancer `python -B -m usine exemple --help` puis `python -B -m usine exemple <nom>` dans `IDLE_GAME_FACTORY`. L’exemple reçoit un dossier neuf avec sa demande de démonstration, son concept, ses modules propres, sa [recette de paysage](terrain.md) éventuelle et la trame d’audit. Pour essayer une variante, préciser `--id <nouvel-identifiant>`. Les jeux, les parties et les lecteurs générés restent locaux.

## 2. Prévisualiser avant de construire

Après `usine nouveau` et la rédaction du premier `Fabrique/concept.json`, lancer ce contrôle avant la modélisation.

```powershell
python -B -m usine previsualiser <jeu>
```

Le validateur du concept et le calcul de la carte sont les mêmes que pour la fabrication. `Fabrique/previsualisation/` contient le plan du dessus `plan.svg`, les maquettes portrait `accueil.png` et `parc.png`, ainsi que `direction.md` avec les cotes, les cadrages et le brief des illustrations. Les volumes, l’ornement et le HUD de ces maquettes servent de repères de conception. Pour éprouver la mécanique dans un prototype jouable, suivre aussi [la première minute jouable](../../tycoon-premiere-minute/SKILL.md).

Ouvrir les deux vues au format 486 × 864 et le schéma. Relire le chemin de l’arrivée à l’activité ouverte, le dégagement de la façade, la silhouette vedette et l’espace réservé aux quartiers. Pour résoudre un écart d’implantation, corriger la source du concept ou du plan puis régénérer les vues. Conserver les emplacements et l’orientation du plan retenu pendant la modélisation.

Si l’assistant dispose d’un outil de génération d’images, lui fournir la maquette, le plan et le brief. Examiner son résultat et joindre les illustrations compatibles pour guider les formes, les matières et le décor. La commande fonctionne aussi avec ses maquettes générées localement. Installer Pillow si les PNG demandent la dépendance `python -m pip install "Pillow>=10.1"`.

```powershell
python -B -m usine previsualiser <jeu> --illustration-accueil cible-accueil.png --illustration-parc cible-parc.png
```

Les images de direction sont liées au concept et à la carte qui ont servi à les produire. Une nouvelle implantation demande de revoir les images précédentes avant de les rattacher.

## 3. Fabriquer les attractions propres au thème

Pour une activité de mode `circuit`, avec une voie, cinq niveaux et une emprise d’au moins 11 × 9 × 3 m, démarrer à partir d’un tracé éditable.

```powershell
python -B -m usine attraction <jeu> <installation> passerelle --vue <dossier-de-rendus>
python -B -m usine attraction <jeu> <autre-installation> descente --vue <dossier-de-rendus>
```

Le tracé est dans `parcours` de l’installation dans `Fabrique/concept.json`. Les réglages de largeur, profondeur et relief par niveau pilotent le tablier, les protections, les appuis et le trajet des visiteurs. La passerelle est parcourue à pied. La descente utilise un wagon. L’entrée et la sortie restent liées à la façade. Les paliers d’économie et la capacité restent ceux définis dans le concept. Un nouvel appel de la même famille conserve les modifications apportées aux réglages.

L’option `--vue` exporte la planche et les fichiers Blender éditables. Revoir visuellement les cinq niveaux, la montée et la descente du voyageur, puis appliquer [la revue 3D](../../../../validation/qa3d/README.md). Pour une attraction qui demande une autre mécanique ou une autre forme, suivre [la méthode de modélisation sur mesure](modeles.md).

## 4. Comparer les cibles au lecteur Windows

Après la compilation de revue, lancer la [recette de première partie](../../../../validation/premiere-partie/README.md) et ouvrir la planche.

```powershell
python -B -m usine comparer <jeu>
# Seulement si la preuve est absente/périmée :
python -B -m usine comparer <jeu> --jouer
```

Sur un profil temporaire, le lecteur observe jusqu’à 60 secondes de temps simulé. Dès qu’une offre est abordable, il prend la moins chère parmi les offres disponibles, ouvre sa fiche par Parc et clique une fois. Le rapport relève l’action, le prix, le débit réel et le niveau obtenu. En cas de travaux, il attend l’effet avant la seconde capture. La planche `Fabrique/comparaison.html` rapproche ces captures, les vues cibles et les archives de référence. Elle conserve le cadrage d’origine des archives, dont la fiche peut correspondre à un autre achat. Sans `--jouer`, la commande rassemble les preuves déjà disponibles pour la révision actuelle.

Regarder l’ensemble à la taille du jeu. L’accueil montre-t-il encore le même départ et la vedette garde-t-elle une silhouette reconnaissable ? Le premier achat a-t-il l’effet attendu ? Rejouer aussi la décision propre au thème. Après correction, régénérer les seules preuves touchées. Pour mesurer la différence entre deux versions de l’usine, utiliser le [protocole des essais du premier prompt](../../../../validation/premier-prompt/README.md).
