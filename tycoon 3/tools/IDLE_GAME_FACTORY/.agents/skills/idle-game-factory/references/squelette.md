# Squelette

## Du concept au jeu

```text
phrase
  └─ Fabrique/concept.json        écrit par Claude, seule partie créative obligatoire
  └─ Fabrique/modeles/*.py        attractions faites pour ce jeu
       │
       ├─ carte        usine/carte.py        avenue, rues droites, parvis, route, parking, décor
       ├─ modeles      atelier/ (Blender)    cinq niveaux par bâtiment, places et trajets posés sur le modèle
       ├─ sons         usine/audio.py        musique, ambiances et effets calculés
       ├─ economie     usine/economie.py     prix réglés en faisant jouer le vrai moteur (banc/)
       ├─ epreuves     banc/Epreuves.cs      blocages, sauvegardes coupées, reprises, affluence
       ├─ compilation  usine/unity.py        projet Unity, scène, version de contrôle
       ├─ revue        Park/ParkReview.cs    le vrai jeu joué par de vrais appuis, plusieurs écrans, captures
       └─ livraison                          Builds/Windows/Tycoon.exe et Jouer.cmd
```

Chaque étape garde l'empreinte de ce dont elle dépend. Relancer la même commande ne refait que ce qui a changé, et reprend après une coupure.

## Où se trouve quoi

| Besoin | Fichier |
| --- | --- |
| Terrain qui grandit, sol, forêt | [terrain.md](terrain.md) |
| Parking en dix niveaux | [parking.md](parking.md) |
| Trajets et collisions | [deplacements.md](deplacements.md) |
| Règles du concept, bornes physiques | `IDLE_GAME_FACTORY/usine/conception.py` |
| Bâtiments du catalogue | `IDLE_GAME_FACTORY/atelier/gabarits.py` |
| Décor, véhicules, visiteurs | `IDLE_GAME_FACTORY/atelier/communs.py` |
| Couleurs et lumières par univers | `IDLE_GAME_FACTORY/atelier/themes.py` |
| Formes de base (tube, prisme, rocher, eau, cascade) | `IDLE_GAME_FACTORY/atelier/noyau/vf.py` |
| Mobilier, toits, escaliers, garde-corps, personnages | `IDLE_GAME_FACTORY/atelier/noyau/kit.py` |
| Contrôles et export d'un modèle | `IDLE_GAME_FACTORY/atelier/batir.py` |
| Durée visée, prix, profils de joueur | `IDLE_GAME_FACTORY/usine/economie.py` |

Le jeu lui-même est le paquet Unity `MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon` :

| Dossier | Contenu |
| --- | --- |
| `Core/` | Les règles, en C# sans Unity : visiteurs, files, places, achats, sauvegarde. 30 pas par seconde. `ParkSession` est le cœur, `ParkSpec` le format de `Site.json`. |
| `Park/` | Ce qu'on voit et entend : `ParkGame` relie tout, `ParkGround` le sol, `ParkWorld` la forêt et les bâtiments, `ParkCrowd` les personnages, `ParkHud` les écrans, `ParkSound` les sons, `ParkReview` les contrôles en jeu. |
| `Park/Interface/` | Boutons, portraits, pictogrammes, styles (`Hud.uss`). |
| `Editor/` | Fabrique la scène à partir des fichiers de l'atelier. |
| `Runtime/` | Composants plus anciens et indépendants, pour un projet qui ne passe pas par l'usine. |

## Trois principes

- **La simulation décide, l'image suit.** Position, place, argent et phase d'un visiteur viennent de `Core/`. `Park/` les dessine et n'en invente aucune.
- **Une seule source par vérité.** Le trajet d'un visiteur est celui du modèle. La valeur affichée est celle du moteur.
- **Le généré ne se retouche pas.** `Site.json`, `Vue.json`, la scène et les maillages sont refaits à chaque production.

## Dans un jeu produit

`Fabrique/etat.json` dit où en est chaque étape, `Fabrique/revue/` contient les captures, `Fabrique/Blender/` les modèles éditables, `Assets/Jeu/` les ressources propres au jeu. Le paquet y est copié : le jeu reste compilable seul.
