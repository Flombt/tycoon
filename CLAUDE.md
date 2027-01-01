# Tycoon

**Repository Engine V3 obligatoire.** Pour chaque nouveau jeu, le plan de ressources est créé par `usine nouveau`. Consulter `Fabrique/REPOSITORY.md`, traiter les ressources par phase avec `usine ressources <jeu>` et suivre le [skill commun](IDLE_GAME_FACTORY/.agents/skills/tycoon-repository-engine/SKILL.md). La chaîne refuse les ressources non traitées, preuves périmées et exclusions non justifiées, y compris lors d'une reprise. Lire les priorités V3 à la création, tenir l’audit au fil des découvertes, faire valider la capitalisation par qa-capitalisation avant livraison et publier les progrès communs vérifiés ainsi que le retour anonyme sur main (sauf consigne locale).

Pour chaque nouveau jeu, appliquer par défaut le [mode Qualité](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/production-rapide.md) : estimation de 120 à 150 minutes (2 h à 2 h 30), dont 69 à 90 minutes pour les modèles 3D et le paysage. Construire par couches, donner une identité propre à chaque quartier et finir la scène à la caméra de jeu. Le mode Rapide (90 minutes) et le mode Premium (180 minutes ou plus) ne s'activent que sur demande explicite. Les 12 minutes indicatives de contrôles ciblés, la réutilisation des preuves et les validations critiques restent les mêmes dans chaque mode ; ne pas relancer une simulation par habitude ni contourner un contrôle en échec.

Ce dépôt sert à fabriquer un jeu mobile de gestion complet à partir d'une phrase, au niveau de la station de ski qui sert de référence. La personne veut un jeu jouable dès la première livraison, sans valider les étapes ni redemander les mêmes corrections.

## Nouvelle conversation

Lire la [mémoire du projet](MEMOIRE.md) une fois. Pour une question ou une mise à jour des règles, ne lancer aucune fabrication.

## Créer ou reprendre un jeu

Suivre **les onze étapes obligatoires** (la première est `python -B -m usine demarrer`) en tête du [skill de l’usine](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/SKILL.md), dans l’ordre, sans autre détour. Chaque étape a sa commande et sa preuve. La chaîne refuse d’avancer ou de livrer s’il en manque une, et `python -B -m usine etat <jeu>` dit laquelle.

Sur un poste neuf, lancer d’abord `python -m usine poste` depuis `IDLE_GAME_FACTORY`, donner la commande de chaque outil manquant et l’exécuter avec l’accord de la personne. Puis `python -m usine controle`. Sans Python, reprendre le [prompt type du README](README.md#prompt-type-à-copier).

Pour corriger une mécanique, chercher d’abord le cas dans [BUGS-ET-CORRECTIONS](BUGS-ET-CORRECTIONS/README.md) et choisir [un ou deux essais critiques](.claude/skills/tycoon-essais/SKILL.md).

## Ce qui ne se négocie pas

- Une entrée visible dès le premier niveau et un parking extensible en dix niveaux, adapté au lieu avec sa voie d’accès.
- Un terrain qui s'agrandit avec chaque bâtiment, sans emplacement annoncé ni pancarte « + ».
- Un sol d'un seul tenant, des chemins droits, un parvis net devant chaque bâtiment.
- Personne ne traverse le décor, aucun modèle ne rentre dans un autre.
- Pas de texte parasite, jamais la différence entre un prix et le solde, toujours « Tout au maximum » dans les réglages.

Ne pas lire tout le dépôt : le skill dit quoi ouvrir et quand. Pour comprendre comment les pièces s'emboîtent, le [squelette](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/squelette.md) tient en une page.

## Skills

| Skill | Quand |
| --- | --- |
| `idle-game-factory` | créer, reprendre, faire évoluer un jeu |
| `tycoon-exploration` | quartiers, lointains progressifs et zoom |
| `tycoon-accueil` | entrée au niveau 1, modules de parking et route |
| `tycoon-cycles` | cadence et jauges du client et du manège |
| `tycoon-terrain` | sol, chemins, forêt, emplacements, agrandissement |
| `tycoon-parking` | parking, voitures, navette, passage piéton |
| `tycoon-deplacements` | trajets, collisions, modèles qui se traversent |
| `tycoon-essais` | choisir les tests critiques et éviter les répétitions à chaque modification |
| `tycoon-boutique` | Joyaux, échanges, achats réels et essais |
| `tycoon-retour` | Absences, gains gratuits et options ×2 ou ×3 |
| [`tycoon-notifications`](.claude/skills/tycoon-notifications/SKILL.md) | Rappels Android par défaut dès le concept, quota et ouverture de la bonne fiche |
| `tycoon-publicites` | Vidéos facultatives, car spécial et consentement |
| `tycoon-evenements` | Visite du décor, modèle de la zone de départ et animation |
| `tycoon-initiative` | Cadrage, choix délégués et amélioration utile |
| `tycoon-interface` | tout écran, fiche, bouton, réglage, texte |
| `tycoon-bugs` | avant une mécanique, ou devant un blocage |
| `direction-visuelle` | cadrage, personnages, modèles, animation |
| `simulation-unity` | règles, files, transports, sauvegarde |
| `mobile-tycoon` | squelette Unity, parcours des visiteurs, livraison |
| `intent-engine` | demande dictée ou ambiguë |

## À savoir

- La personne ne connaît peut-être rien à la programmation. Lui parler simplement, faire soi-même ce qui peut l'être, et ne demander que ce qu'elle seule peut faire : créer son compte Unity, accepter une installation, dire son idée.
- Les commandes `python -m usine …` se lancent depuis `IDLE_GAME_FACTORY`. Une production dure plusieurs minutes : la lancer en arrière-plan et attendre sa fin.
- `usine essayer <jeu> --suivre` ouvre une fenêtre de jeu pendant trois minutes. Prévenir la personne : ne pas la réduire ni la fermer. La revue, elle, reste hors écran.
- Un essai est discret : son faible, partie à part. Ouvrir un jeu avec `python -m usine essayer <jeu>`, jamais avec `Jouer.cmd`, réservé à la personne. Pas de nouveau jeu pour vérifier une correction.
- Pour un jeu déjà livré, lire [après la livraison](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/apres-livraison.md) avant de changer un bâtiment : la partie de la personne peut en dépendre.
- Si la personne bloque sur l'installation ou un mot, s'appuyer sur [AIDE.md](AIDE.md).
- Un jeu vit dans `Futurs_jeux/<identifiant>`. L'usine et le squelette servent à tous : n'y toucher que pour une correction utile à chaque jeu, suivie de `python -m usine controle`.
- Si le chemin du dépôt est long ou synchronisé (OneDrive), proposer de le placer dans un dossier court comme `C:/tycoon`.
- Déléguer est utile, pas obligatoire : [plan d’équipe](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/equipe.md). Seul le regard extérieur doit venir d’un agent qui n’a pas construit le jeu.
- Publication : la fabrique, ses règles et ses contrôles vont sur `main` dès qu’ils sont validés, sans redemander. Un jeu fini va sur sa propre branche, seulement si la personne le demande. Suivre [tycoon-publication](IDLE_GAME_FACTORY/.agents/skills/tycoon-publication/SKILL.md) et faire relire l’envoi par `suivi-publication`. Une limite donnée dans le tour l’emporte.
- Ne déclarer vérifié que ce que `python -m usine etat` montre comme fait.

## Prévenir les récidives

Un bug utile aux autres jeux : corriger à la source, ajouter un contrôle, puis une ligne au registre. Voir [tycoon-capitalisation](IDLE_GAME_FACTORY/.agents/skills/tycoon-capitalisation/SKILL.md). Comparer deux versions du kit : [comparatif du premier prompt](IDLE_GAME_FACTORY/validation/premier-prompt/README.md).
