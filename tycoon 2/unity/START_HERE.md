# Vallée des Sapins, version Unity

Portage du jeu web du dossier parent : mêmes règles, mêmes prix, mêmes bâtiments. Depuis le 30 décembre 2026, l'accueil et le paysage vont plus loin que sur le web (voir « Mises à jour »). Dernière révision du dépôt reprise : `74f8ed7`, le 1er janvier 2027.

- **Jouer** : double-clic sur `Jouer.command` (Mac, fenêtre portrait 486 × 864, agrandissable).
- **Commandes** : glisser pour se déplacer, molette ou pincement pour zoomer, toucher un bâtiment pour ouvrir sa fiche, maintenir un bouton d'achat pour répéter. Au clavier : flèches, `+`, `-`, `Échap`.
- **Sauvegarde** : automatique toutes les 10 secondes et à la fermeture, dans `~/Library/Application Support/com.flo.tycoon.vallee_des_sapins/sauvegarde`. Elle est séparée de celle du jeu web : une partie commencée dans le navigateur n'est pas reprise ici.

## Où modifier

| Quoi | Où |
| --- | --- |
| Prix, durées, places, objectifs | `Assets/Jeu/Config/Site.cs` |
| Règles, visiteurs, voitures, économie | `Assets/Jeu/Core/` (sans Unity) |
| Cadrage des fiches, place des cadrans | `CameraRig.cs` (`Fit`, `Show`, `DialPlan`) et `World.Outline` |
| Modèles, caméra, scène | `Assets/Jeu/View/Models.cs`, `CameraRig.cs`, `World.cs` |
| Composition du paysage : bois, clairières, rochers, sommets | `Assets/Jeu/View/Paysage.cs` (le même que `js/view/paysage.js`) |
| Paysage propre à Unity : essences, lac, futures parcelles | `Assets/Jeu/View/Nature.cs` |
| Repère du premier geste, prochaine étape | `Hud.Mark`, `Pages.Etape` dans `Assets/Jeu/UI/` |
| Moteur d'affichage | `Assets/Jeu/View/Kit.cs` et `Resources/Kit.shader` |
| Textes des fiches, icônes | `Assets/Jeu/UI/Pages.cs`, `Icons.cs` |
| Apparence de l'interface | `Assets/Jeu/UI/Hud.uss` |
| Sons | `Assets/Jeu/Audio/Sound.cs` |

Chaque fichier garde le nom et l'ordre de son équivalent dans `js/`. La scène, le matériau et le panneau de `Assets/Jeu/Scene` sont créés par `Assets/Jeu/Editor/Build.cs` : ne pas les corriger à la main.

## Reconstruire

Depuis ce dossier (Unity 6000.2.13f1, un seul Unity à la fois grâce à `tour.py`) :

```bash
python3 "../../tycoon 3/tools/PORT_UNITY/tour.py" unity -batchmode -nographics -quit -buildTarget OSXUniversal -projectPath "$PWD" -executeMethod Build.Mac -logFile "$PWD/Logs/build.log"
```

## Vérifier

Les règles, sans lancer Unity :

```bash
~/.dotnet/dotnet run -c Release --project Tests -- rules
```

```bash
~/.dotnet/dotnet run -c Release --project Tests -- page
```

```bash
~/.dotnet/dotnet run -c Release --project Tests -- economy
```

```bash
~/.dotnet/dotnet run -c Release --project Tests -- parking
```

```bash
~/.dotnet/dotnet run -c Release --project Tests -- cycle
```

`page` contrôle le cadrage sur quatre tailles d'écran, les cadrans, les portes des toilettes, les gestes, le nom sur l'arche, le paysage et la fiche du nouvel hiver. `cycle` joue trente minutes à cinq niveaux, puis ferme les entrées. `reprise`, suivi de fichiers de sauvegarde (par exemple `../tests/anciennes/*.json`), ouvre d'anciennes parties, joue 30 minutes et les réenregistre.

`copie`, `vue`, `fiches` et `son`, suivis d'un dossier, écrivent un fichier à comparer avec celui du JavaScript (`Tests/copie.js`, `vue.js`, `fiches.js`, `son.js`). `vue` et `fiches` comparent la scène et les fiches du web : ils laissent de côté `Nature.cs` et la nouvelle fiche Parc, propres à Unity. `son` vérifie aussi un changement de cadence de la sortie audio.

Le jeu compilé joue seul un scénario à la souris et range ses images et `journal.txt` dans le dossier indiqué, sans toucher à la vraie sauvegarde :

```bash
open "Builds/Mac/Tycoon.app" --args -screen-fullscreen 0 -screen-width 486 -screen-height 864 -capture "$HOME/Desktop/capture-vallee"
```

## Mises à jour

### 1er janvier 2027 (révision `74f8ed7`)

Règles, à l'identique dans `js/core/` et `Core/` :

- **Ouverture** : une partie neuve est prête et vide, sans rien simuler en cachette. Ceci remplace la « partie neuve » du 31 décembre. Elle commence avec 70 pièces au lieu de 60, seul changement de départ : les prix restent les mêmes.
- **Visite** : sa durée est fixée à l'arrivée et gardée dans la sauvegarde. L'heure passée, le visiteur finit son activité, quitte la file à pied et rend sa place une seule fois.
- **Voitures** : chacun revient à la sienne, qui attend le dernier passager. La portière s'ouvre à l'approche et se ferme après.
- **Arrivées** : une part des places reste ouverte aux voitures ; la navette ne remplit plus le parc à elle seule.
- **Navette** : elle dépose au plus une fois par tirage de 180 à 205 s, au passage suivant de son horaire, donc toutes les 184 à 240 s. Un passage sans personne à déposer ni à reprendre n'a pas lieu.
- **Parking** : places numérotées par rangées depuis l'entrée. Une partie d'avant garde les siennes.

Affichage, dans les deux versions : accueil bâti et enrichi à chaque niveau, nom de la vallée sur l'arche, cadrans à l'écart des employés et des enseignes, portes des toilettes, portières, gestes propres à chacun, paysage composé (`Paysage.cs`).

Unity seulement : la carte « Prochaine étape » attend que la première famille descende de voiture, car elle cachait l'allée par où la voiture entre.

Les images d'avant et d'après sont dans `Validation/mise-a-jour-2027-01-01/`.

### 31 décembre 2026 (révision `3509947`)

Règles, à l'identique dans `js/core/` et `Core/` :

- **Chantiers** : un chantier dont le délai est écoulé attend que le bâtiment se vide. La jauge s'arrête à 99 % et la fiche dit ce qu'on attend. Les nouveaux clients n'entrent plus pendant ce temps : 58 s d'attente au plus dans l'épreuve.
- **Sortie du parking** : une voiture prête cède le passage pendant 12 s, puis passe devant une arrivée ; après 20 s elle réserve la voie, après 50 s elle est prioritaire. Deux voitures qui sortent ne se touchent plus (0,44 m au plus près, contre 0,08 m).
- **Navette et chorale** : tous les passagers descendent et sont servis (3 sur 4 auparavant au niveau 2).
- **Gains ×2** : le temps restant passe à l'hiver suivant.
- **Partie neuve** : deux premiers achats sont possibles, le repère montre le moins cher.
- **Champ argenté** : il était trop peu visité (13 à 14 %), il dépasse maintenant le minimum.

Affichage, dans les deux versions :

- **Cadrage** : l'ouverture et les fiches se règlent sur la silhouette du bâtiment, faîte et nacelles comprises, et sur la place laissée par la fiche et les boutons.
- **Cadrans** : jamais sous un bouton, sur un autre cadran ou devant un passager.
- **Petits écrans** : 390 × 844 et 360 × 640. Sous 380 points, le bouton de la vallée d'essai dit seulement « Revenir ».
- **Nouvel hiver** : la fiche donne le bonus total, ce qui repart de zéro et ce qui reste.
- **Modèles** : plus de faces confondues (elles scintillaient quand la carte bougeait), enseignes des comptoirs posées sur des poteaux, pieds des rennes au sol.

Unity seulement : pincement au pavé tactile, molette réglée comme celle du navigateur, « ×2 » et « Aa » penchés, invite du champ « Nom de la vallée » en gris, plus aucun message de police au démarrage, et un repère qui ne couvre ni enseigne ni entrée.

Les images d'avant et d'après sont dans `Validation/mise-a-jour-2026-12-31/`.

### 30 décembre 2026

Règles, à l'identique dans `js/core/traffic.js` et `Core/Traffic.cs` :

- **Parking** : une voiture prête en attente n'arrête plus toutes les autres. Au dernier niveau, quand les 40 voitures partent en même temps, la dernière attend 93 s au lieu de 153 s, et la moitié des voitures 41 s ou moins au lieu de 58 s. En partie normale, l'attente ne change presque pas (une demi-seconde en général, 16 s au pire) : le parking y est rarement plein.

Unity seulement :

- **Premier geste** : un repère vert est posé sur la parcelle de la mise en filet, avec son gain par visiteur et son prix. Le toucher ouvre la fiche sans rien dépenser. Une parcelle libre se touche aussi directement.
- **Prochaine étape** : affichée en bas à gauche, avec son prix ou sa condition.
- **Fiche Parc** : les 17 bâtiments, une fois chacun ; ceux qui sont ouverts d'abord, puis ceux qui s'achètent, puis les terrains à venir.
- **Paysage** : lac gelé à l'est, bois de bouleaux et tour de guet à l'ouest, sommets au nord, coupe de bois et cabane au sud. Les futures parcelles sont des clairières, défrichées au début des travaux ; un écriteau marque celles qui s'achètent.
- **Technique** : tampons graphiques sans verrou, son recalé si la sortie audio change, fermeture d'un scénario figé après 60 s.

Les images d'avant et d'après sont dans `Validation/mise-a-jour/`.

## Vérifié le 1er janvier 2027

Règles et affichage, sans Unity :

- Les 26 épreuves de règles, les 9 d'économie, les 11 d'affichage, celle du parking et celle du cycle passent, avec les mêmes résultats que le JavaScript (qui a 16 épreuves d'affichage). Prix inchangés ; progression complète en 3,50 h contre 3,40 h (moyenne de huit tirages : + 3 %, et + 4,9 % au plus sur un tirage).
- Comparaison ligne à ligne avec le JavaScript, sans aucun écart : 240 états de partie, 231 achats, 94 995 lignes de modèles, de caméra et de lumière, 1 208 lignes de textes de fiches.
- Trois parties chargées du 31 décembre (jusqu'à 170 visiteurs et 40 voitures) et les sauvegardes écrites par l'ancien jeu s'ouvrent, continuent 30 minutes et se réenregistrent, avec les mêmes recettes dans les deux langages.
- Trente minutes simulées par niveau, avant et après :

| Niveau | Plus longue attente entre deux arrivées | Visite la plus longue | Navette, écart minimal | Sortie de tous, entrées fermées |
| --- | --- | --- | --- | --- |
| 1 | 30 s → 27 s | 3,2 → 3,6 min | aucune | 1,9 → 3,2 min |
| 2 | 29 s → 32 s | 7,0 → 7,1 min | 60 → 240 s | plus de 40 → 6,2 min |
| 3 | 30 s → 32 s | 11,6 → 7,7 min | 58 → 232 s | plus de 40 → 6,2 min |
| 5 | 29 s → 32 s | 18,9 → 8,2 min | 54 → 216 s | plus de 40 → 7,7 min |
| 10 | 89 s → 25 s | 27,2 → 12,5 min | 44 → 220 s | plus de 40 → 11,9 min |
| 10, second tirage | 55 s → 25 s | 24,9 → 12,4 min | 44 → 220 s | plus de 40 → 11,6 min |

Dans le jeu compilé pour Mac :

- Scénario complet à 486 × 864 puis à 360 × 640 : 71 contrôles à chaque taille, aucun échec, aucune erreur. Il ouvre aussi les sauvegardes d'avant (2, 6, 13 et 17 bâtiments).
- Première voiture entière à l'écran, sans rien dessus, 1,4 s après l'ouverture aux deux tailles.
- 364 boutons mesurés à 486, 390 et 360 points de large, texte normal et agrandi, bonus actif ou non : icône à 5 points au moins du texte, bord à 8 points au moins. Plus de 1 000 textes regardés, aucun ne déborde.
- Parc complet : 120 images par seconde avant et après ; calcul par image 0,25 → 0,34 ms. Au dernier passage à 486, une autre fenêtre couvrait le jeu : son journal indique 42 images par seconde, mesure à ne pas retenir.

Captures, journaux et mesures : `Validation/mise-a-jour-2027-01-01/`.

Vérifié le 30 décembre et non rejoué : quitter puis relancer par `Jouer.command` reprend la partie, et le jeu se met en pause quand sa fenêtre est entièrement recouverte. Sept sons comparés à ceux du navigateur : écart maximal 0,0001.

## Écarts avec le web

- Repère du premier achat, prochaine étape et fiche Parc complète : propres à Unity. Le paysage suit la même composition, avec en plus les bouleaux, le lac, la tour de guet et les futures parcelles.
- **Police** : Unity prend la police ronde du Mac, premier choix de la feuille de style, à laquelle Chrome ne donne pas accès : il en affiche une autre. Les graisses et quelques retours à la ligne diffèrent. Sans cette police, Unity prend la sienne.
- La musique est improvisée au hasard, comme sur le web : deux écoutes ne sont jamais identiques.
- La partie est enregistrée à part.

## Non vérifié

- Un autre ordinateur, un écran non Retina, un téléphone ou une tablette.
- Le pincement avec de vrais doigts : seulement avec des évènements simulés.
- Un vrai branchement de casque : seul le redémarrage de la sortie audio a été essayé, à la même cadence ; le changement de cadence est vérifié par le calcul.
- L'écoute de la musique et des sons par une personne.
- Une longue partie jouée par une personne : la durée de progression vient d'une simulation.
