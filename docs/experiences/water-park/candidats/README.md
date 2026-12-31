# Propositions au kit · lot séparé

Base fdbacaab8fdbccb3f485084d4f1f2ced41218232. Les témoins s'exécutent depuis la racine. Aucune modification du framework, des seuils d'admission ou des profils partagés. Deux cas reproductibles et deux pistes à évaluer en consolidation.

## Couleur de sol

Le même sable rose faisait échouer successivement Pillow dans `usine/maquettes.py` sans dièse puis `lin` dans `atelier/noyau/vf.py` avec dièse. Le modèle sans planche passait. L'appelant ne recevait parfois que « rien produit ». Pour cette livraison, conserver le dièse dans le concept et préparer les planches de travail sur une copie sans dièse. Les vues de contrôle utilisent directement les maillages finaux.

Proposition pour le skill de prévisualisation, tester les deux consommateurs avant le premier rendu et garder la fin du journal si Blender n'émet aucune ligne RESULTAT. [Témoin](couleurs.py) exécuté avec Python et Blender 5.3.1, même résultat sur les deux graphies, six valeurs invalides rejetées. Restreindre la conversion au champ hexadécimal RGB. L'appliquer aux tuples linéaires, à l'alpha ou aux noms de matières changerait leur sémantique.

## Hauteur hors triangle

Deux sondes de houle ont signalé un point au-dessus du maximum du maillage, dont 0,445 m pour un maximum à 0,364 m au niveau 2. Le test de projection de `usine/qa3d/collisions.py` rapproche des bornes de paramètres qui ne s'intersectent pas. Le cas réduit reproduit le mécanisme sur un triangle étroit dont le sommet est à 1 m. La sonde à Y=2 renvoie 2 m sur la base. [La coupe proposée](projection.py) renvoie une absence d'intersection et conserve 0,5 m au milieu, 1 m au sommet et 0 m en bordure. Contrôle exécuté dans Blender. La correspondance avec toutes les alertes sur des formes complexes reste à mesurer.

Proposition pour la QA collision, vérifier l'ordre des bornes avant interpolation et contrôler le résultat par l'enveloppe des sommets. Risque aux tangences flottantes. Confronter les écarts avec une coupe exacte avant intégration. Préserver les mesures et la revue des cas ambigus.

~~~powershell
$lot = 'docs/experiences/water-park/candidats'
python -B "$lot/couleurs.py"
blender -b --factory-startup --python-exit-code 1 --python "$lot/couleurs.py"
blender -b --factory-startup --python-exit-code 1 --python "$lot/projection.py"
~~~

## Rive et immersion

La marche plongeait sous le sol avant la limite de mouillage. [Correction du jeu](../rive.py) insérant un seuil sur les deux sens du segment, sur 196 transitions. [Contrôle](../verification/immersion.py) des matières, boîtes, poses, seuils et obstacles pour documenter les doutes de type PIEDS. Intégrer au skill eau une coupe du dernier segment sec et une mesure distincte de la profondeur en nage. Ne jamais exclure une pièce solide parce qu'elle partage le matériau ou le nom du bassin. L'ellipse intérieure employée ici ne convient ni à une berge concave ni à une marée variable.

## Arrivée et économie

Le premier réglage automatique ménageait 104 s sans achat pour le bâtisseur et 18 % d'occupation de la tour. Le jeu agit sur prix précoces, flux et intérêt du phare. Le [témoin de cycle](../verification/Maree.cs) vérifie un débit supérieur, la réutilisation refusée du devis, le départ et la restauration. Le banc du kit juge les sept profils avec ses critères inchangés. Pour la fabrique, enregistrer le premier intervalle sans achat par profil et explorer séparément l'arrivée, les premiers coûts et les prix tardifs lorsque l'optimisation plafonne. Tester aussi un site à deux entrées avant généralisation. La limite de 100 visiteurs est spécifique à cette carte.
