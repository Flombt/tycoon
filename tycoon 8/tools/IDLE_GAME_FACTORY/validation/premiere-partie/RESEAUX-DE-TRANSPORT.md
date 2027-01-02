# Répertoire et trajets des réseaux de transport

Retour d’expérience des Lignes d’Aubier, comparées à Ski Tycoon sur une partie neuve. Les principes s’appliquent aussi à un tram, à une navette ou à un funiculaire, avec les contraintes de son réseau.

## Accéder aux destinations

- Installer un point d’information à portée de l’arrivée, par exemple le panneau des départs d’une gare. Il ouvre le même répertoire que le bouton de l’écran.
- Dans le répertoire, montrer les destinations ouvertes avant les chantiers. Relier une destination du répertoire et son repère sur la carte à la même fiche, au même identifiant et au même cadrage. Sur un plan interactif, donner aux points de vraies cibles tactiles. Sur un plan de lecture, garder la liste visible à côté et réserver l’apparence de bouton aux commandes.
- Depuis une fiche, ouvrir la desserte en service et permettre de suivre le véhicule. Montrer sa destination ou son attente à partir de l’état simulé. Au retour, restituer la liste à la même position. Garder le recentrage de la carte accessible séparément.

## Réserver le passage et montrer le mouvement

- Réserver le tronçon, ses jonctions communes et une place réelle à destination avant le départ. Séparer la capacité des files de celle des véhicules. Sur voie unique, départager les demandes simultanées et vérifier que chaque rame finit par circuler.
- Lors d’un doublement, arrêter les nouvelles entrées si le chantier attend. Laisser le dernier véhicule dégager la zone avant d’appliquer la nouvelle géométrie. Deux axes séparés peuvent encore partager un aiguillage. Mesurer son dégagement avec la trajectoire rendue et la rame entière jusqu’à la dernière voiture.
- Au quai, débarquer avant de remplir. Conserver les voyageurs ou le fret excédentaires dans leur file. Comptabiliser une seule recette par livraison avec le tarif convenu au départ.
- Au terminus, dissocier le sens du service de l’orientation du modèle. Pour un véhicule réversible, conserver la position et l’orientation des voitures pendant l’arrêt et repartir dans l’autre sens. Si un retournement est prévu, lui donner une trajectoire et un espace dédiés. Suivre la rame la plus longue et asymétrique de la dernière image à quai aux premières images du départ.

## Deux épreuves courtes

| Épreuve | Déclencheur | Résultat et preuve |
| --- | --- | --- |
| Carte et répertoire | Sur une partie normale neuve en portrait, ouvrir le point d’information, sélectionner une destination ouverte, suivre sa desserte, revenir à la liste et toucher la même destination sur la carte. | Même fiche et même état par les deux accès. Retour à la position précédente et aucun achat déclenché. Observer l’interface et la caméra dans le lecteur. |
| Deux rames opposées et un terminus | Sur une copie déterministe, demander deux départs opposés sur une voie unique. Commander son doublement pendant un passage. Préparer une file qui dépasse la capacité du véhicule et suivre le retour de la rame asymétrique au quai. | Attente au signal, chantier appliqué une fois la zone libre, croisement sur voies distinctes avec jonctions dégagées, puis trajets achevés dans les deux sens. Contrôler les charges, les files et les crédits. À quai, vérifier la continuité de la position de chaque voiture et de son orientation dans une courte séquence à la caméra de jeu. |

Garder dans la preuve de simulation le pas de temps, les identifiants du véhicule, de la voie et du quai, l’état de réservation, la charge et le solde. Garder la séquence visuelle séparément. Le test de circulation peut passer alors qu’un modèle pivote d’un demi-tour sur place au terminus, comme dans la version comparée des Lignes d’Aubier.

[Recette de la première partie](README.md) · [Choix des essais](../../.agents/skills/idle-game-factory/references/essais.md)
