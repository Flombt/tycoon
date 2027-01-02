# Le Val des Fossiles

Un chantier de fouilles dans un canyon : les visiteurs prennent un pinceau à l'accueil, dégagent des os, passent au tamis, moulent un fossile, montent dans les wagonnets, puis découvrent le squelette géant. Sa particularité : le squelette gagne une partie du corps à chaque niveau.

- [Journal des lacunes](JOURNAL.md) : problème, cause, effet, fréquence, solution et état de validation.
- [Audit](AUDIT.md) : comparaison avec Snowlift Valley 1.3.0 et suites proposées.
- Sources propres au jeu : [concept](../../../IDLE_GAME_FACTORY/exemples/val-des-fossiles.json) et [modèles](../../../IDLE_GAME_FACTORY/exemples/modeles/val_des_fossiles.py).

## Refaire le jeu

Depuis `IDLE_GAME_FACTORY`, avec Blender 5.3 et Unity 6000.2.13f1 :

```powershell
python -B -m usine nouveau val-des-fossiles "un chantier de fouilles de dinosaures"
Copy-Item exemples/val-des-fossiles.json ../Futurs_jeux/val-des-fossiles/Fabrique/concept.json
Copy-Item exemples/modeles/val_des_fossiles.py ../Futurs_jeux/val-des-fossiles/Fabrique/modeles/
python -B -m usine produire ../Futurs_jeux/val-des-fossiles --jusque modeles
python -B -m usine.qa3d declarer ../Futurs_jeux/val-des-fossiles tous
python -B -m usine.qa3d analyser ../Futurs_jeux/val-des-fossiles tous
```

Relire les images, remplir chaque `vision.json`, lancer `python -B -m usine.qa3d conclure ../Futurs_jeux/val-des-fossiles tous`, puis relancer `produire` sans `--jusque`.

Le jeu compilé reste sur le poste : le dépôt n'accepte ni les projets Unity générés ni les fichiers de plus de 5 Mo.
