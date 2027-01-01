# Vues cibles · Canopée des Aigles

Une clairière de montagne devient un parc d'acrobranche : chênes, passerelles de bois, harnais colorés et grande tyrolienne au-dessus des fougères.

Le [plan d’implantation](plan.svg) fixe les emprises avant modélisation. X va vers l’est, Z vers le nord. Les façades et les files sont côté sud.
Les contours du plan correspondent aux emprises maximales. La carte de départ ne montre que les lieux ouverts.
Le plan est technique. Les PNG donnent le cadrage et les volumes à retrouver en jeu.

| Installation | Quartier | x, z en m | Emprise en m | Hauteur max. | Au départ |
| --- | --- | --- | --- | --- | --- |
| Billetterie des Aigles (`billetterie`) | 1 | 0.0, 0.0 | 13 × 7 | 5.5 m | Ouvert |
| Parcours des Chênes (`accrobranche`) | 1 | 13.85, 15.99 | 16 × 9 | 7 m | Ouvert |
| Buvette des Fougères (`buvette`) | 1 | -2.85, 14.49 | 8 × 6 | 4.8 m | Ouvert |
| Sanitaires de la Clairière (`sanitaires`) | 1 | -11.85, 14.49 | 8 × 6 | 4 m | Fermé |
| Toupie des Branches (`toupie`) | 2 | -5.85, 41.5 | 14 × 12 | 7 m | Fermé |
| Le Refuge des Canopées (`refuge`) | 2 | -19.85, 40.0 | 12 × 9 | 6 m | Fermé |

Teintes de référence · sol `#7DB450` · chemin `#E3CDA2` · route `#59636E` · lisiere `#519542` · accent `#FF9233` · secondaire `#18686A`

## Paysage du projet

La maquette place les végétaux individuels et leurs retouches, puis estime les groupes avec les poids et tailles des recettes de chaque secteur. La revue réutilise ensuite les positions du lecteur dans maquette-accueil.png et maquette-parc.png. La visibilité des détails reste à juger sur les captures du jeu.

- Entree · (0, -50) · alpage, eboulis-clairiere, sapiniere, boulaie
- Ouest · (-56, 22) · sapiniere, dent-verticale, boulaie, eboulis-clairiere
- Coeur · (3, 56) · alpage, eboulis-clairiere, boulaie
- Est · (62, 28) · sapiniere, boulaie, blocs-larges, eboulis-clairiere
- Nord ouest · (-52, 98) · sapiniere, dent-verticale, boulaie
- Nord · (26, 138) · dent-verticale, blocs-larges, sapiniere, eboulis-clairiere
- Arriere · (0, 214) · sapiniere, boulaie, blocs-larges
- Vallee · (-4, -150) · alpage, eboulis-clairiere, boulaie

## Marge sous les compteurs

Distance en pixels entre le haut de l’emprise annoncée et la bande des compteurs. Une marge négative annonce un recouvrement. Les volumes suspendus indiquent la position haute des pièces en élévation. Après export, la revue compare la course de chaque pièce mobile au sommet lu dans le jeu dans projection.json.

- 486 × 864 · billetterie 216.2 px · accrobranche 93.1 px · buvette 113.0 px
- 390 × 844 · billetterie 233.5 px · accrobranche 134.6 px · buvette 150.7 px
- 360 × 640 · billetterie 160.2 px · accrobranche 68.9 px · buvette 83.7 px

L’arrivée est en bas de l’image. Le parking est centré en (-0.45, -26.6) et la route en Z = -17.6.
Comme dans Snowlift, le parc monte vers le haut à droite. En portrait, garder la projection orthographique à 46° d’inclinaison et −11,5° de rotation. À X et altitude constants, un point plus loin en +Z doit apparaître plus haut et plus à droite, du départ au parc développé. Les attractions peuvent rester latérales.

## Images provisoires à produire

Utilise de préférence les deux maquettes existantes comme images de composition. Garde le cadrage portrait 486 × 864, la caméra 2,5D, la palette du lieu, les emprises et le sens des circulations. Affirme les silhouettes, les matières, le décor et l’échelle des visiteurs. La carte centrale doit rester lisible.

- [Accueil](accueil.png). Montrer le parking vide et déjà rangé, une première voiture qui arrive, les marquages, le passage, les guichets, l’office, l’activité en volume et son service payant distinct. Installer bancs, luminaires et plantations hors des trajets. Laisser les extensions dans le paysage et les commandes dégagées.
- [Parc développé](parc.png). Reprendre le même univers, montrer les quartiers ouverts et la vedette visible à distance. Rendre les protections, accès et appuis compatibles avec les tracés du plan.

Si un générateur d’images est disponible, fournis-lui ce brief, le plan et la maquette de la vue. Garde les illustrations qui respectent l’implantation et dont les volumes sont réalisables. Joins-les avec `usine previsualiser --illustration-accueil` et/ou `--illustration-parc`.

**Parcours des Chênes** · Quatre visiteurs sur les passerelles → Cinq visiteurs et un pont de singe → Six visiteurs, parcours plus haut → Sept visiteurs et une tyrolienne → Huit visiteurs sur tout le sentier
