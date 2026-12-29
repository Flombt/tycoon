# Tycoon · une phrase, un jeu

Ce dépôt permet à Claude de fabriquer un jeu mobile de gestion complet à partir d'une phrase : concept, modèles 3D, personnages, économie, interface, sons, version Windows et contrôles.

| La référence : la station de ski | Le deuxième jeu : Via Ferrata | Fabriqué par ce dépôt |
| --- | --- | --- |
| ![Station de ski](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/ski/carte.jpg) | ![Via Ferrata](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/via-ferrata/depart.jpg) | ![Fête foraine](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/usine/fete-foraine-complet.jpg) |

Les deux premiers jeux ont été faits à la main. Leurs règles, leurs erreurs corrigées et leur interface sont ici, sous une forme que Claude applique directement.

## Démarrer

Il faut un PC **Windows 10 ou 11** et [Claude Code](https://claude.com/claude-code). Envoyer ce message à Claude, en changeant le thème :

> Récupère https://github.com/Flombt/tycoon dans C:/tycoon et lis son CLAUDE.md. Prépare mon PC, puis crée un tycoon sur le thème d'une fête foraine, au niveau du jeu de ski. Va jusqu'au jeu Windows jouable sans me demander de valider les étapes.

Claude vérifie d'abord les outils et indique ce qui manque. Tout est gratuit :

| Outil | Version |
| --- | --- |
| Unity | 6000.2.13f1 exactement, avec un compte Unity et une licence personnelle |
| Blender | 5.3 |
| .NET SDK | 10 |
| Python | 3.10 ou plus, avec numpy |

La création du compte Unity et l'activation de sa licence restent à faire soi-même dans Unity Hub.

## Résultat

Le jeu arrive dans `Futurs_jeux/<nom>`. `Jouer.cmd` le lance en fenêtre portrait. Une fois le concept et les modèles écrits, la fabrication complète a pris entre trois et huit minutes sur le PC de mise au point, dont une bonne part à jouer et contrôler le vrai jeu. **Pendant ce contrôle, laisser la fenêtre du jeu au premier plan.**

Pour continuer plus tard : « Reprends la production de ma fête foraine. » Pour changer quelque chose, le dire simplement : seules les étapes concernées sont refaites.

## Contenu

| Dossier | Rôle |
| --- | --- |
| [IDLE_GAME_FACTORY](IDLE_GAME_FACTORY/START_HERE.md) | l'usine : étapes, atelier Blender, bancs d'essai, exemples |
| [MOBILE_TYCOON_FRAMEWORK](MOBILE_TYCOON_FRAMEWORK/README.md) | le squelette Unity : règles, personnages, interface, sauvegarde |
| `.claude/skills` et `.claude/agents` | les savoir-faire et les rôles que Claude charge seul |
| [BUGS-ET-CORRECTIONS](BUGS-ET-CORRECTIONS/README.md) | 52 bugs du jeu de ski : reproduction, cause, correction, test, plus le carnet des défauts visuels |
| [Captures et niveau attendu](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/niveau-attendu.md) | ce qui fait la qualité de la référence |
| [Décisions déjà prises](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/decisions.md) | les corrections qu'on n'a plus à demander |

## Ce que Claude sait déjà ne pas refaire

![Le terrain s'agrandit avec le bâtiment](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/usine/terrain-agrandi.jpg)

- [Terrain](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/terrain.md) : il s'agrandit avec chaque bâtiment, sans emplacement annoncé ni pancarte, sur un sol d'un seul tenant.
- [Interface](.claude/skills/tycoon-interface/SKILL.md) : l'écran du ski repris tel quel, sans texte parasite.
- [Leçons](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/lecons.md) et [registre des défauts](IDLE_GAME_FACTORY/defauts.json) : ce qui a coûté des allers-retours, et le contrôle qui l'empêche de revenir.

## Limites

- Essayé sur Windows uniquement. Ni téléphone ni APK n'ont été testés.
- Les sources des deux jeux d'origine et leurs modèles ne sont pas dans ce dépôt, seulement des captures.
- Les contrôles repèrent les blocages, les erreurs d'affichage et les prix absurdes. L'intérêt du jeu se juge en jouant.
