# Vues cibles · Le Karting

Sur un plateau de Provence, un ancien séchoir à lavande ouvre sa cour aux karts. Piste d’asphalte aux vibreurs rouges et blancs, rangs violets, cyprès et murs de pierre blonde.

Le [plan d’implantation](plan.svg) fixe les emprises avant modélisation. X va vers l’est, Z vers le nord. Les façades et les files sont côté sud.
Les contours du plan correspondent aux emprises maximales. La carte de départ ne montre que les lieux ouverts.
Le plan est technique. Les PNG donnent le cadrage et les volumes à retrouver en jeu.

| Installation | Quartier | x, z en m | Emprise en m | Hauteur max. | Au départ |
| --- | --- | --- | --- | --- | --- |
| Billetterie (`billetterie`) | 1 | 0.0, 0.0 | 13 × 7 | 6 m | Ouvert |
| Piste des Lavandes (`piste`) | 1 | -9.35, 18.49 | 21 × 14 | 7 m | Ouvert |
| Citronnade du stand (`buvette`) | 1 | 9.85, 14.49 | 8 × 6 | 4.8 m | Ouvert |
| Défi du pit-stop (`pitstop`) | 1 | 21.85, 15.99 | 14 × 9 | 5 m | Fermé |
| Snack du Virage (`snack`) | 1 | -5.35, 38.42 | 8 × 6 | 4.8 m | Fermé |
| Sanitaires (`sanitaires`) | 1 | 12.85, 38.42 | 9 × 6 | 4.5 m | Fermé |
| Hangar des simulateurs (`simulateurs`) | 2 | 13.35, 61.4 | 15 × 10 | 7 m | Fermé |
| Anneau de glisse (`anneau`) | 2 | 16.35, 83.83 | 16 × 15 | 8 m | Fermé |
| Boutique des pilotes (`boutique`) | 2 | 39.35, 59.4 | 9 × 6 | 5 m | Fermé |
| Pause des oliviers (`oliviers`) | 2 | 27.85, 60.4 | 12 × 8 | 4.8 m | Fermé |
| Le Grand Huit (`huit`) | 3 | -12.35, 137.71 | 22 × 18 | 10 m | Fermé |
| Scène du podium (`podium`) | 3 | -5.85, 113.7 | 14 × 12 | 7 m | Fermé |
| La Table du Stand (`restaurant`) | 3 | -21.35, 113.2 | 15 × 11 | 6 m | Fermé |

Teintes de référence · sol `#B9C871` · chemin `#F3E0BC` · route `#565F6B` · lisiere `#8FA656` · accent `#E5402E` · secondaire `#8A5BC7`

## Paysage du projet

La maquette place les végétaux individuels et leurs retouches, puis estime les groupes avec les poids et tailles des recettes de chaque secteur. La revue réutilise ensuite les positions du lecteur dans maquette-accueil.png et maquette-parc.png. La visibilité des détails reste à juger sur les captures du jeu.

- Prairie de l’entrée · (2, -50) · prairie, haie, boulaie
- Pessière · (-60, 34) · pessiere, bouquet-epicea, pierrier
- Clairières du parc · (2, 48) · bouquet-epicea, boulaie, haie, prairie, pierrier
- Aiguilles calcaires · (-22, 136) · aiguilles, pierrier, bouquet-epicea, prairie
- Combe du lac · (58, 82) · boulaie, prairie, bouquet-epicea
- Hêtraie · (62, 12) · hetraie, haie, boulaie
- Haut du massif · (10, 210) · pessiere, pierrier, bouquet-epicea
- Vallée · (0, -150) · hetraie, haie, pessiere, prairie

## Marge sous les compteurs

Distance en pixels entre le haut de l’emprise annoncée et la bande des compteurs. Une marge négative annonce un recouvrement. Les volumes suspendus indiquent la position haute des pièces en élévation. Après export, la revue compare la course de chaque pièce mobile au sommet lu dans le jeu dans projection.json.

- 486 × 864 · billetterie 260.0 px · piste 55.6 px · buvette 178.1 px
- 390 × 844 · billetterie 268.6 px · piste 104.6 px · buvette 202.9 px
- 360 × 640 · billetterie 192.6 px · piste 41.2 px · buvette 131.9 px

L’arrivée est en bas de l’image. Le parking est centré en (-0.45, -26.6) et la route en Z = -17.6.
Comme dans Snowlift, le parc monte vers le haut à droite. En portrait, garder la projection orthographique à 46° d’inclinaison et −11,5° de rotation. À X et altitude constants, un point plus loin en +Z doit apparaître plus haut et plus à droite, du départ au parc développé. Les attractions peuvent rester latérales.

## Images provisoires à produire

Utilise de préférence les deux maquettes existantes comme images de composition. Garde le cadrage portrait 486 × 864, la caméra 2,5D, la palette du lieu, les emprises et le sens des circulations. Affirme les silhouettes, les matières, le décor et l’échelle des visiteurs. La carte centrale doit rester lisible.

- [Accueil](accueil.png). Montrer le parking habité, ses marquages, le passage, les guichets, l’office, l’activité en volume et son service payant distinct. Installer bancs, luminaires et plantations hors des trajets. Laisser les extensions dans le paysage et les commandes dégagées.
- [Parc développé](parc.png). Reprendre le même univers, montrer les quartiers ouverts et la vedette visible à distance. Rendre les protections, accès et appuis compatibles avec les tracés du plan.

Si un générateur d’images est disponible, fournis-lui ce brief, le plan et la maquette de la vue. Garde les illustrations qui respectent l’implantation et dont les volumes sont réalisables. Joins-les avec `usine previsualiser --illustration-accueil` et/ou `--illustration-parc`.

**Le Grand Huit** · Six karts se croisent en l’air → Sept karts dans le tunnel → Huit karts devant la tribune → Dix karts sur le viaduc → Douze karts sous le casque d’or
