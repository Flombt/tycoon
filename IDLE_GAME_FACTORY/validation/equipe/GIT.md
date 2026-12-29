# Contrôler une modification avant de la partager

Trois profils indépendants se partagent la relecture. Le pilote reste seul responsable des commandes Git et des envois autorisés. Aucune commande de contrôle ne déclenche un appel à un modèle.

| Profil | Question à trancher | Preuve |
| --- | --- | --- |
| [coherence-depot](../../../.claude/agents/coherence-depot.md) | Deux changements sont-ils incompatibles, y compris si Git sait les fusionner ? | Fichiers concernés, lots, règle à préserver et ordre de résolution |
| [revue-commit](../../../.claude/agents/revue-commit.md) | Le contenu indexé correspond-il à la demande ? | Différence de l’index, arbre Git, tests et fichiers à écarter |
| [revue-push](../../../.claude/agents/revue-push.md) | Les bonnes révisions vont-elles sur la bonne branche ? | Ancienne et nouvelle révision, commits sortants et confirmation distante |

## Installation locale

À la racine d’un clone Git de confiance, lancer une fois la commande suivante. Un téléchargement ZIP ne contient aucun dépôt Git. Git ne copie pas les hooks lors d’un clonage.

```powershell
python -I -S -B IDLE_GAME_FACTORY/usine/garde_git.py installer
```

L’installateur ajoute `pre-commit`, `pre-merge-commit` et `pre-push` dans le dossier local des hooks. Il conserve les hooks préexistants et refuse de changer une configuration personnalisée. Si une équipe utilise déjà ses propres hooks, lui transmettre les sous-commandes `commit` et `push` du [vérificateur](../../usine/garde_git.py). La seconde lit les lignes de mise à jour fournies par [Git](https://git-scm.com/docs/githooks). Pour retirer les contrôles locaux, supprimer uniquement les scripts créés par l’installateur et portant sa mention Tycoon.

## Avant un commit

Le pilote examine `git status --short`, `git diff --cached --stat` et le contenu pertinent de `git diff --cached`. Il vérifie le partage des sources et les changements hors index sans les ajouter automatiquement. Lorsqu’une relecture est demandée, il transmet ces preuves aux profils de la mission `commit` après retrait des données privées.

```powershell
python -I -S -B IDLE_GAME_FACTORY/usine/garde_git.py commit
```

Ce contrôle lit l’arbre exact de l’index. Une correction présente uniquement dans le dossier de travail ne masque pas un conflit indexé. À l’inverse, une modification locale laissée volontairement hors du commit reste hors de l’analyse des fichiers candidats. Le vérificateur utilise les règles installées dans la copie de travail. Il n’exécute aucun fichier extrait de l’index. Refaire la relecture en cas de changement du contenu indexé.

### Créditer une contribution de Codex

Quand Codex a contribué au changement, utiliser son identité GitHub dans le crédit de coauteur. Ajouter cette ligne après une ligne vide dans le message du commit.

```text
Co-authored-by: Codex <267193182+codex@users.noreply.github.com>
```

## Avant et après un envoi

L’exemple vise la branche `main` de `origin`. Adapter le dépôt et la branche à l’autorisation reçue. Le pilote actualise la référence distante, regarde les commits à envoyer et vérifie les écarts. La mission `publication` regroupe les trois profils et la qualité. Si le commit a déjà été examiné, utiliser la mission `push`.

```powershell
git fetch --quiet --no-tags origin refs/heads/main:refs/remotes/origin/main
git log --oneline origin/main..HEAD
python -I -S -B IDLE_GAME_FACTORY/usine/garde_git.py revision HEAD --depuis origin/main
```

Lors du push, Git transmet au hook chaque mise à jour de branche. Il examine les commits sortants, y compris un conflit masqué par un commit ultérieur. Il refuse une suppression ou une réécriture non linéaire de `main`. Pour une branche nouvelle, le contrôle remonte l’historique accessible. Les tags sont hors périmètre.

Après le push autorisé, comparer la branche publiée au commit approuvé. Utiliser son identifiant à la place de `HEAD` si la copie locale a évolué. Une erreur de lecture du serveur ne prouve pas l’échec du push. Vérifier la révision avant toute nouvelle tentative.

```powershell
python -I -S -B IDLE_GAME_FACTORY/usine/garde_git.py confirmer origin main HEAD
```

## Étendue des contrôles

- Les vérifications locales examinent les chemins, les collisions de casse, les marqueurs de fusion complets, la limite de taille du kit et les projets privés dans `Futurs_jeux`. Sur la version finale, elles contrôlent les profils, les références, les liens et la répartition des sources. Elles peuvent bloquer un commit ou un envoi. Elles ne jugent ni l’intention du changement ni le comportement visuel d’un jeu.
- Le [contrôle GitHub](../../../.github/workflows/controle-kit.yml) s’exécute sur les envois de branches et les demandes de fusion lorsque GitHub Actions est activé. Il vérifie la révision et les tests courts sans lancer Unity. Il dispose d’un accès en lecture au contenu. Il intervient après l’envoi et ne configure aucune règle de protection de branche.
- Les [tests Git](test_git.py) utilisent de vrais dépôts Git temporaires, avec uniquement le transport local. Ils ne contactent pas GitHub et ne modifient pas les branches de travail.
