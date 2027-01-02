---
name: tycoon-exploration
description: Composer une carte de tycoon en quartiers, dévoiler les décors extérieurs à mesure des achats et contrôler le zoom en jeu. À appliquer dès le concept et à toute reprise de carte ou de caméra.
---

# Explorer le parc

## Préparer la carte

1. Relever le premier cadrage et la diversité des directions dans les [repères visuels](../idle-game-factory/references/niveau-attendu.md). Reprendre la liberté de déplacement du ski dans la topographie du nouveau lieu. Conserver les contraintes de la demande et les sauvegardes des jeux existants.
2. Dessiner l’arrivée, les quartiers et leur ouverture. Donner plusieurs destinations latérales, des embranchements et des boucles rejoignant des repères distincts. Un visiteur doit pouvoir choisir entre plusieurs directions depuis un carrefour. Des façades alternées à gauche et à droite d’un couloir unique restent une progression linéaire. Sur une carte à plusieurs quartiers, contrôler les extrêmes en X **et** en profondeur, les trajets aller et retour et les destinations atteintes sans remonter systématiquement le même axe.
3. Garder chaque segment praticable net, les intersections raccordées, les files et les parvis dégagés. Le réseau ouvert aux visiteurs et le sol visible proviennent du même plan. Une branche s’ouvre avec l’achat, sans pancarte, dalle vide ni chemin vers le prochain achat. Ne pas déplacer une construction déjà débloquée lors du chargement. Voir [terrain](../idle-game-factory/references/terrain.md) et [accueil](../tycoon-accueil/SKILL.md).

## Promenade de fin de visite

Quand le lieu mérite une halte, régler `promenade` dans le [concept](../idle-game-factory/references/concept.md). Le plan conserve ses positions et indices. Une fois le quartier entièrement ouvert, des passagers de la navette peuvent faire une dernière halte après un service payant. Le moteur respecte les réservations et attend que les activités prévues soient terminées. Une promenade peut remplacer un arrêt facultatif. L’aller, la pause et la traversée de retour doivent tenir avant l’échéance de la visite. Il exclut les groupes en voiture et en car pour laisser partir leurs compagnons. Il cesse de proposer des détours à la fermeture.

Le détour le plus court doit respecter le supplément prévu par rapport au retour direct, pause de 3 à 7 secondes comprise. La traversée qui quitte la halte doit être distincte des segments d’aller et de retour vers la navette. Si aucune promenade n’aboutit, examiner les haltes latérales, les services payants du quartier et la desserte. Adapter le plan ou le budget sans relâcher les seuils de circulation. Omettre l’option pour un lieu sans promenade.

Dans `epreuves.json`, distinguer les allées du plan, celles ouvertes au sol, les itinéraires engagés et les traversées terminées. Une boucle peut réunir les passages de plusieurs personnes. Seul `promenades_terminees` compte les visiteurs suivis du service à la navette via une halte et son carrefour de retour. `promenades_en_cours` reste séparé à la fin de la mesure. Le banc recharge une partie à l’aller, à la halte et au retour, avec puis sans option. La relecture recalcule les quatre réseaux et les deux sens de passage à partir de chaque trace d’allée.

## Composer les lointains

Définir un repère de départ et, pour chaque extension, une nouvelle vue ou un détail identifiable. Conserver les silhouettes déjà vues, préparer les transitions et maintenir un horizon habillé jusqu’au dézoom maximal. Varier distances, échelles et contraste. Contrôler à la fois le coût des objets lointains et leur disparition éventuelle au changement de niveau de détail. Les décors hors domaine restent inaccessibles et ne capturent aucun geste.

- Dans un parc spatial, laisser découvrir des planètes distinctes en explorant les quartiers. Vérifier la lisibilité des bâtiments contre leur silhouette et éviter de tout dévoiler dès l’accueil.
- En montagne, préserver la succession de crêtes et le dégradé atmosphérique de Via Ferrata. Ne pas remplacer ses lointains par ceux d’un autre jeu.
- Pour un autre univers, choisir des indices qui lui appartiennent, par exemple les îlots et les voiles d’une côte.

Distinguer le plan, les voies ouvertes au sol et celles des itinéraires déjà engagés. Un tronçon choisi ne prouve pas une traversée terminée. Pour un pont ou un relief généré dans Unity, vérifier les appuis bas sur les voies réellement ouvertes, à l’entrée puis après extension. Centrer la travée sur l’axe utile, laisser la largeur de passage et un recul de chaque côté. Donner priorité aux nouvelles allées si les deux volumes ne peuvent coexister. Contrôler aussi les rochers et les sapins de plain-pied. Un tablier élevé peut surplomber le chemin.

## Vérifier la caméra

Faire tester la **molette réelle** sur la carte Windows dans les deux sens depuis une distance intermédiaire. Relever la taille orthographique ou le cadrage avant et après. Vérifier le retour depuis un panneau, un défilement dans la liste et les deux limites du zoom. Un élément transparent ne doit pas intercepter le geste sur le monde. Un menu ouvert garde son défilement. Aucun geste de caméra ne confirme un achat. Préserver le pincement et le déplacement tactile. Recalculer les bornes selon la carte ouverte et le format pour atteindre les côtés sans révéler le vide.

La revue complète conserve `4-ouest.png`, `4-est.png` et `4-panorama.png` avec le parc ouvert. Les rapprocher de `5-route.png`, de la première vue et des vues de cycle dans `Fabrique/revue`. Les limites de déplacement ne garantissent pas la qualité du décor au bord du cadre.

Si le travail est réparti, le pilote utilise la mission `exploration` du [plan d’équipe](../idle-game-factory/references/equipe.md). Remettre à `qa-exploration` la vue initiale, les extrêmes latéraux après extension, une vue large et la preuve du geste dans la même version. Une capture fixe seule laisse le zoom à vérifier.

## Dégagement réel du panorama

En revue Unity, `WalkClearance` vérifie les triangles des pièces actives sur l’emprise pavée de chaque nouvelle allée, du sol inclus à deux mètres exclus. Une pale passe sur une voie entre deux poses. Vérifier tout son tour, y compris si le lecteur ne s’y est jamais arrêté. Un contact indécis après subdivision reste bloquant. Ouvrir le diagnostic de la face, de la voie et de la rotation en cause, puis déplacer le support ou la pièce.

Suivre les compteurs des allées sous le relief, des pièces fixes et des rotations dans `revue.json`. Les fichiers importés, les files et le parvis gardent leurs propres contrôles. Une surface entièrement sous terre et un pont haut doivent rester autorisés.

## Détail par quartier

Après le panorama, lire les vues `4-quartier-1.png` et suivantes dans `Fabrique/revue/direction.html`. La caméra du joueur cherche un cadre pour les emprises, les volumes exportés au niveau atteint et le sommet des élévations. Elle essaie de dégager l’offre latérale sans franchir les limites de déplacement. Le lecteur reprend ensuite sa vue précédente.

Pour chaque zone, recouper `quartier_*_batiments` avec le site. Contrôler le nombre d’enveloppes dans la bande utile, les centres couverts par des commandes et le débord en pixels. Une façade partiellement masquée par un bâtiment voisin demande toujours une lecture de l’image, même lorsque tous les centres sont libres.

Pour le portique, conserver l’implantation initiale quand les deux appuis passent. Un office plus large peut imposer un déplacement de toute la travée vers le parc. `GateLine` garde les deux piliers alignés, cherche sur 48 cm par pas de 2 cm et limite le déplacement à la profondeur disponible pour la toiture. La revue d’un lecteur courant doit exécuter au moins 24 cas de géométrie. Les lecteurs figés déjà instrumentés pour 20 cas gardent leur historique.
