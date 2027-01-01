---
name: tycoon-repository-engine
description: Exploiter les ressources pertinentes du dépôt à chaque nouveau tycoon ; détecter les omissions, choisir les outils, consigner leur application, et bloquer la production si une ressource obligatoire est ignorée.
---

# Repository Engine V2

Actif pour chaque production neuve, Claude comme Codex. Après `usine nouveau`,
ouvrir `Fabrique/REPOSITORY.md` et les sources indiquées dans
`Fabrique/repository-engine.json`. Le catalogue est construit depuis le dépôt
courant, par familles de ressources : skills (miroirs regroupés), fiches,
références, agents, kits, exemples, atelier, mécaniques, framework et contrôles.
Il n'indexe pas les sauvegardes, caches ou dossiers de jeux privés.

## Parcours

Depuis IDLE_GAME_FACTORY, lancer `python -B -m usine ressources <jeu> --gabarit concept` (ou la phase à traiter). Le lot Fabrique/REPOSITORY-lot-<phase>.json contient uniquement les décisions à compléter, les chemins requis et les unités restantes. Il ne valide rien. Déplacer un lot déjà présent avant d'en générer un autre. Compléter le lot puis lancer `python -B -m usine ressources <jeu> --lot <fichier.json>`. Toute modification substantielle du concept ou de la demande exige une relecture des décisions manuelles ; la mise en forme JSON seule ne les périme pas.

1. Avant le concept, examiner les ressources de la phase `concept` ; sélectionner
   dans les catalogues les profils, exemples, outils et références utiles. Noter
   les décisions spécifiques au projet dans son concept et ses preuves.
2. À chaque phase, consulter seulement les familles et fiches demandées. Choisir
   les modèles et modules existants en connaissance de cause ; ne pas refaire un
   système commun déjà validé uniquement pour déclarer du travail.
   Pour les familles (kits, agents, exemples, atelier, contrôles et références),
   renseigner les chemins exacts retenus dans `retenus`. Chaque unité logique
   (profil d'agent, module, dossier, chapitre ou autre groupe affiché) doit
   contenir un chemin retenu ou être explicitement écartée, jamais les deux.
   Respecter tous les chemins `requis`. Exemple de champ pour une famille :

   ```json
   {"retenus": ["IDLE_GAME_FACTORY/usine/carte.py"],
    "ecartes": [{"unites": ["audio"], "raison": "Le projet réutilise la bande sonore déjà validée sans reprise du module audio."}]}
   ```

   Cet extrait est illustratif : utiliser les identifiants et les chemins
   du gabarit réel, sans supposer que la famille ne contient que deux unités.
   Un membre nouveau ou changé oblige à revoir sa famille.
3. Enregistrer une application avec une preuve réelle dans le dossier du jeu :

   ```powershell
   python -B -m usine ressources <jeu> --traiter skill-tycoon-parking --decision applique --preuve Fabrique/parking.json --note "Le plan choisi suit le relief, avec rangées continues et sortie dégagée."
   ```

   La note décrit ce qui a changé ou a été retenu. Une simple affirmation « lu »
   ne suffit pas. Pour une famille, indiquer les éléments examinés, ceux retenus
   et pourquoi les autres ne sont pas nécessaires. Une preuve peut servir à
   plusieurs ressources si chaque constat est distinct et pertinent. Ajouter
   `repere` (pointeur JSON tel que /regles/tycoon-initiative, ou ligne de texte
   exacte). En JSON, seul le champ ciblé est signé ; pour un repère de texte,
   sa présence est vérifiée et le fichier entier est signé.
   Les plans, bilans et lots du Repository Engine ne constituent pas une preuve.
   Après relecture des skills, `usine ressources <jeu> --importer-demarche`
   peut reprendre les notes existantes spécifiques sans écraser un choix.
4. Une ressource conditionnelle peut être écartée, jamais une obligatoire :

   ```powershell
   python -B -m usine ressources <jeu> --traiter kit-restauration --decision hors-perimetre --note "Le concept ne comporte aucun restaurant ni comptoir nécessitant ces modules."
   ```

   L'exclusion est réexaminée si le concept change. En cas de doute, consulter
   la ressource et l'appliquer si pertinente. Les rôles, décors et la demande
   activent des exigences de restauration, eau, réseau, circuit, Android,
   montage ou publication quand ils sont concernés. Les exclusions explicites
   de plateforme ou de montage sont respectées ; un jeu mobile n'implique pas
   automatiquement un APK. Le thème ne remplace jamais le jugement du concepteur.
5. Les ressources héritées du cadre commun sont attestées par les étapes
   effectives déjà contrôlées : jamais par une déclaration de lecture. En cas
   de modification du commerce ou de l'interface, consulter les guides concernés
   et vérifier le changement par les tests correspondants.
6. La livraison relit toutes les ressources, preuves et versions, même après
   reprise. Corriger la cause d'une preuve périmée ou manquante, ne pas inventer
   de fichier et ne pas modifier la liste pour obtenir un succès.

La commande `usine ressources <jeu>` présente le bilan courant. Le fichier
Markdown sépare les applications, exclusions et héritages. Le fichier
`Fabrique/REPOSITORY-bilan.json` contient des mesures sans notes, preuves ni
nom de jeu. `usine comparer-ressources <avant.json> <apres.json>` compare
uniquement les familles de même version, phase, mode et nombre d'unités ;
les ajouts, suppressions et changements sont indiqués séparément. Il ne prétend pas
prouver la lecture attentive, la pertinence d'une note ou la beauté du résultat :
le regard extérieur et les contrôles du jeu restent obligatoires.

Les registres V1 conservent leurs décisions, mais doivent les revoir pour
respecter les nouveaux critères et la partition V2. Un jeu historique à paquet figé conserve ses preuves d'origine. Une production
neuve ne doit jamais utiliser ce statut pour éluder le moteur.
