# Retour d’expérience de Snowlift Valley

## Réutiliser les contrôles de Snowlift Valley 1.2.0

Pour un parc, un restaurant ou un hôtel avec des arrivées groupées, ouvrir le [répertoire des bugs et corrections](../BUGS-ET-CORRECTIONS/README.md). Les fiches décrivent les mécanismes, la correction et le test associé. Le [plan de tests réutilisable](../BUGS-ET-CORRECTIONS/09-prevention/01-plan-de-tests-pour-un-autre-jeu.md) couvre notamment le lot qui dépasse le quai, la dernière ressource libre, les travaux pendant une visite et les reprises en cours de file.

## Simulation et économie

- Utiliser un pas fixe de 30 Hz et des échéances en ticks entiers. Appliquer la vitesse de jeu une seule fois. Un budget par image borne le rattrapage de la dette. Une suspension arrête la simulation active. Les mesures de simulation et de rendu répondent à deux questions différentes.
- Faire porter les files, les places et les paiements par la simulation. Une place ou un équipement réservé garde le même identifiant jusqu'à sa libération. Un visiteur reste rattaché à son groupe, à son véhicule ou à sa navette et à sa propre paire. Prévoir explicitement la saturation, le renoncement et le retour. Les vues lisent les instantanés et les événements sans déclencher de recettes.
- Distinguer Essai ∞ et Normal avec deux sauvegardes. En Essai, garder les prix visibles et les conditions de progression actives. En Normal, tester le seuil exact, le paiement unique et le refus lorsque la capacité ou le solde manque. Stopper le maintien d'un bouton au changement de profil. Mesurer l’effet sur l’ensemble de la chaîne. Agrandir un parking peut seulement déplacer l’attente vers un guichet.
- Distinguer la demande d’achat, le chantier payé et l’effet livré. Rétablir l’infrastructure, puis ses réservations et enfin les acteurs. À la réouverture, une commande déjà payée s’achève une seule fois. Annuler les événements d’une installation réinitialisée lors du changement de saison.

## Stockage et reprise

- Versionner les données et conserver un repère UTC. Tester la reprise en comparant avec une partie témoin continue, notamment au milieu d'un paiement, d'une réservation, d'un embarquement et d'un chantier. Conserver l'état du générateur aléatoire de simulation et distinguer le hasard purement visuel.
- Écrire la sauvegarde dans un fichier préparé, le synchroniser puis publier la nouvelle version. Conserver un secours. Enregistrer ensemble le repère UTC et le crédit d’absence avant de le montrer. Un recul d'horloge ne fait pas remonter le crédit et une première date manquante initialise le repère. La méthode de Snowlift crédite l’absence sans simuler tous les visiteurs.
- Pour une extension, copier les sauvegardes vers un nouvel emplacement une seule fois et vérifier qu'une autre instance ne les écrit pas. Les Épicéas utilisent un profil distinct pour la visite guidée. Les vérifications locales se font sur un profil temporaire ou une copie de partie.

## Direction artistique et ergonomie

- Partir d'une vue de jeu en portrait avec une caméra orthographique oblique. Définir les couleurs, la silhouette et l’emprise par type d’équipement. Les contrastes entre bois miel, neige, bitume ardoise et repères colorés rendaient la station lisible. Vérifier la lisibilité à taille réelle, au zoom et avec la fiche ouverte. Pour Snowlift, prélever les teintes et cadrages depuis les références propres à la station.
- Donner à chaque achat un changement visible et utile. Comparer le même cadrage avant et après, interface masquée, puis montrer un visiteur qui utilise l’amélioration. Réserver l’emprise du plus grand niveau dès la conception. Vérifier que les décors, les panneaux et les toits laissent voir les parcours et les intersections.
- Toucher le bâtiment ouvre sa fiche compacte avec capacité réelle, attente et action chiffrée. Prioriser le bâtiment en cas de superposition avec un visiteur. Garder le suivi du visiteur accessible et facilement interruptible. Tester les zones sûres, le défilement et l’agrandissement du texte en 360 × 640 puis 390 × 844. Prévoir des cibles tactiles d’au moins 44 unités logiques.
- Pour un itinéraire lisible, partager les points d'appui entre simulation, animation et construction. Montrer les virages, les appuis et les changements de posture au rythme joué. Si une caméra suit un acteur ou attend le prochain, un geste de déplacement ou Retour redonne la main.

## Contrôle et intégration

- Conserver les `.meta` Unity et les GUID. Pour une scène assemblée par un générateur, reporter le changement durable dans la source du générateur. Garder les modèles éditables et leurs scripts d’export, puis réutiliser les prefabs et les matériaux existants.
- Cibler la vérification sur le risque concret. Utiliser un test de logique pour une réservation ou un paiement, puis un lancement du joueur pour le geste et la lisibilité. Une capture de concept ne démontre aucun comportement du jeu. Un rendu noir ou des images perdues lors d’une suspension ne mesurent pas les performances en jeu.
- Garder par jalon le résultat validé, le scénario et la preuve qui répond à la question. À la reprise, utiliser la dernière décision de la personne, les sources qui la matérialisent et une référence visuelle ciblée. Éviter de régénérer des variantes avant d’examiner l’existant.

## Jalons de référence

La 1.0.26 couvre la carrière et la haute vallée. La 1.0.27 ajoute le cycle fermeture, damage et réouverture. La 1.0.28 ajoute le restaurant et ses contraintes de capacité, de réservation et de prix au moment de la commande. La 1.1.0 reprend ces systèmes et ajoute la boucle des Épicéas, dont les réservations, les trois modes d'accès et le suivi du premier skieur admissible. Fermer un accès laisse finir les visiteurs déjà engagés. Un deuxième tour inclus ne crédite aucune vente supplémentaire.

Le chantier parallèle 1.0.28 porte des fonctions postérieures à la livraison, comme les moniteurs, les activités, les liaisons, les bains et des corrections d'accès et de terrain.
