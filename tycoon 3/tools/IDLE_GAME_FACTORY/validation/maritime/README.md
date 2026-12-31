# Contrôler l’eau et la navigation

Pour un jeu de port, de location de yachts ou de pêche, mobiliser les agents [Eau visuelle](../../../.claude/agents/qa-eau-visuelle.md) et [Navigation](../../../.claude/agents/qa-navigation.md) sur le modèle et la simulation du jeu. Pour un bassin sans embarcations, choisir la mission `eau`. Lancer le plan depuis `IDLE_GAME_FACTORY`.

~~~powershell
python -B -m usine equipe --mission maritime
~~~

## Les deux scènes à vérifier d’abord

1. **Un départ et un retour au ponton.** Prendre le yacht le plus large ou profond, à vitesse de jeu, pendant une crête et un creux. Vérifier la place réservée, la rotation, les pare-battages, le passage sous la quille, le pont et la passerelle. Les mains courantes qui accompagnent un escalier s’ancrent sur les marches. La même géométrie fixe les points de passage.
2. **Deux bateaux dans le passage le plus étroit.** Rejouer le croisement avec l’approche et le virage les plus rapides autorisés. Exporter aussi les positions aux transitions de cap, de vitesse et de profondeur. Rechercher un contact entre relevés, un changement de file, un obstacle juste hors champ et un sillage qui traverse la rive. Le cas avec un bateau en attente au quai complète ce contrôle si son mouvement ou la règle de réservation a changé.

## Eau visuelle

~~~powershell
python -B validation/maritime/lancer_eau.py blender chemin/lagon.blend --collection "lagon N1" --frame 1 --frame 5 --sonde 0 2.16 0.09 --sondes-degagees --sortie ../Revue-eau-blender
python -B validation/maritime/lancer_eau.py unity chemin-du-parc --modele lagon_1 --sortie ../Revue-eau-unity
~~~

Le premier contrôle analyse le maillage évalué d’une copie dans Blender. Il localise les normales incorrectes, les recouvrements coplanaires, les faces dégénérées, les images de matériau manquantes et certains UV absents ou écrasés. Les matériaux attendus sont `VF eau` et `VF eau2`. Pour une autre scène, répéter `--materiau` avec les noms exacts. Passer `--orientation mixte` pour une cascade ou un volume dont le dessous est volontaire. Répéter `--sonde X Y Z` le long d’une rive, d’une couture ou en pleine eau. L’option `--sondes-degagees` signale aussi une couche de décor au-dessus d’une sonde prévue libre. Examiner la matière au point trouvé avant de conclure à son opacité. Choisir les extrema de l’animation et les frames signalées.

Le second contrôle réimporte le catalogue du parc sur une copie et produit trois vues Unity, dont deux instants sous l’angle du jeu et une incidence rasante. Ouvrir les images. Pour chaque anomalie garder l’angle, le moment, l’objet et la zone. La différence de pixels documente le mouvement visible. Elle ne juge pas la qualité du rendu. Rejouer aussi les changements de zoom et de niveau de détail dans le vrai décor si le problème dépend de la caméra.

| Zone | Ce que l’agent vérifie dans les images |
| --- | --- |
| Surface et rivage | Couture, scintillement, trou, rive sans appui lisible, reflet ou écume coupé par un aplat |
| Escaliers, échelles et passerelles | Accès continu du sol vers l’eau ou le bateau, rampes fixées, marches lisibles, pieds des éléments sous l’eau au bon endroit, place pour le visiteur |
| Transparences et reflets | Tri des vitres, coques, écume et eau, champ derrière la surface, profondeur, lumière rasante et changement de zoom |
| Animation | Clapot, crêtes, sillage au démarrage puis à l’arrêt, franchissement de la coque et continuité temporelle |

Pour une eau transparente, examiner la file de rendu et le tri dans le pipeline utilisé. Les commandes ci-dessus utilisent le cadre `ParkCatalog` de la fabrique. Elles se lancent avec Blender et l’éditeur Unity du projet, et écrivent dans des dossiers neufs. [Ordre de rendu des matériaux dans Unity](https://docs.unity3d.com/6000.2/Documentation/Manual/built-in-rendering-order.html)

## Navigation

~~~powershell
python -B validation/maritime/navigation.py validation/maritime/exemples/accostage.json
python -B validation/maritime/navigation.py validation/maritime/exemples/croisement-defauts.json
~~~

Les deux exemples synthétiques contiennent les unités mètres-secondes, les objets, leurs poses et les sondes au même repère. Utiliser X et Y pour le plan, Z pour la hauteur. En Unity, convertir la position vers X, Z, Y et convertir le sens du cap si nécessaire. Un cap de 0° aligne l’axe long sur +X et 90° l’aligne sur +Y.

- Chaque entrée de `objets` décrit `id`, `type`, `demi_xy`, `z_local` et `poses`. Une `pose` contient `t`, `xyz` et `cap`. Donner à chaque piste mobile les mêmes temps initial et final. Un obstacle fixe a une seule pose. Ajouter un point intermédiaire pour un demi-tour de 180° ou si la trajectoire accélère, suit une courbe ou change d’orientation entre les poses. Utiliser une enveloppe qui inclut l’emprise réelle, le tangage et le roulis attendus.
- Une `sonde` donne `bateau`, `nom`, `t`, `xy` et les cotes `eau_physique`, `eau_visuelle`, `flottaison`, `quille`, `pont`, `fond`. Exporter proue, poupe, bâbord et tribord à chaque pose au minimum. Les valeurs sont des hauteurs monde. La hauteur visuelle vient de la géométrie et du déplacement de la surface affichée au même instant. Une hauteur copiée à partir de la seule simulation ne permet pas de vérifier leur accord.
- Pour un `pare-battage` fixe déclaré comme tel, `amortisseurs` autorise un contact limité à la paire indiquée, à une fenêtre de temps, à une zone et à un recouvrement maximal. Le quai reste contrôlé séparément. Régler les tolérances selon le gabarit et les unités du jeu.
- Le test balaie des boîtes orientées dans le plan avec une hauteur. Les translations sont testées entre les relevés. Un intervalle tournant est affiné jusqu’à établir la séparation, trouver un recouvrement ou signaler un doute à la résolution définie. Confirmer tout recouvrement sur les maillages et la manœuvre réelle. Les cotes d’eau s’évaluent aux sondes fournies, y compris au sommet des vagues. La physique de navigation se vérifie dans le moteur. [Collision continue et limites des mouvements rapides dans Unity](https://docs.unity3d.com/6000.2/Documentation/Manual/ContinuousCollisionDetection.html)

La commande renvoie 0 si le scénario fourni est conforme, 1 si un écart est mesuré et 2 si une mesure ou une preuve manque. Le rapport indique les objets, le temps, la position, la gravité et les seuils. Choisir les deux premiers scénarios selon les risques du projet. Réutiliser les mesures qui couvrent encore exactement la révision et les conditions du test.

## Régression du lagon

Vérifier à chaque niveau les quatre marches de chaque accès et les deux pieds de chaque main courante. Sur le modèle corrigé, les 40 marches et les 40 ancrages se contrôlent par projection verticale sur les maillages. Examiner aussi la liaison du premier appui à la berge et la largeur du passage. Une marche basse peut entrer dans l’eau selon le dessin. Une marche masquée par un objet solide, une rampe qui flotte ou un trajet qui traverse un appui renvoie le modèle en correction.

Un ancien aplat opaque placé 14 mm au-dessus de l’eau masquait l’animation au centre du lagon. Le dégradé est désormais porté par la surface animée. Les accès du gabarit bassin utilisent un escalier continu, avec des rampes ancrées dans les marches et des trajectoires issues de ces mêmes paliers. Garder la sonde au centre de l’eau libre et vérifier la silhouette des deux accès à la caméra de jeu et en vue rasante.

## Traversée du ponton et retour de Port d’Azur

- Préparer une file d’embarquement déjà formée pendant le retour d’un groupe. Mesurer pendant la descente l’écart monde entre les deux flux et vérifier l’appui sous la marche, le raccord de poupe et le demi-tour à terre. Utiliser les dimensions des visiteurs du jeu. Port d’Azur a introduit un retour par le couloir de droite après avoir mesuré seulement 10,2 cm entre deux personnes. Le raccord de 15 cm de ce modèle et le seuil de 55 cm du scénario sont des mesures propres au port.
- Identifier dans le rapport les caps réellement exercés, les coques et les voies. Sur des axes fixes avec une mer plane animée par shader, le test quantifie le dégagement entre les trajectoires et les appuis mesurés. Pour un virage, un chenal partagé ou une eau dont la surface se déforme, exporter aussi ces transitions et mesurer la surface effectivement rendue. Garder une rasante dégagée depuis la mer quand un bâtiment occulte l’accès.
- Si un trajet rapporte au retour, modifier la route programmée en cours de traversée. Vérifier la route, le prix et le contrat du cycle actif, puis la nouvelle route au départ suivant. Rejouer le cas avec reprise entre les deux états. Le rapport associe les encaissements aux passagers et les contrats à la route réellement parcourue.

[Bilan de Port d’Azur](PORT-AZUR.md)
