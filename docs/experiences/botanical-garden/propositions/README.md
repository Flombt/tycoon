# Propositions pour la consolidation

Ce lot reste autonome. Aucun fichier du kit commun n'est remplacé. Les cas relèvent des contrôles existants de [capitalisation](../../../../IDLE_GAME_FACTORY/.agents/skills/tycoon-capitalisation/SKILL.md) et de la [fiche J12](../../../../IDLE_GAME_FACTORY/validation/commerce/corrections/03-interface.md).

## 1. Contrôler les deux catalogues et la notation des couleurs

Le validateur acceptait `99C96D` comme couleur du sol. Le dessin Pillow refusait ensuite cette valeur. Le précontrôle a aussi détecté des clés de décor choisies pour les massifs de bâtiment. `feuillu-rond` et `buisson-fleuri` sont admis dans le décor, alors que le constructeur de massifs attend ses propres clés. La correction est dans le concept. Le sélecteur conserve les feuillus ronds en lisière.

Proposition pour le skill de conception et le profil direction artistique. Appeler `controle.concept` avant tout calcul de plan et avant Blender. Prévoir une extension pour les jeux qui enregistrent eux-mêmes des espèces. La lecture statique dépend de la déclaration actuelle de VEGETAUX. Rendre un diagnostic si le catalogue change. Ne pas imposer le dièse aux couleurs de textures du module Blender.

## 2. Repérer un matériau absent dans une capture

Le témoin dessiné par script produisait une surface magenta. La diversité des textes suffisait à franchir le test de variance lumineuse. Le lecteur référence désormais le matériau Standard par un champ sérialisé de scène. Sur une grille de 64 × 96 pixels, la première capture comportait 4 662 pixels suspects et la seconde zéro. La forme du test est reprise par défaut dans le lanceur du témoin.

Proposition pour le skill de première minute et le profil QA intégration Unity. Avant comparaison, attirer l'attention sur toute capture quasi uniforme ou avec plus de 60 pixels magenta saturés sur cette grille. Laisser le verdict à la personne chargée du rendu. Une enseigne volontairement fuchsia ou un shader de diagnostic peut déclencher le signal. Une teinte proche ou un petit objet peut lui échapper.

## Test portable

Depuis la racine du dépôt, avec Pillow installé, exécuter `python -B docs/experiences/botanical-garden/propositions/controle.py`. Les quatre témoins positifs et négatifs sont autonomes. On peut ajouter le chemin du concept puis des PNG à examiner. Chaque PNG est lu sans modification.

## 3. Séparer la mesure des rendus coûteux

Une copie dont le balayage des épaules a déjà trouvé un obstacle continue à rendre les 35 vues avant de rendre la main. Le pilote a testé le mode existant `--mesures` de `usine/qa3d/analyser.py` sur des copies temporaires, puis effectué la revue complète de la version retenue. Proposer au profil QA collisions un mode de diagnostic groupé dès la fabrication des cinq niveaux. Un échec du balayage doit fournir la position, le niveau et le segment avant le rendu.

Pour le tester, déplacer sur une copie un massif à la sortie du premier poste au niveau 5, contrôler le signal PASSAGE, remettre le massif hors axe puis confirmer la disparition du même signal. Garder la signature de toutes les entrées, y compris les voisins. Le risque serait d'utiliser une passe sans images comme autorisation de compiler. La conclusion et les sept vues par niveau restent obligatoires.
