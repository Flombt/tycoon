# Contrat de `Fabrique/concept.json`

Exemple complet et validé : [parc-aquatique.json](../../../../exemples/parc-aquatique.json). Deux autres : [ferme.json](../../../../exemples/ferme.json) et [fete-foraine.json](../../../../exemples/fete-foraine.json), dont l'attraction vedette a son propre modèle. Copier l'un d'eux comme point de départ de structure, jamais de contenu. `python -m usine produire <jeu> --jusque concept` contrôle le fichier en une seconde et dit quoi corriger.

## Imaginer avant de remplir

- Partir d'un lieu précis (« une crique qui devient un parc aquatique »), pas d'une catégorie.
- Chaque bâtiment répond à une envie ou à un besoin d'un visiteur. S'il ne change rien pour lui, le retirer.
- Chaque zone apporte une chose jamais vue : autre façon de jouer, autre service ou attraction vedette. La dernière contient la plus spectaculaire.
- Première zone de 5 ou 6 bâtiments. Ouvrir le guichet, une activité et un service distinct. Les deux derniers reçoivent des clients, rapportent et peuvent être améliorés. L’office gratuit qui ouvre le répertoire s’ajoute tout seul : le régler dans `ambiance.office`, jamais dans `installations`.
- Chaque palier se voit : une pièce, un étage, une piste, une toiture de plus. Le nom du palier dit laquelle.
- Repère de taille : 3 zones et 12 à 14 bâtiments comparables au Karting relèvent du [mode Qualité par défaut](production-rapide.md), estimation de 120 à 150 minutes de fabrication, distincte de `duree_h` (durée jouée). Réserver les 10 à 12 premières minutes à une direction artistique propre au lieu et les 12 à 16 suivantes à la carte et aux cycles. Une demande plus ambitieuse peut monter à 7 zones et 40 bâtiments ; estimer ses besoins propres plutôt que promettre le même temps.

## Racine

| Clé | Contenu |
| --- | --- |
| `id` | minuscules et tirets, identique au dossier |
| `titre` | 24 caractères au plus, 18 conseillés |
| `theme`, `univers` | le thème, puis une phrase qui fixe lieu, matières et couleurs |
| `ambiance` | `palette`, `sol`, `ciel`, `decor`. `paysage` impose un milieu du [kit](../../../../../KIT_PAYSAGE/README.md) (`tempere`, `campagne`, `jardin`, `montagne`, `neige`, `mediterranee`, `lagon`, `desert`). `office` règle le bâtiment d’information : `style` (`chalet`, `mas`, `grange`, `paillote`, `adobe`, `pavillon`, `capsule`), `frise` (`damier`, `rayures`, `dents`, `losanges`, `unie`), `texte` de 12 caractères au plus. Et si besoin `monde`, `couleurs` et `palette_retouches` pour remplacer une teinte de matière par son code `#RRGGBB` |
| `zones` | `titre`, `accroche` (une phrase, pour fixer l'idée : elle ne s'affiche pas), `nouveaute` |
| `installations` | les bâtiments |
| `promenade` | Facultatif. `{"frequence": 5, "supplement_s": 80}` sélectionne un identifiant de visiteur sur cinq et autorise 80 secondes de détour, halte incluse. Entiers de 2 à 100 et de 10 à 120. Voir [les conditions de la promenade](../../tycoon-exploration/SKILL.md#promenade-de-fin-de-visite). |
| `parking` | `titre`, et si l'on veut `noms` : dix noms de niveaux. `terrain` oriente le choix automatique : `relief` (`plat`, `pente`, `ville`, `littoral`, `espace`), `largeur` de 32 à 90 m, `profondeur` de 23 à 60 m, `visiteurs` de 40 à 400. `modele` et `taille` (`compact`, `moyen`, `grand`) imposent un plan de la [bibliothèque](parking.md). Voir [le site et les accès](../../tycoon-accueil/SKILL.md) |
| `sons` | facultatif : `tempo`, `gamme`, `instrument` (marimba, guitare, boite), `fond` (mer, oiseaux, vent, foule) |
| `capital_initial` | Facultatif, 100 unités de monnaie par défaut (100 € si le jeu utilise l’euro). Ne changer que sur demande explicite ; ni l’équilibrage ni le premier choix ne le remplacent. |
| `arrivees` | Facultatif. `intervalle` : deux nombres croissants entre 2 et 38, les secondes entre deux voitures quand le parking est vide puis presque plein. Par défaut `[8, 34]`, avec un tirage irrégulier. `avance` et `cadence` sont refusés : un parc ouvre vide. |
| `premier_choix` | Facultatif. `capacite` identifie une activité ouverte qui gagne des places au prochain palier. `guichet` vaut `vitesse` ou `places`. `billets` fixe le coût commun des deux offres entre 1 et 10 billets. Le capital initial reste disponible ; le prix des deux offres vaut le capital initial plus ces billets, afin de conserver le premier choix après une recette réelle. Comparer les temps d’attente et les soldes à 60 et 180 secondes avec et sans achat. |
| `duree_h` | facultatif : durée visée pour un joueur actif, 3 par défaut |

`palette` : `lagon`, `foret`, `ferme`, `desert`, `fete`, `neige`. Pour un univers différent, partir de la plus proche et redéfinir `monde` (sol, bord, chemin, bordure, route, eau, ciel, soleil, ombre, lisiere en `#RRGGBB`) et `couleurs`.

`decor` : pour `arbre`, `arbuste`, `rocher`, `fleur`, `banc`, `lampe`, `poubelle`, `objet`, une liste d'éléments parmi ceux de `COMMUNS` dans `atelier/communs.py`. Deux clés facultatives composent l'horizon : `lisiere`, ce qui pousse autour du parc à la place des arbres, et `repere`, de grands reliefs de 7 m de rayon (`mesa`, `butte`, `falaise`, ou un décor propre au jeu). Les reliefs se posent hors du terrain, et rien ne pousse dedans.

## Une installation

| Clé | Contenu |
| --- | --- |
| `id`, `titre`, `action`, `unite` | « Se baignent dans le lagon », « bains » |
| `role` | `entrance` (une seule), `activity`, `change`, `food`, `drink`, `toilet`, `rest`, `shop` |
| `mode` | façon d'utiliser le lieu, tableau ci-dessous |
| `decor3d` | modèle de l'atelier, tableau ci-dessous |
| `mouvement` | Facultatif. `elevation` avec le mode `groupe` annonce une montée et une descente collectives, à synchroniser avec les [repères du modèle](modeles.md). |
| `zone` | 0 pour la première |
| `emprise`, `hauteur` | mètres du plus grand niveau : largeur 6 à 22, profondeur 5 à 18, hauteur 2 à 16 |
| `attrait`, `prix` | Attrait strictement positif, généralement de 1 à 5. Le prix initial est ajusté par le banc. |
| `ouvert` | 1 si le bâtiment existe au départ (première zone seulement) |
| `requis` | bâtiment à visiter avant, par exemple les vestiaires |
| `vedette` | vrai pour l'attraction phare d'une zone |
| `paliers` | cinq niveaux : `nom` et `apport` guident la modélisation et ne s'affichent pas,  `places`, `duree`, `file`, et pour un `circuit` : `intervalle` entre deux départs, `voies` parallèles |
| `personnel`, `qualite` | facultatif : noms affichés des deux autres améliorations (« Caissiers », « Tarif »), 12 caractères au plus |
| `tenue` | `maillot` sur le vestiaire quand les visiteurs se changent |
| `animaux`, `monture`, `totem` | Facultatifs. Habitants d'un `enclos` (mouton, chevre, poney, cheval, vache, lama, girafe), sièges d'un `manege`, d'une `boucle` ou d'un circuit sur mesure (cheval, kart, wagon, bouee, barque), objet géant d’un `kiosque` ou d’une `boutique` (cornet, burger, tasse, verre, sac, bouee, vague, etoile, gaufre, jus). Les deux derniers demandent une hauteur d’au moins 4,15 m. Sans `totem`, le commerce montre un cornet pour `food`, une tasse pour `drink` ou un sac pour `shop`. |
| `motif` | Pour un `kiosque` ou une `boutique` à cinq niveaux de guichet, remplace `totem` par une [enseigne originale en relief](modeles.md#dessiner-une-enseigne). Le symbole suit la palette et les améliorations. |
| `teinte` | facultatif, 0 à 2 : couleurs du bâtiment. Sans ce réglage, deux bâtiments de même gabarit reçoivent d'office des couleurs différentes |
| `icone` | pictogramme de `HudSymbol` (`Dig`, `Sieve`, `Cart`, `Bone`, `Shell`, `Wheel`…). Obligatoire pour une activité au modèle original, facultatif ailleurs |
| `son` | facultatif : boucle sonore du lieu (`eau`, `activite`, `repas`, `calme`, `caisse`) |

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

## Événement du lieu

Prévoir une arrivée dès le premier quartier. Décrire dans le concept le choix et la raison interne. Le titre reste court. Ne pas imprimer la raison en sous-titre.

```json
{
  "evenement": {
    "titre": "Sortie du club",
    "modele": "cordee",
    "icone": "climb",
    "raison": "Le club réserve les voies et loue le matériel de sa cordée."
  }
}
```

Utiliser le [skill des événements](../../tycoon-evenements/SKILL.md). Les modèles fournis sont associés à leur thème. Pour un autre univers, donner son nom ici dès l’étape 3, puis créer le modèle en Python à l’étape 4 dans `Fabrique/modeles`, importer `communs`, puis enregistrer une fonction sans argument sous `communs.ESCALES["nom_du_modele"]`. Le constructeur emploie les primitives de [l'atelier](../../../../atelier/communs.py). Le nez regarde vers +Y et le sol est à Z = 0. Le quai accepte un véhicule centré de largeur 2,02 m, longueur 5,68 m et hauteur 3,40 m au maximum. Pour une autre forme d'arrivée, prévoir une implantation spécifique, son contrôle de dégagement et une interaction adaptée.

Les icônes intégrées sont `star`, `climb`, `float`, `fair`, `cash`, `flight`, `flower` et `harvest`. Ajouter une icône propre dans `TradeArt.cs` et le catalogue si cela rend le thème plus reconnaissable. Le titre contient 3 à 21 caractères, la raison 12 à 80, et la clef du modèle 2 à 48.

## Première vue et signature du thème

Décrire la grande silhouette de l’activité, l’architecture du service, les matériaux et accessoires du parking, le mouvement visible dès la première voiture, le parc étant vide à l’ouverture, et le devenir des parcelles encore libres. Les reprendre en 3D dans la vue réelle. Vérifier le [parcours et la comparaison](../../../../validation/premiere-partie/README.md) dès la première version jouable, y compris pour un mini-test.

Écrire ce que le joueur verra bouger, le gain qu’il peut obtenir et ce qu’il aura envie de débloquer ensuite. Placer ces éléments sur une vue qui monte vers le haut à droite depuis l’entrée, même en mini-test.
