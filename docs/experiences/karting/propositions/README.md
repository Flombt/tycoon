# Propositions pour la consolidation

Ce lot reste dans l’expérience. Le [registre](registre.json) rattache dix constats aux contrôles et aux profils existants. Ses chemins source partent du dossier Karting. Aucun changement de comportement des autres jeux. Le [skill proposé](SKILL.md) complète les cycles. Pour la production Karting, le contrôle est réalisé par le banc des duels et la revue du lecteur.

## 1. Empêcher le rattrapage lors d’un achat

Le moteur fige la date de sortie du premier pilote. Un achat de vitesse peut réduire la durée du suivant sur la même voie. Le [changement local](../Espacement.cs.txt) borne sa durée. Les [mesures](../preuves/chronos.json) couvrent les 15 répartitions possibles de quatre crans ou moins entre l’avant et l’après-départ, sur 15 variantes de tracé. Elles interpolent la position relative entre deux pas de simulation. Le seuil local de 2 m sert de garde. Le frôlement de cette borne ne démontre pas à lui seul un choc de maillages.

Depuis la racine, après production du Site et installation du moteur privé, comparer les deux exécutions. La première doit lever une erreur sur Pins N5 au pas 576, quatre crans en course, écart arrondi à 1,993 m. La seconde doit sortir avec succès, minimum de 2,621 m aux Esses N4.

```powershell
$c = 'docs/experiences/karting/contre_la_montre'
$site = 'Futurs_jeux/karting/Fabrique/Site.json'
dotnet build $c -t:Rebuild -c Release -p:Core="$PWD/MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Core"
dotnet "$c/bin/Release/net10.0/Chrono.dll" $site
dotnet build $c -t:Rebuild -c Release
dotnet "$c/bin/Release/net10.0/Chrono.dll" $site
```

Conserver ce contre-test avec les scénarios de réservation et de libération du [registre du kit](../../../../IDLE_GAME_FACTORY/defauts.json). Limiter l’option aux trajets qui satisfont le contrat du skill. Ajouter au schéma une garde par véhicule et refuser les valeurs supérieures ou égales à la longueur utile. La recherche linéaire par départ convient ici à 80 visiteurs nominaux. Sur une grande foule, mesurer un index par voie.

## 2. Contrôler avant de rendre

Les centimètres manquants au premier raccord ont imposé trois essais. Insérer [mesures.py](../mesures.py) avant la revue illustrée, puis bloquer sur les défauts établis. La commande de reconstruction donne le témoin positif. Un relevé sans images ne valide rien. Même des passages libres ont laissé une pile visible dans la pente. Le [test des piles](piles.py) se lance depuis la racine avec `python -B docs/experiences/karting/propositions/piles.py Futurs_jeux/karting/Fabrique/fiches/viaduc.json`. Il évalue chaque position admissible, y compris entre piles, sur l’axe arrondi au centimètre sans dévers. Les pires marges simulées par niveau passent de −6,7 à −0,9 cm avant correction à +5,1 à +9,3 cm après. Il ne reproduit ni la sélection exacte des piles ni la triangulation de la chaussée. Pour toute rampe sur poteaux, lancer des rayons verticaux depuis le dessus, en plusieurs points jusqu’au bord de la pile, et vérifier que le premier matériau est le revêtement. Avant intégration, essayer ce contrôle avec deux voies superposées pour éviter de confondre pont et obstacle.

Les [coutures](../coutures.py) ne se traitent que sur des volumes fermés et après examen des zooms. Le contrôle a conservé 38 signalements avec leur contre-mesure. Garder la décision humaine ou visuelle en présence d’une fente, d’un LOD différent ou d’un changement des images. Proposer le [rendu OptiX](../instantane.py) en option, avec repli CPU sans argument. Comparer les couleurs et les petits reflets car le débruitage peut les atténuer.

## 3. Uniformiser le format des couleurs

Dans `usine/maquettes.py`, Pillow interprète une chaîne de six chiffres comme un nom inconnu. Dans `atelier/noyau/vf.py`, le lecteur lin découpe les paires dès le premier caractère. Un dièse décale ces paires. [Le témoin](couleur.py) reproduit les deux refus et propose une conversion aux frontières. Lancer `python -B docs/experiences/karting/propositions/couleur.py` depuis la racine. Il accepte quatre cas et en refuse cinq. Cibler uniquement les valeurs RVB personnalisées, en laissant intacts noms de palette, transparence et booléens. Karting utilise la palette forêt existante.

## 4. Synchroniser la première minute

Étendre la fiche « Revue faussée quand une autre fenêtre est devant » du registre du kit, confiée à `qualite-tests` pour `tycoon-essais`. Après la visite du point d’information, la fermeture de fiche masque le bandeau pendant 120 ms. Sur la base, `comparer karting --jouer` échouait à trouver `facilities` alors que le premier plan était conservé. Le [scénario](../revue.py) attend que la commande soit visible pendant deux secondes au plus, avant de rejouer exactement le même clic. Conserver le refus si la commande n’apparaît pas. Tester aussi le cas sans animation. Distinguer une perte de premier plan du délai UI Toolkit. Les essais masqués et en échec sont à reprendre sous le verrou du kit.

## 5. Empreintes du moteur privé

Relier à la fiche « Validé alors qu’un essai échouait ou que le lecteur avait changé » du même registre. Un banc lié au moteur partagé mesure encore le rattrapage malgré la correction dans le paquet privé. [L’adaptateur](../adapter.py) lie explicitement le banc au Core livré et en mémorise l’empreinte. Le double essai de la section 1 en montre l’intérêt. Pour la consolidation, inclure le Core effectif, le scénario de revue et les entrées sonores externes dans les clés de cache des étapes concernées. Modifier successivement un seul fichier, vérifier que les étapes dépendantes sont rejouées et qu’une partie existante reste inchangée. Écarter les caches et tester le renouvellement des métadonnées Unity pour éviter des reconstructions inutiles.

## 6. Synchroniser foule et décor en une image

Un changement de profil à vitesse nulle a laissé un kart de la première piste sur l’herbe du niveau 5. Les positions des acteurs étaient mises à jour uniquement par le pas de simulation. Le décor change dès la première image. [Le raccord](../raccord.py) vide les anciennes instances logiques, y compris les identifiants réutilisés, et rééchantillonne à l’entrée dans une autre session ou saison. Le coût est une reconstruction des acteurs à chaque bascule, jamais à chaque image.

Témoin avant correction dans la vue gauche de [la comparaison](../preuves/transition.jpg). Après correction, exécuter `revue.py jouer` sur le nouveau lecteur, garder la simulation en pause pendant la bascule et son retour, rapprocher chaque position du moteur au millimètre puis regarder les vues successives des Pins. Les matrices de rendu et les poses du squelette demandent toujours un contrôle visuel. Tester les variantes à costumes et les changements de saison avant généralisation.
