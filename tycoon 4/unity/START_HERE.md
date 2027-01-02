# THOCK! L'usine à claviers, version Unity

Le jeu web de `tycoon 4`, porté dans Unity 6000.2.13f1 : mêmes règles, mêmes prix, mêmes sons. Le guidage va plus loin que le web depuis le 30 décembre 2026. À jour de la révision `74f8ed7` du dépôt `Flombt/tycoon` (commit 116, 1er janvier 2027).

- **Jouer** : double-clic sur `Jouer.command` (Mac, portrait 486 × 864). Tape sur ton clavier ou clique sur les touches dessinées.
- **Recompiler** : `sh Tests/build.sh` (environ une minute).
- **Régler l'équilibre** : `Assets/Jeu/Config/Site.cs`, puis recompiler.
- **Sauvegardes** : dossier de l'application (`~/Library/Application Support/Tycoon/THOCK!/Sauvegarde`). La partie et l'essai « argent illimité » sont séparés ; « tout au maximum » n'est jamais enregistré. La partie du navigateur n'est pas reprise.

## Où trouver quoi

Un fichier C# porte le nom de son équivalent JavaScript.

| Dossier de `Assets/Jeu` | Contenu |
|---|---|
| `Config/Site.cs` | Réglages d'équilibre |
| `Core/` | Règles sans affichage : `Session`, `Base` |
| `Audio/` | `Synth` (sons calculés), `Mixer` (mixage), `Sound` (lecture et musique) |
| `View/` | `Gl` (moteur), `World` (usine), `Deck` (grand clavier), `Glyphs` (lettres), `Fx` (effets), `Native` (appels macOS) |
| `UI/` | `Hud` (interface), `Slab` (blocs et ombres), `Icons`, `Hud.uss` (mise en forme) |
| `Main.cs` | Boucle, gestes, clavier, sauvegarde |
| `Scenario.cs` | Contrôle automatique du jeu compilé |
| `Editor/Build.cs` | Crée la scène et compile |

`Scene/Game.unity` et `UI/Panel.asset` sont créés par `Build.cs` : ne pas les corriger à la main.

## Contrôles

```bash
sh Tests/compare.sh
```

Compare prix, économie et sons au JavaScript.

```bash
sh Tests/suite.sh /tmp/thock
```

Joue dix scénarios dans le jeu compilé, avec une sauvegarde jetable : partie, reprise, retour d'absence, nouveautés (dossier `-ajouts`), corrections du 31 décembre (dossier `-corrections`), partie neuve et décor (`-neuf`), textes des boutons (`-textes`) et une partie de chacune des trois versions précédentes (dossiers `-ancienne-…`). Images et journal vont dans le dossier donné.

```bash
sh Tests/suite.sh /tmp/thock-petit 720 1280
```

La même chose dans une petite fenêtre : 720 × 1280 pixels font 360 × 640 points sur un écran Retina. Le jeu garde désormais toute taille d'au moins 320 points de large ; en dessous, il s'agrandit au lancement.

```bash
sh Tests/scenario.sh /tmp/thock-generations 486 864 -suite generations
```

Enchaîne une soixantaine de nouvelles générations. Prendre un dossier neuf à chaque fois. Si le jeu se fige, `fige.txt` y dit où en est chaque fil.

```bash
python3 Tests/gel.py /tmp/thock-gel 3 8
```

Répète la suite du gel du 31 décembre, trois fois, avec huit cœurs occupés (0 à 8) : sons recalculés, fenêtre cachée puis revue, nouvelle génération 1 à 6 s après. Le coin du jeu dépasse en bas à droite de l'écran pendant l'essai. `SUITE=retours` devant la commande cache et remontre la fenêtre sans arrêt ; `OPTIONS="-synchro 1"` remet l'ancienne attente de l'écran, pour comparer. Un arrêt de plus de 0,3 s est noté dans `arrets.txt`, avec l'état des fils dans `fige.txt`.

```bash
sh Tests/scenario.sh /tmp/thock-lent 486 864 -suite lent
```

Ralentit exprès deux sons et vérifie qu'aucune image ne les attend.

Quand la file de l'écran est longue, un seul tour suffit pour tout un lot : `python3 "../../tycoon 3/tools/PORT_UNITY/tour.py" ecran env TOUR=1 sh Tests/suite.sh /tmp/thock`.

Par défaut, le jeu de contrôle s'ouvre derrière les autres fenêtres. `FOCUS=1` devant la commande l'ouvre devant.

```bash
python3 Tests/captures.py /tmp/web
```

Prend les images du jeu web correspondantes, dans Chrome. `Tests/images.py` et `Tests/planche.py` les comparent, `Tests/mix.py` compare le mixage.

## Mise à jour du 1er janvier 2027 (commit 116)

Web et Unity reçoivent les mêmes corrections. Prix inchangés.

| N° | Sujet | État |
|---|---|---|
| 1 | Partie neuve | Corrigé : tapis et jauge vides, aucune seconde simulée en cachette (avant : jauge à 99 %, 0,6 s simulée). Premier boîtier sorti à 2,4 s, entier à l'écran à 3,4 s, vendu à 4,1 s. Une nouvelle génération repart aussi vide ; une partie enregistrée reprend comme avant |
| 2 | Première vente | Déjà conforme : 4,1 s sans achat ni frappe, 74 ventes en trois minutes |
| 3 | Premier choix | Déjà conforme : à trois minutes sans frappe, 478 pièces sans achat, 956 avec l'amélioration à 25, 1 457 avec le circuit à 120 |
| 4 à 6 | Séjour, véhicule, arrêts pour rien | Sans objet : ni visiteur ni véhicule. Un clavier reste 21 s au plus sur le tapis |
| 7 | Arrivées | Déjà conforme : 2,4 s au plus sans nouveau clavier en trente minutes, du premier niveau au maximum |
| 8 | Places de parc | Sans objet |
| 9 | Bâtiments | Corrigé : au dernier palier, les huit machines devenaient toutes dorées ; chacune garde sa couleur, l'or va sur les flancs et les bandeaux |
| 10 | Nom et enseignes | Corrigé : sur le web, le titre couvrait les machines ; à 390 et 360 points, les boutons des halls étaient cachés sous le compteur de joyaux |
| 11 | Cadrans et employés | Déjà conforme : pas de cadran, et les étiquettes évitent machines et compteurs |
| 12 | Personne n'est figé | Corrigé : tous les employés avaient le même geste au même rythme. Quatre gestes, un rythme chacun, et « Mouvements réduits » les calme |
| 13 | Intimité | Sans objet |
| 14 | Paysage | Corrigé : le web reçoit le tapis de coupe et l'établi d'Unity ; devant la règle, des touches semées au hasard laissent la place à un casier de tri, des colis, un clavier fini et une plaque de switches |
| 15 | Textes des boutons | Corrigé : la pièce touchait le prix (0 point) ; 3,4 points au moins, aux trois tailles, texte normal et agrandi, bonus éteint, prêt et en cours. Le « +5 » qui s'envole ne passe plus sur une étiquette. À 360 points, « Compact 40 % : valeur ×2 » débordait sur son icône |
| 16 | Produits | Corrigé : avant les switches, un clavier était une plaque lisse ; la place de chaque touche est dessinée dès le boîtier |

Les intervalles irréguliers du point 1 ne sont pas repris pour le moule : sa cadence est affichée et achetée. Le drone, lui, arrive déjà à intervalles irréguliers.

Durée d'une première génération sur 120 parties simulées par version, avec les mêmes graines : +0,6 % en jouant (entre −2,2 et +3,5), −0,5 % sans frapper (entre −2,8 et +1,9).

Écarts de texte trop petits dans le jeu compilé : 202, 186 et 205 sur 2 802 avant (486, 390 et 360 points), 0 sur 3 038 après. Dans la version web : 756 avant, 0 sur 7 952 après.

Calcul des modèles par image, usine au maximum, les deux versions jouées à la suite : 0,84 puis 1,35 ms à 486 points, 1,84 puis 1,74 ms à 390, 0,89 puis 0,93 ms à 360. Une image à 120 par seconde en laisse 8,3.

Essai du gel rejoué : 31 passages de la suite du gel, plus longue image 28 ms ; 418 retours de fenêtre avec huit cœurs occupés, plus longue image 0,57 s, pendant que macOS réduit la fenêtre ; 22 et 9 ms d'attente avec un son ralenti exprès. Aucun gel.

Images et journaux avant et après : `Validation/mise-a-jour-2027-01-01/` (`planche-486.png`, `planche-390.png`, `planche-360.png` : avant à gauche, après à droite, par paires).

```bash
python3 Tests/textes.py
```

Mesure les mêmes écarts de texte dans la version web.

## Mise à jour du 31 décembre 2026

Corrigé, web et Unity :

- **Achat maintenu** : garder « Installer » appuyé achetait la machine puis ses niveaux, et continuait après le relâchement sur le web. Une seule machine est installée.
- **Nouvelle génération** : la frénésie en cours et la jauge sont gardées, et enregistrées à la fermeture. La question annonce le bonus total et tout ce qui repart de zéro.
- **Jauges** : 99 % au plus tant que l'objectif n'est pas atteint.
- **Première image** : un clavier est déjà en route sur le tapis (remplacé le 1er janvier 2027).
- **Fiche ouverte** : l'usine reste entière entre les compteurs et la fiche, en fenêtre étroite.
- **Étiquettes** : elles s'écartent des compteurs, des boutons et les unes des autres. Dans une vue basse, elles passent sur une ligne au lieu de disparaître.
- **Retour de l'essai** : l'argent gagné pendant ce temps est annoncé.
- **« Tout au maximum »** : « Effacer » y effaçait la vraie partie ; la ligne n'y est plus proposée.
- **Petite hauteur** : dans « Génération », l'illustration se réduit ; « Lancer la génération » est visible sans défiler à 360 × 640 points.
- **Icônes** : modèle, touche, colis et halls ont des détails visibles ; le signe ⌫ est tracé plus épais.

Corrigé, Unity seulement : la flèche de la fiche Cadence, le texte « Une autre fenêtre a repris cette usine », la petite fenêtre agrandie au lancement, le pot de la plante posé sur le circuit imprimé, les étiquettes qui couvraient la trémie, la balance ou une machine, un switch posé sur la règle graduée.

### Les 14 nouveautés du dépôt

| N° | Sujet | État |
|---|---|---|
| 1 | Travaux et jauges | Pas de travaux ici ; jauges de génération et d'objectifs corrigées |
| 2, 3, 4 | Parking, navettes, sorties décalées | Sans objet : ni voiture ni visiteur |
| 5 | Bonus conservé au nouveau départ | Corrigé |
| 6 | Service gratuit | Déjà conforme : « Offert », aucune pièce débitée |
| 7 | Premier choix | Déjà conforme : un seul achat possible, aucun juste après |
| 8 | Première image | Corrigé |
| 9 | Cadrage d'une fiche | Corrigé en fenêtre étroite ; voir les écarts connus pour une fenêtre basse |
| 10 | Cadrans et repères | Corrigé |
| 11 | Petits écrans | L'usine tenait déjà à l'écran ; la fenêtre de 360 × 640 points s'essaie maintenant vraiment |
| 12 | Décor | Corrigé : pot de la plante |
| 13 | Reconnaître les choses | Corrigé : icônes |
| 14 | Texte du nouveau départ | Corrigé |

Images avant et après : `Validation/mise-a-jour-2026-12-31/`.

## Mise à jour du 30 décembre 2026

- **Règle changée, web et Unity** : une partie neuve commence avec 25 pièces, le prix du premier achat. Une nouvelle génération repart toujours à zéro. La durée d'une partie change de moins de 2 %.
- **Accueil** : l'usine tourne dès l'écran titre, sur un établi garni (switches, vis, circuit imprimé, outils, clavier fini).
- **Premier geste** : une étiquette verte montre ce que l'on peut acheter et ce que cela rapporte. Elle ouvre la fiche sans rien dépenser, comme l'étiquette de la prochaine machine.
- **La suite** : la fiche Usine liste les huit machines avec leur prix et leur condition. Tout ouvert, l'étiquette annonce la prochaine génération.
- **Clavier** : Tab et Maj + Tab parcourent les boutons, Entrée appuie, les flèches règlent un curseur, une lettre rend la main au jeu.
- **Trackpad** : pincer zoome.
- **Corrigé** : le vide de 17 pixels dans « Génération » ; l'appui perdu pendant que le titre s'efface ; les sons sont recalculés si la sortie audio change de fréquence.

Images avant et après : `Validation/mise-a-jour/`.

## Résultats (Apple M5, macOS, clavier français)

Comparé au JavaScript :

- Règles : 109 contrôles réussis côté web, 118 côté C# (les mêmes, plus 9 propres au portage).
- Prix : 5 145 valeurs, aucun écart. Économie : même déroulé, avec le même tirage imposé.
- Sons : 93 sons, 2,9 millions d'échantillons, aucun écart.
- Attente sans achat possible dans les dix premières minutes : 7,5 s au plus sur 60 parties simulées.

Dans le jeu compilé :

- Suite complète sans échec le 1er janvier : 113 contrôles à 486 × 864 points, 113 à 360 × 640, avec une partie de chacune des trois versions précédentes. Contrôles de cadrage et d'étiquettes aussi à 390 × 844, 700 × 400 et 1280 × 800.
- Délai entre la touche et l'écriture du son : 11,1 ms en moyenne, 14,0 ms au pire.
- Une partie de chacune des deux versions précédentes, rouvertes avec leurs machines, leurs joyaux et leurs réglages, puis continuées. Une partie de l'ancien jeu web s'ouvre aussi dans le nouveau.
- Fenêtre réduite ou application masquée : le jeu et le son s'arrêtent, la partie est enregistrée, puis reprend.
- Nouvelle génération lancée par les boutons, enregistrée, et la nouvelle usine produit.
- 120 images par seconde, usine au maximum, en portrait et en fenêtre large (0,6 ms de calcul des modèles par image). Aux derniers essais du 31 décembre, 60 à 71 images par seconde pour 2 ms de calcul par image ; une autre fenêtre couvrait le jeu, cause probable mais non prouvée. Le 30 décembre, 12 à 29 images par seconde quand d'autres programmes occupaient tout le Mac (charge de 46 à 66).

## Écarts voulus avec le web

- Étiquettes, liste complète des machines, navigation au clavier : version Unity seulement.

## Écarts connus

- **Le gel du 31 décembre (14 h 24) n'a jamais été reproduit.** Sa cause n'est donc pas prouvée. Deux défauts réels, trouvés en la cherchant, sont corrigés :
  - *L'attente de l'écran, cause la plus probable.* Avec `vSyncCount`, le fil du jeu attend sans limite que l'image précédente soit montrée. Fenêtre cachée puis revue sans arrêt, huit cœurs occupés : des images bloquées 1,0 s dans 4 essais sur 5 avant, aucun sur 4 après. Le gel d'origine avait duré plus de 20 s. Unity a une fiche sur un gel de ce genre (UUM-67400, « Won't Fix » pour 6.2). Le jeu suit maintenant la cadence de l'écran sans `vSyncCount` : toujours 120 images par seconde.
  - *L'attente des sons.* Une touche ou un achat pouvait attendre un son en cours de calcul : 1,7 s et 1,5 s avec un son ralenti exprès, 24 ms et 9 ms après. Un son pas prêt est joué dès qu'il l'est, ou oublié après 0,25 s.
  - Suite du gel répétée : 66 passages avec l'ancien code, 39 avec le nouveau, fenêtre visible, aucun gel dans les deux cas : cet essai ne départage donc pas les deux versions. Journaux et piles : `Validation/mise-a-jour-2026-12-31/gel/`. Journal d'origine : `Validation/mise-a-jour-2026-12-31/apres/journaux/486-ajouts-fige.txt`.
- Dans une fenêtre de moins de 480 points de haut, une fiche ouverte couvre toute l'usine : il n'y a pas la place pour les deux.
- Au premier niveau, le tapis est vide environ 0,7 s entre deux claviers, et les 2,8 premières secondes d'une partie neuve.
- Vue de loin au tout début, le « +5 » d'une vente reste caché : l'étiquette du premier achat occupe sa place. Les pièces volent quand même vers le compteur.
- Fenêtre étroite avec plusieurs halls : les boutons des halls s'effacent pendant qu'une fiche est ouverte.

## Non vérifié

- Un vrai pincement au trackpad : le zoom est essayé avec de faux événements macOS de même type.
- L'écoute par une personne. Le délai mesuré n'inclut pas celui du haut-parleur ou d'un casque sans fil.
- Un vrai casque branché en jeu : le changement de fréquence est simulé, ce Mac a gardé 48 000 Hz.
- Une vraie souris à molette et la forme du pointeur.
- Les touches `<` et `²`, un autre clavier qu'AZERTY, un écran non Retina, un Mac Intel, un téléphone.
