# Trône & Cie

Jeu de gestion en 3D dans une usine de toilettes. De l'argile entre, une cuvette passe d'atelier en atelier sur le tapis, puis part en camion. Chaque livraison rapporte des pièces, qui servent à agrandir l'usine.

## Jouer

Double-cliquer sur `index.html`. Rien à installer, aucune connexion nécessaire. Il faut un navigateur récent (WebGL 2).

- Toucher un atelier ouvre sa fiche. Trois achats : agrandir, accélérer, augmenter le tarif.
- Garder le doigt sur un bouton d'achat achète en série.
- Glisser déplace la vue, pincer ou utiliser la molette zoome.
- L'usine continue de produire en absence, jusqu'à deux heures.
- Réglages › « Tout au maximum » montre l'usine finie sans toucher à la partie. Un second appui revient au jeu.
- Réglages › « Argent illimité » ouvre une partie d'essai, sauvegardée à part.

La partie est enregistrée dans le navigateur. Vider ses données l'efface. Réglages › « Sauvegarder » répond toujours : sauvegardée, ou la raison pour laquelle elle ne l'est pas.

## Version Unity

Le même jeu, porté en C# dans `unity/` (Unity 6000.2.13f1). Double-clic sur `unity/Jouer.command` (Mac, fenêtre portrait).

Les règles, l'économie, les prix et les sons donnent les mêmes résultats que la version web. L'accueil, le paysage et le classement de la fiche Usine sont propres à la version Unity depuis le 30 décembre 2026. La partie est enregistrée à part : elle ne reprend pas celle du navigateur. Ce qui a été vérifié, ce qui ne l'a pas été, et comment modifier : `unity/START_HERE.md`.

## Le jeu

13 ateliers dans 3 zones, 10 niveaux de quai, 14 objectifs.

| Zone | Ouverture | Ateliers |
| --- | --- | --- |
| L'Atelier | au départ | Moulage, Émaillage, Four, Abattants, Emballage, Expédition |
| Hall Confort | 5 ateliers | Chasses d'eau, Décor peint, Dérouleurs, Banc d'essai |
| Aile Royale | 9 ateliers | Jets et musique, Dorure, Trône royal |

## Mise à jour du 31 décembre 2026

Principes repris du dépôt `Flombt/tycoon`, révision `3509947`, dans la version web et dans la version Unity :

- **Appuis** : un bouton touché répond même s'il glisse, s'il est redessiné ou si un autre prend sa place avant le relâchement. Le second coup d'un double appui n'achète plus rien par accident.
- **Sons** : ils ne doublent plus après « Tout au maximum » ou une nouvelle saison.
- **Gains ×2** : le temps restant est gardé en changeant de saison et en réinitialisant.
- **Première image** : le four tourne et un camion arrive dès l'ouverture d'une nouvelle partie.
- **Fiches** : l'atelier choisi se voit en entier, hauteur comprise. Les cadrans ne passent plus sous un bouton ni l'un sur l'autre.
- **Textes et icônes** : la nouvelle saison et la réinitialisation disent ce qui est perdu et ce qui est gardé ; le quai et l'expédition n'ont plus le même dessin.
- **Réduire les animations** : au premier lancement, le jeu suit le réglage de l'appareil.

Aucun prix n'a changé.

## Organisation

Même arborescence et mêmes noms dans tous les tycoons web du dossier.

| Dossier | Contenu |
|---|---|
| `index.html` | Le jeu, à ouvrir d'un double-clic |
| `css/style.css` | Mise en forme |
| `js/config/` | `site.js` : ateliers, zones, objectifs, textes ; `prices.js` : prix **calculés**, à ne pas modifier à la main |
| `js/core/` | Règles du jeu, sans affichage : `session` (simulation), `economy` (devis, achats), `geometry` (tapis et routes), `wallet` (joyaux), `store` (sauvegarde) |
| `js/view/` | Rendu 3D : `gl` (moteur), `kit` et `models` (modèles), `camera` (cadrage des fiches, place des cadrans), `world` (scène) |
| `js/ui/` | Interface : `hud`, `pages`, `icons` |
| `js/audio/` | Sons et musique calculés |
| `js/main.js` | Boucle de jeu, gestes, sauvegarde, assemblage |
| `tests/` | Règles, économie et calcul des prix |

`js/core/` ne connaît ni l'écran ni le navigateur : la simulation décide, l'image suit.

## Ce qui vient du dépôt

| Dépôt | Ici |
|---|---|
| `Core/ParkSpec.cs`, `Runtime/SiteDefinition.cs` | `js/config/site.js` |
| Banc d'équilibrage de `IDLE_GAME_FACTORY` | `js/config/prices.js`, `tests/` |
| `Core/ParkSession*.cs` | `js/core/session.js`, `economy.js` |
| `Core/Network.cs`, `Core/Geometry.cs` | `js/core/geometry.js` |
| `Core/GuestWallet.cs` | `js/core/wallet.js` |
| `Core/RevisionStore.cs`, `Runtime/SiteArchive.cs` | `js/core/store.js` |
| `Park/ParkWorld.cs`, `Park/ParkMeshes.cs` | `js/view/` |
| `Park/ParkHud*.cs`, `Park/Interface/` | `js/ui/`, `css/style.css` |
| `Park/ParkSound.cs` | `js/audio/sound.js` |
| `Park/ParkGame.cs` | `js/main.js` |

## Modifier

Pour changer un atelier, une zone ou un texte : `js/config/site.js`. Ensuite, recalculer les prix, puis vérifier :

```bash
sh tests/run.sh prices > /tmp/prices.js && mv /tmp/prices.js js/config/prices.js
```

Un nouvel atelier a aussi besoin de son décor dans `js/view/models.js` et de son icône dans `js/ui/icons.js`.

## Vérifier

```bash
sh tests/run.sh economy
```

```bash
sh tests/run.sh rules
```

`economy` fait terminer le jeu à 7 profils de joueurs et signale toute règle d'économie enfreinte. `rules` lance 16 épreuves (déplacements, sauvegarde, réglages abîmés, absences, offres, saison, sons en double, première image, départs groupés, blocages au maximum, cadrage des fiches, place des cadrans). Les appuis sur les boutons s'éprouvent dans un Chrome sans fenêtre : `python3 unity/Tests/comparer/appuis_web.py`, et « Sauvegarder » à tous les instants, avec chacune de ses réponses, par `python3 unity/Tests/comparer/sauver_web.py`. Les commandes utilisent le moteur JavaScript de macOS, ou Node s'il est absent.

## Choix et hypothèses

- **Web au lieu d'Unity.** Le dépôt vise Unity sous Windows. Son code C# ne peut pas tourner tel quel dans une page web : l'architecture, les règles et l'interface ont été reprises, le code a été réécrit en JavaScript.
- **Toilettes, pas automobile.** La demande citait les deux thèmes. L'usine de toilettes a été retenue.
- **Aucun paiement réel.** La vidéo est une démonstration de 5 secondes et les joyaux ne s'achètent pas.
