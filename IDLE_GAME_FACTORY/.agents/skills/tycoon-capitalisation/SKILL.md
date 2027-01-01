---
name: tycoon-capitalisation
description: À chaque bug de tycoon découvert ou idée réutilisable, transformer la leçon en comportement par défaut, skill opérationnel et contrôle court. Attribuer les problèmes importants à un agent spécialisé.
---

# Éviter la répétition d’un défaut

## Dès la découverte

1. Reproduire sur copie. Noter le contexte, le résultat observé et celui attendu. Distinguer une hypothèse, un défaut confirmé et une amélioration. Une idée utile ne devient pas un faux rapport de bug.
2. Chercher par symptôme et cause dans [le registre](../../../defauts.json), les skills et le [plan d’équipe](../idle-game-factory/references/equipe.md). Enrichir le cas et le spécialiste existants si le même mécanisme est déjà couvert.
3. Corriger la cause dans le jeu. Quand elle est partagée, corriger aussi le générateur, le paquet ou le gabarit commun et préserver les autres univers. Définir les conditions d’application et le comportement de repli.

## Journal de fabrication

Conserver le détail du cas dans `Fabrique/audit.json`. La commande `python -B -m usine audit "<jeu>"` crée la trame des anciens projets, valide les observations et produit `Fabrique/AUDIT.md` et le rapport interactif autonome `Fabrique/AUDIT.html`. Le journal regroupe les tentatives par étape et les constats par domaine. Indiquer dans la preuve l’essai qui relie le symptôme à la correction. Compléter à chaque jalon, y compris si une opération fonctionne mais demande des reprises manuelles.

Pour chaque observation, renseigner un `id` unique, le `domaine` du tableau, le `statut` (`ouvert`, `à vérifier`, `vérifié`) et les champs `contexte`, `cause`, `impact`, `depannage`, `correction`, `futurs` et `preuve`. Donner à chaque domaine une couverture avant et après ainsi que ses limites. Justifier tout passage à « complet » par un test rejouable sur le périmètre annoncé. Laisser « non évalué » si la preuve manque.

Dans `couverture`, le tableau facultatif `operations` permet de distinguer les progrès partiels au sein d’un domaine. Pour chaque entrée, donner un `nom` distinct, `avant`, `apres` et `preuve` sur le même périmètre. Une vérification de dix niveaux dans Unity sur ordinateur laisse le test sur téléphone à part. Les comptes décrivent uniquement la sélection documentée. Ils ne mesurent ni un pourcentage du jeu fini ni des heures économisées.

Conserver les détails de partie, les chemins locaux et la demande dans le projet privé. Dans le registre partagé, ne conserver que la cause réutilisable et le contrôle court après relecture.

À la reprise, exécuter `python -B -m usine skills`. Examiner les références signalées, y compris si le guide principal n’a pas changé. Le suivi couvre les liens Markdown relatifs directs vers des fichiers locaux dans le dépôt ou le dossier du guide externe. Il exclut les liens distants et ne parcourt pas les renvois en cascade. Enregistrer seulement les lectures effectuées. Conserver la révision de départ et distinguer les règles déjà fournies par les autres projets des contrôles ajoutés ici.

### Préparer une synthèse à partager

Chaque exécution de `usine audit` produit aussi `Fabrique/AUDIT-chiffres.md`. Utiliser cette édition lorsqu’on veut comparer la couverture sans relire les notes. Le tableau n’utilise que les domaines connus du kit et des comptages. Les titres, chemins, identifiants, notes, justificatifs et incidents en sont absents. Une série sans opération renseignée compte zéro opération. Le tableau ne lui attribue aucun taux.

Chaque observation peut indiquer dans `sources` la liste des fichiers du kit concernés, avec leur chemin depuis la racine du dépôt. La fiche de prévention se concentre sur le correctif commun. L’audit peut également citer un témoin, un outil de mesure ou la recette d’exemple qui expose le problème.

Pour citer aussi la méthode, `sources` accepte le guide `IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/SKILL.md`, les guides du kit et les fiches de son dossier `references` auxquels il renvoie directement. Recopier le chemin exact depuis la racine du dépôt. Les dossiers personnels, les notes non liées et les renvois en cascade restent exclus. Une référence ne vaut pas preuve de lecture ni d’exécution.

Avec `python -B -m usine audit "<jeu>" --partage`, relire `Fabrique/AUDIT-partage.md`. Cette édition exclut les tentatives de production et le journal brut. Elle refuse une source absente, extérieure au kit ou propre à un projet privé, ainsi que les chemins de profil Windows détectés par le garde Git. Le texte libre et le titre du jeu nécessitent une relecture humaine. Après cette relecture, copier la synthèse retenue dans `docs/experiences/<jeu>/AUDIT.md` où ses liens relatifs prennent effet. Vérifier les liens sur la révision destinée au dépôt. L’outil ne publie aucun fichier.

Le brouillon détaillé signale la rubrique qui contient une adresse de contact, un chemin local reconnaissable ou un lien libre. Conserver les liens au code dans `sources`. En cas de refus, la dernière édition reste intacte et date de la précédente exécution réussie. Corriger la rubrique et relancer la commande avant tout partage. Les noms de personnes, données commerciales et autres renseignements contextuels nécessitent toujours une relecture du brouillon détaillé.

Le sommaire Markdown regroupe les symptômes par domaine. Pour citer une observation depuis un bilan, reprendre le fragment stable du sommaire. Le contrôle de `usine/references.py` examine les chemins, la casse et les renvois explicites vers les constats dans `docs/experiences`. Si un ancien bilan cite une source déplacée, rétablir un chemin valide ou rattacher la citation à la révision historique concernée. Relire le sens des renvois et les preuves illustrées.

## Boucle Repository Engine V3

Pour chaque nouveau jeu, suivre le [parcours V3](../tycoon-repository-engine/SKILL.md) : le journal et les observations sont collectés automatiquement. Classifier tous les signaux, sceller le témoin commun et sa revue indépendante, puis intégrer le retour anonyme après livraison. Les constats privés restent locaux. Une amélioration n'est réutilisable qu'après correction et vérification de la cause ; ne pas créer un défaut artificiel pour un jeu sans incident commun.

## Choisir une action durable

| Signal | Travail à faire |
| --- | --- |
| Geste répétable, amélioration utile à plusieurs jeux | Créer ou enrichir un skill avec déclencheur, action, exemple et critère de réussite. Automatiser les étapes déterministes dans l’outil concerné. Le référencer dans le parcours utilisé par défaut et vérifier son activation. |
| Plantage, blocage de progression, mauvaise transaction, perte de sauvegarde, collision ou défaut visuel majeur ou récurrent | Attribuer la prévention à un agent spécialisé. Si le risque n’a pas de responsable capable de le contrôler, créer le profil Claude et son miroir Codex, déclarer sa mission, ses limites et sa preuve dans le plan. Faire relire indépendamment le résultat. |
| Les deux | Combiner la procédure avec la vérification indépendante. Un contrôle exécutable doit pouvoir détecter à nouveau le symptôme. |
| Cas isolé ou non reproduit | Consigner le contexte et la prochaine observation utile. Conserver la mention « à vérifier » tant que la preuve manque. |

Pour tester une production fictive, lui donner son propre registre de lots sous le dossier temporaire. Simuler les variables sur une copie de l’environnement et limiter leur portée au processus testé. Rejouer le test avec une réservation active dans le projet réel puis enchaîner les suites concernées dans le même processus.

## Avant d’annoncer la correction

Pour chaque défaut, renseigner dans le registre `vu`, `origine`, `cause`, `prevention`, `controle`, `skill` et `agent`. Utiliser les identifiants réels des profils. Si un fichier unique porte le correctif, ajouter son chemin relatif dans `source` et lui associer son responsable du plan. Ajouter aussi `repere` si plusieurs fichiers présentent des fonctions proches. Choisir un identifiant stable du code, sans numéro de ligne. Le contrôle automatique vérifie l’attribution et la présence du mot entier dans le fichier. Le lecteur indépendant examine la fonction citée et son lien avec le défaut, car une simple mention dans un commentaire peut suffire au contrôle automatique. Pour un fichier réservé au pilote, désigner `coherence-depot` ou `qa-capitalisation` pour la relecture. Le pilote reste seul chargé des écritures. Par exemple, une barre droite au-dessus du manège relève de `tycoon-cycles` et de `qa-cycles`. Son contrôle compare un cadran au guichet et un cadran pendant un tour à la taille du jeu.

Exécuter le plus petit cas qui échouait puis son témoin valide. Pour un rendu, examiner la capture à la caméra du jeu. Faire relire les preuves par `qa-capitalisation` avant livraison. Depuis `IDLE_GAME_FACTORY`, vérifier `python -B -m usine equipe --mission capitalisation`, puis le contrôle ciblé concerné. Le test du registre vérifie les références. Il ne prouve pas le comportement dans le jeu.

Garder le kit réutilisable sans chemins privés, sauvegardes ni ressources propres au jeu. Respecter les autorisations de publication de la tâche en cours.

La commande `python -B -m usine audit "<jeu>" --partage` produit aussi `Fabrique/AUDIT-partage.html`, une version autonome avec recherche et impression, et `Fabrique/AUDIT-grille.json`, une référence sans constats ni journal. Le HTML reprend les constats et les chemins vérifiés. La grille ne retient que les domaines, niveaux, limites, questions et preuves. Relire ces textes avant de les transmettre. Les fichiers `AUDIT.md`, `AUDIT.html`, `audit.json` et le journal complet restent locaux. Un échec de préparation laisse les anciens brouillons en place, il faut obtenir une réussite avant de les republier.

## Préparer une vue à partager

Avant d’intégrer un rendu PNG à un dossier public, utiliser `python -B -m usine.comparaison partager-png "rendu.png" "diffusion/vue.png"` depuis la fabrique. Choisir un répertoire existant et un nom neuf. Les textes, données EXIF et blocs privés sont retirés de la copie. Le lecteur vérifie les pixels avant et après sans réencoder le rendu. Le contrôle accepte aussi les vues carrées et de profil. La preuve du jeu en portrait reste soumise au format vertical.

Relire ce qui apparaît à l’écran et le profil couleur conservé. Une copie sans champs descriptifs ne garantit pas l’absence de données personnelles. Composer aussi le HTML et le PDF depuis ces copies, puis appliquer le [contrôle Git](../../../validation/equipe/GIT.md) à l’ensemble.

## Comparer deux bilans de production

Conserver la grille précédente dans un fichier distinct. Avec `python -B -m usine audit "<jeu>" --reference "<ancien-audit.json>"`, la fabrique lit ce bilan sans le modifier. Pour les relectures régulières, placer la référence dans `Fabrique/audit-reference.json`. La commande ordinaire la détecte automatiquement.

Pour repartir du dernier projet, utiliser comme référence son fichier `AUDIT-grille.json` relu. Conserver cette copie hors des sorties du nouveau projet afin de ne pas l’écraser. Le rapport du nouveau jeu doit montrer ses résultats propres même quand la méthode reste identique.

Si les notes sont absentes ou correspondent exactement à la trame vierge, le premier passage reprend uniquement les noms d’opérations et les niveaux de départ. Chaque opération reste non évaluée jusqu’à la revue. Les notes déjà saisies restent intactes. Revoir les états et les preuves dans `Fabrique/audit.json`. Une évolution demande une nouvelle preuve, à vérifier sur le fond.

`Fabrique/AUDIT-progression.md` donne les trois relevés, les progrès et reculs par domaine et la matrice des transitions sans texte libre. Les opérations sont rapprochées par domaine et par nom, indépendamment de l’ordre, des espaces ou de la casse. Une opération ajoutée, manquante, en double, renommée ou déplacée empêche la comparaison, tout comme une rupture entre les niveaux de référence et de départ. Si le périmètre a réellement changé, établir une nouvelle grille et conserver la précédente séparément.
