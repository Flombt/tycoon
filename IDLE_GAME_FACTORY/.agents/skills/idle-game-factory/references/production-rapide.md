# Production rapide et qualité artistique

Appliquer dès le premier prompt, pour toute création de tycoon. Le bilan du Karting (112 minutes, 46 passages économiques, 65 dossiers 3D pour 13 bâtiments, moins de 2 minutes de composition du paysage) montre une disproportion entre fabrication et validation. L'objectif est une production de 90 minutes à complexité comparable, avec 75 % de temps de contrôle répétitif en moins. Ce sont des cibles expérimentales : aucun résultat n'est présumé.

## Budget indicatif en temps réel

| Phase | Minutes | Résultat concret |
| --- | ---: | --- |
| Concept et direction artistique | 7 | Thème lisible, références réellement ouvertes, palette, 3 quartiers |
| Carte et cycles | 8 | Plan, état initial, premier achat sur volumes provisoires, capacités, parking |
| Modèles 3D | 32 | Silhouettes, architecture, matériaux, 5 niveaux, objets métier |
| Paysage, décors et vie | 16 | Masses paysagères, relief, office, personnages animés et mobilier |
| Intégration Unity | 10 | Modèles installés, interface, animations, sons, économie |
| Contrôles ciblés | 12 | Scénarios critiques, vérification des preuves, regard externe |
| Livraison | 5 | Jeu Windows jouable et limites honnêtes |

Lancer le chronomètre au concept. Ne pas attendre l'expiration d'un budget si un résultat est atteint. Si un défaut bloquant est découvert, corriger la cause et rejouer le témoin même si la cible de durée est dépassée. Ne jamais déclarer une preuve inexistante. Comparer les temps réels, la qualité visuelle et le nombre de nouveaux défauts sur deux productions de même complexité.

## Construire par couches

1. Choisir la composition et le caractère du lieu, utiliser les références visuelles du dépôt. Dessiner terrain, quartiers, arrivée, parking et points de repère.
2. Préparer tôt la recette de paysage (`Fabrique/Paysage.json`, puis sa copie Unity). Placer les silhouettes provisoires. Fixer la capacité, les files et les dimensions avant les modèles détaillés. Vérifier au témoin la première minute.
3. Développer les modèles définitifs en lots. Enrichir le niveau 1, les cinq silhouettes, les reliefs de façade, les matériaux, les accessoires métier. Détailler d'abord l'accueil, la vedette et les bâtiments visibles dès le premier écran.
4. Composer les forêts et lisières, le relief, les repères éloignés, le décor commun adapté au thème et les visiteurs animés. Juger le panorama à la caméra réelle en cours de création, corriger visuellement une fois les éléments en place. Ne pas attendre la revue finale pour découvrir un terrain vide.
5. Intégrer le socle validé. Corriger les formes par lots avant de recalculer la revue 3D.
6. Faire une inspection finale indépendante de la qualité artistique et jouer une courte partie réelle. Les captures doivent être réellement examinées. Aucune revue technique ne remplace l'observation du mouvement.

## Vérifier uniquement les risques et les entrées changées

- Les empreintes de carte, modèles et sons sont indépendantes des prix. Les scènes et maillages ne se régénèrent pas pour un simple changement commercial. Les fichiers de preuve restent scellés. Un résultat modifié ou manquant est à vérifier.
- Une surface retouchée ne relance pas le banc économique lorsque le concept, la carte, les places et trajets économiques sont inchangés. Une modification de capacité, prix, moteur ou circulation relance les contrôles concernés.
- Le diagnostic 3D se relance seulement lorsque la preuve est absente ou périmée. Les modèles proches sont déterminés par toutes leurs enveloppes horizontales, même en rotation. Les nouvelles vues et les anomalies réelles restent à examiner.
- Calibrer l'économie avec trois sondages maximum de 5 minutes simulées au parc maximal. Le premier achat est contrôlé à 60 et 180 secondes avant les profils longs lorsqu'un premier choix existe. Arrêter trois essais identiques sans progrès ; une relance aux mêmes entrées d'un refus déterministe est interrompue sans recalcul. Le candidat retenu doit passer les sept profils de progression complets et les règles d'économie.
- Tester la nouvelle partie (premier achat, visite, arrivée et départ) puis des états intermédiaire et maximal préparés. Le banc de circulation utilise 7 cas au lieu de 30 pour un parking à 10 niveaux ; la fenêtre de 30 minutes accélérées par cas permet de mesurer les longs séjours, les navettes et la vidange. Si la circulation du framework change, ou en cas de risque dépendant des graines, lancer `python -B -m usine circulation-complete <jeu>` pour les 30 cas.
- Réutiliser la preuve du premier achat et le regard extérieur tant que la version est inchangée. N'effectuer une revue de détail supplémentaire que lorsque l'observation ou le diagnostic le justifie.

Garder les contrôles du premier écran, des achats et sauvegardes, des réservations et sorties, des collisions, du paysage, de la caméra et du regard extérieur de la fabrique. Signaler les limites (tests non exécutés, plateforme non testée, qualité non mesurée). L'objectif de rapidité ne permet ni de contourner un refus ni de masquer un défaut.

Consulter [les essais](essais.md), [le niveau attendu](niveau-attendu.md) et [le guide de production](../SKILL.md).
