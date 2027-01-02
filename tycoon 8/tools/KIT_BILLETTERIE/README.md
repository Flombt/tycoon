# Kit billetterie

53 pièces pour composer une entrée de parc, du simple portique au grand pavillon. Les barrières servent aussi devant les attractions.

![Les trois bâtiments au même cadrage de jeu](Vues/comparaison_portrait.jpg)

| Contenu | Emplacement |
| --- | --- |
| Pièces sources et bâtiments, Blender 5.3 | [KB_Bibliotheque_Billetterie.blend](KB_Bibliotheque_Billetterie.blend) |
| 53 pièces ([planche](Vues/pieces.jpg)) et 6 modules composés (59 FBX) | [FBX/Modules](FBX/Modules) |
| Trois bâtiments (3 FBX) | [FBX/Batiments](FBX/Batiments) |
| Palettes 64 × 64, communes avec le kit restauration | [Textures](Textures) |
| Dimensions, emprises, raccords, repères, parcours, capacités | [fiche.json](fiche.json) |
| Vues de jeu, de dessus, Unity, essais | [Vues](Vues) |
| Construction et contrôles | [Sources](Sources) |

## Bâtiments

| | Guichets | Places de file, client servi compris | Largeur bâtie | Hauteur | Triangles |
| --- | --- | --- | --- | --- | --- |
| [Entrée de départ](Vues/jeu_entree_depart.jpg) | 1 | 5 | 6 m | 5,94 m | 5 388 |
| [Pavillon couvert](Vues/jeu_pavillon_couvert.jpg) | 2 | 8 + 8 = 16 | 8 m | 5,94 m | 8 744 |
| [Grande entrée](Vues/jeu_grande_entree.jpg) | 4 | 9 + 9 + 13 + 13 = 44 | 18 m avec la sortie | 8,72 m | 21 918 |

Vues de dessus avec files et trajets : [départ](Vues/dessus_entree_depart.jpg), [pavillon](Vues/dessus_pavillon_couvert.jpg), [grande entrée](Vues/dessus_grande_entree.jpg).

## Emprise et raccords

Réserver dès le premier niveau **21 × 16 m** : X ± 10,5 et Z ± 8 autour du pivot. Les trois bâtiments ont le même pivot au sol.

| Raccord (Unity, x / z) | Rôle |
| --- | --- |
| `R_Raccord_Chemin_Public` 0 / −8 | Allée de 4 m vers le parking, à tous les niveaux |
| `R_Raccord_Allee_Parc` 0 / 8 | Allée de 4 m vers le parc, à tous les niveaux |
| `R_Raccord_Sortie_Parc` 9 / 8 et `R_Raccord_Sortie_Public` 9 / −8 | Sortie latérale de 2 m, utilisée par la grande entrée seulement |

D’un niveau à l’autre, les caisses, les places de file, les arrivées et les passages d’entrée ne bougent pas. Les files s’allongent. À l’ouverture de la grande entrée, la sortie quitte l’axe central pour x = 9 : laisser sortir les visiteurs déjà engagés avant de changer de modèle.

## Repères

| Repère | Usage |
| --- | --- |
| `R_Arrivee_01`, `_02` | Arrivée depuis le chemin public, à gauche et à droite de l’axe |
| `R_File_01_Debut` | Bouche de la file 01, à relire après chaque agrandissement |
| `R_File_01_Place_05` … `_02` | Places d’attente, de l’arrière vers la caisse |
| `R_Commande_01` | Visiteur servi (place 1) |
| `R_Caisse_01`, `R_Service_01` | Caisse, employé |
| `R_Indicateur_01` | Indicateur de service, au-dessus du visiteur servi |
| `R_Passage_Parc_01`, `R_Parc_01` | Passage emprunté après la caisse, arrivée dans l’allée du parc |
| `R_Sortie_Debut`, `R_Passage_Sortie`, `R_Sortie_01` | Sortie du parc vers le chemin public |

Guichets 01 et 02 : sortie par le portique central. Guichets 03 et 04 : chacun son passage latéral.

## Assembler

Dans Blender : mètres, Z en haut, sol à Z = 0, façade vers −Y. Dans Unity : Y en haut, façade vers −Z. Trame de 4 m, demi-trame de 2 m, barrières sur une grille de 1 m.

| Pivot | Pièces |
| --- | --- |
| **centre** de case | Dalles, allées, toits |
| **nœud** | Poteau, mât, angles et fins d’auvent, potelet, angle de barrière |
| **bord**, dehors vers −Y | Guichets, parois, passages, poutres, auvents, portiques, lisses |
| **objet** | Borne, totem, panneaux, motifs, fanion |

- **Travée de 2 m** : quatre `KR_Poteau`, quatre `Poutre_2`, un toit. Ne poser qu’un poteau par nœud commun.
- **Côtés** : `Guichet_2`, `Guichet_Ferme_2`, `Passage_2`, `Passage_Ferme_2` et les trois parois se remplacent partout.
- **Toits** : `Toit_Chapiteau_2x2` et `Toit_Passage_2x2` ont la même emprise. `Toit_Chapiteau_4x4` se pose sur `KR_Rehausse_4`.
- **Auvents** : toile et verre s’échangent. Tourner un coin avec `Auvent_Angle`, fermer chaque bout avec `Auvent_Fin_G` ou `_D`, vus de l’extérieur. Même logique pour les lambrequins.
- **Portique** : `Portique_Soleil` va directement sur la poutre, 14 cm plus haut devant une verrière, 24 cm en avant et plus bas devant une rehausse.
- **Barrières** : un `Barriere_Potelet` à chaque bout de lisse. `Barriere_Angle` couvre 1 m de chaque côté du coin.
- **Enseignes** : support, panneau et motif séparés, sur les raccords `R_Panneau` et `R_Motif`. Les motifs du kit restauration conviennent.

Prêts à poser : `Module_Guichet`, `Module_Passage`, `Module_Portique`, `Module_File_2`, `Module_File_Angle`, `Module_File_Fin`. Deux modules côte à côte auraient leurs poteaux en double : retirer ceux du second.

**File d’attraction.** Répéter `Module_File_2` tous les 2 m, tourner avec `Module_File_Angle`, finir par `Module_File_Fin`. Exemple de file repliée dans les [essais](Vues/essais_raccords.jpg).

**Habillage.** Remplacer la matière `KR_Palette_Refuge` par `KR_Palette_Aqua` suffit ([résultat](Vues/habillage_aquatique.jpg)). Un nouveau thème demande une palette avec les mêmes cases.

## Repris du kit restauration

`KR_Poteau`, `KR_Poutre_4`, `KR_Rehausse_4`, `KR_Rehausse_Poteau`, `KR_Chemin_2x2`, `KR_Dalle_4x4`, `KR_Jardiniere_1` et `KR_Caisse` sont repris sans changement, sous leur nom d’origine. Leurs FBX sont fournis dans `FBX/Modules/Reprises`.

Les auvents de ce kit ne sont pas repris. Larges de 3,60 m et 2,48 m, ils ne suivent pas la trame de 2 m, et leur bord descend à 2,13 m et 1,95 m, devant la caisse.

## Import Unity

1. Cocher **Bake Axis Conversion** sur les FBX.
2. Importer les palettes en filtre **Point**, sans mipmap ni compression.
3. Associer `KR_Palette_Refuge` et `KR_Verre` à deux matières du projet. Le verre est transparent.

Comme pour le kit restauration, ranger ces FBX hors de `Assets/Jeu/Modeles/` : l’import automatique de l’usine retire les matières et tourne les modèles.

## Contrôles réalisés

Mesures complètes dans le [rapport](Sources/controle/rapport.json). Gabarit : 0,25 m de rayon, 1,80 m de haut.

- **Pièces et raccords** : volumes fermés, reprises identiques au kit restauration, sections jointives, cinq travées aux côtés, toits et auvents échangés, sans jour ni croisement ([bancs d’essai](Vues/essais_raccords.jpg)).
- **Trajets**, files vides puis pleines, à 0, 90, 180 et 270 degrés : arrivée, file, caisse, passage, parc, sortie. L’axe du visiteur reste à 0,43 m au moins de tout obstacle, virages compris, soit 0,18 m autour du gabarit.
- **Passages** : 1,40 m entre les vantaux latéraux et à la sortie, 1,16 m entre borne et guichet, 1,04 m entre les bornes. Rien au-dessus d’un trajet à moins de 2,60 m.
- **Roulement à la caisse** : le visiteur servi part au moment exact où le suivant avance, tous guichets ensemble, avec arrivées et sortie. Deux personnes restent à 0,51 m d’axe en axe au plus près, dans le virage des files 03 et 04, pour 0,50 m de gabarit. À la caisse, 0,55 m sans temps de réaction et 0,72 m avec 0,3 s.
- **Emprise** : toits à 0,50 m du bord de la parcelle, barrières à 0,40 m, décors à 0,94 m, poteaux à 0,38 m, dans les quatre orientations.
- **Vue de jeu** : visiteur servi, caisse et indicateur visibles à tous les guichets ([quatre orientations](Vues/quatre_orientations.jpg)).
- **Contre-épreuve** : une jardinière dans le passage et un guichet avancé ont bien été signalés.
- **Unity** : les 62 FBX sont importés dans Unity 6000.2.13f1 et comparés au `.blend` : 907 objets, dont 296 repères, sans écart d’échelle, d’axe, de pivot, de position ni de matière. Voir la [vue portrait](Vues/unity_portrait.jpg) et les [quatre orientations](Vues/unity_quatre_orientations.jpg). Les capsules y sont posées sur les repères lus dans les FBX.

## Points ouverts

- Marche et attente avec les vrais personnages animés : seul un gabarit rond a été testé.
- Sous les auvents en toile, l’employé est caché en vue de jeu. La caisse et le visiteur servi restent visibles. Il est entièrement visible à l’entrée de départ.
- Rendu avec les matières et la lumière d’un jeu, scintillement en mouvement, fluidité sur téléphone. La grande entrée compte 278 objets : activer le regroupement statique. Aucun modèle simplifié n’est fourni.
- `python -m usine.publier` ne connaît pas encore ce dossier.

## Reconstruire

Garder `KIT_RESTAURATION` à côté de ce dossier : les scripts y lisent la trame, les palettes et les pièces reprises. Depuis `Sources` :

```powershell
blender -b --factory-startup --python-exit-code 3 --python batir.py -- blend fbx
blender -b --factory-startup ../KB_Bibliotheque_Billetterie.blend --python-exit-code 3 --python controles.py -- RAPPORTS/Grande_Entree.json Grande_Entree
```

`batir.py` remplace le `.blend` et les FBX : enregistrer à part toute retouche manuelle. Il passe par un dossier temporaire à la racine du disque, modifiable avec la variable `KB_TEMP`. Les plans des bâtiments sont dans `plans.py`, les pièces dans `pieces_billetterie.py`. L’usage de `vues.py`, `planches.py`, `fiche.py` et `ControleUnity.cs` est indiqué dans leurs premières lignes.
