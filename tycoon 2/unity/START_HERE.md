# Vallée des Sapins, version Unity

Portage du jeu web du dossier parent : mêmes règles, mêmes prix, mêmes bâtiments. Depuis le 30 décembre 2026, l'accueil et le paysage vont plus loin que sur le web (voir « Mises à jour »). Dernière révision du dépôt reprise : `3509947`, le 31 décembre 2026.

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
| Paysage autour du parc : essences, lac, sommets, futures parcelles | `Assets/Jeu/View/Nature.cs` |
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

`page` contrôle le cadrage sur quatre tailles d'écran, les cadrans, les arbres et la fiche du nouvel hiver. `reprise`, suivi de fichiers `.sav`, ouvre d'anciennes parties, joue 30 minutes et les réenregistre.

`copie`, `vue`, `fiches` et `son`, suivis d'un dossier, écrivent un fichier à comparer avec celui du JavaScript (`Tests/copie.js`, `vue.js`, `fiches.js`, `son.js`). `vue` et `fiches` comparent la scène et les fiches du web : ils laissent de côté `Nature.cs` et la nouvelle fiche Parc, propres à Unity. `son` vérifie aussi un changement de cadence de la sortie audio.

Le jeu compilé joue seul un scénario à la souris et range ses images et `journal.txt` dans le dossier indiqué, sans toucher à la vraie sauvegarde :

```bash
open "Builds/Mac/Tycoon.app" --args -screen-fullscreen 0 -screen-width 486 -screen-height 864 -capture "$HOME/Desktop/capture-vallee"
```

## Mises à jour

### 31 décembre 2026 (révision `3509947`)

Règles, à l'identique dans `js/core/` et `Core/` :

- **Chantiers** : un chantier dont le délai est écoulé attend que le bâtiment se vide. La jauge s'arrête à 99 % et la fiche dit ce qu'on attend. Les nouveaux clients n'entrent plus pendant ce temps : 58 s d'attente au plus dans l'épreuve.
- **Sortie du parking** : une voiture prête cède le passage pendant 12 s, puis passe devant une arrivée ; après 20 s elle réserve la voie, après 50 s elle est prioritaire. Deux voitures qui sortent ne se touchent plus (0,44 m au plus près, contre 0,08 m).
- **Navette et chorale** : tous les passagers descendent et sont servis (3 sur 4 auparavant au niveau 2).
- **Gains ×2** : le temps restant passe à l'hiver suivant.
- **Partie neuve** : visiteurs et voitures déjà en place à la première image. Deux premiers achats sont possibles, le repère montre le moins cher.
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
- **Prochaine étape** : toujours affichée en bas à gauche, avec son prix ou sa condition.
- **Fiche Parc** : les 17 bâtiments, une fois chacun ; ceux qui sont ouverts d'abord, puis ceux qui s'achètent, puis les terrains à venir.
- **Paysage** : lac gelé à l'est, bois de bouleaux et tour de guet à l'ouest, sommets au nord, coupe de bois et cabane au sud. Les futures parcelles sont des clairières, défrichées au début des travaux ; un écriteau marque celles qui s'achètent.
- **Technique** : tampons graphiques sans verrou, son recalé si la sortie audio change, fermeture d'un scénario figé après 60 s.

Les images d'avant et d'après sont dans `Validation/mise-a-jour/`.

## Vérifié le 31 décembre 2026

Règles et affichage, sans Unity :

- Les 19 épreuves de règles, les 9 d'économie, les 5 d'affichage et celle du parking passent, avec les mêmes résultats que le JavaScript (qui a 10 épreuves d'affichage). Progression complète en 3,4 h, comme avant ; prix inchangés.
- Comparaison ligne à ligne avec le JavaScript, sans aucun écart : 240 états de partie, 231 achats, 87 518 lignes de modèles, de caméra et de lumière, 1 223 lignes de textes de fiches.
- Quatorze parties écrites par la version du 30 décembre s'ouvrent à l'identique, continuent 30 minutes et se réenregistrent, dans les deux langages.
- Attentes au parking, foule au niveau 10, seize tirages : 95 % des voitures attendent moins de 14,5 s (16,7 s avant) ; 95 % des piétons moins de 2,4 s (2,3 s avant). La pire attente d'une voiture passe de 27 à 30 s. Quand 40 voitures partent ensemble, rien ne change : 93 s pour la dernière.

Dans le jeu compilé, à la souris et au clavier simulés, le scénario complet passe sans échec ni erreur à 486 × 864 puis à 360 × 640 points (64 contrôles à chaque fois) :

- ouverture, repère du premier geste, prochaine étape, fiche Parc complète, fiche d'un chantier qui attend ;
- sauvegardes d'avant les deux mises à jour ouvertes, puis jouées une minute ;
- partie neuve à 60 pièces, bouton Parc, achat, améliorations, bouton maintenu ;
- glisser, molette, pincement (évènements simulés), recentrage, flèches, `+`, `-`, `Échap` ;
- toucher un bâtiment, suivre un visiteur, toutes les fiches ;
- texte agrandi, neige coupée, vallée d'essai et retour, nom accentué gardé ;
- sauvegarde écrite puis relue, identique au caractère près ;
- fenêtres de 1200 × 760, 390 × 844, 380 × 700, 360 × 640 et 320 × 640 ;
- redémarrage de la sortie audio, la musique continue ;
- aucun texte ne sort de son bouton ni de sa carte, sur toutes les images du scénario ;
- parc complet : 94 images par seconde à 486 × 864, pendant que d'autres programmes tournaient, et 120 à 360 × 640 ; 0,3 ms de calcul par image.

Vérifié le 30 décembre et non rejoué : quitter puis relancer par `Jouer.command` reprend la partie, et le jeu se met en pause quand sa fenêtre est entièrement recouverte. Sept sons comparés à ceux du navigateur : écart maximal 0,0001.

## Écarts avec le web

- Repère du premier achat, prochaine étape, fiche Parc complète et paysage : propres à Unity.
- **Police** : Unity prend la police ronde du Mac, premier choix de la feuille de style, à laquelle Chrome ne donne pas accès : il en affiche une autre. Les graisses et quelques retours à la ligne diffèrent. Sans cette police, Unity prend la sienne.
- La musique est improvisée au hasard, comme sur le web : deux écoutes ne sont jamais identiques.
- La partie est enregistrée à part.

## Non vérifié

- Un autre ordinateur, un écran non Retina, un téléphone ou une tablette.
- Le pincement avec de vrais doigts : seulement avec des évènements simulés.
- Un vrai branchement de casque : seul le redémarrage de la sortie audio a été essayé, à la même cadence ; le changement de cadence est vérifié par le calcul.
- L'écoute de la musique et des sons par une personne.
- Une longue partie jouée par une personne : la durée de progression vient d'une simulation.
