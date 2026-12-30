# IDLE GAME FACTORY

L'usine qui transforme une phrase en jeu mobile de gestion.

## Vérifier sa copie

Lire les [références actuelles et les contre-exemples de Snowlift](.agents/skills/idle-game-factory/references/snowlift.md). Dans le dossier `IDLE_GAME_FACTORY` d’une copie distribuée, `python -B usine/references.py` contrôle les références sans ouvrir Unity. Les [résultats historiques](validation/snowlift/README.md) indiquent quels scénarios rejouer selon le changement.

## Créer un jeu

Dans une nouvelle conversation, avec Claude ou Codex, ouverte sur ce dépôt :

> J'aimerais un tycoon sur le thème d'un parc aquatique.

Le skill [idle-game-factory](.agents/skills/idle-game-factory/SKILL.md) prend la suite. L’assistant prépare le brief, le plan et les vues cibles, puis compare les captures Windows et le premier achat. Le jeu arrive dans `Futurs_jeux/<nom>` avec son `Jouer.cmd`. [Outils de premier jeu](.agents/skills/idle-game-factory/references/premier-jeu.md)

## Reprendre

> Reprends la production du parc aquatique.

ou, dans un terminal ouvert ici :

```powershell
python -m usine etat
```

Sur une copie neuve, « Aucune production » signifie qu’aucun jeu local n’a encore été lancé en fabrication. La commande de reprise concerne un jeu déjà commencé. La production repart de la première étape incomplète. Ce qui était fait et n'a pas changé n'est pas refait.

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

Unity 6000.2.13f1, Blender 5.3, .NET SDK 10, Python 3.10 ou plus avec NumPy et Pillow 10.1 ou plus pour les maquettes PNG. `python -m usine poste` les vérifie. Autres emplacements possibles par les variables `UNITY_EDITOR` et `BLENDER`.
