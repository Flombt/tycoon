# Vues cibles · Le Grand Cabas

À la lisière de la forêt, un petit supermarché installe ses rayons sous des halles de bois. Chaque amélioration ajoute une allée, un métier, puis un quartier, jusqu’au Grand Rayon où les caddies grimpent entre des boîtes géantes.

Le [plan d’implantation](plan.svg) fixe les emprises avant modélisation. X va vers l’est, Z vers le nord. Les façades et les files sont côté sud.
Les contours du plan correspondent aux emprises maximales. La carte de départ ne montre que les lieux ouverts.
Le plan est technique. Les PNG donnent le cadrage et les volumes à retrouver en jeu.

| Installation | Quartier | x, z en m | Emprise en m | Hauteur max. | Au départ |
| --- | --- | --- | --- | --- | --- |
| Accueil caddies (`caddies`) | 1 | 0.0, 0.0 | 13 × 7 | 6.4 m | Ouvert |
| Fruits et légumes (`primeurs`) | 1 | -6.85, 17.49 | 15 × 12 | 6.2 m | Ouvert |
| Boulangerie (`boulangerie`) | 1 | 12.65, 14.79 | 8.6 × 6.6 | 5.6 m | Ouvert |
| Allées de l’épicerie (`epicerie`) | 1 | -6.85, 39.07 | 16 × 12 | 5.4 m | Fermé |
| Crèmerie (`cremerie`) | 1 | 18.85, 36.27 | 8 × 6.4 | 5.4 m | Fermé |
| Toilettes (`toilettes`) | 1 | 9.85, 36.07 | 8 × 6 | 4 m | Fermé |
| Le Grand Froid (`surgeles`) | 2 | -15.85, 65.81 | 14 × 11 | 6.6 m | Fermé |
| Poissonnerie (`poissonnerie`) | 2 | -3.35, 63.71 | 9 × 6.8 | 5.6 m | Fermé |
| Café du marché (`cafe`) | 2 | -5.15, 84.17 | 7.6 × 6.2 | 5 m | Fermé |
| La démo du chef (`chef`) | 2 | -20.95, 87.82 | 17 × 13.5 | 8.6 m | Fermé |
| Coin pause (`pause`) | 2 | -28.85, 64.01 | 10 × 7.4 | 3.8 m | Fermé |
| Le Grand Rayon (`grand-rayon`) | 3 | 17.85, 142.93 | 22 × 17 | 13.5 m | Fermé |
| La ronde des caddies (`ronde`) | 3 | 22.85, 118.2 | 14 × 14 | 7.5 m | Fermé |
| Rayon jouets (`jouets`) | 3 | 10.35, 114.7 | 9 × 7 | 5.8 m | Fermé |

Teintes de référence · sol `#7DB450` · chemin `#E3CDA2` · route `#59636E` · lisiere `#519542` · accent `#E2553A` · secondaire `#1E7A68`

## Paysage du projet

La maquette place les végétaux individuels et leurs retouches, puis estime les groupes avec les poids et tailles des recettes de chaque secteur. La revue réutilise ensuite les positions du lecteur dans maquette-accueil.png et maquette-parc.png. La visibilité des détails reste à juger sur les captures du jeu.

- Entree · (0, -50) · labour, moisson, verger, haie, pre-fleuri
- Ouest · (-56, 22) · labour, moisson, verger, haie, pre-fleuri
- Coeur · (3, 56) · verger, haie, pre-fleuri, labour
- Est · (62, 28) · labour, moisson, verger, haie, pre-fleuri
- Nord ouest · (-52, 98) · labour, moisson, verger, haie, pre-fleuri
- Nord · (26, 138) · labour, moisson, verger, haie, pre-fleuri
- Arriere · (0, 214) · labour, moisson, verger, haie, pre-fleuri
- Vallee · (-4, -150) · labour, moisson, verger, haie, pre-fleuri

## Marge sous les compteurs

Distance en pixels entre le haut de l’emprise annoncée et la bande des compteurs. Une marge négative annonce un recouvrement. Les volumes suspendus indiquent la position haute des pièces en élévation. Après export, la revue compare la course de chaque pièce mobile au sommet lu dans le jeu dans projection.json.

- 486 × 864 · caddies 188.2 px · primeurs 14.5 px · boulangerie 100.6 px
- 390 × 844 · caddies 211.0 px · primeurs 71.6 px · boulangerie 140.7 px
- 360 × 640 · caddies 139.4 px · primeurs 10.7 px · boulangerie 74.5 px

L’arrivée est en bas de l’image. Le parking est centré en (-0.45, -26.6) et la route en Z = -17.6.
Comme dans Snowlift, le parc monte vers le haut à droite. En portrait, garder la projection orthographique à 46° d’inclinaison et −11,5° de rotation. À X et altitude constants, un point plus loin en +Z doit apparaître plus haut et plus à droite, du départ au parc développé. Les attractions peuvent rester latérales.

## Images provisoires à produire

Utilise de préférence les deux maquettes existantes comme images de composition. Garde le cadrage portrait 486 × 864, la caméra 2,5D, la palette du lieu, les emprises et le sens des circulations. Affirme les silhouettes, les matières, le décor et l’échelle des visiteurs. La carte centrale doit rester lisible.

- [Accueil](accueil.png). Montrer le parking vide et déjà rangé, une première voiture qui arrive, les marquages, le passage, les guichets, l’office, l’activité en volume et son service payant distinct. Installer bancs, luminaires et plantations hors des trajets. Laisser les extensions dans le paysage et les commandes dégagées.
- [Parc développé](parc.png). Reprendre le même univers, montrer les quartiers ouverts et la vedette visible à distance. Rendre les protections, accès et appuis compatibles avec les tracés du plan.

Si un générateur d’images est disponible, fournis-lui ce brief, le plan et la maquette de la vue. Garde les illustrations qui respectent l’implantation et dont les volumes sont réalisables. Joins-les avec `usine previsualiser --illustration-accueil` et/ou `--illustration-parc`.

**Le Grand Rayon** · Quatre caddies sur le tapis → Cinq caddies, un étage de plus → Sept caddies au-dessus des allées → Neuf caddies autour de la pyramide → Onze caddies au sommet du rayon
