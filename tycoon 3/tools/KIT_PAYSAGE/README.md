# Kit paysage

Des arbres, des rochers et des sous-bois en plusieurs variantes, et un système de placement pour composer le décor d’un tycoon : secteurs reconnaissables autour de la carte, futures parcelles fondues dans la nature, clairière qui s’ouvre seulement à l’achat.

![Les Salines du Phare : avant, puis nouveau décor avant et après l’achat du phare](Vues/salines_parcelle.jpg)

| Contenu | Emplacement |
| --- | --- |
| Modèles éditables, Blender 5.3 | [KP_Bibliotheque_Paysage.blend](KP_Bibliotheque_Paysage.blend) |
| Modèles, deux niveaux de détail chacun ([planche](Vues/modeles.jpg)) | [Modeles](Modeles) |
| Huit milieux complets, un par climat | [compositions.py](compositions.py) |
| Identifiants, tailles, pied, triangles | [bibliotheque.json](bibliotheque.json) |
| Deux paysages plus anciens, gardés comme exemples d’eau et de relief. Ils ne suivent pas les règles actuelles sur les forêts | [Salines du Phare](Configurations/salines-du-phare.json), [Massif calcaire](Configurations/massif-calcaire.json) |
| Même bibliothèque, deux jeux | [comparaison](Vues/deux_jeux.jpg) |
| Construction, export, essais | [Sources](Sources) |
| Code Unity | [Park/Landscape](../MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Park/Landscape) |

## Composer le décor d’un nouveau jeu

Un jeu créé par l’usine reçoit dès sa première compilation un paysage complet, choisi parmi huit milieux : `tempere`, `campagne`, `jardin`, `montagne`, `neige`, `mediterranee`, `lagon`, `desert`. Le milieu suit la palette et le relief, ou `ambiance.paysage` dans le concept. Les sites orbitaux gardent leur décor propre.

### Un paysage, pas des arbres posés

- **De vraies masses.** Au moins deux secteurs portent une forêt dense (`foret`), avec sa lisière (`oree`), son sous-bois et des clairières. Rochers groupés, jamais seuls au milieu d’un pré.
- **Des repères lointains.** Au moins une recette avec `reperes` se voit au dézoom maximal.
- **Aucune grande surface vide** sans raison visible, comme un lac, une route ou une piste.
- **Aucune répétition visible.** Plusieurs variantes par essence, tailles et orientations tirées au sort. Un même motif posé à la main dix fois est un tampon.
- **Des modèles soignés**, avec plusieurs nuances par matière. Une boule sur un bâton ne passe pas.

`compositions.defauts` refuse une recette vide, répétée ou sans forêt avant même Blender. Dans le lecteur, `LandscapeReview` refuse un vide de plus de 14,5 m, un arbre qui dépasse 32 % des plants et tout élément décollé. Regarder d’abord les treize vues de `Fabrique/paysage`, à l’étape 7 de la fabrication, puis après la revue les six captures `5-paysage-depart-*` et `5-paysage-complet-*`, proche, normal et large, à côté du [niveau attendu](../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/qualite/paysage.png). Un paysage pauvre bloque la livraison, même si toutes les mesures passent.

Pour aller plus loin que le paysage de départ :

1. Écrire le milieu le plus proche du lieu, puis l’installer. Seuls les modèles cités sont copiés dans le jeu.

   ```powershell
   python KIT_PAYSAGE/compositions.py montagne CHEMIN_DU_JEU/Fabrique/Paysage.json
   ```

   ```powershell
   python KIT_PAYSAGE/installer.py CHEMIN_DU_JEU --config CHEMIN_DU_JEU/Fabrique/Paysage.json
   ```

2. Régler `Assets/Jeu/Donnees/Paysage.json`, dans l’ordre : `palette` et `sol`, puis `secteurs`, puis `recettes`.
3. Si le jeu date d’avant ce kit, mettre son paquet à jour, puis assembler la scène (**Mobile Tycoon → Parc**) :

   ```powershell
   python KIT_PAYSAGE/Sources/essayer.py CHEMIN_DU_JEU synchroniser
   ```

   Le jeu garde son ancienne forêt tant que `Paysage.json` n’existe pas.
4. Regarder le résultat sans recompiler à chaque réglage :

   ```powershell
   python KIT_PAYSAGE/Sources/essayer.py CHEMIN_DU_JEU compiler
   ```

   ```powershell
   python KIT_PAYSAGE/Sources/essayer.py CHEMIN_DU_JEU jouer KIT_PAYSAGE/Sources/scenarios/commun.json DOSSIER --donnee=CHEMIN_DU_JEU/Assets/Jeu/Donnees/Paysage.json
   ```

| Clé | Ce qu’elle règle |
| --- | --- |
| `graine` | Le tirage. La même graine redonne le même décor, sur tous les appareils |
| `maille` | L’espacement moyen des bosquets, en mètres |
| `palette` | Une couleur par rôle (`feuillage`, `tronc`, `roche`, `fleur`…). Les quatre tons s’en déduisent |
| `sol` | Prairie, lande, eau et rive. Choisir une lande bien différente du sol des parcelles achetées, sinon elle ressemble à un terrain à vendre |
| `recettes` | Un groupement : `coeur`, `lisiere`, `tapis`, `roches`, rayon, espacement, allongement. `rare` : jamais deux groupes rares dans des mailles voisines, hors groupes posés à la main |
| `secteurs` | Un centre, une portée, une couverture, les recettes et leur poids, les tailles, les arbres isolés, les plantes de `raccord` |
| `reliefs` | Des collines. Elles s’effacent d’elles-mêmes sur tout ce qui se construit |
| `nappes` | Lacs, mares et bassins |
| `vues` | Une ouverture gardée basse entre deux points, vers un repère |
| `reserves` | Un rond laissé libre |
| `degagements` | La distance minimale aux parcelles et à la route, par strate |

Donner à chaque secteur **une silhouette qui lui appartient** : une plante utilisée partout ne signale plus aucun lieu. Quatre à six secteurs suffisent autour du parc, plus deux pour les lointains.

## Retoucher à la main

Dans Unity, **Mobile Tycoon → Paysage → Ouvrir le paysage dans la scène**. Chaque bosquet, affleurement ou arbre isolé est un objet.

| Geste | Résultat |
| --- | --- |
| Déplacer ou tourner un groupe | Il garde sa forme |
| Déplacer un seul rocher ou un seul arbre | Le reste du groupe ne bouge pas |
| Supprimer un groupe ou une plante | L’emplacement reste libre |
| Dupliquer un groupe (Ctrl+D) | La copie devient un groupe posé à la main, `M1`, `M2`… |

Terminer par **Relever mes retouches**. Le paysage se rouvre à jour, prêt pour le geste suivant. Pour faire revenir un groupe supprimé, effacer sa ligne dans `retouches`. Seules les listes `poses` et `retouches` de `Paysage.json` changent. Ce qui est posé à la main passe avant le décor tiré au sort ; les voisins directs s’écartent, le reste ne bouge pas.

Pour refaire un seul secteur, changer ses réglages dans `secteurs` : les autres secteurs restent identiques, sauf sur leur frontière commune. Changer `graine` ou `maille` retire tout au sort ; faire les retouches après.

## Ajouter ou remplacer un modèle

- **Pour un seul jeu** : déposer le FBX dans `Assets/Jeu/Paysage/Locaux`. Avec le nom d’un modèle du kit, il le remplace. Avec un nouveau nom, déclarer sa strate dans `locaux` (`{"id": "mon-arbre", "strate": "arbre"}`), puis le citer dans une recette.
- **Pour tous les jeux** : ajouter une fonction dans [essences.py](Sources/essences.py), puis relancer [batir.py](Sources/batir.py). Pour reprendre une forme à la main, modifier le `.blend`, puis lancer [exporter.py](Sources/exporter.py) avec le nom du modèle : il efface aussi du fichier les chemins personnels gardés par Blender. `batir.py` reconstruit le `.blend` entier : ne plus l’utiliser après des retouches manuelles non reportées.

Règles d’un modèle : mètres, Z en haut, pivot au contact du sol, tronc prolongé de 0,40 m sous le sol, un seul matériau `KP_Palette`, deux objets `NOM_LOD0` et `NOM_LOD1`. Un modèle porte des rôles de couleur, jamais une couleur.

Strates : `arbre`, `rocher`, `buisson`, `sol`.

## Ce que le système garantit

- Rien ne pousse sur une route, un chemin, un parvis ou dans une parcelle ouverte. Aucun arbre haut ne masque un chemin qui passe derrière lui.
- Les secteurs, les prairies et les landes traversent les limites des futures parcelles. Aucune n’est dessinée ni annoncée.
- À l’achat, seules les plantes touchées par la nouvelle emprise se retirent. Des plantes basses de `raccord` apparaissent le long de la nouvelle lisière.
- Le bord d’une clairière est irrégulier ; les chemins restent droits.

## Contrôles

`jouer` exécute un scénario dans le vrai jeu, sur une partie jetable et sans son. Le scénario `commun.json` est **obligatoire** : `usine produire <jeu> --jusque paysage` le joue, et la livraison est refusée sans lui. La recette de départ jamais réglée est refusée aussi, comme une composition de moins de trois repères. Ce scénario convient à tous les jeux : il photographie les bords au zoom le plus large et la dernière grande parcelle avant et après son achat. L’étape `controle` vérifie chaque plante debout (passages, route, bassins, bâtiments, pied au sol, plantes qui se traversent, passage masqué), la répétition d’un même arbre, le plus grand vide et les visiteurs en marche. `mesure` relève le coût. `travelling` photographie un déplacement de caméra. `--ancien` rejoue tout avec l’ancienne forêt.

`retoucher` ouvre le paysage dans Unity, déplace, retire et copie des groupes, règle un secteur, ajoute et remplace un modèle local, puis vérifie que le reste n’a pas bougé. Le fichier du jeu est remis en place à la fin.

Résultats du premier lot : [validation.md](validation.md).
