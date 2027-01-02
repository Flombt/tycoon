# Tycoon

**Repository Engine V3 obligatoire.** Pour chaque nouveau jeu, le plan de ressources est créé par `usine nouveau`. Consulter `Fabrique/REPOSITORY.md`, traiter les ressources par phase avec `usine ressources <jeu>` et suivre le [skill commun](IDLE_GAME_FACTORY/.agents/skills/tycoon-repository-engine/SKILL.md). La chaîne refuse les ressources non traitées, preuves périmées et exclusions non justifiées, y compris lors d'une reprise. Lire les priorités V3 à la création, tenir l’audit au fil des découvertes, faire valider la capitalisation par qa-capitalisation avant livraison et publier les progrès communs vérifiés ainsi que le retour anonyme sur main (sauf consigne locale).

Pour chaque nouveau jeu, appliquer par défaut le [mode Qualité](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/production-rapide.md) : estimation de 120 à 150 minutes (2 h à 2 h 30), dont 69 à 90 minutes pour les modèles 3D et le paysage. Construire par couches, donner une identité propre à chaque quartier et finir la scène à la caméra de jeu. Le mode Rapide (90 minutes) et le mode Premium (180 minutes ou plus) ne s'activent que sur demande explicite. Les 12 minutes indicatives de contrôles ciblés, la réutilisation des preuves et les validations critiques restent les mêmes dans chaque mode ; ne pas relancer une simulation par habitude ni contourner un contrôle en échec.

Au premier message de chaque nouvelle conversation, consulter la [mémoire du projet](MEMOIRE.md). Pour une création ou une reprise, suivre [CLAUDE.md](CLAUDE.md) et les skills utiles. Une demande de contexte seule ne lance aucun jeu.

Compiler ou recompiler un APK Android ou une IPA iOS uniquement si Flo le demande explicitement pour la tâche en cours, y compris pour Ski Tycoon (Snowlift Valley). Une demande antérieure ne s’étend pas aux tâches suivantes. Pour une diffusion demandée de Ski Tycoon, suivre la [procédure Guide V7](Integrations/Snowlift/GuideV7/README.md#publier-lapk-android).

## Créer ou reprendre un jeu

Récupérer ce dépôt si nécessaire. Depuis `IDLE_GAME_FACTORY`, lancer `python -B -m usine demarrer -- "<demande d’origine>"`, puis suivre **les onze étapes obligatoires** en tête du [skill de l’usine](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/SKILL.md), dans l’ordre et dans le même chat. Chaque étape a sa commande et sa preuve. La chaîne refuse d’avancer ou de livrer s’il en manque une. Les choix explicites de la personne priment.

Publication ([tycoon-publication](IDLE_GAME_FACTORY/.agents/skills/tycoon-publication/SKILL.md), relecture par `suivi-publication`) et récidives : mêmes règles que dans [CLAUDE.md](CLAUDE.md#à-savoir). Les deux relectures indépendantes requises sont le regard extérieur de l’étape 10 et la capitalisation V3 ; déléguer les autres travaux est facultatif ([plan d’équipe](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/equipe.md)).
