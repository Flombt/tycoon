# Départs et preuves visuelles · candidats pour le kit

## Délai de départ et fin de travaux

**Origine.** Le cas du [registre des cycles](../../../../IDLE_GAME_FACTORY/defauts.json) vise les groupes partiels. Le moteur de la base commune saute l'attente de deux secondes quand une amélioration finit et que le bâtiment se vide. Cela déclenche le départ de clients déjà assis. La durée du tour lui-même reste inchangée.

**Reproduction.** Configurer une activité collective à dix places au premier niveau, deux personnes en accès et aucune arrivée supplémentaire. Au dernier embarquement, injecter une fin de travaux neuf pas plus tard. Le pas dure 1/30 s. Le départ a eu lieu à 2 630 au lieu de 2 681 pour une dernière installation à 2 621. Le témoin sans travaux donne 2 681 et le plein part à 2 780 dès l'installation finale. La reprise en mémoire ne doit pas changer ces dates.

**Correctif proposé.** Dans `ParkSession.StartCycle`, remplacer le prédicat `!f.draining` par `(!f.draining || IsCyclicRide(i))` dans le contrôle du délai partiel. Les tests de places, d'accès et de groupe complet restent en vigueur. Rejouer le test au milieu du délai, puis le cas de la personne arrivant au dernier pas. La portée est limitée aux activités à cycle. Ne pas étendre aux services individuels ou aux groupes d'un restaurant, dont les règles de fermeture peuvent être différentes. Vérifier la libération du niveau et la durée du chantier sur chaque nouveau thème.

**Responsables.** Skill `tycoon-cycles` et agent `qa-cycles`. Le pilote du jeu applique la substitution dans le paquet local seulement. L'intégration commune reste une décision de consolidation.

## Rejouer le premier achat après la fermeture d'une fiche

Après le retour depuis le point d'information, le lecteur Windows de revue hors écran ne trouvait plus la commande `facilities`. Le même écran fonctionnait au test d'annuaire. Réserver un rafraîchissement du panneau avant le premier achat. L'essai avec 450 ms comme au début de la revue complète a rétabli l'achat au premier essai. Pour généraliser, attendre une commande visible avec une borne de temps explicite. Conserver l'échec si le bouton manque et vérifier le débit réel. Risque de masquer un défaut d'interface par une attente sans borne. Skill de première minute et agent `qa-integration-unity`.

## Observer la caisse et le groupe au même instant que le moteur

Le premier cliché de guichet au maximum n'avait aucun client servi. En figeant les pas automatiques, le témoin a confirmé l'absence de service dans les deux premières minutes observées. Autoriser une recherche bornée à dix minutes simulées en avançant explicitement la foule avec la simulation, attendre une demi-prestation, garder la vue active, puis noter identifiant, début, instant et fin. En cas d'absence, signaler un défaut de couverture. Comparer les cadrans réellement visibles au temps attendu. Deux taux observés sur le jardin, 43/86 au guichet et 408/691 à l'atelier. Le risque serait de prendre une vue figée pour un test de fluidité, ou d'ignorer une longue attente en masquant le temps de recherche. Garder la mesure en mouvement séparée. Skill `tycoon-cycles` et agent `qa-cycles`.
