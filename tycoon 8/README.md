# Le Grand Cabas

Un tycoon de supermarché de village en 2,5D, fabriqué avec le dépôt [Flombt/tycoon](https://github.com/Flombt/tycoon) (révision `74f8ed7`).

## Jouer

- **Windows** : copier le dossier `unity/` entier, puis double-cliquer sur `unity/Jouer.cmd`. Fenêtre verticale de 486 × 864, rien à installer.
- **Mac** : double-cliquer sur `unity/Jouer.command`.

| Geste | Effet |
|---|---|
| Glisser, molette | Déplacer et zoomer le parc |
| Toucher un bâtiment | Ouvrir sa fiche : améliorer, accélérer, augmenter le tarif |
| Toucher l'office | Voir le prochain projet et sa condition |

## Depuis ce dépôt

Les versions compilées et `Maillages.asset` (234 Mo, au-delà de la limite de GitHub) ne sont pas dans la branche. Les lanceurs `Jouer` ne marchent donc qu'après une compilation.

1. Ouvrir `unity/` avec Unity 6000.2.13f1.
2. Menu **Mobile Tycoon > Parc > Assembler la scène** : les maillages sont refaits depuis `Assets/Jeu/Modeles`.
3. Ouvrir `Assets/Jeu/Scene/Parc.unity` et lancer, ou compiler avec **Mobile Tycoon > Parc > Compiler Windows**.

## Le jeu

Le magasin ouvre prêt et vide. La première voiture arrive tout de suite ; la famille loue un caddie, choisit ses légumes, puis achète son pain.

- **Trois quartiers** : Le Marché frais, Les Halles gourmandes, Le Grand Magasin. Le terrain s'agrandit à chaque ouverture.
- **Quatorze installations** à cinq niveaux, qui changent de forme et gagnent des places.
- **Installation de départ** : l'étal de fruits et légumes, de deux parasols à une grande halle.
- **Vedette** : Le Grand Rayon, un rayonnage géant que les caddies contournent sur un tapis roulant.
- **Parking** en dix niveaux, de 8 à 43 places.
- **Camion du maraîcher** : l'événement qui rapporte un bonus.
- **Gains d'absence** jusqu'à deux heures.

Progression complète calculée : environ 2 h 45 pour un joueur actif.

## Organisation

| Dossier | Contenu |
|---|---|
| `unity/` | Le jeu, projet Unity 6000.2.13f1. Voir son `START_HERE.md` |
| `unity/Fabrique/concept.json` | Installations, prix, niveaux, quartiers |
| `unity/Fabrique/modeles/grand_cabas.py` | Les bâtiments propres au jeu |
| `unity/Fabrique/Blender/` | Les modèles 3D, à ouvrir dans Blender |
| `unity/Assets/Jeu/Donnees/Paysage.json` | Forêts, clairières et repères lointains |
| `tools/` | La fabrique et le framework du dépôt, adaptés au Mac |
| `usine.sh` | Lance la fabrique avec les bons réglages |

`tools/Futurs_jeux/grand-cabas` est un raccourci vers `unity/`.

## Modifier

Changer `unity/Fabrique/concept.json`, puis :

```bash
./usine.sh produire grand-cabas
```

Seules les étapes concernées sont refaites. Si un bâtiment change, son contrôle 3D est à refaire avant la compilation.

## Vérifier

```bash
./usine.sh etat grand-cabas
```

```bash
./usine.sh controle
```
