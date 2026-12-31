# Propositions pour la consolidation

Ce lot reste séparé du jeu. Il n’installe ni hooks ni règles globales. La base du kit est fdbacaab.

## Rendus de revue sur carte graphique

Le passage CPU de la porte prenait plus de 105 s dès la 26e vue. Sur la même machine équipée d’une RTX 5070 Ti Laptop, le rendu des 35 vues de la Dalle avec OptiX s’est terminé en 12,88 s dans Blender, mesures comprises. Les modèles et la charge concurrente diffèrent. Comparer à modèle et charge fixes avant de chiffrer le gain.

Depuis IDLE_GAME_FACTORY, sur un jeu généré dont les vues sont absentes, utiliser la commande suivante. Elle exige Blender 5.3 et OptiX. La commande ordinaire reste disponible si la machine est incompatible.

```powershell
rtk proxy python -B ../docs/experiences/climbing-park/propositions/optix/revue_gpu.py analyser ../Futurs_jeux/climbing-park tous
```

Le lanceur ajoute un script de session et le périphérique Cycles à la commande Blender, sans changer l’analyse, les sept angles, la résolution ni les seuils. Les 315 images ont été lues, puis les neuf dossiers acceptés par le vérificateur standard. Les empreintes du kit n’incluent pas le choix du périphérique. Pour une intégration, tracer le moteur, le pilote et le temps par vue, et conserver la comparaison des petites silhouettes et des textures après débruitage. Le point d’extension Python est privé et dépend de la version de la fabrique.

## Raccords de parcours

Sur les 160 raccords de grimpe, la Fissure présente 20 différences de 1 cm. Hypothèse à confirmer par une trace avant export, le point partagé passe une fois en flottant Blender et une fois en nombre Python avant arrondi à deux décimales. Le phénomène se produit à la frontière de demi-centimètre. Aucun déplacement bloquant mesuré. Complément aux contrôles C02 et H04 de Snowlift.

```powershell
rtk proxy python -B ../docs/experiences/climbing-park/propositions/raccords.py ../Futurs_jeux/climbing-park/Fabrique/fiches
```

Le témoin synthétique compare 1 cm puis zéro après réemploi du point exporté. Il imprime le nombre de raccords, les écarts non nuls et le maximum en mètres par installation. Proposition pour la fonction d’export de l’atelier, normaliser une seule fois les extrémités communes et les réutiliser. Garder les décalages voulus des sièges, des véhicules et des sauts. Ne généraliser ni le seuil ni la correction à ces modes sans test distinct.

## Autres cas à intégrer au kit

| Situation | Prévention proposée et témoin | Risque |
|---|---|---|
| Couleur du monde sans dièse acceptée au concept puis refusée par Pillow | Tester `ACBA72` et `#ACBA72` dans les maquettes, normaliser au même format que la vue Unity. Le second cas produit les deux portraits. | Ne pas transformer les noms des matériaux Blender. |
| Rôle drink et modèle personnalisé sans pictogramme de catalogue | Ajouter une valeur de repli Drop dans ROLES de l’assemblage Unity. Comparer le comptoir jus avec et sans icône explicite. Le jeu fixe l’icône dans son concept. | Réserver la priorité à l’icône choisie par le jeu. Risque identifié par lecture du code. |
| Posture d’escalade sur la tangente de la traversée | Voir [adapter.py](../adapter.py) et [essai.py](../essai.py). Vérifier que le cap reste dirigé vers le mur et que les deux poses sont utilisées. | Sur une paroi courbe le cap devrait suivre la normale locale. |
| Décision propre au jeu différente de l’offre la moins chère | Ajouter un second essai paramétrable par identifiant, conserver le premier test de prix minimum. | Un scénario spécifique ne doit ni modifier la partie réelle ni remplacer la recette générique. |



## Attribution proposée

- À chaque revue 3D, qa-vision compare les vues sur un même modèle avant de proposer une option GPU. Le mode CPU du dépôt reste le témoin.
- Pour chaque nouveau tracé, modeleur et qa-collisions vérifient les raccords lors du contrôle de déplacement.
- Avant la première prévisualisation, direction-artistique et integration-unity vérifient les couleurs et tous les rôles sans icône.
- À la première minute, flux-visiteurs et qualite-tests suivent les poses du même visiteur. Le premier essai contrôlait les deux poses collectivement. Le test livré exige les deux poses sur un même identifiant.

Le registre partagé et les skills par défaut restent à la charge de la consolidation. La vérification locale de raccord est à lancer systématiquement avec le reproducteur du jeu.
