# Rapport sur l’équipe de production

[Guide de travail des agents](../../.agents/skills/idle-game-factory/references/equipe.md) · [Plan et attribution des fichiers](../../usine/equipe.py) · [Contrôle de livraison](../../usine/preuves.py)

## Conclusion

L’équipe existait déjà. La [version examinée](https://github.com/Flombt/tycoon/tree/5e740d2036cde66e3ff590c3345052c3984a8221) proposait cinq profils Claude Code. La coordination était décrite dans un guide. Les spécialités sont communes à Claude Code et Codex. Leur nombre est vérifié à chaque appel de `python -B -m usine equipe`. La conversation principale coordonne le travail. Utiliser un seul des deux outils suffit.

Un exemple donne le fonctionnement attendu. Si des visiteurs traversent une barrière, le spécialiste du terrain examine les emprises pendant que celui des flux suit les réservations. À partir du même trajet, l’animation examine les contacts et la qualité prépare un test. Le pilote fait vérifier la version corrigée et la performance compare le coût sous la même charge. Si ce trajet commence dans le car offert, la mission `car` inclut la remise de la récompense et la position du véhicule dans Unity. La [mission eau ou navigation](../maritime/README.md) complète ces métiers lorsqu’une scène contient un bassin, des quais ou des embarcations.

| Point audité | Avant | Maintenant |
| --- | --- | --- |
| Profils du projet | 5 pour Claude Code, aucun profil TOML de projet pour Codex | Profils en nombre identique, avec les mêmes missions et limites |
| Propriété des sources | Répartition par grands dossiers | Inventaire recalculé par `python -B -m usine equipe` pour le code, les tests, les styles, les shaders et les définitions techniques. Un seul responsable par fichier contrôlé |
| Étapes de la fabrique | Rôles généraux, sans vérification contre la liste réelle | 9 étapes avec un responsable et un autre intervenant chargé de les examiner |
| Parallélisme | Plusieurs rôles invités à déclencher des commandes concurrentes | Écriture sur des sources distinctes, validation centralisée et verrou par jeu sur le poste |
| Qualité | Relecture des captures et contrôles métier | Contrôle indépendant des mesures, de la première impression et du dossier final |
| Reprise | Une étape enregistrée pouvait masquer une pièce perdue | Relecture après acquisition du verrou et contrôle du contenu avant annonce de livraison |

Le nombre de profils décrit une capacité du projet. Il ne mesure ni les agents actifs, ni la vitesse de production. Aucun gain de temps chiffré n’a été supposé. Les profils de relecture reçoivent uniquement des outils de lecture dans les fiches Claude. Dans Codex, la lecture seule est une consigne de mission et les permissions effectives dépendent de la session parente. Voir les [profils de projet Claude Code](https://code.claude.com/docs/en/sub-agents) et la [configuration Codex](https://developers.openai.com/codex/subagents/).

## Vérification de l’historique

Au point de départ `5e740d2`, la tête `d9f94a1` de la branche de validation de Claude est déjà un ancêtre de la branche principale. L’index ne contient aucun fichier non fusionné. Il n’y avait donc aucune modification à récupérer sur cette branche. Les risques observés concernaient le travail en parallèle sur une même copie et les annonces de livraison fondées sur un état ancien.

Le [registre des lots](../../usine/lots.py) conserve localement les réservations, leur statut et l’empreinte des fichiers remis. Le pilote refuse une seconde attribution ou une source modifiée après remise. Le contrôle [de cohérence du dépôt](../../usine/coherence.py) repère les conflits Git, les collisions de casse sur Windows et les profils dupliqués. L’index est consulté quand Git et le dépôt sont présents. Les contrôles de contenu restent utilisables depuis un ZIP. Ils recherchent les marqueurs de fusion complets et ignorent les exemples Markdown balisés. Ils ne tranchent pas les conflits de sens entre deux changements compatibles pour Git.

## Responsabilités lors d’une création complète

Le pilote vérifie le poste, la demande et les données de départ avec l’intégration avant toute fabrication. Il arrête les contrats communs et demande les compétences du [guide d’équipe](../../.agents/skills/idle-game-factory/references/equipe.md) par groupes selon les dépendances. Les neuf lignes décrivent la supervision des calculs de l’usine. Les commandes de production restent centralisées.

| Étape | Responsable | Deuxième regard | Ce qui permet de poursuivre |
| --- | --- | --- | --- |
| Concept | Concepteur | Direction artistique | Première action, identité, événement, paliers et capacités |
| Carte | Terrain et parking | Flux des visiteurs | Emprises et passages praticables à l’ouverture et en charge |
| Modèles | Modeleur | Animation des visiteurs | Ancrages, cinq niveaux, place et mouvement des personnages |
| Sons | Audio du jeu | Interface et son | Retours associés aux gestes, volume maîtrisé et silence respecté |
| Économie | Simulation et économie | Commerce et retour | Progression gratuite, attente, cadence et bonus équilibrés |
| Épreuves | Qualité | Sauvegardes | Aucun blocage, reprise et transactions cohérentes sur copie |
| Compilation | Intégration Unity | Performance | Bonne révision et lecteur de revue utilisable pour mesurer |
| Revue | Regard extérieur | Qualité | Premier geste compréhensible, carte visible, écrans et mesures cohérents |
| Livraison | Relecteur de livraison | Intégration Unity | Dossier complet et limites explicites. Le pilote prononce la remise |

Après remise, le pilote traite la compatibilité des versions avec la persistance, affecte chaque anomalie au propriétaire de sa cause et fait ajouter une régression par la qualité. Le savoir réutilisable rejoint la mémoire et le registre. Les sauvegardes, conversations et identifiants privés restent hors du dépôt.

## Relecture des commits et des envois

La mission `jeu` suit les étapes de la réalisation. Les missions `maritime` et `publication` mobilisent les spécialistes de ces domaines. Le [guide des commits et des envois](GIT.md) distingue les contrôles de cohérence, de l’index, de la branche et des fiches de publication. La présence d’un profil ne signifie jamais qu’un agent a été lancé.

## Contrôles reproductibles

Depuis `IDLE_GAME_FACTORY`, les commandes suivantes ne créent aucun jeu et n’appellent aucun modèle.

```powershell
python -B -m usine equipe
python -B -m usine equipe --mission car --places 2
python -B -m usine equipe --mission exploration --places 2
python -B -m usine equipe --mission accueil --places 2
python -B -m usine equipe --mission cycles --places 2
python -B -m usine equipe IDLE_GAME_FACTORY/usine/carte.py IDLE_GAME_FACTORY/usine/economie.py
python -I -S -B -m unittest discover -s validation/equipe -v
```

- L’organisation, la concurrence et les verrous sont testés sur des registres temporaires. Une réservation ouverte dans un autre projet ne doit pas influencer les tests locaux.
- Le contrôle Git utilise les chemins suivis. Avant la suite complète, vérifier les nouveaux modules avec `git status --short`. Pour inclure un nouveau fichier du lot dans la copie d’essai sans ajouter son contenu au prochain commit, utiliser `git add --intent-to-add -- <chemin exact>`. Vérifier ensuite `git diff --cached --stat`. Ne pas inclure les projets privés.
- Les essais de publication et de conservation des hooks utilisent des dépôts jetables. Une variable d’environnement temporaire doit être simulée sur une copie du dictionnaire. Éviter la restauration globale de l’environnement sous Windows, qui peut supprimer des valeurs vides de Git.
- Les essais de livraison contrôlent en particulier l’exécutable, ses bibliothèques, les fichiers de démarrage, les rapports et la correspondance des premiers paiements entre banc et lecteur. Les dates seules ne suffisent pas.

Deux anciens dossiers de travail, parc aquatique et fête foraine, ont également été examinés en lecture seule. Le contrôle a écarté ces copies partielles dont la revue de production et le lanceur final étaient absents. Aucune conclusion n’en est tirée sur les autres versions des jeux.

Le contrôle `python -B -m usine.preuves "<dossier du jeu>"` convient au dossier de production complet de la fabrique. Il examine les empreintes des étapes, les rapports, les modèles et les sons répertoriés, les captures principales et les pièces de lancement. Il ne s’applique pas au seul dossier Windows destiné au joueur. Il ne certifie ni la qualité d’une image ni l’exécution du binaire. Les essais de concurrence ont été effectués sur Windows, sur un seul poste.

## Maintenance

1. Modifier les fiches dans [les profils Claude Code](../../../.claude/agents). Les cinq noms initiaux sont conservés.
2. Pour un métier ajouté ou déplacé, ajuster la répartition des sources, les missions, le guide et les tests. Les profils de lecture ne reçoivent aucun fichier en écriture. Les documents, bibliothèques, scènes, données générées et ressources binaires hors inventaire exigent une attribution explicite par le pilote.
3. Depuis la fabrique, `python -B -m usine equipe --synchroniser` réécrit [les profils Codex](../../../.codex/agents) à partir des fiches de référence. Relire le diff. Sans cette option, la commande ne change rien.
4. Lancer les tests ciblés, puis `python -B -m usine controle` sur un poste équipé. Vérifier la révision partagée depuis une copie neuve. Conserver une référence figée pour les utilisateurs d’une ancienne version.

## Prévention dès la découverte

Pour un défaut, partir du [registre](../../defauts.json) et du [skill de capitalisation](../../.agents/skills/tycoon-capitalisation/SKILL.md). Chaque fiche désigne le skill à appliquer et l’agent responsable. La mission `python -B -m usine equipe --mission capitalisation` organise la reproduction et la relecture. Le contrôle automatique de l’équipe, également exécuté par GitHub Actions, refuse les fiches incomplètes, les références absentes et les doublons de symptôme et cause après normalisation des espaces et de la casse. Le pilote reste chargé de vérifier les preuves sur la version du jeu concernée.
