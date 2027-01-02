# Production : mode Qualité par défaut

Cette fiche est la référence commune des consignes Claude, Codex, du prompt et des onze étapes de la fabrique. Son nom de fichier historique est conservé pour ne casser aucun lien. Le bilan du Karting (112 minutes, 46 passages économiques, 65 dossiers 3D pour 13 bâtiments, moins de 2 minutes de composition du paysage) a révélé une disproportion entre fabrication et validation. Réinvestir le temps économisé dans la création. Viser environ 75 % de temps réel de contrôle répétitif en moins ; c'est une cible à mesurer, pas un résultat déjà prouvé.

## Choisir le mode de production

| Mode | Estimation | Quand |
| --- | --- | --- |
| Rapide | 90 min | Sur demande explicite : prototype ou production simple, sans renoncer à la qualité minimale ni aux preuves obligatoires |
| **Qualité (défaut)** | **120 à 150 min (2 h à 2 h 30)** | Toute nouvelle création d'un tycoon complet, même si la demande n'est qu'une phrase |
| Premium | 180 min ou plus | Sur demande explicite : modèles sur mesure, mise en scène plus ambitieuse, détails et animations supplémentaires |

Une durée ou un mode explicitement demandé prime. Ne pas déduire un mode Rapide du seul fait que le prompt est court. Une reprise ou une correction isolée n'est pas une nouvelle production de 2 h : repartir du dernier résultat validé. Les mêmes seuils et preuves critiques s'appliquent dans tous les modes. Les estimations supposent un parc comparable au Karting sur un poste prêt ; la complexité, les outils disponibles, la parallélisation et les défauts réellement découverts peuvent faire varier le temps.

## Budget indicatif en minutes réelles

| Phase | Rapide | Qualité 120 | Qualité 150 | Premium 180 | Résultat concret |
| --- | ---: | ---: | ---: | ---: | --- |
| Concept et direction artistique | 7 | 10 | 12 | 15 | Références regardées, thème, identité, palette et architecture |
| Carte et cycles | 8 | 12 | 16 | 19 | Plan, quartiers, relief et vues cibles ; premier achat sur volumes provisoires |
| Modèles 3D | 32 | 45 | 58 | 70 | Silhouettes, architecture, matières, cinq niveaux, pièces et objets métier |
| Paysage, décors et vie | 16 | 24 | 32 | 40 | Masses paysagères, transitions, repères, office, personnages et accessoires |
| Intégration Unity et finitions | 10 | 12 | 15 | 19 | Scène, interface, animations, sons, économie et cohérence visuelle |
| Contrôles ciblés | 12 | 12 | 12 | 12 | Scénarios critiques, preuves valides, regard extérieur |
| Livraison | 5 | 5 | 5 | 5 | Jeu Windows jouable, limites honnêtes |
| **Total** | **90** | **120** | **150** | **180** | |

En Qualité, les modèles et le paysage disposent ensemble de 69 à 90 minutes, soit 57,5 à 60 % du temps indicatif. Les 30 minutes séparant le plancher du haut de la fourchette sont attribuées à la création et à l'intégration (+2 concept, +4 carte, +13 modèles, +8 paysage, +3 Unity) ; aucune n'est réservée à des tests supplémentaires ou à des rapports. Le surplus Premium suit le même principe.

Dès le concept, estimer les lots en prenant le plancher de 120 min comme point de départ. Choisir le haut de la fourchette lorsque les pièces spécifiques, les quartiers et leur mise en scène le méritent. Garder la main sur le temps réel (pas le temps simulé ni la somme des minutes de tous les agents) ; noter les temps réellement passés selon ces grandes phases dans le journal existant si disponibles. Réattribuer le temps gagné là où une amélioration visible reste possible. Ne pas rester devant un chronomètre ou prolonger une phase finie artificiellement. Si un défaut bloquant est découvert, corriger la cause et rejouer le témoin même si la cible de durée est dépassée. Ne jamais déclarer une preuve inexistante. Comparer les temps observés, le résultat visuel et les défauts sur des productions de complexité voisine.

## Construire par couches, de la silhouette à la finition

Suivre l'ordre des onze étapes existantes : les livrables ci-dessous s'intègrent au concept, à la carte, aux sources Blender, aux captures et aux preuves déjà demandées. Ils ne créent pas un second circuit de validation.

### 1. Direction artistique et concept (avant de modeler)

- Ouvrir les références du [niveau attendu](niveau-attendu.md) et les images propres au sujet. En tirer les principes de composition, de détails et de lisibilité, sans reproduire les assets ni le plan d'un autre jeu. Consigner ce qui est retenu dans la démarche existante.
- Établir une identité visuelle : ambiance, architecture, matériaux dominants, accents, rapport des volumes au personnage, contraste entre bâtiments et terrain. Choisir quelques motifs récurrents (toitures, garde-corps, signalétique, végétation) qui rendent l'univers cohérent ; varier leur forme selon la fonction et le quartier.
- Concevoir l'arrivée, l'installation de départ, la vedette de fin, les services complémentaires et les différents quartiers comme un lieu reconnaissable ; exprimer la transformation visible apportée par chaque palier de progression. Privilégier des idées réellement jouables et correctement finies plutôt qu'un grand catalogue de bâtiments génériques. Garder le contrat du concept et du premier investissement.

### 2. Implantation et prévisualisation (avant Blender définitif)

- Esquisser les grandes masses du site : relief, axes piétons et accès, accueil, parking et activités, transitions, vues lointaines. Prévoir des zones denses et des respirations utiles (parvis, allées et zones d'attente), sans surfaces oubliées ou parcelles annoncées.
- Composer la hiérarchie des quartiers autour d'une silhouette forte par zone. Prévoir ouverture, état intermédiaire et parc complet depuis la caméra orthographique réelle : le premier écran montre l'entrée et une activité, le parc complet garde une lecture claire et une vedette visible. Respecter les dimensions du thème, sans rétrécir une attraction pour la faire entrer dans un gabarit.
- Produire le plan et les vues cibles via `previsualiser`, puis préparer tôt `Fabrique/Paysage.json` et sa copie Unity. Poser les silhouettes provisoires. Fixer emprises, niveaux de parking, files, capacités, pivots, placements et repères des trajets avant les détails. Jouer la première minute sur le cycle réel et conserver le témoin tant que ses entrées sont identiques.

### 3. Modélisation 3D (le principal investissement)

Organiser le travail en lots de modèles indépendants, avec la silhouette, l'échelle, les matériaux et les repères communs définis avant de commencer. Ne pas produire tous les bâtiments par simple recoloration du même cube. Conserver les sources éditables, générateurs et repères du parcours.

| Couche | Travail visible à réaliser |
| --- | --- |
| 1 — Volumes | Socle, emprise et hauteurs crédibles, silhouette lisible à la distance de jeu, volumes réservés aux actions et accès |
| 2 — Structure | Façades, toiture, poutres, appuis, marches, garde-corps, quai, passages, détails de construction adaptés au sujet |
| 3 — Fonction | Machines, sièges, portes, comptoirs, outils, installations métier, trajets et mobiles réellement utilisables ; chaque action doit se comprendre sans texte |
| 4 — Matières | Palette de matériaux par rôle, nuances, reliefs ou textures distinctes pour le bois, métal, verre, pierre, tissu, sol, selon l'univers ; pas d'objets monochromes ou de détails invisibles coûteux |
| 5 — Éléments de finition | Enseigne crédible, menuiseries, luminaires, bancs, plantes, clôtures, équipement et détails visibles au zoom proche, sans bloquer les passages |
| 6 — Progression et vie | Cinq niveaux dont les différences se perçoivent en volume et en capacité ou cadence ; personnages articulés, véhicules et pièces mobiles cohérents avec les trajets |

Développer d'abord l'office, l'attraction de départ et la vedette, puis les autres installations ; donner aux services secondaires de vrais objets, terrasses, comptoirs et usages reconnaissables. Créer deux à quatre modèles spécifiques au jeu comme demandé par l'usine, et adapter les modèles de catalogue réemployés au lieu (formes, accessoires métier, matériaux, niveaux et implantation), pas seulement leur couleur. Le premier niveau est modeste mais fini ; les niveaux supérieurs ajoutent de nouvelles parties utilisables et le niveau 5 offre une transformation spectaculaire, compatible avec les emprises et accès.

Utiliser les outils 3D disponibles adaptés au sujet, puis regarder les planches de travail groupées aux cinq niveaux, à l'échelle du jeu. Avant de demander la revue formelle, corriger les proportions, objets génériques, ombres incohérentes et accès gênants en une même passe. Les détails doivent survivre à la caméra de jeu sans surcharger les maillages ni dépasser les budgets de l'atelier. Si une retouche finale modifie un modèle vérifié, actualiser la seule preuve effectivement périmée, ses voisins concernés et les contrôles requis. Voir [modeles.md](modeles.md).

### 4. Paysage, décor et vie (construire un lieu, pas un fond)

- Modeler la composition de grandes masses jusqu'aux détails : topographie et fond continu, lisières et bosquets ou éléments équivalents selon le thème, rochers groupés, clairières, zones d'activité, repères lointains puis petits objets. La végétation doit être adaptée au lieu ; pour un thème urbain ou spatial, préférer les masses architecturales et les décors propres à cet univers plutôt que copier une forêt.
- Créer des variations de silhouettes, hauteurs, rotation, échelle et palette. Regrouper les objets de manière crédible, utiliser les lisières et les transitions entre surfaces. Éviter la grille de clones, le semis uniforme et les vides non intentionnels. Préserver les voies, façades, animations et proportions du parking.
- Intégrer le bâtiment au sol : seuils, enrochements, murets, massifs, bordures et continuité de la matière. Traiter les arrières et les côtés visibles, les limites lointaines, et la transition entre quartiers ouverts et futurs quartiers sans signaler de parcelle.
- Donner de la vie à l'ensemble : personnages articulés qui attendent, regardent et accomplissent le cycle, personnel et mouvements propres aux installations, véhicules et mobilier utile. Aucun public figé. Une animation sert le lieu ; préserver le mode mouvements réduits et le budget de performance.
- Composer le décor tôt, pendant l'implantation et le modelage ; ne pas lui laisser les deux dernières minutes. Regarder la caméra réelle en cours de création aux zooms prévus, en ouverture, état intermédiaire et parc maximal. Utiliser la recette et les preuves de paysage existantes ; ajouter du détail là où la composition est creuse, sans multiplier les captures identiques.

### 5. Intégration et finitions en Unity

Importer les modèles à l'échelle et dans le sens attendus ; harmoniser matières, contrastes et éclairage pour la lisibilité en portrait. Vérifier la lisibilité des volumes, des accès, des personnages et des zones d'action à la caméra réelle. Ne pas compenser une géométrie pauvre par des effets de post-traitement. Conserver l'interface, le parcours gratuit et les mécaniques validées du socle ; adapter les cycles, animations et sons aux installations réellement créées.

Consacrer une passe artistique groupée aux trois vues principales, en utilisant les captures disponibles : départ, progression et parc maximal. Repérer les zones génériques, les ruptures de sol, une façade plate, une lumière illisible ou une attraction peu spectaculaire. Corriger la cause dans les sources, puis juger le résultat à la caméra de jeu. Cette observation est un outil de création, pas un rapport supplémentaire. Garder le regard indépendant obligatoire de la livraison.

### 6. Quand transférer le temps restant

Si le parc est fonctionnel et les preuves encore valides, dans l'ordre : finir ce qui est vu en premier, enrichir les activités et l'architecture faibles, améliorer les transitions et quartiers les plus vides, puis ajouter du mouvement cohérent et des finitions. Préférer une amélioration de silhouette ou de fonction perceptible au zoom normal à une accumulation de microdétails. Lorsque le résultat atteint les références et les critères de livraison, terminer sans remplir artificiellement l'enveloppe. En cas de manque de temps, reporter les extras décoratifs non essentiels, jamais un défaut bloquant ni un modèle provisoire.

## Vérifier uniquement les risques et les entrées changées

- Les empreintes de carte, modèles et sons sont indépendantes des prix. Les scènes et maillages ne se régénèrent pas pour un simple changement commercial. Les fichiers de preuve restent scellés. Un résultat modifié ou manquant est à vérifier.
- Une surface retouchée ne relance pas le banc économique lorsque le concept, la carte, les places et trajets économiques sont inchangés. Une modification de capacité, prix, moteur ou circulation relance les contrôles concernés.
- Le diagnostic 3D se relance seulement lorsque la preuve est absente ou périmée. Les modèles proches sont déterminés par toutes leurs enveloppes horizontales, même en rotation. Les nouvelles vues et les anomalies réelles restent à examiner.
- Calibrer l'économie avec trois sondages maximum de 5 minutes simulées au parc maximal. Le premier achat est contrôlé à 60 et 180 secondes avant les profils longs lorsqu'un premier choix existe. Arrêter trois essais identiques sans progrès ; une relance aux mêmes entrées d'un refus déterministe est interrompue sans recalcul. Le candidat retenu doit passer les sept profils de progression complets et les règles d'économie.
- Tester la nouvelle partie (premier achat, visite, arrivée et départ) puis des états intermédiaire et maximal préparés. Le banc de circulation utilise 7 cas au lieu de 30 pour un parking à 10 niveaux ; la fenêtre de 30 minutes accélérées par cas permet de mesurer les longs séjours, les navettes et la vidange. Si une modification du moteur est détectée, le banc sélectionne automatiquement les 30 cas et conserve cette couverture jusqu'à réussite. En cas de risque lié aux graines ou de demande explicite, lancer `python -B -m usine circulation-complete <jeu>` pour la couverture approfondie lorsque cette preuve manque ou est périmée ; ne pas doubler une couverture identique déjà valide.
- Réutiliser la preuve du premier achat et le regard extérieur tant que la version est inchangée. N'effectuer une revue de détail supplémentaire que lorsque l'observation ou le diagnostic le justifie.

Garder également les contrôles de fermeture, de promenades et d'arrivée du moteur en vigueur (voir [essais.md](essais.md)), sans relancer ceux dont les preuves restent valides.

Garder les contrôles du premier écran, des achats et sauvegardes, des réservations et sorties, des collisions, du paysage, de la caméra et du regard extérieur de la fabrique. Signaler les limites (tests non exécutés, plateforme non testée, qualité non mesurée). Le budget de production ne permet ni de contourner un refus ni de masquer un défaut.

Consulter [les essais](essais.md), [le niveau attendu](niveau-attendu.md) et [le guide de production](../SKILL.md).
