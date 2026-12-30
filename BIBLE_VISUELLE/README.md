# Bible visuelle Tycoon

[Feuilleter les fiches sur GitHub](FICHES.md) · [Index pour les agents](index.json) · [Galerie hors ligne](index.html)

Après clonage, ouvrir `BIBLE_VISUELLE/index.html` dans un navigateur. Garder l’arborescence du dépôt pour les prises d’archives. Cliquer sur une fiche puis sur son image pour examiner les pixels d’origine. Les flèches changent de fiche et Échap ferme la vue. Le menu de comparaison place deux ou trois prises côte à côte.

| Silhouette | Façade | Échelle de jeu |
| --- | --- | --- |
| [![Refuge](images/architecture/refuge.png)](FICHES.md#refuge) | [![Bardage](images/materiaux/bardage.png)](FICHES.md#bardage) | [<img src="images/composition/azur.png" alt="Ponton de Port d’Azur" height="185">](FICHES.md#azur) |

**Ce que valide une fiche** est indiqué sous « Seuil de qualité ». Par exemple, la tour du parking aide à distinguer trois niveaux. Elle ne démontre ni les rayons de braquage ni le bon fonctionnement des ascenseurs. Les exigences courantes du [framework](../MOBILE_TYCOON_FRAMEWORK/Docs/ART.md) et du [guide d’interface](../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/snowlift.md) priment sur les commandes visibles dans les archives.

## Trouver une référence

Depuis la racine du dépôt, avec Python 3.10 ou plus récent et sans dépendance externe.

```sh
python -B BIBLE_VISUELLE/atlas.py parking --theme montagne --etape implantation --json
python -B BIBLE_VISUELLE/atlas.py --categorie architecture --etape modelisation
python -B BIBLE_VISUELLE/atlas.py --theme port --etape animation --json
python -B BIBLE_VISUELLE/atlas.py --categorie interfaces --contre-exemples
```

Les filtres se cumulent et ignorent les accents. La recherche libre porte sur le titre, le projet, l’identifiant, les thèmes et les catégories. Sans correspondance, retirer le thème puis chercher la fonction. Les contre-exemples sont exclus par défaut. Sans Python, filtrer `fiches` dans l’index sur `statut = validé`, puis sur `categories`, `themes` et `etapes`. Résoudre `image` depuis la racine du dépôt, ouvrir le fichier et lire sa fiche avant de décider.

| Étape | Point de départ | Décision à prendre |
| --- | --- | --- |
| concept | [Station](FICHES.md#station) et [marina](FICHES.md#azur) | Montrer une boucle complète ou un seul départ. |
| implantation | [Jardin](FICHES.md#canopee), [lacets](FICHES.md#lacets), [bras](FICHES.md#bras) | Choisir le plan selon le sol, le relief et la vue à distance. Consulter les [27 configurations](../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/parking.md). |
| modelisation | [Refuge](FICHES.md#refuge), [musée](FICHES.md#geant), [viaduc](FICHES.md#viaduc) | Distinguer une façade de service, un parcours autour d’un objet et un parcours en hauteur. |
| integration | [Bains au niveau 1](FICHES.md#bains-debut) puis [au niveau 5](FICHES.md#bains-sommet) | Fixer l’accès, comparer la silhouette et suivre un visiteur. |
| animation | [Attente](FICHES.md#attente), [seuil](FICHES.md#seuil), [sortie](FICHES.md#sortie) | Suivre les mêmes bonnets aux prises 0, 2 et 3. La prise 1 a été examinée et écartée pour éviter la répétition. |
| interface | [Répertoire](FICHES.md#repertoire), [achat](FICHES.md#devis), [réglages](FICHES.md#reglages) | Garder les informations utiles à la décision et contrôler le petit portrait. |
| finition | [Bardage](FICHES.md#bardage), [lisière](FICHES.md#lisiere), [vitrage](FICHES.md#ponts) | Vérifier les ombres, l’échelle des textures et la distinction des matières. |

Dans la revue du jeu, citer les identifiants retenus, la propriété à transférer, ce qui doit rester propre au thème et le résultat du contrôle sur une capture du nouveau jeu. Exemple pour un parc côtier, conserver le contraste entre platelage et eau de `azur`, remplacer le phare par un repère local et vérifier la direction du large au premier écran. Ne pas importer automatiquement le modèle source.

## Origine et arbitrages

Première sélection sur la base de `239eab5`. Les fichiers publiés sont des prises natives Windows, des vues de collections Blender existantes ou des images déjà suivies. Aucune illustration de synthèse générative. Les comparaisons entre projets illustrent un choix de conception. Seules les séries d’une même scène permettent de juger sa transformation.

- **Sources locales.** Snowlift Valley, Via Ferrata, Port d’Azur, Les Lignes d’Aubier, Clairvent, La Belle Étoile, La Fête des Lampions, La Ferme aux Tilleuls et Lagon Tycoon ont été examinés dans leurs lecteurs. Les copies de recette, variantes et sauvegardes ne comptent pas comme de nouveaux jeux. La fête partage trop de structures avec le parc aquatique pour servir ici de seconde référence de guichet. La carte spatiale plus récente distingue mieux les quais. À Clairvent, les marquages sont lisibles mais le raccord routier reste un contre-exemple.
- **Expériences GitHub.** Les branches `experiences/tycoon-*` du [dépôt](https://github.com/Flombt/tycoon) ont été rapprochées des ateliers locaux. Botanical Garden `73be11f`, Climbing Park `6e61f3c`, Karting `c88c3bf`, Space Discovery `40228d2`, Water Park `95da243` et Fossil Dig `49b197b`. Ces révisions identifient les travaux distants, sans garantir que les binaires locaux sont reproductibles depuis ces commits. Le Val des Fossiles a fourni une scène Blender, aucun lecteur complet retrouvé. Les bibliothèques d’entrée et de restauration ont été examinées séparément des jeux.
- **Emplacements.** Les chemins des scènes et des outils sont relatifs à la racine IDLE, à l’atelier de l’expérience ou au dossier parent du projet local pour `ferme/` et `parc-aquatique/`. Les jeux privés ne sont pas distribués. Seules les images de l’index sont requises pour consulter les fiches. Une partie des archives ne permet pas de retrouver la révision exacte de la scène.
- **Prises Blender.** Collections isolées en mémoire, géométrie et matériaux d’origine, caméra orthographique, soleil et fond de présentation temporaires. Angles indiqués en azimut depuis −Y puis élévation. Les pièces de raccord peuvent paraître suspendues hors du terrain. Vérifier éclairage, appuis et dilution des détails dans Unity. Les groupes du refuge et du parking s’appellent `RefugeGuides N5` et `GrandParking N10`.
- **Limites Windows.** Les modes de revue ont utilisé des profils temporaires. L’essai UI de Via Ferrata s’est interrompu à « Essai », le relevé de terrain a abouti. Les lecteurs de grimpe, karting, espace et parc aquatique expérimentaux ont signalé une fenêtre sans focus et un échec au répertoire, ainsi qu’au zoom pour le karting. Leurs vues natives retenues servent uniquement à l’analyse visuelle. Plusieurs anciens lecteurs ont été fermés après les prises utiles. Aucun bilan de validation fonctionnelle n’en découle.

## Maintenance après chaque Tycoon

1. **Proposer.** La direction artistique rapproche une vue de jeu et un détail de la meilleure fiche comparable. Noter le projet, la révision si connue, la scène, le niveau, la caméra, le fichier source et l’outil. Pour un mouvement, vérifier aussi les instants intermédiaires. Conserver les candidats hors de la sélection publique pendant la revue.
2. **Arbitrer.** Faire examiner les prises à taille de jeu et à 100 % par le spécialiste et la revue visuelle. Exiger un bénéfice observable ou une erreur instructive, un contrôle reproductible et une condition d’emploi. Écarter les écrans de transition, les panneaux de développement, les doublons visuels et toute donnée privée. Avant publication, retirer les métadonnées de texte et EXIF des nouvelles prises, notamment le chemin de scène Blender. Vérifier les pixels décodés avant et après ce retrait. Une revue sans nouveauté peut conclure à zéro ajout.
3. **Inscrire.** Copier uniquement la prise autorisée en PNG ou JPEG sous `images/<categorie>/`, ou référencer l’original déjà suivi. Un contre-exemple neuf va dans `images/contre-exemples/`. Dupliquer la structure d’une fiche dans `index.json`, fixer un identifiant ASCII unique, les champs de lecture et les tags. Reporter l’empreinte obtenue par `Get-FileHash -Algorithm SHA256 <fichier>` en minuscules. Ajouter, si utile, deux ou trois identifiants ordonnés dans `comparaisons`.
4. **Remplacer.** Conserver l’identifiant si le principe reste identique. Pour un nouveau principe, créer un nouvel identifiant, actualiser les liens, séries et tests. Retirer l’ancienne prise seulement si aucune autre fiche ou documentation ne l’utilise. L’historique Git garde la version précédente. Consigner dans le commit l’ancien et le nouveau critère avec la justification visuelle.
5. **Publier.** Régénérer les deux vues, relire les images et les comparaisons sur ordinateur et petit écran, contrôler l’index Git et suivre le [guide de publication](../IDLE_GAME_FACTORY/validation/equipe/GIT.md). L’empreinte détecte une copie identique, la revue humaine détecte les variantes redondantes.

```sh
python -B BIBLE_VISUELLE/atlas.py --generer
python -B BIBLE_VISUELLE/atlas.py --verifier
python -B BIBLE_VISUELLE/test_atlas.py
```

Éditer le modèle `galerie.html.in` pour faire évoluer l’interface. Les fichiers `index.html` et `FICHES.md` sont produits par le script. Le contrôle automatisé vérifie leur concordance, les chemins d’images, les empreintes, les identifiants, les catégories et les comparaisons.
