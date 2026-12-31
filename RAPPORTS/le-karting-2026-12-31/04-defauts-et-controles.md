# Défauts et contrôles

Les mesures de parking et de bus ont été faites **pour ce rapport**, avec le vrai moteur et le site livré, sur 30 minutes simulées. Un seul tirage par cas. Rien n'a été modifié.

| Situation | Parking occupé | Séjour d'une voiture | Voitures parties en 30 min | Bus sans personne |
| --- | --- | --- | --- | --- |
| Partie neuve, sans achat | 100 % en moyenne, plein 99 % du temps | 9 min 19 s | 10 | Pas de bus au niveau 1 |
| Parking au niveau 2 seulement | 99 % | 4 min 29 s | 33 | 0 sur 29 |
| Tout au maximum | 80 % | 22 min 7 s | 15 | **32 sur 44** |

Séjours en valeur médiane. **[mesuré]**

## Tes neuf défauts

### 1. Paysage pauvre et vide au dézoom

- **L'avais-tu vu ?** J'ai ouvert [le panorama](../../Futurs_jeux/le-karting/Fabrique/revue/4-panorama.png) à 01:41. Je n'ai rien signalé. **[mesuré]**
- **Une règle ?** Oui, plusieurs : « aucune grande surface vide », « aucune répétition visible », et le scénario `commun.json`.
- **Pourquoi est-ce passé ?** J'ai sauté ce scénario. La revue compte 4 701 éléments visibles sur cette vue et s'en contente. De l'herbe en touffes compte autant qu'un village.
- **Quel contrôle ?** Lancer `commun.json` dans la revue et refuser les vides. Exiger aussi trois repères différents sur le panorama.

### 2. Parc déjà rempli à l'ouverture

- **L'avais-tu vu ?** Oui, et je l'ai pris pour une qualité. À l'ouverture : 9 visiteurs et **5 voitures pour 5 places**. **[mesuré]**
- **Une règle ?** Oui, mais dans l'autre sens : « parking habité ». Ta demande parlait aussi d'un « lieu reconnaissable en activité ».
- **Pourquoi est-ce passé ?** La revue refuse un parc sans visiteurs. Elle ne refuse jamais un parc trop plein. Le moteur simule 99 s avant l'ouverture et donne des points à chaque voiture présente.
- **Quel contrôle ?** Une fourchette au départ : 2 à 5 visiteurs et 40 à 60 % des places occupées.

### 3. Bus qui s'arrêtent sans déposer personne

- **L'avais-tu vu ?** Non. Je ne regardais que des images fixes.
- **Une règle ?** Pas pour ce cas. L'épreuve vérifie qu'un bus dépose autant de monde que de sièges.
- **Pourquoi est-ce passé ?** L'épreuve ne teste pas un parc au plafond. Or le parc s'arrête à 80 visiteurs, plafond atteint 94 % du temps à la fin. Le bus continue de passer, mais personne ne peut entrer.
- **Quel contrôle ?** Rejouer la navette au plafond. Un bus sans place disponible ne s'arrête pas, ou reprend au moins des visiteurs.
- À quel moment tu l'as vu : **[je ne sais pas]**. Le camion de l'écurie s'arrête aussi sans déposer personne. C'est l'offre de visite, et rien ne l'explique à l'écran.

### 4. Visiteurs trop longs, parking qui ne se vide presque pas

- **L'avais-tu vu ?** Non. Un indice existait dans les épreuves : 23,5 minutes pour vider le parc. Je ne l'ai pas relevé. **[mesuré]**
- **Une règle ?** Non. Le dépôt limite l'attente pour sortir d'une place, pas la durée de la visite.
- **Pourquoi est-ce passé ?** Chaque visiteur veut 3 à 5 activités, alors qu'une seule est ouverte au départ. Il attend et refait la même file. L'épreuve accepte jusqu'à une heure pour vider le parc.
- **Quel contrôle ?** Séjour médian de 2 à 4 minutes au départ, et au moins une place libre 30 % du temps.

### 5. Places de parking éparpillées au niveau 1

- **L'avais-tu vu ?** Oui, sur l'accueil et sur `8-parking-01.png`. Je ne l'ai pas jugé gênant.
- **Une règle ?** Non. Le dépôt exige qu'une place garde son emplacement jusqu'au niveau 10. Les cinq premières sont donc des morceaux du grand plan.
- **Pourquoi est-ce passé ?** Aucun contrôle ne regarde la forme du niveau 1. Dans mon plan, 3 places sur 5 sont isolées, avec 4,9 m entre voisines en moyenne. Le plan `terrasses/espalier`, de la même famille, n'en isole aucune : 2,0 m. **[mesuré]**
- **Quel contrôle ?** Refuser un niveau 1 avec plus d'une place isolée. Neuf plans sur 27 sont concernés. **[mesuré]**

### 6. Office trop simple

- **L'avais-tu vu ?** Je l'ai vu sans le critiquer. J'ai seulement vérifié qu'il s'ouvrait.
- **Une règle ?** Oui, mais vague : distinguer l'office par sa toiture, ses matériaux et sa fonction.
- **Pourquoi est-ce passé ?** C'est un objet commun de 464 triangles, le même dans tous les jeux. La revue 3D ne couvre que les 13 bâtiments du concept.
- **Quel contrôle ?** Ajouter l'office, le parking et les objets communs à la revue 3D. Exiger un office propre au thème.

### 7. Spectateurs en cubes et immobiles

- **L'avais-tu vu ?** J'ai vu une tribune « pleine » et je m'en suis félicité. Je n'ai pas relevé les cubes.
- **Une règle ?** Oui : « les personnages articulés du jeu, jamais des pions ».
- **Pourquoi est-ce passé ?** La tribune est écrite dans le moteur, dans `ParkPanorama.cs`. Chaque spectateur est fait d'une boîte, d'une boule et d'une casquette, sans mouvement. La revue compte les ensembles, pas leur qualité.
- **Quel contrôle ?** Interdire tout humain fait de boîtes dans le décor. Utiliser les vrais personnages, avec trois gestes au moins.

### 8. Texte mal centré sur « Gains ×2 »

- **L'avais-tu vu ?** Non, alors qu'il est sur presque toutes les captures.
- **Une règle ?** Oui, générale : chercher les défauts de texte.
- **Pourquoi est-ce passé ?** Le contrôle cherche ce qui dépasse du bouton. Ici, rien ne dépasse. Le texte commence sur la ligne pointillée du ticket, car la découpe est fixée à 37 unités du bord et le texte se centre sans en tenir compte.
- **Quel contrôle ?** Mesurer la position du texte dans la zone à droite de la découpe : au moins 4 unités de marge et un écart de centrage de 2 unités au plus.

### 9. Modèles 3D pas assez détaillés

- **L'avais-tu vu ?** En partie. J'ai soigné les pistes, pas le reste.
- **Une règle ?** Oui, sans chiffre : « un restaurant n'est pas un cube avec une enseigne ».
- **Pourquoi est-ce passé ?** La revue 3D cherche des erreurs, pas un manque. Un modèle simple et propre passe toujours. Au niveau 1, la billetterie a 901 triangles, la buvette 910 et la piste 6 502. Un cyprès en a 123. **[mesuré]**
- **Quel contrôle ?** Une planche côte à côte avec Via Ferrata, au même zoom, et une liste de détails attendus par type de bâtiment. Le nombre de triangles seul ne prouve rien.

## Défauts que tu n'as pas cités

| Défaut | Preuve | Statut |
| --- | --- | --- |
| Le plafond de 80 visiteurs est trop bas pour 42 places et des bus de 16 sièges | Mesure ci-dessus | Découvert aujourd'hui |
| Mon concept annonçait 140 visiteurs. Ce chiffre ne sert qu'à choisir le parking | `concept.json`, `assemblage.py` | Découvert aujourd'hui |
| Les grandes attractions partent presque vides : 4 passagers sur le Grand Huit, 2 au podium à la capture | `revue.json` | Signalé pour le Grand Huit seulement |
| Améliorer la billetterie rend 8 pièces de moins que ne rien faire, à 180 s | `equilibre.json` | Signalé |
| Pieds jusqu'à 2,3 cm sous le bord du bitume | Revue 3D | Noté pendant la production, oublié dans le message de livraison |
| Des sapins restent autour du parking provençal | `8-parking-10.png`, `parking.json` | Vu, jamais signalé |
| Le parking passe du bitume sombre à la pierre claire entre les niveaux 1 et 3 | `8-parking-01.png`, `8-parking-03.png` | Vu aujourd'hui |
| L'enseigne « Le Karting » se lit à peine au premier écran | `1-accueil.png` | Vu aujourd'hui |

## Livré sans vérification suffisante

- **Le son** : jamais écouté.
- **Les animations** : jamais regardées en mouvement. J'ai jugé des images fixes et des mesures.
- **Le parc entier** : jamais joué par une personne. Les 2,6 h viennent d'une simulation.
- **32 captures sur 75** : jamais ouvertes, dont six niveaux de parking, l'ouverture du terrain et la navette. **[mesuré]**
- **La revue 3D** : 4 vues sur 7 regardées par niveau. 285 alertes portent une justification écrite par script qui cite un gros plan. Je n'ai ouvert que quelques planches de gros plans. Ces avis affirment donc plus que ce que j'ai vu. **[mesuré]**
- **Un autre PC ou un téléphone** : aucun essai.
- **Mes trois changements dans la fabrique** : jamais essayés sur un autre jeu.

## Affirmations à corriger dans mon bilan de livraison

| J'ai écrit | La vérité |
| --- | --- |
| « Je n'ai trouvé que des notes écrites » sur La Belle Étoile | Faux. Deux captures sont dans `captures/espace/`, et j'avais vu la première au début |
| « Le Karting tient la comparaison avec Via Ferrata » | Trop flatteur. C'est défendable pour les pistes, pas pour le paysage |
| « Les 13 bâtiments ont été examinés sur leurs cinq niveaux » | Vrai, mais avec 4 vues sur 7 |
