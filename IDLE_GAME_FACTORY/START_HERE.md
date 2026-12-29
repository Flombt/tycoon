# IDLE GAME FACTORY

L'usine qui transforme une phrase en jeu mobile de gestion.

## Créer un jeu

Dans une nouvelle conversation, avec Claude ou Codex, ouverte sur ce dépôt :

> J'aimerais un tycoon sur le thème d'un parc aquatique.

Le skill [idle-game-factory](.agents/skills/idle-game-factory/SKILL.md) prend la suite. Le jeu arrive dans `Futurs_jeux/<nom>` avec son `Jouer.cmd`.

## Reprendre

> Reprends la production du parc aquatique.

ou, dans un terminal ouvert ici :

```powershell
python -m usine etat
```

La production repart de la première étape incomplète. Ce qui était fait et n'a pas changé n'est pas refait.

## Ce que contient le dossier

| Dossier | Rôle |
| --- | --- |
| `usine/` | les étapes : concept, carte, modèles, sons, économie, Unity, revue |
| `atelier/` | Blender : gabarits de bâtiments, décor, véhicules, personnages, palettes |
| `banc/` | parties jouées à grande vitesse avec le vrai moteur du jeu |
| `exemples/` | trois concepts validés et une attraction faite sur mesure |
| `defauts.json` | les défauts déjà rencontrés et ce qui les empêche de revenir |
| `.agents/skills/` | le skill et ses références |

Le moteur du jeu et son interface vivent dans [MOBILE_TYCOON_FRAMEWORK](../MOBILE_TYCOON_FRAMEWORK/README.md), dossiers `Core`, `Park` et `Editor` du paquet. Chaque jeu en embarque une copie.

## Outils nécessaires

Unity 6000.2.13f1, Blender 5.3, .NET SDK 10, Python 3.10 ou plus avec numpy. `python -m usine poste` les vérifie. Autres emplacements possibles par les variables `UNITY_EDITOR` et `BLENDER`.
