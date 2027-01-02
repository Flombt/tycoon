# Journal des décisions de production

[Retour au bilan](README.md) · [Constats détaillés](AUDIT.md) · [Épreuves et résultats](PREUVES.md)

## 1. Établir ce qui existe

L’inventaire initial du dépôt à [fdbacaa](https://github.com/Flombt/tycoon/tree/fdbacaab8fdbccb3f485084d4f1f2ced41218232) portait sur 741 chemins. La copie de travail historique recensait 159 sources de production, la base du dépôt 182. Les étapes suivantes ont distingué les ressources du jeu de ski, le paquet Unity partagé, les scripts Python, les modèles, les exemples, les rôles et les vérifications. Le pointage automatique porte sur l’ensemble de l’arborescence. La lecture technique et visuelle approfondie concerne les composants utilisés et les zones à risque.

Le cycle de production en neuf étapes existait. Le projet a réutilisé la simulation à pas fixe, la progression par niveaux, les personnages, les commandes en portrait, les portefeuilles, les réglages, les sauvegardes, les scénarios commerciaux d’essai, la fabrication Blender et les revues. Le [retour d’expérience du framework](../../../MOBILE_TYCOON_FRAMEWORK/RETOUR-EXPERIENCE.md) et les [contrôles Snowlift](../../../IDLE_GAME_FACTORY/validation/snowlift/README.md) ont servi de point de départ. Le périmètre des tests est celui du nouveau parc. Les capacités et les chemins du ski ne lui ont pas été imposés.

Les points les moins couverts au départ étaient la cohérence entre prévisualisation et démarrage réel, la reprise après interruption, les défaillances qui laissent un fichier plausible, la comparaison de plusieurs solutions économiques et le coût de production des preuves. Il manquait également un moyen de conserver ensemble les causes, les décisions et les limites de chaque contrôle.

## 2. Choisir un témoin qui expose les limites

Le verger, les montgolfières et les ruches ont été choisis pour tester simultanément une pièce verticale, un plateau en rotation, les files et des stands de petite taille. Ce choix artistique reste propre à l’exemple. La couleur, les formes de toit, l’emplacement des accessoires et l’ambiance du paysage restent modifiables sans modifier les règles du moteur.

Le principe de comparer le guichet et l’envol au même prix a demandé une décision de conception. Le champ facultatif `premier_choix` permet au concepteur de choisir deux dépenses que le banc confronte à une troisième situation sans investissement. Le prix est défini en nombre de billets. Le banc refuse les choix incompatibles. Les jeux qui ne déclarent pas ce champ gardent leur économie.

## 3. Faire échouer les vérifications trop indulgentes

| Constat | Pourquoi le premier contrôle ne suffisait pas | Décision prise |
| --- | --- | --- |
| 07, 11 et 105 | Un fichier portant la bonne date pouvait contenir une autre géométrie. | Vérifier le contenu, localiser le groupe touché et reconstruire ce groupe. |
| 16, 19, 28 et 34 | Lancer la totalité des rendus après chaque modification rendait les diagnostics lents. Un pivot déplacé pouvait laisser la silhouette intacte. | Mesurer sur une copie avant la revue. Conserver un essai à pivot volontairement décalé. |
| 25, 26, 78, 119 et 128 | Le nombre de tickets, de sièges ou de sorties ne décrit pas l’état réel d’une file. | Vérifier le départ, les places disponibles, les trajectoires et les identifiants revenus au quai après reprise. |
| 61 et 95 | Le contrôle d’import pouvait continuer en présence d’erreurs. Une voiture appuyée en son centre pouvait avoir une roue dans le vide. | Examiner le journal du moteur et sonder quatre roues dans leur orientation réelle. |
| 97, 106 et 117 | Le dessin du réseau masquait le choix réel des chemins et des rochers créés après import. | Distinguer plan, ouverture et engagements. Contrôler aussi les pièces basses du décor produit par le lecteur. |
| 101, 110 et 127 | Une fenêtre masquée interrompait les tests et une archive d’images ou un marqueur de succès pouvaient donner une fausse assurance. | Rendre hors écran lorsque le paquet le permet. Contrôler les copies de captures et le noyau de mesures avant livraison. |
| 121, 122 et 126 | Une référence de registre pouvait viser le mauvais fichier, un ancien paquet perdait ses commandes et un rapport devait être nettoyé à la main. | Contrôler un repère de code, isoler le mode économique ancien et préparer une édition du rapport sans le journal. |

Un dernier contrôle a exposé deux faiblesses des preuves elles-mêmes. Le banc de stationnement employait les bonnes cotes, mais aucune comparaison ne l’obligeait à suivre le générateur. Le contrôle des captures cherchait dix-sept images fixes et pouvait accepter une vue de groupe absente ou remplacée. Les constats 129 et 130 complètent deux fiches existantes. Ils ne créent ni nouveau profil ni nouveau guide.

La rédaction a servi de dernier essai de l’outil d’audit. À 130 observations, le lecteur du dépôt devait déjà parcourir plus de mille lignes. Le sommaire Markdown reprend maintenant les identifiants de la page HTML. La vérification des références signalait par erreur un lien valide depuis la racine vers un bilan et laissait passer une source inexistante à l’intérieur de ce bilan. Le dossier des expériences entre dans son périmètre. La copie de test a aussi rencontré la limite des chemins Windows. Elle utilise désormais le même emplacement temporaire à chemin étendu que le contrôle Git. Voir les [constats 131](AUDIT.md#constat-131), [132](AUDIT.md#constat-132), [133](AUDIT.md#constat-133) et [134](AUDIT.md#constat-134).

Un premier passage sur 268 tests, avec et sans dépendances d’image, a signalé un défaut commun dans la copie des documents. Le document d’accueil référençait déjà les bilans, encore absents de l’index des fichiers suivis. Une fois les rapports déclarés, l’essai sur clone a réussi. Le même essai sur ZIP restait en défaut car il utilisait une troisième liste de dossiers. Le choix des répertoires est maintenant commun et les deux scénarios ont été rejoués.

## 4. Conserver les apports du dépôt pendant une reprise

Le premier parcours a été conservé au lieu de recommencer à chaque interruption. Pour les fichiers concurrents, la revue a rapproché la base, la version de travail et les changements entrants. Les preuves dont les entrées avaient changé ont été relancées. Les contrôles et les avis artistiques d’un ancien modèle ne valent pas pour un nouveau modèle.

| Révision ou étape | Ce qui a changé pendant le travail | Ce qui a été fait ici |
| --- | --- | --- |
| `f7326ca` | Douze révisions, 337 chemins touchés et 22 communs. | Conserver la première fabrication et comparer les 12 fichiers initialement en conflit. |
| `4c1342a` puis `6f00dad` | Nouveau parcours d’accueil et nouvelles règles de circulation. | Étudier 31 blocs sur la première passe, puis rapprocher les trois fichiers communs de la seconde passe. |
| `b59fd03` | Les rappels et le registre de prévention évoluent simultanément. | Réunir les consignes et les preuves, sans déclencher de construction mobile. |
| `8fe49d3` | Le Val des Fossiles apporte des règles de progression, de circulation et des outils de validation. Douze révisions, 64 chemins, dont 35 communs. | Réconcilier les tests et relancer ce parc comme cinquième témoin. |
| `dd208e3` | Le suivi des fichiers Java arrive au moment où les recettes JSON intègrent l’inventaire. | Garder les deux extensions et leurs contrôles de responsabilité. |
| `d4f514e` | Le dépôt refuse les chemins personnels dans les modèles. | Conserver cette protection. Corriger la longueur des chemins temporaires Windows et utiliser cette révision pour tester les anciens moteurs. |
| `4fe7dc4` | L’équipe Snowlift ajoute quatre défauts sur les rappels. | Conserver ces fiches séparément des apports du verger. L’essai Android cité par cette révision relève du travail de cette équipe. |
| `85c9e32` | Une autre variante des rappels apparaît pour le téléphone. | Conserver les sources et leur attribution dans l’inventaire. Aucun APK produit pour le verger. |

L’inventaire de `85c9e32` porte sur 1 112 chemins. La [fusion contrôlée](https://github.com/Flombt/tycoon/commit/e83dd2be13a37dc816fb717f1e13c033efa547c1) conserve les deux apports aux rappels et porte l’inventaire à 1 136 chemins. Les cinq fiches de livraison concernent 114 fichiers distincts. Deux sources ont été modifiées dans deux lots. La commande d’équipe attribue alors 280 sources à des responsables, avec 34 spécialités disponibles.

Le registre de prévention avait 75 entrées à la première révision examinée. Les apports de la branche partagée l’ont porté à 133 dans `85c9e32`. Les travaux de cette expérience ont ajouté 76 fiches et précisé six règles antérieures. Le total est de 209. Les mêmes symptômes mis à jour n’ont pas été recomptés.

### Attribution des corrections

Les décisions suivantes sont venues de la branche partagée pendant la mission. Les contrôles ont été étendus ici.

- La séparation du sol et de la silhouette animée vient de `2c4842e`. La mesure additionne désormais les pièces mobiles au budget et vérifie leur origine.
- La sélection des places embarquées vient de `88a8b47`. Le nouveau banc compare la taille de file et les sièges disponibles sur tous les paliers. Le lecteur joue aussi un cas de file courte.
- Les limites de douze minutes sans mouvement et d’une heure pour le car proviennent de `e86d01e`. Le travail sur le verger protège le programme des groupes pendant les pauses et contrôle le dernier retour après deux rechargements.
- La priorité des voitures, les réservations et les quatre tirages de l’essai sur parking existaient. Le réglage fait passer le délai de priorité de quinze à douze secondes et ventile les deux files par tirage et par niveau.
- Les profils de jeu et le principe du paquet figé préexistaient. Les nouveaux contrôles portent sur l’état commun de départ, la concordance des ventes, le cache du moteur et le périmètre des anciens exécutables.

## 5. Organiser la revue indépendante

Les lots ont été réservés avant les écritures parallèles. Le pilote a centralisé les essais lourds. Les responsables du terrain, des modèles, du déplacement, des cycles, de l’interface et de l’économie ont travaillé sur leurs propres sources. Les lecteurs indépendants ont comparé les images et les preuves aux résultats annoncés. Les contrôleurs du dépôt ont relu les périmètres, les conflits et les fiches de publication.

Cette séparation a changé le résultat. Un lecteur a retrouvé un rocher sur le chemin malgré une revue réussie. Un autre a retrouvé six fiches qui pointaient vers un fichier existant, mais inadéquat. Un troisième a retiré des mesures de performance une par une. La relecture de l’index a enfin mis en évidence une divergence de règle sur les files courtes. Ces cas ont conduit à de nouveaux témoins ou à une correction des contrôles existants.

Le nombre de profils décrit par l’usine est calculé par `python -B -m usine equipe`. Il correspond aux responsabilités disponibles. Le nombre de personnes ou de processus ayant travaillé simultanément ne se déduit pas de cette liste.

## 6. Ce que l’on peut désormais automatiser

Le répertoire des [compétences](../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/SKILL.md) et les procédures existantes ont été enrichis. Les changements portent sur l’accueil, la première minute, les cycles, le stationnement, l’exploration, les événements, la boutique et la capitalisation, en complément du guide de fabrication. Les tests exécutables restent auprès du code qu’ils protègent.

| Situation | Travail disponible sur le prochain jeu | Décision conservée |
| --- | --- | --- |
| Un thème vient d’être proposé | Retrouver un exemple, préparer le plan et rejouer le premier achat avant la fabrication complète des objets. | Choisir le geste central et la silhouette qui doit donner envie de l’essayer. |
| Une recette est réutilisable | Instancier séparément le concept, sa composition et les dépendances locales statiques de ses modèles. | Revoir la pertinence des noms et des motifs dans le nouveau thème. |
| Une modification change un seul modèle | Relancer les exports touchés, mesurer avant de refaire les rendus et comparer deux jeux de FBX. | Admettre les réserves visuelles ou reprendre la forme. |
| Un arrêt conserve des fichiers | Retrouver les tentatives, vérifier l’empreinte des entrées et sorties, relire la référence modifiée et reprendre les étapes touchées. | Interpréter une divergence volontaire de la copie locale. |
| Un défaut réapparaît | Relier la preuve au fichier et au responsable, rejouer le témoin et son voisin, compléter le bilan. | Décider si la prévention relève d’une règle, d’un test, du moteur ou de la direction artistique. |
| Le projet se termine | Générer les rapports hors ligne et préparer une édition sans journal avec renvois vers les sources du kit. | Relire les données libres, l’attribution des changements et les limites des preuves. |

### Temps constatés et limites

Le journal local de la copie qui a produit la livraison compte **71 départs d’étape**, 70 aboutissements et un échec enregistré. Les dossiers de travail plus anciens, les essais directs, les reprises avant écriture du journal et le temps de relecture humaine sortent de ce décompte. Les négliger conduirait à sous-estimer le coût de production.

| Étape | Départs | Durée cumulée |
| --- | ---: | ---: |
| Concept | 7 | moins de 0,1 s |
| Carte | 8 | 30,1 s |
| Sons | 6 | 5,2 s |
| Modèles | 9 | 259,9 s |
| Économie | 11 | 113,3 s |
| Épreuves | 11 | 116,7 s |
| Compilation | 6 | 186,2 s |
| Revue | 7 | 1 687,3 s |
| Livraison | 6 | 78,3 s |

Lors de la dernière reprise, la revue a duré 195,3 secondes, puis la livraison 8,6 secondes. La durée cumulée de toutes les étapes est de 2 477 secondes. Certaines tournent en parallèle. Le premier passage de revue interrompu et les passages complets suivants ont des périmètres différents. Ces mesures permettent de cibler les reprises coûteuses. Pour estimer un gain net sur plusieurs jeux, il faudrait mesurer aussi le travail humain à périmètre égal.

## 7. Travail restant, par ordre d’utilité

1. **Mesurer sur appareil.** Les données Windows ne mesurent pas la chauffe, le tactile, la consommation ni les pertes d’images sur un téléphone. Le paysage dépasse un million de triangles dans la vue large du scénario dédié.
2. **Tester l’intérêt d’une promenade.** Le plan du verger propose quatre boucles, sans boucle ouverte sur le réseau utile. Introduire une destination facultative seulement si le thème s’y prête. Comparer les visites, les files et les derniers retours à budget constant avant d’en faire une règle.
3. **Renforcer la lisibilité à petite taille.** Aux premiers niveaux, la gaufre perd son quadrillage et la pomme peut se lire comme un fruit plutôt qu’un jus. Examiner deux variations avec les mêmes vues de jeu. Le nombre de sommets ou l’absence de collision ne tranche pas ce point.
4. **Étendre la reproductibilité.** Les dépendances Python dynamiques, les documents cités indirectement, les recadrages d’images et la correspondance entre un texte libre et sa fonction demandent encore une vérification humaine.
5. **Comparer des campagnes appariées.** Partir du même brief et du même périmètre sur deux versions du dépôt. Chronométrer séparément les reprises, le travail humain et les tests. La grille fournie ici ne permet pas de déduire un gain de temps moyen.
