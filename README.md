# Tycoon · une phrase, un jeu

**Repository Engine V3 obligatoire.** Pour chaque nouveau jeu, le plan de ressources est créé par `usine nouveau`. Consulter `Fabrique/REPOSITORY.md`, traiter les ressources par phase avec `usine ressources <jeu>` et suivre le [skill commun](IDLE_GAME_FACTORY/.agents/skills/tycoon-repository-engine/SKILL.md). La chaîne sélectionne les ressources selon le thème, exige le traitement de chaque unité des catalogues et refuse les omissions, preuves périmées et exclusions non justifiées, y compris lors d'une reprise. Le bilan distingue applications, héritages et exclusions. Chaque nouveau jeu capitalise ses difficultés et ses améliorations vérifiées, avant de transmettre un retour anonyme pour les prochains jeux.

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

Pour un nouveau jeu, un seul agent extérieur est obligatoire : celui qui juge le résultat sans l’avoir construit. Répartir le reste entre des spécialistes est facultatif. Les deux outils disposent des mêmes spécialités. La commande d’équipe donne leur nombre à partir des profils actifs. Un seul outil suffit. Ouvrir le dépôt à sa racine dans une nouvelle session. Pour voir la répartition sans lancer de modèle ni de jeu, exécuter `python -B -m usine equipe` depuis `IDLE_GAME_FACTORY`.

[Activer les contrôles Git et vérifier une publication](IDLE_GAME_FACTORY/validation/equipe/GIT.md)

## Retours de production

Le [bilan de Montgolfières du Miel](docs/experiences/miel-en-vol/PROGRES.md) suit 58 opérations dans dix domaines. Le nombre d’opérations complètement couvertes passe de 4 à 41 puis à **52 sur 58**. Quatre décisions artistiques et deux étapes mobiles restent partielles. Le [rapport illustré](docs/experiences/miel-en-vol/RAPPORT.pdf) présente les sept comparaisons avant et après. La [grille de référence](docs/experiences/miel-en-vol/grille.json) permet de reprendre les questions sur un nouveau projet.

La [première production](docs/experiences/miel-en-vol/README.md) et ses [134 constats](docs/experiences/miel-en-vol/AUDIT.md#index-constats) sont conservés. Les [58 constats suivants](docs/experiences/miel-en-vol/SUIVI.md#index-constats) et le [journal des 36 révisions](docs/experiences/miel-en-vol/JOURNAL-SUITE.md) relient chaque difficulté aux contrôles et aux sources.

Pour un autre exemple de production, consulter le [Val des Fossiles](docs/experiences/fossil-dig/README.md).

## Reprendre les références du ski

[Voir les écrans validés, les textes refusés et les trajets](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/snowlift.md) · [Chercher un bug](BUGS-ET-CORRECTIONS/README.md) · [Consulter les scénarios mesurés](IDLE_GAME_FACTORY/validation/snowlift/README.md)

Les règles communes et les références sont fournies avec la fabrique. Le jeu original, ses sauvegardes et ses exécutables restent séparés. Une copie complète du dépôt suffit pour consulter les exemples. Pour vérifier le téléchargement sans lancer Unity, ouvrir un terminal à la racine et exécuter `python -B IDLE_GAME_FACTORY/usine/references.py`.

Pour garder la même base à plusieurs, partager le lien d’un commit précis et télécharger son ZIP. Extraire une nouvelle version dans un autre dossier. Conserver les jeux et les profils de la version utilisée jusqu’à validation de la reprise.

## Démarrer

Le [mode Qualité](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/production-rapide.md) est le mode par défaut : estimation de **2 h à 2 h 30 (120 à 150 minutes)** pour un jeu comparable au Karting. 69 à 90 minutes sont consacrées aux modèles 3D et au paysage ; les contrôles restent ciblés (12 minutes indicatives). Demander explicitement le mode Rapide (90 min) pour un prototype ou le mode Premium (180 min ou plus) pour une création plus ambitieuse. Ces budgets guident la production : ils ne permettent jamais de livrer des preuves manquantes ni de masquer un défaut.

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

### Outils intégrés

| Usage | Dépôt source | Accès dans Tycoon |
| --- | --- | --- |
| Base de personnage articulé | [MPFB2](https://github.com/makehumancommunity/mpfb2) | [Atelier Blender](Integrations/README.md#atelier-blender) |
| Modélisation de pièces rigides | [ND](https://github.com/hugemenace/nd) | [Atelier Blender](Integrations/README.md#atelier-blender) |
| Textures et matériaux | [Ucupaint](https://github.com/ucupumar/ucupaint) | [Atelier Blender](Integrations/README.md#atelier-blender) |
| Cycle d’une attraction | [Stateless](https://github.com/dotnet-state-machine/stateless) | [Cycle d’attraction](Integrations/README.md#cycle-dattraction) |
| Montage de rushes | [MoviePy](https://github.com/Zulko/moviepy) | [Montage vidéo](IDLE_GAME_FACTORY/.agents/skills/tycoon-montage/SKILL.md) |

### Prompt type à copier

Remplace les mots entre parenthèses dans la première phrase, puis envoie tout le bloc.

```text
Crée un jeu idle/tycoon original en 2,5D, jouable sous Windows. Mon idée est « (décris ici l’univers du jeu, par exemple un club de badminton, une équipe de basket, un centre de foot ou une station spatiale) ».

Pars de https://github.com/Flombt/tycoon. Lis MEMOIRE.md et les consignes Codex ou
Claude Code à la racine. Suis le skill de la fabrique, son index des défauts et ses
références visuelles. Choisis pour moi les détails que je délègue. Crée le projet dans
Futurs_jeux/ et poursuis dans ce chat jusqu’à la version jouable.

Mémoire https://github.com/Flombt/tycoon/blob/main/MEMOIRE.md
Codex https://github.com/Flombt/tycoon/blob/main/AGENTS.md
Claude Code https://github.com/Flombt/tycoon/blob/main/CLAUDE.md

Depuis IDLE_GAME_FACTORY, lance python -B -m usine demarrer avec ma demande d’origine.
Dès la création, ouvre Fabrique/REPOSITORY.md et utilise usine ressources <jeu> --gabarit <phase>.
Traite les unités de chaque catalogue avec des preuves réelles et des exclusions justifiées.
Ne livre pas tant que la couverture reste incomplète.
Lis Fabrique/REPOSITORY-priorites.md, complète les constats pendant la production, puis
utilise usine capitaliser <jeu> pour la revue indépendante et le retour commun après livraison.
Sauf mode ou durée explicitement demandés, applique le mode Qualité (120 à 150 minutes,
soit 2 h à 2 h 30). En mode Qualité, consacre 69 à 90 minutes aux modèles 3D et au
paysage. Dans tous les modes, garde 12
minutes indicatives pour les contrôles ciblés. Le temps supplémentaire sert à créer,
pas à répéter des simulations valides. Produis le plan et les vues cibles avec usine
previsualiser. Compose les quartiers, le relief et le paysage dès ce stade. Consulte le
catalogue de mécaniques. Avant les modèles définitifs, joue une première minute avec le
cycle propre au thème. Vérifie la capacité réelle, le premier gain, le premier achat et
son effet visible. Calibre le premier investissement sur le débit observé dans ce scénario.

Dès la première image, donne envie de rester. Ouvre sur un lieu reconnaissable, prêt et vide :
bâtiments soignés, vrai paysage de forêts, de clairières et de repères lointains, office en dur,
parking rangé dont le premier niveau est déjà fini. La première voiture entre en moins de cinq
secondes et dépose ses passagers. Prévois deux sources de revenus en plus du guichet.
Rends le bénéfice du premier achat visible en jeu.
Fais découvrir le prochain projet réel et sa condition de déblocage depuis l’office.
Vérifie que le parc monte vers le haut à droite à l’ouverture, après recentrage et au
dézoom, y compris dans un mini-test. Ouvre des quartiers latéraux avec des repères
lointains et laisse la carte libre au lancement.

Travaille par couches : implantation, silhouettes, architecture, détails métier, matériaux,
végétation, accessoires et vie du parc. Donne une identité visuelle à chaque quartier.
Crée une attraction vedette et une première installation propres à mon thème ; développe
leurs cinq niveaux avec des différences de volume, de capacité et d'action visibles.
Soigne aussi l'office, le parking, les services secondaires et les transitions paysagères.
Compare les vues de départ, de progression et du parc maximal à la caméra de jeu ;
corrige les zones encore génériques, vides ou répétitives avant la revue finale.
Garde les sources 3D éditables. Utilise les mêmes repères pour le modèle, les sièges et
les trajets. Donne une silhouette aux visiteurs et montre-les en train d’utiliser
l’installation. Garde les cadrans circulaires de Snowlift. Fais partir un groupe à plein
ou 2 secondes après la dernière montée pour un manège collectif.

Consulte https://github.com/Flombt/tycoon/blob/main/Integrations/README.md et active les
briques utiles au brief. MPFB2 prépare un personnage articulé, ND aide à construire une
pièce modifiable et Ucupaint prépare les textures pour Unity. Utilise Stateless quand
une nouvelle attraction gagne à expliciter ses phases. Utilise MoviePy si je demande
aussi un montage.

Adapte la visite et l’événement au lieu. Prévois un parcours gratuit complet, une
interface courte et une sauvegarde qui reprend correctement. Fais un ou deux essais sur
les risques principaux, avec une partie neuve courte et des états intermédiaire et maximal
préparés. Réutilise les preuves intactes et les modules communs validés. Garde la validation
économique finale complète et les seuils de circulation critiques. Ne relance une simulation
longue que sur un risque identifié. Vérifie les modèles importés à la caméra du jeu. Utilise les
références Snowlift, Via Ferrata et La Belle Étoile pour juger la lisibilité et la
finition. Corrige les défauts observés et vérifie le premier achat avec usine comparer
<jeu> (ajoute --jouer si la preuve est absente ou périmée).

Livre le jeu dans une fenêtre Windows verticale de 486 × 864 ou adaptée à l’écran.
Indique le chemin de Jouer.cmd, les contrôles réellement effectués et les limites qui
affectent la partie.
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
├─ Integrations                 les outils Blender, cycles d’attraction et montage vidéo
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
