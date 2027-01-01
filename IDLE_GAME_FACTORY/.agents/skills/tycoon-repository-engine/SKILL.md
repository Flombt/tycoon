---
name: tycoon-repository-engine
description: Exploiter les ressources pertinentes du dépôt à chaque nouveau tycoon ; détecter les omissions, choisir les outils, consigner leur application, et bloquer la production si une ressource obligatoire est ignorée.
---

# Repository Engine

Actif pour chaque production neuve, Claude comme Codex. Après `usine nouveau`,
ouvrir `Fabrique/REPOSITORY.md` et les sources indiquées dans
`Fabrique/repository-engine.json`. Le catalogue est construit depuis le dépôt
courant, par familles de ressources : skills (miroirs regroupés), fiches,
références, agents, kits, exemples, atelier, mécaniques, framework et contrôles.
Il n'indexe pas les sauvegardes, caches ou dossiers de jeux privés.

## Parcours

Pour éviter une commande par fiche, préparer une liste JSON d'objets `id`, `decision`, `note`, `preuve` (facultative pour une exclusion) par phase, puis lancer `usine ressources <jeu> --lot <fichier.json>`. Un concept modifié exige une relecture des décisions ; relancer uniquement le lot concerné après avoir vérifié que les preuves et choix restent valables.

1. Avant le concept, examiner les ressources de la phase `concept` ; sélectionner
   dans les catalogues les profils, exemples, outils et références utiles. Noter
   les décisions spécifiques au projet dans son concept et ses preuves.
2. À chaque phase, consulter seulement les familles et fiches demandées. Choisir
   les modèles et modules existants en connaissance de cause ; ne pas refaire un
   système commun déjà validé uniquement pour déclarer du travail.
   Pour les familles (kits, agents, exemples, atelier, contrôles et références),
   renseigner les chemins exacts retenus dans `retenus` dans le lot JSON,
   ou répéter `--retenir chemin/du/depot` en commande individuelle. La note
   explique les choix et les ressources voisines écartées. Un chemin inventé
   ou une sélection vide est refusé pour une famille appliquée.
3. Enregistrer une application avec une preuve réelle dans le dossier du jeu :

   ```powershell
   python -B -m usine ressources <jeu> --traiter skill-tycoon-parking --decision applique --preuve Fabrique/parking.json --note "Le plan choisi suit le relief, avec rangées continues et sortie dégagée."
   ```

   La note décrit ce qui a changé ou a été retenu. Une simple affirmation « lu »
   ne suffit pas. Pour une famille, indiquer les éléments examinés, ceux retenus
   et pourquoi les autres ne sont pas nécessaires. Une preuve peut servir à
   plusieurs ressources si chaque constat est distinct et pertinent.
4. Une ressource conditionnelle peut être écartée, jamais une obligatoire :

   ```powershell
   python -B -m usine ressources <jeu> --traiter kit-restauration --decision hors-perimetre --note "Le concept ne comporte aucun restaurant ni comptoir nécessitant ces modules."
   ```

   L'exclusion est réexaminée si le concept change. En cas de doute, consulter
   la ressource et l'appliquer si pertinente. Les mots-clés ne décident pas seuls.
5. Les ressources héritées du cadre commun sont attestées par les étapes
   effectives déjà contrôlées : jamais par une déclaration de lecture. En cas
   de modification du commerce ou de l'interface, consulter les guides concernés
   et vérifier le changement par les tests correspondants.
6. La livraison relit toutes les ressources, preuves et versions, même après
   reprise. Corriger la cause d'une preuve périmée ou manquante, ne pas inventer
   de fichier et ne pas modifier la liste pour obtenir un succès.

La commande `usine ressources <jeu>` présente le bilan courant. Le fichier
Markdown sépare les applications, exclusions et héritages. Il ne prétend pas
prouver la lecture attentive, la pertinence d'une note ou la beauté du résultat :
le regard extérieur et les contrôles du jeu restent obligatoires.

Un jeu historique à paquet figé conserve ses preuves d'origine. Une production
neuve ne doit jamais utiliser ce statut pour éluder le moteur.
