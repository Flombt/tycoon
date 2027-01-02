---
name: idle-game-factory
description: Produire un jeu mobile tycoon ou idle complet à partir d'une simple phrase de la personne, écrite ou dictée (« j'aimerais un tycoon sur un parc aquatique », « fais-moi un idle de ferme », « nouveau jeu comme le ski mais dans l'espace »), reprendre une production interrompue ou faire évoluer un jeu déjà fabriqué. Couvre concept, carte, modèles 3D, économie, personnages, interface, sons, compilation Windows et contrôles.
---

# IDLE GAME FACTORY

**Repository Engine V3 actif par défaut.** `usine nouveau` crée le plan. Consulter `Fabrique/REPOSITORY.md` et les sources de `repository-engine.json` avant chaque phase ; suivre [le moteur de couverture](../tycoon-repository-engine/SKILL.md). `usine ressources <jeu> --lot <fichier.json>` enregistre en une fois les décisions distinctes et leurs preuves. Préparer les lots avec `--gabarit <phase>` et traiter chaque unité des catalogues, dont les chemins requis pour le thème. Un héritage est contrôlé automatiquement ; une ressource obligatoire ne peut pas être écartée. La production bloque aussi en reprise si une preuve est périmée. Lire les priorités V3 à la création, capitaliser les constats via `usine capitaliser <jeu>`, obtenir la revue indépendante avant livraison et intégrer le retour anonyme après succès.

Une phrase suffit. Le but est un jeu Windows jouable et beau. Ne rien faire valider en route : la chaîne contrôle et refuse.

**Priorité par défaut : mode Qualité.** Suivre le [parcours de production et sa direction artistique](references/production-rapide.md) dès la demande. Estimation de 120 à 150 min (2 h à 2 h 30), dont 69 à 90 min pour la modélisation et le paysage à complexité comparable au Karting. Commencer par le budget de 120 min ; investir jusqu'à 150 min là où le résultat visuel le justifie. Le mode Rapide (90 min) et le mode Premium (180 min ou plus) sont réservés aux demandes explicites. Ne pas allonger les contrôles par défaut : 12 min indicatives, preuves critiques, regard extérieur et vérifications ciblées sont identiques dans les trois modes. Les budgets ne sont ni des chronomètres à remplir ni des délais autorisant une livraison incomplète. Faire confiance au socle validé tant que ses entrées restent identiques.

## Les onze étapes obligatoires, dans l’ordre

Toutes les commandes partent de `IDLE_GAME_FACTORY`. `python -B -m usine etat <jeu>` dit à tout moment l’étape en cours et les preuves qui manquent. **`produire` refuse d’avancer sans la preuve de la dernière colonne.** Les mots en `code` de cette colonne sont des cases de `Fabrique/demarche.json`. Ce fichier est créé à l’étape 1 et explique lui-même le format de chaque case. `<jeu>` est le nom du dossier dans `Futurs_jeux`, pour toutes les commandes.

| | Étape | Commande | Preuve exigée |
| --- | --- | --- | --- |
| 1 | **Ouvrir le dossier** | `python -B -m usine demarrer -- "<phrase>"`, puis `nouveau <jeu> "<phrase>"` | dossier créé |
| 2 | **Regarder et choisir** : les trois planches du [niveau attendu](references/niveau-attendu.md), deux autres images, les cinq skills de conception, au moins deux idées d’événement | ouvrir les images, lire les fiches | `references`, `regles`, `evenement`, `rappel` |
| 3 | **Écrire le concept** avec [son contrat](references/concept.md) et les [décisions déjà prises](references/decisions.md), regarder le plan, lire le choix du parking, composer la hiérarchie des quartiers, le relief et la recette de paysage dès maintenant ; cadrer le départ, l'étape intermédiaire et le parc complet, puis jouer un témoin de première minute avant Blender définitif | `previsualiser <jeu>`, `parkings choisir <jeu>`, puis `produire <jeu> --jusque carte` | concept et carte acceptés, `parking` |
| 4 | **Modeler** : décrire chaque bâtiment, faire deux à quatre [modèles propres au jeu](references/modeles.md), puis enrichir chaque bâtiment, office et décor commun par couches : silhouette, structure, détail métier, matières, finitions et animation. Développer les cinq niveaux, corriger par lots et comparer aux références à la caméra de jeu avant la revue | `produire <jeu> --jusque modeles` | `batiments`, cinq niveaux par bâtiment |
| 5 | **Juger chaque modèle** avec la [revue 3D](../../../validation/qa3d/README.md). Regrouper les corrections d'abord ; ouvrir les planches seulement pour les preuves nouvelles ou périmées, sept vues par niveau | `python -B -m usine.qa3d declarer <jeu> tous`, puis avec `analyser`, `planches`, et `conclure` une fois chaque `vision.json` rempli | verdict VALIDÉ, sept vues lues par niveau |
| 6 | **Compiler** et mesurer l’économie, la circulation et le paysage | `produire <jeu> --jusque paysage` | bancs sans défaut (sondes courtes puis validation économique complète ; circulation ciblée), scénario `commun.json` joué |
| 7 | **Régler le paysage** : regarder `Fabrique/paysage/` au zoom large, corriger `Assets/Jeu/Donnees/Paysage.json` avec le [kit](../../../../KIT_PAYSAGE/README.md), relancer. Un premier refus « recette de départ » est normal : elle doit être réglée pour ce lieu | la même qu’à l’étape 6 | recette propre au jeu, quartiers différenciés, 13 vues, `paysage` |
| 8 | **Jouer la revue** et regarder ses captures | `produire <jeu> --jusque revue`, puis `comparer <jeu>` ; ajouter `--jouer` seulement si la preuve du premier achat est absente ou périmée | revue sans défaut |
| 9 | **Suivre des yeux** une visite, une voiture, la navette, l’événement et une attraction : ouvrir les trois planches de `Fabrique/essai` et les vues `1-visite-*` et `6-cycle-*` de la revue | `essayer <jeu> --suivre` | 36 images de la version actuelle, `suivi`, `limites` |
| 10 | **Faire juger** par un agent qui n’a pas construit le jeu : profil `regard-exterieur` | `regard <jeu>`, donner `Fabrique/regard/consigne.txt` à l’agent, enregistrer sa réponse telle quelle, puis `regard <jeu> --verdict` | `Fabrique/regard/verdict.json`, une phrase par capture, sept points conformes |
| 11 | **Livrer** : la chaîne relit toutes les preuves | `produire <jeu>` | `Jouer.cmd` |

- **Chargement.** Après l’assemblage de la scène, appliquer la [recette de chargement](../../../validation/premiere-partie/CHARGEMENT.md) avant la revue. Prendre l’illustration dans le jeu et regarder sa transition vers la carte dans le lecteur.
- **Refus.** Corriger la cause, relancer la même commande : seules les étapes touchées sont refaites. Voir [corriger](references/corriger.md). Jamais de limite relâchée, de preuve inventée ni de phrase écrite sans avoir ouvert l’image.
- **Aucun agent disponible pour l’étape 10.** Le jeu n’est pas livrable. Demander à la personne d’ouvrir une nouvelle conversation et d’y coller `Fabrique/regard/consigne.txt`, puis de rapporter ici la réponse complète. Le pilote l’enregistre telle quelle dans `Fabrique/regard/verdict.json`.
- **Ce qu’une correction oblige à refaire.** Une modification commerciale ne refait ni carte, ni modèles, ni sons inchangés. La carte et les formes modifiées périment seulement les preuves dont les entrées ont changé ; les dossiers 3D valides des bâtiments éloignés restent acquis. L'économie utilise les places et trajets issus des modèles ; une retouche de surface seule ne déclenche pas une simulation complète. Utiliser `etat` pour voir exactement les résultats à refaire. Après un changement de circulation/visiteurs du framework, le banc rejoue automatiquement les 30 cas si le moteur a changé ; s'assurer que la preuve est complète. Utiliser `circulation-complete <jeu>` pour un risque ciblé ou une couverture approfondie manquante, sans dupliquer une preuve valide. Une phrase de `demarche.json` : rien. Finir donc toutes les corrections visibles avant l’étape 9.
- **Témoin court avant les modèles.** `premiere-minute <jeu> --mecanique parc`, après la carte, montre le premier achat avant de modeler. Une fois valide, conserver sa preuve tant que les entrées sont identiques.
- **Reprise.** Commencer par `etat`. Pour un jeu déjà livré, lire [après la livraison](references/apres-livraison.md).
- **Ordre de priorité.** La demande du jour, cette page, les [décisions](references/decisions.md), puis les autres fiches.

Premier PC : `python -m usine poste` dit quoi installer. Qui fait quoi dans le code : [squelette](references/squelette.md).

## Skills de conception, à lire à l’étape 2

[tycoon-initiative](../tycoon-initiative/SKILL.md) · [tycoon-premiere-minute](../tycoon-premiere-minute/SKILL.md) · [tycoon-accueil](../tycoon-accueil/SKILL.md) · [tycoon-exploration](../tycoon-exploration/SKILL.md) · [tycoon-cycles](../tycoon-cycles/SKILL.md)

Boutique, retours, publicités et interface sont déjà dans le jeu fabriqué. Lire leur skill seulement pour modifier un écran.

## Les autres fiches, seulement dans la situation indiquée

| Quand | Skill |
| --- | --- |
| Joyaux, échanges, achats réels et essais | [tycoon-boutique](../tycoon-boutique/SKILL.md) |
| Absences, gains gratuits et options ×2 ou ×3 | [tycoon-retour](../tycoon-retour/SKILL.md) |
| Choix du rappel Android à l’étape 2 | [tycoon-notifications](../tycoon-notifications/SKILL.md) |
| Personnage articulé, pièce technique, texture ou cycle propre au jeu | [tycoon-outils-externes](../tycoon-outils-externes/SKILL.md) |
| Demande de montage de rushes ou de bande-annonce | [tycoon-montage](../tycoon-montage/SKILL.md) |
| Vidéos facultatives, car spécial et consentement | [tycoon-publicites](../tycoon-publicites/SKILL.md) |
| Choix de l’événement à l’étape 2 | [tycoon-evenements](../tycoon-evenements/SKILL.md) |
| Demande dictée, ambiguë ou mêlant plusieurs idées | [intent-engine](../../../../.claude/skills/intent-engine/SKILL.md) |
| Toute modification d'écran, de fiche, de bouton ou de réglage | [tycoon-interface](../../../../.claude/skills/tycoon-interface/SKILL.md) |
| Sol, chemins, forêt, emplacements, ouverture d'une zone | [terrain.md](references/terrain.md) |
| Demande sans thème précis | [idees.md](references/idees.md) |
| Choisir les tests critiques, ouvrir un jeu ou régler le volume | [essais.md](references/essais.md) |
| Changer un jeu déjà livré | [apres-livraison.md](references/apres-livraison.md) |
| Version téléphone demandée | [telephone.md](references/telephone.md) |
| Parking, voitures, navette, passage piéton | [tycoon-parking](../tycoon-parking/SKILL.md), [les 27 plans](references/parking.md) |
| Trajets des personnages, collisions, modèles qui se traversent | [deplacements.md](references/deplacements.md) |
| Trains, trams et navettes qui partagent un passage | [Répertoire et trajets des réseaux de transport](../../../validation/premiere-partie/RESEAUX-DE-TRANSPORT.md) |
| Bassins, rives, accès à l’eau, bateaux | [Contrôles de l’eau et de la navigation](../../../validation/maritime/README.md) |
| Avant d'écrire ou de modifier une mécanique, et dès qu'un visiteur se bloque | [lecons.md](references/lecons.md), puis les [52 fiches de bugs du ski](../../../../BUGS-ET-CORRECTIONS/README.md) |
| Files, guichet, voitures, refus, équipe, livraison | [mobile-tycoon](../../../../MOBILE_TYCOON_FRAMEWORK/.agents/skills/mobile-tycoon/SKILL.md) et sa [production](../../../../MOBILE_TYCOON_FRAMEWORK/.agents/skills/mobile-tycoon/references/production.md) |
| Modèle 3D qui n'existe pas dans l'atelier | [modeles.md](references/modeles.md) |
| Direction artistique 2,5D, cadrage, petits personnages | [direction-visuelle](../../../../.claude/skills/direction-visuelle/SKILL.md) |
| Identité, icône de lancement et pictogrammes | [Standard graphique](references/standard-graphique.md), à appliquer dès le concept ou la refonte |
| Simulation Unity inhabituelle | [simulation-unity](../../../../.claude/skills/simulation-unity/SKILL.md) |
| Bug ou manipulation répétée utile aux prochains jeux | [tycoon-capitalisation](../tycoon-capitalisation/SKILL.md) |
| Écran à dessiner ou à comparer | [captures et contre-exemples de Snowlift](references/snowlift.md) |
| Travail à plusieurs agents | [plan d’équipe](references/equipe.md), facultatif sauf l’étape 10 |
| Envoi sur GitHub | [tycoon-publication](../tycoon-publication/SKILL.md) |

`python -m usine skills` signale une fiche nouvelle ou modifiée. Après lecture : `python -m usine skills --lu <nom>`.

## Règles fixes

- Le terrain s'agrandit avec chaque bâtiment. Aucun emplacement annoncé, ni parcelle, ni pancarte « + ». Un seul sol, sans morceaux de chemin superposés, avec des chemins droits et un parvis net devant chaque bâtiment.
- Adapter l’entrée, la route et les dix niveaux du parking au site. Montrer l’arrivée dès le premier écran. Ouvrir les quartiers latéraux avec leurs propres lointains.
- Une partie neuve ouvre au tick zéro avec 100 unités (100 € pour l’euro), parking et parc vides. La première voiture entre en moins de cinq secondes, puis le parking initial de huit places se remplit en environ quatre minutes, sans achat ni départ. Circulation à droite selon le sens de marche. Hors ligne dès le premier lancement, sauvegarde automatique au plus toutes les 5 s et après décisions/suspension, sans bouton manuel. Une seule offre facultative compacte à droite, avec illustration IA thématique et gain dans l’unique CTA ; fermer par croix discrète ou hors carte, 5 min de visibilité et 5 min de repos global. Car vidéo : 30 visiteurs, arrêt acheté et ouvert obligatoire avant l’offre et le crédit ; aucun bouton de 200 visiteurs. Capacité « Place » et chiffre seul ; pas de sous-titre de modèle/niveau, « Améliorer » sans +1, prix conservé et aucun montant manquant. Lire les skills accueil, retour, interface, événements et publicités dès le concept ; tester ces règles avant livraison. Aucune activité simulée avant la première image. Après chaque correction validée, la fenêtre de recette s'ouvre sur une nouvelle partie isolée, avec sauvegarde normale pour cette version ; ne jamais réinitialiser automatiquement les sauvegardes des joueurs lors d'une mise à jour de production. Voir l’[ouverture](../tycoon-accueil/SKILL.md#ouverture-dune-partie-neuve).
- Aucun public ni personnage de décor figé, dans aucun jeu.
- Personne ne traverse le décor, aucun modèle ne rentre dans un autre. Un contact trouvé se corrige à la source, jamais en relâchant le contrôle.
- Chaque jeu garde dans ses réglages « Tout au maximum » : la personne y regarde le jeu terminé, sans toucher à sa partie.
- Ne jamais afficher la différence entre un prix et le solde (« −123 », « Il manque… ») : bouton gris et prix seul.
- Un jeu vit dans `Futurs_jeux/<identifiant>`. Ne jamais modifier un autre jeu ni ses sauvegardes.
- `Site.json`, `Vue.json`, la scène et les maillages sont générés. Corriger la source, jamais le résultat.
- Une correction utile à tous les jeux va dans l'usine ou le framework, avec un contrôle qui l'empêche de revenir et une ligne dans [defauts.json](../../../defauts.json). Une particularité reste dans le jeu.
- Un essai lancé par un agent joue à faible volume et sur une partie à part : `python -m usine essayer <jeu>`, jamais `Jouer.cmd`. Ne pas créer un jeu de plus pour vérifier une correction.
- Windows portrait 486 × 864. Compiler un APK ou une IPA uniquement sur demande explicite pour la tâche en cours. Un essai sur appareil exige une demande explicite.
- Ne déclarer vérifié que ce que `etat` montre comme fait. Citer une référence du dépôt seulement après l’avoir ouverte. Le reste se dit « non vérifié ».
- Aucune ressource extérieure par défaut. Sons et modèles sont calculés ici.
- La fabrique, ses règles et ses contrôles vont sur `main` dès qu’ils sont validés. Un jeu fini ne va jamais sur `main` : sa propre branche, si la personne le demande, sans `Builds/Revue`.
- Ni vidéo ni rapport : les captures de la revue suffisent. `usine audit` est facultatif.
