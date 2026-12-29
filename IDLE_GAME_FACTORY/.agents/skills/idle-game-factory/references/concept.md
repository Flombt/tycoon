# Contrat de `Fabrique/concept.json`

Exemple complet et validé : [parc-aquatique.json](../../../../exemples/parc-aquatique.json). Deux autres : [ferme.json](../../../../exemples/ferme.json) et [fete-foraine.json](../../../../exemples/fete-foraine.json), dont l'attraction vedette a son propre modèle. Copier l'un d'eux comme point de départ de structure, jamais de contenu. `python -m usine produire <jeu> --jusque concept` contrôle le fichier en une seconde et dit quoi corriger.

## Imaginer avant de remplir

- Partir d'un lieu précis (« une crique qui devient un parc aquatique »), pas d'une catégorie.
- Chaque bâtiment répond à une envie ou à un besoin d'un visiteur. S'il ne change rien pour lui, le retirer.
- Chaque zone apporte une chose jamais vue : autre façon de jouer, autre service ou attraction vedette. La dernière contient la plus spectaculaire.
- Premier quart d'heure généreux : deux ou trois bâtiments ouverts au départ, première zone de 5 ou 6 bâtiments.
- Chaque palier se voit : une pièce, un étage, une piste, une toiture de plus. Le nom du palier dit laquelle.
- Repère de taille : 3 zones et 12 à 14 bâtiments donnent environ 3 h. Une demande plus ambitieuse peut monter à 7 zones et 40 bâtiments.

## Racine

| Clé | Contenu |
| --- | --- |
| `id` | minuscules et tirets, identique au dossier |
| `titre` | 24 caractères au plus, 18 conseillés |
| `theme`, `univers` | le thème, puis une phrase qui fixe lieu, matières et couleurs |
| `ambiance` | `palette`, `sol`, `ciel`, `decor`, et si besoin `monde` et `couleurs` |
| `zones` | `titre`, `accroche` (une phrase, pour fixer l'idée : elle ne s'affiche pas), `nouveaute` |
| `installations` | les bâtiments |
| `parking` | `titre`, puis `paliers` : `nom`, `places` croissantes (16 au plus), `navette` facultative |
| `sons` | facultatif : `tempo`, `gamme`, `instrument` (marimba, guitare, boite), `fond` (mer, oiseaux, vent, foule) |
| `duree_h` | facultatif : durée visée pour un joueur actif, 3 par défaut |

`palette` : `lagon`, `foret`, `ferme`, `desert`, `fete`, `neige`. Pour un univers différent, partir de la plus proche et redéfinir `monde` (sol, bord, chemin, bordure, route, eau, ciel, soleil, ombre, lisiere en `#RRGGBB`) et `couleurs`.

`decor` : pour `arbre`, `arbuste`, `rocher`, `fleur`, `banc`, `lampe`, `poubelle`, `objet`, une liste d'éléments parmi ceux de `COMMUNS` dans `atelier/communs.py`.

## Une installation

| Clé | Contenu |
| --- | --- |
| `id`, `titre`, `action`, `unite` | « Se baignent dans le lagon », « bains » |
| `role` | `entrance` (une seule), `activity`, `change`, `food`, `drink`, `toilet`, `rest`, `shop` |
| `mode` | façon d'utiliser le lieu, tableau ci-dessous |
| `decor3d` | modèle de l'atelier, tableau ci-dessous |
| `zone` | 0 pour la première |
| `emprise`, `hauteur` | mètres du plus grand niveau : largeur 6 à 22, profondeur 5 à 18, hauteur 2 à 16 |
| `attrait`, `prix` | 1 à 5, puis prix d'origine ; l'économie les ajuste |
| `ouvert` | 1 si le bâtiment existe au départ (première zone seulement) |
| `requis` | bâtiment à visiter avant, par exemple les vestiaires |
| `vedette` | vrai pour l'attraction phare d'une zone |
| `paliers` | cinq niveaux : `nom` et `apport` guident la modélisation et ne s'affichent pas,  `places`, `duree`, `file`, et pour un `circuit` : `intervalle` entre deux départs, `voies` parallèles |
| `personnel`, `qualite` | facultatif : noms affichés des deux autres améliorations (« Caissiers », « Tarif »), 12 caractères au plus |
| `tenue` | `maillot` sur le vestiaire quand les visiteurs se changent |
| `animaux`, `monture`, `totem` | facultatif : habitants d'un `enclos` (mouton, chevre, poney, cheval, vache, lama, girafe), sièges d'un `manege`, d'une `boucle` ou d'un circuit sur mesure (cheval, kart, wagon, bouee, barque), objet géant d'un comptoir (cornet, burger, tasse, sac, bouee, vague, etoile) |
| `icone`, `son` | facultatif : pictogramme de `HudIcon`, boucle sonore du lieu (`eau`, `activite`, `repas`, `calme`, `caisse`) |

| Mode | Usage | Places max | Durée (s) |
| --- | --- | --- | --- |
| `guichet` | un client par comptoir | 6 | 2 à 25 |
| `poste` | chacun sa table, sa cabine, son transat | 16 | 4 à 90 |
| `libre` | bassin, aire de jeux | 30 | 12 à 180 |
| `circuit` | toboggan, parcours, départs espacés | 12 | 5 à 60 |
| `groupe` | manège, vagues, spectacle, départ commun | 32 | 8 à 90 |

| `decor3d` | Convient à |
| --- | --- |
| `accueil` | billetterie, porte du parc |
| `cabines` | vestiaires, toilettes, location |
| `kiosque`, `boutique` | glaces, boissons, souvenirs |
| `restaurant` | salle et terrasse |
| `transats`, `repos` | plage, jardin, pique-nique |
| `bassin`, `bains`, `vagues`, `riviere` | eau |
| `glisse`, `tour` | toboggans, descentes |
| `boucle` | circuit à véhicules (`monture` : kart, bouee…) |
| `manege` | carrousel, tasses, chaises volantes |
| `spectacle` | scène, dressage, cinéma |
| `aire` | jeux d'enfants, parcours, sport |
| `enclos` | animaux |

Un bâtiment que rien ne couvre se modélise pour ce jeu : [modeles.md](modeles.md). Une façon de jouer que les cinq modes ne couvrent pas s'ajoute au moteur, avec son épreuve : [corriger.md](corriger.md).
