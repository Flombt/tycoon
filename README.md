# Tycoon · une phrase, un jeu

Tu écris une phrase à Claude Code ou à Codex, par exemple « un tycoon sur une fête foraine ». Il fabrique le jeu en entier : bâtiments en 3D, personnages, prix, interface, sons, puis une version Windows à lancer d'un double-clic.

| La référence : la station de ski | Le deuxième jeu : Via Ferrata | Fabriqué par ce dépôt |
| --- | --- | --- |
| ![Station de ski](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/snowlift-130/accueil.png) | ![Via Ferrata](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/via-ferrata/depart.jpg) | ![Fête foraine](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/usine/fete-foraine-complet.jpg) |

Les deux premiers jeux ont été faits à la main. Tout ce qu'ils ont appris est rangé ici, sous une forme que les agents peuvent consulter : règles, modèles, interface, et chaque erreur déjà corrigée.

[Démarrer un nouveau jeu](#démarrer) · [Mémoire du projet et interdictions](MEMOIRE.md) · [Consignes Codex](AGENTS.md) · [Consignes Claude](CLAUDE.md)

## Équipe de production

[Rapport sur les agents](IDLE_GAME_FACTORY/validation/equipe/README.md) · [Qui fait quoi](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/equipe.md) · [Profils Claude Code](.claude/agents) · [Profils Codex](.codex/agents)

Les [cinq agents qualité 3D](IDLE_GAME_FACTORY/validation/qa3d/README.md) contrôlent chaque bâtiment de la fabrique avant compilation. Une revue incomplète ou périmée empêche son admission. Pour un bassin ou un port, les [contrôles de l’eau et de la navigation](IDLE_GAME_FACTORY/validation/maritime/README.md) couvrent aussi les accès, l’eau animée, les quais et les bateaux en mouvement.

La [revue dans Unity](IDLE_GAME_FACTORY/validation/unity/README.md) prolonge le contrôle du modèle importé et permet de rejouer un trajet problématique avec une graine fixe.

Pour un nouveau jeu, le pilote répartit la création entre les spécialistes disponibles. Il regroupe les tests et contrôle le dossier livré. Les deux outils disposent des mêmes spécialités. La commande d’équipe donne leur nombre à partir des profils actifs. Un seul outil suffit. Ouvrir le dépôt à sa racine dans une nouvelle session. Pour voir la répartition sans lancer de modèle ni de jeu, exécuter `python -B -m usine equipe` depuis `IDLE_GAME_FACTORY`.

[Activer les contrôles Git et vérifier une publication](IDLE_GAME_FACTORY/validation/equipe/GIT.md)

## Retours de production

Le [bilan de Montgolfières du Miel](docs/experiences/miel-en-vol/README.md) compare la couverture de 58 opérations sur dix domaines. Le [sommaire par symptôme](docs/experiences/miel-en-vol/AUDIT.md#index-constats) renvoie aux sources concernées. Les [essais sur cinq parcs](docs/experiences/miel-en-vol/PREUVES.md) et le [journal des décisions](docs/experiences/miel-en-vol/JOURNAL.md) indiquent ce qui a été mesuré, ce qui reste manuel et les limites de la comparaison.

Pour un autre exemple de production, consulter le [Val des Fossiles](docs/experiences/fossil-dig/README.md).

## Reprendre les références du ski

[Voir les écrans validés, les textes refusés et les trajets](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/snowlift.md) · [Chercher un bug](BUGS-ET-CORRECTIONS/README.md) · [Consulter les scénarios mesurés](IDLE_GAME_FACTORY/validation/snowlift/README.md)

Les règles communes et les références sont fournies avec la fabrique. Le jeu original, ses sauvegardes et ses exécutables restent séparés. Une copie complète du dépôt suffit pour consulter les exemples. Pour vérifier le téléchargement sans lancer Unity, ouvrir un terminal à la racine et exécuter `python -B IDLE_GAME_FACTORY/usine/references.py`.

Pour garder la même base à plusieurs, partager le lien d’un commit précis et télécharger son ZIP. Extraire une nouvelle version dans un autre dossier. Conserver les jeux et les profils de la version utilisée jusqu’à validation de la reprise.

## Démarrer

Sur un PC **Windows 10 ou 11**, ouvre un nouveau chat dans [Codex](https://developers.openai.com/codex/) ou [Claude Code](https://claude.com/claude-code) avec accès aux fichiers et au terminal.

Tu peux envoyer **[le lien du dépôt](https://github.com/Flombt/tycoon)** et une seule phrase, par exemple « Crée-moi un tycoon sur une station spatiale ». Codex et Claude Code ont pour consigne de récupérer le dépôt, d’exécuter son générateur et de travailler avec le brief obtenu dans le même chat.

**[Transformer ton idée en prompt](https://tycoon-prompt-flombt.maubantflorian1.chatgpt.site)**. Tape par exemple « Je veux faire un jeu vidéo sur l’espace », puis copie le prompt proposé. Le prompt inclut les liens du dépôt et ajoute des pistes quand il reconnaît un thème. Tu peux aussi ouvrir `docs/index.html` depuis une copie du dépôt.

### Du premier prompt à une minute jouable

Le [catalogue](IDLE_GAME_FACTORY/mecaniques/README.md) fournit trois mécaniques jouables pour une marina, un réseau ferroviaire et un aéroport. Dès que le concept et le plan sont prêts, le mode `parc` rejoue aussi la première minute du projet. Le prompt choisit un exemple lorsque le thème s’y prête. Lancer le témoin avant de fabriquer tous les modèles pour vérifier le premier achat, les trajets et la capacité réelle. Le jeu produit conserve sa propre direction artistique et ses tests.

Le [comparatif du premier prompt](IDLE_GAME_FACTORY/validation/premier-prompt/README.md) prépare des essais appariés sur deux révisions du dépôt. Les mêmes critères s’appliquent aux deux livraisons.

### De la phrase au jeu

| Outil | Ce qu’il prépare |
| --- | --- |
| `usine demarrer` | Le brief, les références de Ski Tycoon ou de Via Ferrata et les décisions de la première partie. |
| `usine previsualiser` | Le plan d’implantation à l’échelle et deux vues cibles en portrait avant Blender. Le brief permet aussi de produire et rattacher des illustrations. |
| `usine attraction` | Une passerelle ou une descente éditable en cinq niveaux avec un tracé commun à la structure et aux visiteurs. |
| `usine comparer --jouer` | Les vues cibles et les captures du lecteur Windows côte à côte, avec le prix, le débit réel et l’effet du premier achat. |

[Parcours complet et commandes](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/premier-jeu.md)

### Prompt type à copier

Remplace les mots entre parenthèses dans la première phrase, puis envoie tout le bloc.

```text
Crée un mini-jeu idle/tycoon original en 2,5D. Mon idée est « (décris ici l’univers du jeu, par exemple un club de badminton, une équipe de basket, un centre de foot ou une station spatiale) ».

Utilise https://github.com/Flombt/tycoon comme base. Récupère le dépôt dans un
dossier de travail dédié si nécessaire. Commence par lire la mémoire et les
consignes de l’outil que tu utilises.

- Mémoire https://github.com/Flombt/tycoon/blob/main/MEMOIRE.md
- Codex https://github.com/Flombt/tycoon/blob/main/AGENTS.md
- Claude Code https://github.com/Flombt/tycoon/blob/main/CLAUDE.md
- Skill https://github.com/Flombt/tycoon/blob/main/IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/SKILL.md
- Bugs déjà corrigés https://github.com/Flombt/tycoon/blob/main/BUGS-ET-CORRECTIONS/README.md
- Essais https://github.com/Flombt/tycoon/blob/main/IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/essais.md

Prépare les outils nécessaires et crée le projet dans Futurs_jeux/ avec la
fabrique du dépôt. Choisis pour moi les détails que je n’ai pas précisés.
Utilise les agents et les contrôles du dépôt quand ils s’appliquent.

Utilise les outils de premier jeu depuis IDLE_GAME_FACTORY. Prépare le brief
avec usine demarrer s’il reste à générer. Produis le plan et les vues cibles avec
usine previsualiser avant de modeler. Termine par usine comparer <jeu> --jouer.

Dès la première image, donne envie de rester. Montre un lieu reconnaissable
en activité, ses visiteurs, un accès aménagé et deux sources de revenus en
plus du guichet. Rends le bénéfice du premier achat visible avant et après
l’action. Fais découvrir le prochain projet réel dans l’office et ce qui
permet de le débloquer. Garde la carte libre de toute fenêtre imposée.

Comme dans Snowlift, le parc monte vers le haut à droite à l’écran, même
pour un entraînement ou un mini-test. Vérifie le sens dans le jeu au départ,
après recentrage et au dézoom. Refuse une vue qui monte vers la gauche.

Avant les modèles finaux, construis une première minute jouable. Fais observer
un cycle propre au thème, son premier gain et l’effet d’un premier achat.
Consulte le catalogue des mécaniques du dépôt et adapte les repères au lieu.
Le témoin et le jeu livré ont chacun leur preuve. Vérifie le rendu final
à la caméra du jeu selon les références Snowlift, Via Ferrata et La Belle Étoile.

Adapte les modèles, le décor, les visiteurs et les événements à mon univers.
Prévois une interface concise, un parcours gratuit complet et une sauvegarde
qui reprend correctement.

Dessine une arrivée reconnaissable et extensible avec un accès adapté au site.
Déploie des quartiers décalés et des décors lointains à découvrir au zoom.
Pour les guichets et les manèges, reprends les cadrans circulaires de Snowlift.
Pour les manèges collectifs, départ à plein ou 2 s après la dernière montée.

Teste dans Unity ce qui risque le plus de casser. Choisis un ou deux scénarios
critiques et vérifie aussi le rendu à la taille de jeu. Corrige les défauts
trouvés et reteste les cas touchés.

Poursuis jusqu’au jeu Windows jouable. Donne-moi le chemin de Jouer.cmd, les
tests réellement effectués et toute limite qui affecte la livraison.
```

Si le poste demande une première installation, l’assistant repère les outils manquants. Active ta licence personnelle dans Unity Hub quand Unity te le demande. Une fois la version Windows livrée, ouvre le `Jouer.cmd` que l’assistant t’indique.

Pour une difficulté d’installation ou de lancement, consulte l’[aide](AIDE.md).

## Ensuite

| Envie | Phrase à envoyer |
| --- | --- |
| Reprendre plus tard | « Reprends la production de ma fête foraine. » |
| Changer quelque chose | « La grande roue doit être plus haute. » |
| Voir le jeu terminé | dans le jeu : réglages, puis « Tout au maximum » |
| Trouver une idée | « Propose-moi trois thèmes. » |
| Signaler un défaut | une capture d'écran et une phrase suffisent |

## Ce que chaque jeu contient

![Neuf familles de parkings](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/parkings/familles.jpg)

- **Un vrai parking en dix niveaux**, choisi parmi 27 plans selon le thème, le relief, l’espace et l’affluence : grand mail, souterrain, étages, terrasses, montagne, port, futuriste, orbital ou végétalisé. Les voitures se garent, les passagers traversent au passage piéton. [Détail](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/parking.md)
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
├─ docs/                        générateur de prompts et retours de production
├─ CLAUDE.md                    ce que Claude lit en premier
├─ .claude/skills               les savoir-faire : terrain, parking, déplacements, interface, bugs…
├─ .claude/agents               profils Claude Code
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
