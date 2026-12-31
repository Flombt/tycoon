# Contrats du socle

## Simulation et vue

`FixedStepper` appelle `TycoonSession.Step` à 30 Hz avec un rattrapage plafonné à huit pas par image. Le modèle maintient un ordre de visites, les positions précédentes, les échéances et une fenêtre de recettes de 120 s. `RoadPath` échantillonne des parcours selon la distance. `TycoonWorld` interpole, partage les matériaux et recycle les acteurs et les effets. `WorldGestures` retient les fronts souris bruts, annule un geste au changement de focus et réserve à l’interface les contacts commencés dessus. La caméra travaille en largeur orthographique et zoome autour du geste.

La place de file est réservée dès le départ. Le client conserve la même identité jusqu’à sa sortie. À la fin du service, il passe en sortie avant la notification de recette. Une amélioration compare le devis affiché avec l’offre courante, débite les centimes entiers, puis applique la nouvelle capacité à l’échéance des travaux. Les vues utilisent ces changements pour déclencher leurs effets.

## Reprise

Le dossier porte l’ID du site. Une instance détient un verrou sur le dossier. Une écriture prépare un fichier temporaire, le vide sur le disque, contrôle le JSON et le CRC, puis publie sur l’emplacement inactif. La révision précédente reste lisible pendant l’opération. Le chargement prend la révision valide la plus élevée. Si aucune copie présente n’est lisible ou si un format est plus récent, la partie est bloquée et les fichiers restent accessibles pour diagnostic.

Le crédit d’absence dépend des recettes ordinaires observées. À partir de 60 s de jeu, le modèle crédite la moitié du débit mesuré, plafonnée en temps, sans avancer les visites. Le portefeuille et la nouvelle référence UTC sont publiés ensemble avant l’annonce. Une horloge reculée accorde zéro. Écritures à l’achat, toutes les douze secondes en jeu, à la suspension, à la demande et à la fermeture normale.

L’archive est synchrone et prévue pour un état compact. Profile les écritures sur téléphone avant une distribution mobile. Les sauvegardes Snowlift conservent leur propre format. Un dérivé qui déploie un changement incompatible doit migrer explicitement les fichiers de son propre jeu.

## Vérification ciblée

`Mobile Tycoon → Vérifier le socle` contrôle les paiements, la capacité, un achat disponible, la reprise au milieu du cycle, un crédit d’absence et la copie de secours sur un dossier temporaire. Le test Play Mode `StarterPlay` couvre le balayage rapide, le pincement simulé, l’ouverture d’une fiche et la commande d’achat. Rejoue l’interaction modifiée dans le Windows portrait. Distingue l’essai sur ordinateur et l’essai multipoint réel sur appareil. Préserve Direct3D 11 pour cette configuration Windows jusqu’à un test concluant sur une autre cible.
