# Kit restauration

61 pièces pour composer un snack, un restaurant ou une halle, en deux habillages : refuge de montagne et parc aquatique.

![Six bâtiments au même cadrage](Vues/comparaison_six_batiments.jpg)

| Contenu | Emplacement |
| --- | --- |
| Sources Blender 5.3, palettes embarquées | [KR_Bibliotheque_Restauration.blend](KR_Bibliotheque_Restauration.blend) |
| Pièces et travées prêtes à répéter (65 FBX) | [FBX/Modules](FBX/Modules) |
| Kiosque, Restaurant, Halle dans les deux habillages (6 FBX) | [FBX/Assemblages](FBX/Assemblages) |
| Palettes 64 × 64 | [Textures](Textures) |
| Boîtes, raccords, repères, trajets et sièges chiffrés | [fiche.json](fiche.json) |
| Vues de jeu, de dessus, essais de raccords, Unity | [Vues](Vues) |
| Scripts de construction et de contrôle | [Sources](Sources) |

## Bâtiments

| | Travées de 4 m | Assises | Files | Triangles refuge / aquatique |
| --- | --- | --- | --- | --- |
| Kiosque | 1 | 8 | 1 | 7 054 / 7 380 |
| Restaurant | 2, plus 1 en terrasse couverte | 24 | 1 | 12 006 / 12 784 |
| Halle | 6 (3 × 2) | 40 | 2 | 20 544 / 21 040 |

Chaque file compte 8 places, commande comprise, au pas de 0,72 m. Vues de dessus avec trajets : [kiosque](Vues/dessus_kiosque_refuge.jpg), [restaurant](Vues/dessus_restaurant_aqua.jpg), [halle](Vues/dessus_halle_refuge.jpg).

## Grille et pivots

Dans Blender : mètres, Z en haut, sol à Z = 0, façade vers −Y. Dans Unity : Y en haut, façade vers −Z.

| Mesure | Valeur |
| --- | --- |
| Trame / demi-trame | 4 m / 2 m |
| Poteau | 0,24 m |
| Façade entre poteaux | 3,76 m |
| Sol fini / chemin | 0,06 m / 0,02 m |
| Dessous de poutre | 2,96 m |
| Plan d’appui des toitures | 3,20 m, ou 4,40 m sur une rehausse |

Le pivot dépend de la famille : **centre** de travée (dalles, couvertures), **nœud** de trame (poteaux, angles), **bord** au milieu d’un côté, dehors vers −Y (façades, poutres, rives, garde-corps), **objet** posé (mobilier). Les raccords sont des repères nommés `R_…`.

## Pièces compatibles

- **Façades** : pleine, vitrée, entrée, baie de service et porte de service se remplacent sur tout côté de travée. Le muret ouvert existe en habillage aquatique, le garde-corps de travée va partout.
- **Toitures à deux pans** : `Toit_2P` et `Verriere` partagent rives, pignon, angles, chéneau et solin `2P`.
- **Toitures légères** : `Couverture_Legere` utilise les mêmes pièces en version `Toile`.
- **Toitures côte à côte** : poser un chéneau entre deux toits à la même hauteur, un solin contre une rehausse, et `Cheneau_Fin` à chaque bout.
- **Terrasse** : la pergola est autonome et reçoit le vélum. Le parasol se pose au centre d’une table carrée.
- **Comptoirs** : droit et présentoir ont le même encombrement de 1,50 m, l’angle se pose au bout. Une baie reçoit deux modules.
- **Enseigne** : support, panneau et motif sont séparés. Trois motifs : couverts, glace, tasse.
- **Répétition** : `KR_Travee_4x4`, puis les fins `Droite`, `Arriere` et `Angle`.

Pour changer d’habillage sur une pièce commune, remplacer la matière `KR_Palette_Refuge` par `KR_Palette_Aqua`. Un troisième thème demande une nouvelle palette avec les mêmes cases.

## Emprise et repères

Les trois bâtiments ont le même pivot au sol. Réserver dès le kiosque **14 × 17 m** (X ± 7, Z ± 8,5), délimités par `R_Emprise_Min` et `R_Emprise_Max`.

| Repère | Usage |
| --- | --- |
| `R_Entree_01`, `R_Sortie_01` | Raccords au chemin, fixes à tous les niveaux |
| `R_Entree_02` | Entrée de la deuxième file, à garder libre jusqu’à la halle |
| `R_File_01_Debut`, `R_File_01_Place_07` à `02`, `R_Commande_01` | File, de l’arrière vers le comptoir |
| `R_Service_01` | Employé derrière le comptoir |
| `R_Passage_…` | Accès aux tables et retour |
| `R_Assise_T01_A` | Un siège : table, puis place |

Une assise garde son nom et sa position d’un niveau à l’autre. T01 et T02 existent partout, T03 et T04 dès le restaurant, T07 à T09 dans la halle. T05 et T06 disparaissent au passage à la halle : libérer ces 8 places avant l’amélioration.

## Import Unity

1. Cocher **Bake Axis Conversion** sur les FBX.
2. Importer les palettes en filtre **Point**, sans mipmap ni compression.
3. Associer `KR_Palette_Refuge`, `KR_Palette_Aqua` et `KR_Verre` à trois matières du projet. Le verre est transparent.

Le script [ControleUnity.cs](Sources/ControleUnity.cs) applique ces réglages et compare l’import aux [valeurs attendues](Sources/controle/attendu.json).

## Avec l’usine IDLE GAME FACTORY

Ces FBX se posent directement dans une scène Unity. L’import automatique de l’usine (`Assets/Jeu/Modeles/`) ne les accepte pas : il retire les matières, tourne les modèles d’un demi-tour et attend des noms en `_LOD0` ou `_Verre`. Ranger le kit dans un autre dossier. Les entrées, les sorties et la hauteur des repères de siège diffèrent aussi du gabarit `restaurant` : lire les repères du kit.

## Contrôles réalisés

Les mesures de raccords et de trajets sont dans le [rapport](Sources/controle/rapport.json).

- **Raccords** : travée répétée, échanges de façade, échange de toiture et noue sur quatre [bancs d’essai](Vues/essais_raccords.jpg), sans jour ni croisement.
- **Trajets** : entrée, comptoir, chaque siège, sortie, avec un gabarit de 0,25 m de rayon et 1,80 m de haut, files pleines, à 0, 90, 180 et 270 degrés. Aucun défaut. Un obstacle ajouté à part, pour éprouver le contrôle, a bien été détecté.
- **Unity 6000.2.13f1** : 71 FBX importés, aucun écart d’échelle, d’axe, de pivot, de matière, de repère ou de maillage partagé. Voir les [quatre orientations](Vues/unity_quatre_orientations.jpg).

L’entrée la plus étroite, celle de la halle refuge, mesure 1,56 m. Dans les files, le décor reste à 0,50 m au moins de l’axe, soit 0,25 m autour du gabarit.

## À vérifier dans le jeu

- Marche, attente et assise avec les vrais personnages : seul un gabarit a été testé.
- Rendu avec les matières du jeu, en particulier le verre.
- Fluidité sur téléphone. La halle compte jusqu’à 177 objets : activer le regroupement statique. Aucun modèle simplifié pour les vues lointaines n’est fourni.

## Reconstruire

Blender 5.3 suffit pour modifier le `.blend` à la main. Pour régénérer le `.blend` et les FBX, puis relancer les contrôles, depuis `Sources` :

```powershell
blender -b --factory-startup --python-exit-code 3 --python batir.py -- blend fbx
blender -b --factory-startup ../KR_Bibliotheque_Restauration.blend --python-exit-code 3 --python controles.py -- RAPPORTS/tout.json
```

`batir.py` remplace le `.blend` et les FBX : enregistrer à part toute retouche manuelle. Il passe par un dossier temporaire à la racine du disque, modifiable avec la variable `KR_TEMP`.

`fiche.json` et le rapport viennent ensuite de `fiche.py`, les rendus de `vues.py`, les planches de `planches.py` (Python avec Pillow). L’usage de chaque script est indiqué dans ses premières lignes.
