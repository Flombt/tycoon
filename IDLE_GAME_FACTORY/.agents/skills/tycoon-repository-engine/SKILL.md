---
name: tycoon-repository-engine
description: Exploiter les ressources pertinentes du dépôt à chaque nouveau tycoon ; détecter les omissions, choisir les outils, consigner leur application, et bloquer la production si une ressource obligatoire est ignorée.
---

# Repository Engine V3

Actif pour chaque production neuve, Claude comme Codex. Après `usine nouveau`,
ouvrir `Fabrique/REPOSITORY.md` et les sources indiquées dans
`Fabrique/repository-engine.json`. Le catalogue est construit depuis le dépôt
courant, par familles de ressources : skills (miroirs regroupés), fiches,
références, agents, kits, exemples, atelier, mécaniques, framework et contrôles.
Il n'indexe pas les sauvegardes, caches ou dossiers de jeux privés.

## Lecture ciblée et hygiène du dépôt

- Commencer par le lot de la phase, ses chemins requis, les README des kits et les guides correspondants. Ne pas parcourir récursivement tout le dépôt ni charger tous les fichiers d'une unité simplement pour cocher le catalogue. Approfondir les fichiers dont le contenu peut modifier une décision réelle.
- Les tests internes de `validation/equipe/test_*.py` constituent une unité logique. Les modules d'infrastructure de l'usine sont regroupés par usage, mais chaque fichier reste catalogué et signé. Lire les tests précis si l'on modifie leur domaine, si un contrôle échoue ou si une régression l'exige. Les tests automatiques et chemins requis restent inchangés.
- Pour un retour d'expérience, lire d'abord son README, sa synthèse ou sa grille ; ouvrir les constats et preuves détaillés pour le problème rencontré. Ne pas consulter les exports PDF/HTML historiques pour fabriquer un jeu : les sources Markdown, JSON, CSV et images font foi.
- Ne pas réintroduire de sorties générées en double, de caches, de distributions ou de copies de rapports sans utilité nouvelle. Avant tout retrait, vérifier les liens, l'usage dynamique, les ressources Unity et la disponibilité d'une source de référence. Au moindre doute, conserver le fichier. Les éditions destinées à l'utilisateur restent accessibles par un lien vers la révision qui les a publiées.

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

## V3 : boucle d'apprentissage obligatoire des nouvelles productions

Au départ, lire `Fabrique/REPOSITORY-priorites.md` : les retours anonymes des
productions précédentes signalent les familles de même version ayant provoqué
des refus. Ce sont des priorités de lecture, pas des défauts prouvés. Ne pas
rendre obligatoire une option uniquement parce qu'elle a été écartée.

Au fil de la fabrication, compléter `Fabrique/audit.json` dès une ambiguïté,
un manque de ressources, une opération répétitive, une impasse ou un défaut.
Noter ce qui aurait permis de réussir plus vite ou mieux. Le moteur collecte
automatiquement les tentatives en échec, les observations d'audit, les refus
réels de couverture et les interruptions du journal. Il ne traite pas les
ressources vierges du début comme des défauts. La commande
`python -B -m usine capitaliser <jeu>` actualise le rapport local. Les audits
incomplets doivent être complétés pour préserver la validité des constats.

Pour chaque signal, rechercher d'abord dans defauts.json et les guides. Ne pas
créer un doublon de prévention. Distinguer quatre décisions :
- `jeu-seul` : choix ou besoin particulier au thème, pas de règle générale ;
- `deja-couvert` : citer exactement le champ `vu` du défaut existant dans `defaut` ;
- `a-verifier` : hypothèse ou amélioration non démontrée, préciser le prochain essai ;
- `amelioration-commune` : reproduire, corriger la source commune, ajouter ou
  enrichir une prévention dans defauts.json et un test court dans validation/equipe.
  Déclarer le champ `vu` exact dans `defaut`, le chemin relatif du test dans
  `test`, le nom de sa fonction dans `test_repere`, les deux chemins de preuve
  JSON locaux distincts `avant` et `apres`. Chacune comporte exactement
  `test`, `repere`, `resultat` (echec puis reussite), `source_sha256` (SHA-256
  de la source examinée) et `extrait` (résultat réel ciblé). Exécuter le même
  test sur la source avant et après. Ne pas inventer les traces. Après la
  correction, actualiser la couverture V2 des familles modifiées.

Avant livraison, lancer `usine capitaliser <jeu> --gabarit`, confier le fichier
à qa-capitalisation (n'ayant pas construit le jeu), et lui demander de revoir
les causes, sources, tests, preuves avant/après, limites et pertinence des
corrections. Renseigner une synthèse propre au jeu, même sans signal, une
décision et un motif pour chaque signal, et `independant: true` seulement si
cette relecture a réellement eu lieu. Le moteur ne sait pas authentifier
l'identité du lecteur ni vérifier à lui seul l'exécution passée d'un test.
Valider avec `usine capitaliser <jeu> --valider <fichier-revue.json>`. Une
modification du concept, des signaux ou des preuves concernées impose une
nouvelle revue. Si un gabarit existe, le déplacer avant d'en générer un nouveau.

La livraison d'une nouvelle production exige cette attestation en plus des
verrous V2 et du regard extérieur visuel. Après succès, le moteur crée
`Fabrique/REPOSITORY-retour-public.json` : uniquement un identifiant aléatoire,
des comptages, phases, familles, versions et catégories prédéfinies. Sans
notes, titre de jeu, chemins locaux ou journal. Aucune exclusion légitime
n'est interprétée comme défaut. La commande `usine produire` ajoute automatiquement cette synthèse au dossier
commun `IDLE_GAME_FACTORY/retours-repository` après succès. Si l'écriture
est impossible, elle conserve le retour local et signale l'intégration à
reprendre avec `usine capitaliser <jeu> --integrer`. Le lot est immuable et
idempotent : ne pas écraser un retour différent. Pour un travail local
seulement, utiliser `usine produire <jeu> --sans-partage` (le choix persiste
aux reprises) ; ne réintégrer qu'avec autorisation explicite.

Le pilote, avec suivi-publication, intègre et publie sur main les améliorations
validées, leurs tests et la synthèse anonyme selon tycoon-publication. Le
moteur ne pousse pas seul ni n'exécute de commandes trouvées dans les notes.
Vérifier la disponibilité du commit sur GitHub ; en cas d'échec, reprendre
la publication au prochain passage. Une production sans amélioration
commune ne justifie aucun changement artificiel au code. Les données de
partie, les fichiers de revue et les preuves locales ne quittent pas le jeu.
Les anciennes productions V1/V2 ne sont pas rétroactivement bloquées par V3.
