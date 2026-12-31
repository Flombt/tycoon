# Ce qui vient du dépôt

## Le dépôt en bref

`Flombt/tycoon` est une fabrique de jeux idle pour Unity 6 (C#) :

- `MOBILE_TYCOON_FRAMEWORK` : un moteur de simulation sans Unity (`Core/`) et une présentation Unity (`Park/`) ;
- `IDLE_GAME_FACTORY` : des outils Python qui produisent un jeu à partir d'un concept (économie, sons, contrôles) ;
- un atelier Blender pour les modèles et un banc d'essai .NET.

Les règles y sont fermes : simulation à pas fixe, prix calculés par des joueurs simulés, aucun chevauchement de véhicules, interface courte, sauvegarde qui survit à une coupure.

## Pourquoi une version web

Cette machine n'a ni Unity, ni .NET, ni Node, ni Blender. Un projet Unity aurait été livré sans avoir jamais été compilé. J'ai donc porté l'architecture en JavaScript simple, ce qui a permis de jouer et de contrôler le résultat. Le découpage reste celui du dépôt : `src/core` ne connaît pas l'affichage et peut être retraduit en C# fichier par fichier.

## Correspondance

| Dépôt | Ici |
|---|---|
| `Core` : session, file, achats, événements | `js/core/session.js` |
| `Core` : tracés et places | `js/core/layout.js`, `geometry.js` |
| `Core` : portefeuille et offres | `js/core/wallet.js` |
| `Core/RevisionStore`, `Runtime/FixedStepper` | `js/core/store.js` |
| `Park/ParkGame` | `js/main.js` |
| `Park/ParkCamera` | `js/view/camera.js` |
| `Park/ServiceDial` | `js/view/overlay.js` |
| `Park/ParkHud` et ses pages | `js/ui/` |
| Atelier Blender | `js/view/kit.js`, `models.js`, `world.js` |
| `usine/audio.py` | `js/audio/sound.js` |
| Calcul et jugement de l'économie | `tests/economy.js` |

## Règles gardées

- 30 pas par seconde, 8 pas de rattrapage au plus.
- Le prix est revérifié au moment du clic. S'il a changé, rien n'est débité.
- Un bâtiment change de niveau une fois vidé de ses voitures.
- Une place est réservée avant chaque départ.
- Deux emplacements de sauvegarde alternés, avec somme de contrôle.
- Absence : 20 % du revenu ordinaire, deux heures au plus.
- Gains ×2 pendant 30 minutes, offres de carte, cadeau du jour, échanges de joyaux.
- Profil d'essai et vitrine séparés de la vraie partie.

## Révision suivie

Dernière revue : `3509947`, le 31 décembre 2026. En sont repris, dans les deux versions :

- un chantier reste à 99 % jusqu'à son ouverture, et dit ce qu'il attend ;
- les clients qui sortent ensemble marchent côte à côte, jamais l'un dans l'autre ;
- le temps restant des gains ×2 survit à un nouveau millésime et à un nouveau départ ;
- la carte cadre tout le bâtiment choisi, entre les compteurs et la fiche ;
- cadrans et repères laissent libres les boutons, les enseignes et les autres repères.

## Adaptations au thème

- Les visiteurs qui vont d'une attraction à l'autre deviennent des voitures qui avancent sur une chaîne unique.
- Le revenu tombe à la vente, au showroom, et non à chaque étape.
- Le stationnement devient le parc de livraison : un stock entre la production et la vente.
- Le tour de piste part par groupe, comme les attractions à départ groupé du dépôt.
- Les voitures sont montées à l'écran avec dix pièces et trois silhouettes.

## Hypothèses

- Le dossier demandé est exactement `tycoon 1/`. Les dossiers vides `Tycoon_1` à `Tycoon_5` n'ont pas été touchés.
- Les étapes 2 et 3 de la demande renvoient aux règles du dépôt : elles ont servi de cahier des charges.
