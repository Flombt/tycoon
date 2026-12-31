# Trône & Cie, version Unity

Le même jeu que `../index.html`, porté en C# : mêmes règles, prix, ateliers et sons. L'accueil et le paysage sont propres à cette version (voir les deux mises à jour plus bas). Projet Unity 6000.2.13f1 indépendant.

## Jouer

Double-clic sur `Jouer.command` (Mac, fenêtre portrait 486 × 864). La fenêtre se redimensionne.

- Au départ, une bulle montre un premier achat possible et ce qu'il apporte : la toucher ouvre la fiche, sans rien dépenser.
- Toucher un atelier, ou une parcelle à bâtir, ouvre sa fiche. Garder le bouton d'achat enfoncé achète en série.
- Glisser déplace la vue, la molette ou deux doigts écartés sur le trackpad rapprochent ou éloignent, les flèches du clavier déplacent aussi, Échap ferme la fiche.
- L'usine continue tant qu'un bout de la fenêtre se voit ; cachée ou réduite, elle passe en absence (deux heures au plus), comme un onglet caché sur le web.
- La partie est gardée dans le dossier de l'application (`~/Library/Application Support/com.flo.tycoon.trone_et_cie/`). Elle ne reprend pas celle du navigateur.

## Modifier

| Dossier | Contenu | Équivalent web |
|---|---|---|
| `Assets/Jeu/Config/` | Ateliers, zones, textes, prix | `js/config/` |
| `Assets/Jeu/Core/` | Règles, sans Unity | `js/core/` |
| `Assets/Jeu/View/` | Modèles, scène, caméra, dessin (`Monde.shader`) ; `Cadrage.cs` : cadrage des fiches et place des cadrans ; `Systeme.cs` : pincement et « Réduire les animations » de macOS ; `Paysage.cs` : fontaine-trône, parcelles, jardins, repères lointains, sans équivalent web | `js/view/` |
| `Assets/Jeu/UI/` | Interface ; mise en forme dans `Hud.uss` | `js/ui/`, `css/` |
| `Assets/Jeu/Audio/` | Sons et musique calculés | `js/audio/` |
| `Assets/Jeu/Main.cs` | Boucle, gestes, sauvegarde | `js/main.js` |
| `Assets/Jeu/Capture.cs`, `Appuis.cs`, `Sauvegardes.cs` | Essais dans le jeu compilé | |
| `Assets/Jeu/Scene/` | Créé par `Editor/Build.cs`, ne pas modifier à la main | |

Reconstruire le jeu, depuis ce dossier :

```bash
python3 "../../tycoon 3/tools/PORT_UNITY/tour.py" unity -batchmode -nographics -quit -buildTarget OSXUniversal -projectPath "$PWD" -executeMethod Build.Mac -logFile "$PWD/Logs/build.log"
```

`Prices.cs` est **calculé** : après un changement dans `Site.cs`, le refaire.

```bash
DOTNET_ROOT=~/.dotnet ~/.dotnet/dotnet run -c Release --project Tests -- prices > /tmp/Prices.txt
```

## Vérifier

Sans Unity (`rules`, `economy` et `prices` donnent les mêmes lignes que `sh ../tests/run.sh`) :

```bash
DOTNET_ROOT=~/.dotnet ~/.dotnet/dotnet run -c Release --project Tests -- rules
```

```bash
DOTNET_ROOT=~/.dotnet ~/.dotnet/dotnet run -c Release --project Tests -- economy
```

Dans le jeu compilé, avec une sauvegarde jetable (le jeu joue seul puis se ferme ; images et `resultats.txt` dans le dossier donné) :

```bash
python3 "../../tycoon 3/tools/PORT_UNITY/tour.py" ecran "$PWD/Builds/Mac/Tycoon.app/Contents/MacOS/Trône _ Cie" -screen-fullscreen 0 -screen-width 486 -screen-height 864 -capture /tmp/trone
```

Ajouter `-suite` pour vérifier la reprise de la partie, `-veille` pour l'arrêt de l'usine quand la fenêtre est réduite, `-intensif` pour l'essai de gel, `-appuis` pour chaque bouton appuyé dans les pires moments (cinq minutes environ), `-sauver` pour « Sauvegarder » à tous les instants et chacune de ses réponses (dix minutes), `-rejeu` pour les gestes de la panne du 30 décembre (six minutes), `-enchaine` pour sa cause seule (deux minutes), ou `-poses` pour les moments figés à comparer au web avec `Tests/comparer/` (images, place des textes, son).

## Mise à jour du 30 décembre 2026

- **Gel** : tous les tampons graphiques sont créés avec `UsageFlags.None` (`View/Gl.cs`).
- **Première image** : trône couronné au milieu du bassin, parcelles à bâtir balisées, jardins sur les portes de quai à venir, flèches dans la cour, voitures sur la voie d'en face. Au loin : lacs, carrière d'argile, champs, village, moulins, et une forêt aux essences variées.
- **Premier achat** : la bulle « Touche » dit maintenant quoi acheter, pour combien et ce que cela rapporte.
- **Fiche Usine** : ateliers ouverts d'abord, puis à construire, puis les halls à venir avec leur prix et leur condition.
- **Molette et pavé tactile** : même vitesse que dans un navigateur.
- **Casque branché ou débranché** : le son repart au lieu de se couper.
- **Épreuves** ajoutées des deux côtés : une file pleine part entière (niveaux 1 et 5), quatre histoires différentes au maximum sans blocage, 90 secondes sans achat au plus pour les sept façons de jouer.

Aucun prix ni règle n'a changé. Images avant et après : `Validation/mise-a-jour/`.

## Mise à jour du 31 décembre 2026

Dépôt `Flombt/tycoon`, révision `3509947`. Changements identiques sur le web et dans Unity, sauf mention. Aucun prix n'a changé.

- **Appuis perdus ou détournés** (`UI/Hud.cs`) : l'appui se juge sur l'image que le joueur voyait, et le bouton appuyé reste le bon même s'il glisse, s'il est recréé ou si un autre prend sa place. Le second coup d'un double appui ne touche plus la fiche qui vient d'arriver. Mesures plus bas.
- **Sons et particules en double** (web) après « Tout au maximum », une nouvelle saison ou une image 3D rétablie : corrigé.
- **Réglages abîmés** (Unity) : chaque réglage revient seul à l'origine, comme sur le web.
- **Gains ×2** : le temps restant est gardé dans la nouvelle saison et après « Réinitialiser ».
- **Première image** : 106 secondes d'usine jouées d'avance au lieu de 80 ; le four tourne et un camion roule ou charge aussitôt. La durée totale change de 0,2 %.
- **Cadrage des fiches** : le sujet entier tient entre les compteurs et la fiche. La vue de départ montre tout ce qui est ouvert.
- **Cadrans** : jamais sous un bouton, un message ou un autre cadran. La bulle du premier achat désigne sa parcelle sans cacher de panneau.
- **Icônes** : l'Expédition a son dessin, le quai garde le camion ; trois réglages ont une icône qui leur ressemble.
- **Nouvelle saison et réinitialisation** : bonus total, ce qui est perdu, ce qui est gardé.
- **Trackpad et « Réduire les animations »** (Unity) : pincer rapproche ; au premier lancement, le jeu suit le réglage du Mac.
- **Texte agrandi en 360 pixels de large** : « Gains ×2 » ne déborde plus de son bouton.

| Appuis réussis | Unity avant | Unity après | Web avant | Web après |
|---|---|---|---|---|
| Fiche immobile | 46/46 | 46/46 | 47/47 | 47/47 |
| Appui et relâchement dans la même image | 46/46 | 46/46 | | |
| Bouton recréé pendant l'appui | 11/46 | 46/46 | 9/47 | 47/47 |
| Fiche qui bouge sous le doigt | 20/46 | 46/46 | 20/47 | 47/47 |
| Fiche encore en train de monter | 10/47 | 47/47 | 9/29 | 29/29 |
| Les mêmes à quatre images par seconde : bouge, monte | 4/9 et 2/15 | 7/7 et 15/15 | | |
| Achat réellement payé, une seule fois, pendant que la fiche monte | | 24/24 | | |

Images avant et après : `Validation/mise-a-jour-2026-12-31/`.

### Panne de « Sauvegarder » : tranchée

Vue une fois le 30 décembre : ni fiche, ni message après l'appui. Elle est reproduite sur le jeu de ce jour-là. Avec les gestes du scénario, elle revient une fois sur 142, avec le même écran (`-rejeu`). En visant le bon moment, elle revient à tous les coups (`-enchaine`).

- **Cause** : l'appui sur « Réglages » tombait sur la fiche précédente, encore en train de descendre. La fiche Réglages ne s'ouvrait donc jamais, et l'appui suivant visait un bouton caché. Appuyé pendant les dix premières images de cette descente, il se perdait dix fois sur dix ; la première correction du 31 décembre l'avait déjà réparé (68/68 depuis). L'écriture sur le disque n'y était pour rien.
- **Deuxième chemin vers le même résultat**, encore présent après la première correction du 31 décembre : viser l'endroit où « Sauvegarder » va se poser pendant que la fiche monte touchait la carte, ce qui fermait la fiche en silence (10 fois sur 241).
- **Correction, Unity et web** : la fiche apparaît presque à sa place (14 pixels et un fondu) au lieu de traverser l'écran. Ses boutons sont tout de suite là où la main les attend. Quand elle s'efface, « Sauvegarder » répond tant qu'on le voit ; aucun autre bouton n'y agit.
- **Réponses** : un appui sur « Sauvegarder » répond toujours, même au deuxième essai : sauvegardée, impossible, indisponible sur ce disque, partie ouverte dans une autre fenêtre, ou démonstration jamais sauvegardée. Avant, les refus pouvaient rester muets ; sans disque, le jeu annonçait même « Partie sauvegardée » à tort.

| « Sauvegarder » visé à chaque image, fiche qui monte, se redessine ou s'efface | Unity | Web |
|---|---|---|
| Jeu du 30 décembre | 117/234 | |
| Jeu d'avant la première correction | 120/237 | 54/148 |
| Après la première correction | 194/241 | 109/148 |
| Aujourd'hui | 336/336 | 235/235 |

Les instants sont les mêmes ; les totaux montent parce que le bouton est maintenant à l'écran dès la première image. Aujourd'hui aussi : 336/336 en 390 × 844 et 310/310 en 360 × 640. Détail : `Validation/mise-a-jour-2026-12-31/sauvegarder-unity.txt` et `sauvegarder-web.txt`.

## Vérifié dans le jeu compilé

Scénario joué à la souris et au clavier simulés, sans échec ni erreur dans le journal :

- Toucher un atelier, acheter, achat trop cher refusé, achats en série en gardant l'appui, travaux
- Chaque fiche ouverte : Atelier, Usine, Quai, Carnet, Gains, Réglages, Saison, Retour, Vidéo démo
- Fermer par la croix, par Échap ou en tirant la tête ; défiler dans une fiche
- Glisser la vue, zoomer dans les deux sens, recentrer, flèches du clavier, suivre une cuvette
- Gains doublés, échange de joyaux, offre du réparateur, vidéo de démonstration
- Texte agrandi, mouvements réduits, volume, nom avec accents, argent illimité
- Tout au maximum, puis retour à la vraie partie ; 120 images par seconde et 0,4 à 0,8 ms de calcul par image sur ce Mac (18 images par seconde et 7,7 ms une fois, pendant qu'un encodage vidéo occupait le processeur)
- Quitter et reprendre, nouvelle saison, réinitialiser
- Fenêtre réduite puis rouverte : l'usine s'arrête puis repart
- Lancement par `Jouer.command`, deux fois de suite, avec reprise de la partie
- Repère du premier achat : visible avec le solde de départ, ouvre la fiche sans dépenser, disparaît après un achat
- Partie écrite par la version d'avant la mise à jour : elle s'ouvre avec son nom, ses pièces et ses ateliers
- Essai intensif : 110 000 et 129 000 tampons créés en 30 secondes, 115 et 135 parties ouvertes, aucun gel
- Son : il repart quand la sortie audio est réinitialisée par programme
- Scénario complet en 486 × 864, 390 × 844 et 360 × 640 le 31 décembre ; en 375 × 760 et 1280 × 800 avant cette mise à jour
- « Sauvegarder » à tous les instants, images rapides, à dix et à quatre par seconde, puis ses huit réponses, sur le vrai disque
- Partie écrite par la version d'avant le 31 décembre : elle s'ouvre et continue, dans Unity comme sur le web

## Non vérifié

- Aucune partie jouée par une personne, avec une vraie souris ou un pavé tactile. La vitesse de la molette est calculée, pas ressentie (`MOLETTE` dans `Main.cs`).
- Un vrai casque branché ou débranché pendant la partie.
- Un vrai clic du système, de macOS jusqu'au bouton : un jeu lancé par un essai n'a pas de fenêtre active et n'en reçoit aucun (« non jugé » dans `-appuis`). Les essais passent par la souris simulée d'Input System.
- Pincer avec de vrais doigts (essayé avec de faux événements macOS), écran tactile, téléphone, Windows, autre Mac.
- Le son a été comparé par le calcul, pas à l'oreille.
- L'intérêt du jeu dans la durée.

## Comparé au web

- `rules` (16 épreuves) et `economy` (7 profils) : sorties identiques au caractère près ; `prices` : les 197 nombres sont identiques.
- 46 états complets de la simulation identiques octet par octet.
- 102 modèles, 1 499 232 sommets : aucun écart.
- 24 secondes de musique et d'effets : 0,01 % d'écart au plus avec Chrome.
- 13 moments figés en 486 × 864, 375 × 760 et 1280 × 800 : mêmes cadrages, objets, textes et couleurs **avant** la mise à jour du 30 décembre 2026. Depuis, le paysage, la bulle de départ et la fiche Usine diffèrent volontairement ; les modèles, eux, n'ont pas changé.

## Écarts voulus ou connus

- « autre onglet » devient « autre fenêtre », « sur ce navigateur » devient « sur ce disque ».
- Police : celle du système macOS, lue sur le Mac, avec un espacement calé sur Chrome. Quelques textes restent décalés de 1 à 3 pixels.
- La barre de défilement ne prend pas de place ; dans Chrome avec une souris, elle retire 11 pixels à droite des fiches longues.
- Sur les images comparées, les contrôleurs de l'allée centrale ne sont pas au même endroit : décoratifs, ils suivent le temps passé à l'écran et non la partie.
