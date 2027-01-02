# Car Factory

Un tycoon d'usine de voitures, dérivé du dépôt [Flombt/tycoon](https://github.com/Flombt/tycoon), à jour de sa révision `74f8ed7`. Il tourne dans un navigateur, sans installation ni dépendance.

## Jouer

Ouvrir `index.html`, ou `dist/car-factory.html` : le même jeu réuni en un seul fichier, pratique à envoyer.

Les deux fichiers ont chacun leur sauvegarde quand on les ouvre par double-clic dans certains navigateurs. Mieux vaut en choisir un et s'y tenir.

Pour jouer sur un téléphone du même réseau :

```bash
python3 tools/serve.py --reseau
```

| Geste | Effet |
|---|---|
| Glisser, pincer, molette | Déplacer et zoomer la carte |
| Toucher un bâtiment | Ouvrir sa fiche |
| Échap, toucher la carte, glisser l'en-tête vers le bas | Fermer la feuille |
| Flèches, `+`, `-`, `U` | Carte et liste de l'usine au clavier |

Il faut WebGL2 (Safari 15, Chrome, Edge et Firefox récents).

## Version Unity

Double-cliquer sur `unity/Jouer.command`. C'est le même jeu, porté en C# pour Unity 6000.2.13f1 : mêmes règles, prix, modèles, paysage et sons, avec la prochaine étape annoncée et une liste de l'usine plus complète. Sa sauvegarde est à part, la partie du navigateur n'est pas reprise.

[unity/START_HERE.md](unity/START_HERE.md) explique comment le modifier, le compiler et le vérifier, et liste ce qui diffère du web et ce qui n'a pas été vérifié.

La version web reste la référence : un changement de règle se fait dans les deux.

## Le jeu

Un châssis sort de la première station, puis passe par chaque station ouverte et y gagne une pièce visible : moteur, carrosserie, couleur, sièges, vitres, phares, certificat, aileron, bandes de course. La voiture finie attend au parc de livraison, un client l'achète au showroom et repart avec.

- La station la plus lente fixe le rythme de la chaîne.
- Un parc plein bloque la chaîne, un parc vide fait partir les clients et baisse la réputation.
- Chaque bâtiment a trois améliorations : machines (postes), équipe (vitesse), qualité (valeur).
- Une partie neuve ouvre vide et prête : la première tôle et le premier client arrivent aussitôt.
- Chaque client repart dans sa propre voiture. S'il attend trop, il s'en va à pied.
- Il y a cinq terrains, puis un nouveau millésime : on recommence avec +50 % de revenus.

## Organisation

Même arborescence et mêmes noms dans tous les tycoons web du dossier.

| Dossier | Contenu |
|---|---|
| `index.html` | Le jeu, à ouvrir d'un double-clic |
| `css/style.css` | Mise en forme |
| `js/config/` | `site.js` : le domaine ; `prices.js` : prix **calculés** (quatre prix relevés ensuite, dits en tête du fichier) |
| `js/core/` | Règles du jeu, sans affichage : `session` (partie), `layout` (circulation), `geometry` (tracés), `wallet` (joyaux), `store` (sauvegarde) |
| `js/view/` | Rendu 3D : `gl` (moteur), `kit` et `models` (modèles), `world` (scène), `scenery` (paysage et cour), `camera`, `overlay` (calque) |
| `js/ui/` | Interface : `hud`, `pages`, `commerce` (boutique), `icons` |
| `js/audio/` | Sons et musique calculés |
| `js/main.js` | Boucle de jeu, gestes, sauvegarde, assemblage |
| `tests/` | Règles, économie, `view.html` (usine terminée sans interface), `ui.js` |
| `tools/` | Serveur local (`serve.py`) et assemblage en un fichier (`build.py`) |
| `dist/` | `car-factory.html`, le jeu réuni en un seul fichier |
| `unity/` | Version Unity du jeu |
| `docs/` | [Ce qui vient du dépôt](docs/DEPOT.md) |

## Vérifier

Les tests utilisent le moteur JavaScript de macOS, rien à installer.

| Commande | Rôle |
|---|---|
| `sh tests/run.sh rules` | 310 contrôles : ouverture à vide, remise des clés, arrivées, places du parc, débit, contacts, blocages, travaux, clients superposés, bonus et millésime, achats, reprise, sauvegarde, anciennes parties, absence, offres |
| `sh tests/run.sh economy` | Joue la partie complète avec cinq profils et vérifie les règles d'équilibre |
| `sh tests/run.sh prices > /tmp/prices.js && mv /tmp/prices.js js/config/prices.js` | Recalcule les prix après un changement de `js/config/site.js` ; remettre ensuite les quatre prix relevés |
| `python3 tools/build.py` | Régénère `dist/car-factory.html` après un changement |

`tests/view.html`, ouvert par le serveur, montre l'usine terminée sans interface. `tests/ui.js` se colle dans la console du jeu et cherche les textes coupés, les cibles trop petites et les sons doublés après un changement de partie.

Après une modification : `rules`, puis `economy` si les durées ou les prix ont changé, puis `build.py`.

## Limites

- Aucun paiement et aucune publicité ne sont branchés. Les boutons « Vidéo démo » lancent une attente de 4 secondes, et les packs de joyaux n'existent que dans le profil d'essai.
- La sauvegarde reste dans le navigateur. Effacer les données du site l'efface aussi.
- Le dépôt d'origine ne contient pas de fichier de licence. Il faut l'accord de son auteur avant une diffusion publique.
