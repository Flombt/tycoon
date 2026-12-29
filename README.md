# Tycoon · une phrase, un jeu

Tu écris une phrase à Claude Code ou à Codex, par exemple « un tycoon sur une fête foraine ». Il fabrique le jeu en entier : bâtiments en 3D, personnages, prix, interface, sons, puis une version Windows à lancer d'un double-clic.

| La référence : la station de ski | Le deuxième jeu : Via Ferrata | Fabriqué par ce dépôt |
| --- | --- | --- |
| ![Station de ski](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/snowlift-130/accueil.png) | ![Via Ferrata](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/via-ferrata/depart.jpg) | ![Fête foraine](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/usine/fete-foraine-complet.jpg) |

Les deux premiers jeux ont été faits à la main. Tout ce qu'ils ont appris est rangé ici, sous une forme que les agents peuvent consulter : règles, modèles, interface, et chaque erreur déjà corrigée.

[Mémoire du projet et interdictions](MEMOIRE.md) · [Consignes Codex](AGENTS.md) · [Consignes Claude](CLAUDE.md)

## Équipe de production

[Rapport sur les agents](IDLE_GAME_FACTORY/validation/equipe/README.md) · [Qui fait quoi](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/equipe.md) · [Profils Claude Code](.claude/agents) · [Profils Codex](.codex/agents)

Les [cinq agents qualité 3D](IDLE_GAME_FACTORY/validation/qa3d/README.md) contrôlent chaque bâtiment de la fabrique avant compilation. Une revue incomplète ou périmée empêche son admission. Pour un bassin ou un port, les [contrôles de l’eau et de la navigation](IDLE_GAME_FACTORY/validation/maritime/README.md) couvrent aussi les accès, l’eau animée, les quais et les bateaux en mouvement.

La [revue dans Unity](IDLE_GAME_FACTORY/validation/unity/README.md) prolonge le contrôle du modèle importé et permet de rejouer un trajet problématique avec une graine fixe.

Pour un nouveau jeu, le pilote répartit la création entre les spécialistes disponibles. Il regroupe les tests et contrôle le dossier livré. Les deux outils disposent des mêmes vingt-neuf spécialités. Un seul outil suffit. Ouvrir le dépôt à sa racine dans une nouvelle session. Pour voir la répartition sans lancer de modèle ni de jeu, exécuter `python -B -m usine equipe` depuis `IDLE_GAME_FACTORY`.

[Activer les contrôles Git et vérifier une publication](IDLE_GAME_FACTORY/validation/equipe/GIT.md)

## Reprendre les références du ski

[Voir les écrans validés, les textes refusés et les trajets](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/snowlift.md) · [Chercher un bug](BUGS-ET-CORRECTIONS/README.md) · [Consulter les scénarios mesurés](IDLE_GAME_FACTORY/validation/snowlift/README.md)

Les règles communes et les références sont fournies avec la fabrique. Le jeu original, ses sauvegardes et ses exécutables restent séparés. Une copie complète du dépôt suffit pour consulter les exemples. Pour vérifier le téléchargement sans lancer Unity, ouvrir un terminal à la racine et exécuter `python -B IDLE_GAME_FACTORY/usine/references.py`.

Pour garder la même base à plusieurs, partager le lien d’un commit précis et télécharger son ZIP. Extraire une nouvelle version dans un autre dossier. Conserver les jeux et les profils de la version utilisée jusqu’à validation de la reprise.

## Démarrer

Aucune connaissance en programmation n'est nécessaire.

1. Avoir un PC **Windows 10 ou 11** et installer [Claude Code](https://claude.com/claude-code) ou [Codex](https://developers.openai.com/codex/).
2. Envoyer ce message à l’assistant, en changeant le thème :

   > Récupère https://github.com/Flombt/tycoon dans C:/tycoon et lis son CLAUDE.md. Prépare mon PC, puis crée un tycoon sur le thème d'une fête foraine, au niveau du jeu de ski. Va jusqu'au jeu Windows jouable sans me demander de valider les étapes.

3. Accepter les installations que l’assistant propose. Tout est gratuit : Unity (le moteur du jeu), Blender (la 3D), .NET et Python (les outils de calcul).
4. Créer soi-même un compte Unity et activer la licence personnelle dans Unity Hub : Claude ne peut pas le faire à ta place.
5. Quand le jeu est prêt, ouvrir `Futurs_jeux/<nom du jeu>` et double-cliquer sur `Jouer.cmd`.

Pendant la fabrication, une fenêtre de jeu s'ouvre et joue toute seule, à faible volume : c'est le contrôle automatique. La laisser au premier plan.

Un mot inconnu, un message d'erreur ? Voir l'[aide](AIDE.md).

## Ensuite

| Envie | Phrase à envoyer |
| --- | --- |
| Reprendre plus tard | « Reprends la production de ma fête foraine. » |
| Changer quelque chose | « La grande roue doit être plus haute. » |
| Voir le jeu terminé | dans le jeu : réglages, puis « Tout au maximum » |
| Trouver une idée | « Propose-moi trois thèmes. » |
| Signaler un défaut | une capture d'écran et une phrase suffisent |

## Ce que chaque jeu contient

![Le parking en dix niveaux](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/usine/parking-dix-niveaux.jpg)

- **Un vrai parking en dix niveaux**, avec dix modèles différents, des voitures qui se garent et des passagers qui traversent au passage piéton. [Détail](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/parking.md)
- **Un terrain qui s'agrandit** avec chaque bâtiment : aucun emplacement montré d'avance, un seul sol, des chemins droits. [Détail](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/terrain.md)
- **Des personnages qui ne traversent rien** : trajets calculés, puis testés sous forte affluence. [Détail](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/deplacements.md)
- **L'interface du jeu de ski**, sans texte parasite. [Détail](.claude/skills/tycoon-interface/SKILL.md)
- **Des bâtiments en cinq niveaux**, une musique, des ambiances et des prix réglés en faisant jouer le vrai jeu.

![Le terrain s'agrandit avec le bâtiment](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/usine/terrain-agrandi.jpg)

## Boutique et événements de départ

Chaque parc généré reçoit un portefeuille, deux onglets de boutique, un cadeau quotidien, les retours hors ligne et des offres facultatives. La visite change avec le lieu. Le [guide illustré](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/commerce.md) détaille les modèles, les prix et les tests. Les versions Windows simulent les vidéos. Un achat fictif ne concerne que le profil Essai. Le [pont de services](MOBILE_TYCOON_FRAMEWORK/Tools/Commerce/README.md) reste inactif en l'absence de configuration.

| Station de ski | Parc aquatique | Fête foraine |
| --- | --- | --- |
| ![Vol alpin](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/commerce/heliport.png) | ![Livraison de bouées](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/commerce/bouees.png) | ![Roulotte](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/commerce/parade.png) |

## Où est quoi

```text
tycoon
├─ README.md                    cette page
├─ AIDE.md                      problèmes fréquents et mots expliqués
├─ CLAUDE.md                    ce que Claude lit en premier
├─ .claude/skills               les savoir-faire : terrain, parking, déplacements, interface, bugs…
├─ .claude/agents               vingt-neuf profils Claude Code
├─ .codex/agents                les mêmes responsabilités pour Codex
├─ IDLE_GAME_FACTORY            l'usine : elle transforme la phrase en jeu
├─ MOBILE_TYCOON_FRAMEWORK      le squelette Unity commun à tous les jeux
├─ BUGS-ET-CORRECTIONS          les bugs du jeu de ski : ce qu'on voyait, la cause, la correction, le test
└─ Futurs_jeux                  les jeux fabriqués arrivent ici
```

Pour aller plus loin :

- [Niveau attendu](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/niveau-attendu.md) : les captures commentées de la référence.
- [Décisions déjà prises](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/decisions.md) : les corrections qu'on n'a plus à demander.
- [Pistes de thèmes](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/idees.md), [après la livraison](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/apres-livraison.md), [essais](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/essais.md) et [version téléphone](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/telephone.md).
- [Leçons](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/lecons.md) et [registre des défauts](IDLE_GAME_FACTORY/defauts.json) : ce qui a coûté des allers-retours, et le contrôle qui l'empêche de revenir.
- [52 fiches de bugs du ski](BUGS-ET-CORRECTIONS/README.md), [15 cas de boutique et de reprise](IDLE_GAME_FACTORY/validation/commerce/corrections/README.md) et [essais reproductibles](IDLE_GAME_FACTORY/validation/commerce/README.md).
- [Squelette](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/squelette.md) : comment les pièces s'emboîtent.

## Limites

- Essayé sur Windows uniquement. Ni téléphone ni version Android n'ont été testés.
- Le dépôt propose [les changements de Snowlift](Integrations/Snowlift/README.md) et les sources de l’hélistation. Les deux jeux d’origine complets et les sauvegardes personnelles restent séparés.
- Les contrôles repèrent les blocages, les contacts, les erreurs d'affichage et les prix absurdes. L'intérêt du jeu se juge en jouant.
