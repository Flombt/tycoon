# Billetterie de Lagon Tycoon · contrôle sur copie

[Protocole reproductible](README.md) · [Paramètres du bâtiment](billetterie.json)

**Verdict du bâtiment — REJETÉ.** La revue porte sur la version testée avec Blender 5.3.1, Unity 6000.2.13f1 et une parcelle de 14 × 7 m. Aucun changement de forme, de trajet ou de modèle. Pas de compilation Unity pendant cette revue. Ne pas employer ce rapport comme preuve pour un autre bâtiment.

| N1 | N2 | N3 | N4 | N5 |
| --- | --- | --- | --- | --- |
| ![Billetterie N1](n1.png) | ![Billetterie N2](n2.png) | ![Billetterie N3](n3.png) | ![Billetterie N4](n4.png) | ![Billetterie N5](n5.png) |

## Décision

Les agents ont produit 130 signalements de script et huit observations visuelles. Le chef a réuni neuf doublons, dont trois dépassements mesurés par deux agents. Il reste 10 bloquants, 61 points importants et 58 mineurs. Un signalement à vérifier ne prouve pas un défaut en jeu. Les points bloquants ci-dessous concernent le gabarit d’essai et les limites de la parcelle.

| ID | Niveau | Objet | Problème | Position XYZ (m) | Mesure | Gravité | Image | Correction proposée |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| P015 | 2 | jardiniere / arrivée 1 | Obstacle dans le gabarit du visiteur | -3.490 / -3.080 / 0.078 | Marge de -7.64 cm pour un rayon de 22.0 cm | BLOQUANT | [N2](n2.png) | Confirmer le gabarit et ajuster le trajet après accord. |
| P053 | 4 | Toiture.003 | Dépassement de l’emprise | -4.275 / -3.625 / 3.200 | Axe Y de 12.50 cm | BLOQUANT | [N4](n4.png) | Vérifier la référence d’implantation avant de modifier la forme. |
| P087 | 5 | Structure.009 | Dépassement de l’emprise | -7.040 / -3.200 / -0.060 | Axe X de 4.00 cm | BLOQUANT | [N5](n5.png) | Vérifier la référence d’implantation avant de modifier la forme. |
| P088 | 5 | Toiture.004 | Dépassement de l’emprise | -7.300 / -1.050 / 3.300 | Axe X de 30.00 cm | BLOQUANT | [N5](n5.png) | Vérifier la référence d’implantation avant de modifier la forme. |
| P089 | 5 | Toiture.004 | Dépassement de l’emprise | -4.612 / -3.737 / 3.300 | Axe Y de 23.75 cm | BLOQUANT | [N5](n5.png) | Vérifier la référence d’implantation avant de modifier la forme. |
| P091 | 5 | jardiniere.005 | Dépassement de l’emprise | -7.327 / -2.838 / 0.560 | Axe X de 32.73 cm | BLOQUANT | [N5](n5.png) | Vérifier la référence d’implantation avant de modifier la forme. |
| P107 | 5 | guichet.011 / sortie 1 | Obstacle dans le gabarit du visiteur | -4.775 / -1.297 / 1.065 | Marge de -6.50 cm pour un rayon de 22.0 cm | BLOQUANT | [N5](n5.png) | Confirmer le gabarit et ajuster le trajet après accord. |
| P110 | 5 | guichet.012 / sortie 2 | Obstacle dans le gabarit du visiteur | -3.165 / -1.297 / 1.065 | Marge de -6.50 cm pour un rayon de 22.0 cm | BLOQUANT | [N5](n5.png) | Confirmer le gabarit et ajuster le trajet après accord. |
| P113 | 5 | guichet.013 / sortie 3 | Obstacle dans le gabarit du visiteur | -1.555 / -1.297 / 1.065 | Marge de -6.50 cm pour un rayon de 22.0 cm | BLOQUANT | [N5](n5.png) | Confirmer le gabarit et ajuster le trajet après accord. |
| P117 | 5 | guichet.014 / sortie 4 | Obstacle dans le gabarit du visiteur | 0.055 / -1.297 / 1.065 | Marge de -6.50 cm pour un rayon de 22.0 cm | BLOQUANT | [N5](n5.png) | Confirmer le gabarit et ajuster le trajet après accord. |

## Portée

- 54 objets Blender, 294 paires, 29 jonctions prévues et 35 parcours sur 115 segments. Le niveau 1 présente aussi un risque aux épaules de 8,5 cm contre deux montants. Un déplacement virtuel de 12 cm laisse 3,5 cm aux épaules et seulement 1,13 cm au gabarit de circulation près de la caisse. Vérification requise en mouvement.
- Cinq niveaux, quatre transitions, 12 voisins avec cinq niveaux chacun, quatre côtés et quatre orientations par bâtiment donnent 19 200 implantations virtuelles. Les boîtes de volume se recouvrent dans 7 672 cas, celles du bâti dans 1 668. Ces essais de parcelles contiguës ne prouvent pas de collision sur le plan réel.
- 35 vues et 107 zooms examinés. Les images du dépôt montrent la caméra de chaque niveau. L’audit local produit toutes les vues et chaque localisation. Le test porte sur un bâtiment statique. Le scintillement et le mouvement des visiteurs restent à vérifier dans Unity.
- La tolérance de collision est de 1 cm. Le rayon est de 22 cm et la hauteur d’essai de 1,55 m. L’angle de caméra vaut 46° et le cap −11,5°. Les niveaux restent sous les budgets de 70 000 et 32 000 triangles.

## Relecture des images

- **Niveau 1.** Kiosque corail et entrée reconnaissables. La toile vue exactement par la tranche disparaît presque, ce qui explique le lambrequin isolé de profil. Le texte de l’enseigne est illisible à cette échelle.
- **Niveau 2.** Les deux guichets se distinguent sous l’auvent turquoise. Deux marques brunes visibles sur la toile concordent avec la traversée des montants. Vérifier les fanions noirs avec les matériaux Unity.
- **Niveau 3.** Trois caisses et un palmier identifiables. La jardinière droite se détache du plancher. Son appui sur le terrain reste à vérifier.
- **Niveau 4.** Les chapiteaux et le portail rayé changent la silhouette. Raccord sombre entre toit et pilier. Petits carrés noirs au socle à vérifier dans Unity.
- **Niveau 5.** La vague bleue se voit. Le cinquième guichet se distingue peu au zoom initial. Vérifier les ombres sur les feuilles et le contact avec la toile.

Relecture IA de 35 vues et 107 zooms. Comparaison avec la référence du parc. Pas de texture manifestement absente ou étirée. Éclairage de contrôle différent de celui du jeu. Le scintillement ne peut pas être confirmé sur des vues fixes.

<details><summary>Niveau 1 · autres contrôles</summary>

| ID | Niveau | Objet | Problème | Position XYZ (m) | Mesure | Gravité | Image | Correction proposée |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| P002 | 1 | Structure.001 | Recouvrement coplanaire partiel | -3.349 / -3.200 / 0.032 | 6 paire(s) · cumul 98 cm² · 4 entre matériaux distincts (66 cm²) | IMPORTANT | [N1](n1.png) | Vérifier la visibilité et le risque de scintillement avant toute modification des faces. |
| P004 | 1 | Structure / sortie 1 | Passage tangent au gabarit du visiteur | -0.550 / -0.821 / 0.592 | Marge latérale de 0.00 cm pour un rayon de 22.0 cm | IMPORTANT | [N1](n1.png) | Vérifier la largeur réelle du personnage en mouvement avant décision. |
| P006 | 1 | Structure | Gabarit des épaules dans un appui | -0.550 / -0.800 / 1.035 | 8.50 cm en ligne droite, pose neutre | IMPORTANT | [N1](n1.png) | Vérifier le passage animé dans Unity avant de proposer un détour. |
| P007 | 1 | Structure | Gabarit des épaules dans un appui | -0.550 / -2.050 / 1.035 | 8.50 cm en ligne droite, pose neutre | IMPORTANT | [N1](n1.png) | Vérifier le passage animé dans Unity avant de proposer un détour. |
| P123 | 1 | billetterie | Recouvrements possibles entre parcelles voisines | 1.950 / -2.880 / 2.170 | 268 / 3840 enveloppes, 44 du bâti · toboggans N5 côté -Y à 0° et 90° · 0.240 m · sommet proche | IMPORTANT | [N1](n1.png) | Confirmer le cas témoin sur les maillages avant de modifier un modèle. |
| P001 | 1 | Toiture | Sommets coïncidents entre pièces distinctes | -2.550 / -2.500 / 2.400 | 32 sommets supplémentaires dans une tolérance de 0.01 mm | MINEUR | [N1](n1.png) | Conserver les séparations de pièces et vérifier les coutures avant toute fusion. |
| P003 | 1 | Structure.001 / arrivée 1 | Axe des pieds sous la surface praticable | -3.319 / -3.240 / 0.100 | Écart vertical maximal de 2.14 cm | MINEUR | [N1](n1.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P005 | 1 | Structure.001 / sortie 1 | Axe des pieds sous la surface praticable | -0.562 / 0.950 / 0.090 | Écart vertical maximal de 1.49 cm | MINEUR | [N1](n1.png) | Contrôler la pose des pieds sur la marche dans Unity. |

</details>

<details><summary>Niveau 2 · autres contrôles</summary>

| ID | Niveau | Objet | Problème | Position XYZ (m) | Mesure | Gravité | Image | Correction proposée |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| P010 | 2 | Structure.002 | Recouvrement coplanaire partiel | -3.830 / -0.700 / 0.060 | 9 paire(s) · cumul 128 cm² · 8 entre matériaux distincts (80.01 cm²) | IMPORTANT | [N2](n2.png) | Vérifier la visibilité et le risque de scintillement avant toute modification des faces. |
| P011 | 2 | Structure.003 | Recouvrement coplanaire partiel | -4.799 / -3.200 / 0.032 | 6 paire(s) · cumul 98 cm² · 4 entre matériaux distincts (66 cm²) | IMPORTANT | [N2](n2.png) | Vérifier la visibilité et le risque de scintillement avant toute modification des faces. |
| P012 | 2 | Structure.002 / Toiture.001 | Intersection de surfaces à examiner | 0.550 / -2.021 / 2.678 | 58 couples de triangles BVH, 58 coupes franches | IMPORTANT | [N2](n2.png) | Examiner la jonction puis demander accord pour toute modification. |
| P013 | 2 | Structure.003 / jardiniere | Intersection de surfaces à examiner | -4.340 / -2.700 / 0.040 | 93 couples de triangles BVH, 93 coupes franches | IMPORTANT | [N2](n2.png) | Examiner la jonction puis demander accord pour toute modification. |
| P018 | 2 | Structure.002 / sortie 2 | Passage tangent au gabarit du visiteur | 0.390 / -2.180 / 0.050 | Marge latérale de -1.00 cm pour un rayon de 22.0 cm | IMPORTANT | [N2](n2.png) | Vérifier la largeur réelle du personnage en mouvement avant décision. |
| P124 | 2 | billetterie | Recouvrements possibles entre parcelles voisines | 0.453 / -2.520 / 2.280 | 276 / 3840 enveloppes, 44 du bâti · toboggans N5 côté -Y à 0° et 90° · 0.240 m · sommet proche | IMPORTANT | [N2](n2.png) | Confirmer le cas témoin sur les maillages avant de modifier un modèle. |
| P008 | 2 | Structure.002 | Bords libres sur des surfaces ouvertes | -3.680 / -2.075 / 1.380 | 44 arêtes sur 11 pièce(s) | MINEUR | [N2](n2.png) | Confirmer la fonction de surface mince ou proposer une fermeture si le volume doit être plein. |
| P009 | 2 | Toiture.001 | Sommets coïncidents entre pièces distinctes | -3.547 / -2.500 / 2.600 | 64 sommets supplémentaires dans une tolérance de 0.01 mm | MINEUR | [N2](n2.png) | Conserver les séparations de pièces et vérifier les coutures avant toute fusion. |
| P014 | 2 | Structure.003 / arrivée 1 | Axe des pieds sous la surface praticable | -3.425 / -3.240 / 0.100 | Écart vertical maximal de 6.04 cm | MINEUR | [N2](n2.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P016 | 2 | Structure.003 / sortie 1 | Axe des pieds sous la surface praticable | -2.812 / -2.368 / 0.090 | Écart vertical maximal de 4.92 cm | MINEUR | [N2](n2.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P017 | 2 | Structure.003 / arrivée 2 | Axe des pieds sous la surface praticable | -3.215 / -3.240 / 0.100 | Écart vertical maximal de 9.10 cm | MINEUR | [N2](n2.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P019 | 2 | Structure.003 / sortie 2 | Axe des pieds sous la surface praticable | 0.245 / 1.250 / 0.090 | Écart vertical maximal de 5.84 cm | MINEUR | [N2](n2.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P020 | 2 | Structure.003 / voie 3–11 | Axe des pieds sous la surface praticable | 3.500 / -3.240 / 0.100 | Écart vertical maximal de 10.00 cm | MINEUR | [N2](n2.png) | Contrôler la pose des pieds sur la marche dans Unity. |

</details>

<details><summary>Niveau 3 · autres contrôles</summary>

| ID | Niveau | Objet | Problème | Position XYZ (m) | Mesure | Gravité | Image | Correction proposée |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| P024 | 3 | Structure.004 | Recouvrement coplanaire partiel | -4.570 / -1.707 / 3.000 | 2 paire(s) · cumul 128 cm² · 1 entre matériaux distincts (80 cm²) | IMPORTANT | [N3](n3.png) | Vérifier la visibilité et le risque de scintillement avant toute modification des faces. |
| P025 | 3 | Structure.005 | Recouvrement coplanaire partiel | -5.249 / -3.200 / 0.032 | 6 paire(s) · cumul 98 cm² · 4 entre matériaux distincts (66 cm²) | IMPORTANT | [N3](n3.png) | Vérifier la visibilité et le risque de scintillement avant toute modification des faces. |
| P026 | 3 | Structure.005 / jardiniere.001 | Recouvrement coplanaire partiel | -5.320 / -2.737 / 0.083 | 1 paire(s) · cumul 180 cm² · 1 entre matériaux distincts (180 cm²) | IMPORTANT | [N3](n3.png) | Vérifier la visibilité et le risque de scintillement avant toute modification des faces. |
| P027 | 3 | palmier | Objet en dessous du sol | 6.163 / 2.568 / -0.055 | Enfoncement de 5.49 cm | IMPORTANT | [N3](n3.png) | Confirmer l’ancrage ou revoir la cote après accord. |
| P028 | 3 | palmier | Dépassement de l’emprise | 7.164 / 2.090 / 2.734 | Axe X de 16.39 cm | IMPORTANT | [N3](n3.png) | Vérifier la référence d’implantation avant de modifier la forme. |
| P029 | 3 | palmier | Dépassement de l’emprise | 6.489 / 3.729 / 2.671 | Axe Y de 22.85 cm | IMPORTANT | [N3](n3.png) | Vérifier la référence d’implantation avant de modifier la forme. |
| P030 | 3 | Portail.002 / Toiture.002 | Intersection de surfaces à examiner | 1.612 / -2.598 / 2.851 | 26 couples de triangles BVH, 26 coupes franches | IMPORTANT | [N3](n3.png) | Examiner la jonction puis demander accord pour toute modification. |
| P031 | 3 | Structure.005 / jardiniere.001 | Intersection de surfaces à examiner | -4.470 / -2.700 / 0.040 | 115 couples de triangles BVH, 108 coupes franches | IMPORTANT | [N3](n3.png) | Examiner la jonction puis demander accord pour toute modification. |
| P032 | 3 | jardiniere.002 | Aucun appui détecté dans le périmètre | 5.640 / -2.780 / 0.020 | Base à 2.00 cm du sol | IMPORTANT | [N3](n3.png) | Confirmer la suspension ou le point de fixation. |
| P038 | 3 | Structure.004 / sortie 3 | Passage tangent au gabarit du visiteur | 1.340 / -1.749 / 1.529 | Marge latérale de -1.00 cm pour un rayon de 22.0 cm | IMPORTANT | [N3](n3.png) | Vérifier la largeur réelle du personnage en mouvement avant décision. |
| P125 | 3 | billetterie | Recouvrements possibles entre parcelles voisines | -0.065 / -2.620 / 2.530 | 1444 / 3840 enveloppes, 52 du bâti · toboggans N5 côté -Y à 0° et 90° · 0.240 m · sommet proche | IMPORTANT | [N3](n3.png) | Confirmer le cas témoin sur les maillages avant de modifier un modèle. |
| P021 | 3 | Structure.004 | Bords libres sur des surfaces ouvertes | -4.630 / -1.725 / 1.530 | 44 arêtes sur 11 pièce(s) | MINEUR | [N3](n3.png) | Confirmer la fonction de surface mince ou proposer une fermeture si le volume doit être plein. |
| P022 | 3 | Toiture.002 | Sommets coïncidents entre pièces distinctes | -4.642 / -2.600 / 2.850 | 96 sommets supplémentaires dans une tolérance de 0.01 mm | MINEUR | [N3](n3.png) | Conserver les séparations de pièces et vérifier les coutures avant toute fusion. |
| P023 | 3 | palmier | Sommets coïncidents entre pièces distinctes | 5.966 / 2.430 / 3.250 | 179 sommets supplémentaires dans une tolérance de 0.01 mm | MINEUR | [N3](n3.png) | Conserver les séparations de pièces et vérifier les coutures avant toute fusion. |
| P033 | 3 | Structure.005 / arrivée 1 | Axe des pieds sous la surface praticable | -3.524 / -3.240 / 0.100 | Écart vertical maximal de 6.33 cm | MINEUR | [N3](n3.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P034 | 3 | Structure.005 / sortie 1 | Axe des pieds sous la surface praticable | -1.817 / 1.900 / 0.090 | Écart vertical maximal de 2.43 cm | MINEUR | [N3](n3.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P035 | 3 | Structure.005 / arrivée 2 | Axe des pieds sous la surface praticable | -2.563 / -2.584 / 0.090 | Écart vertical maximal de 4.95 cm | MINEUR | [N3](n3.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P036 | 3 | Structure.005 / sortie 2 | Axe des pieds sous la surface praticable | -0.430 / 1.900 / 0.090 | Écart vertical maximal de 2.43 cm | MINEUR | [N3](n3.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P037 | 3 | Structure.005 / arrivée 3 | Axe des pieds sous la surface praticable | -3.203 / -3.240 / 0.100 | Écart vertical maximal de 9.10 cm | MINEUR | [N3](n3.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P039 | 3 | Structure.005 / sortie 3 | Axe des pieds sous la surface praticable | 0.957 / 1.900 / 0.090 | Écart vertical maximal de 2.43 cm | MINEUR | [N3](n3.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P040 | 3 | Structure.005 / voie 3–11 | Axe des pieds sous la surface praticable | 3.500 / -3.240 / 0.100 | Écart vertical maximal de 10.00 cm | MINEUR | [N3](n3.png) | Contrôler la pose des pieds sur la marche dans Unity. |

</details>

<details><summary>Niveau 4 · autres contrôles</summary>

| ID | Niveau | Objet | Problème | Position XYZ (m) | Mesure | Gravité | Image | Correction proposée |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| P049 | 4 | Portail.003 | Recouvrement coplanaire partiel | 1.993 / -3.059 / 0.223 | 20 paire(s) · cumul 572.2 cm² · 20 entre matériaux distincts (572.2 cm²) | IMPORTANT | [N4](n4.png) | Vérifier la visibilité et le risque de scintillement avant toute modification des faces. |
| P050 | 4 | Structure.006 | Recouvrement coplanaire partiel | -6.090 / -1.707 / 3.200 | 2 paire(s) · cumul 128 cm² · 1 entre matériaux distincts (80 cm²) | IMPORTANT | [N4](n4.png) | Vérifier la visibilité et le risque de scintillement avant toute modification des faces. |
| P051 | 4 | Structure.007 | Recouvrement coplanaire partiel | -6.769 / -3.200 / 0.032 | 6 paire(s) · cumul 98 cm² · 4 entre matériaux distincts (66 cm²) | IMPORTANT | [N4](n4.png) | Vérifier la visibilité et le risque de scintillement avant toute modification des faces. |
| P052 | 4 | drapeau | Faces géométriquement doublées | 6.382 / -2.934 / 3.833 | 4 paire(s) · cumul 8634 cm² · même matériau | IMPORTANT | [N4](n4.png) | Vérifier la visibilité et le risque de scintillement avant toute modification des faces. |
| P054 | 4 | drapeau | Dépassement de l’emprise | 7.340 / -2.951 / 3.900 | Axe X de 34.00 cm | IMPORTANT | [N4](n4.png) | Vérifier la référence d’implantation avant de modifier la forme. |
| P055 | 4 | palmier.001 | Objet en dessous du sol | 6.490 / 2.697 / -0.055 | Enfoncement de 5.49 cm | IMPORTANT | [N4](n4.png) | Confirmer l’ancrage ou revoir la cote après accord. |
| P056 | 4 | palmier.001 | Dépassement de l’emprise | 8.024 / 2.376 / 2.698 | Axe X de 102.37 cm | IMPORTANT | [N4](n4.png) | Vérifier la référence d’implantation avant de modifier la forme. |
| P057 | 4 | palmier.001 | Dépassement de l’emprise | 6.385 / 4.034 / 2.910 | Axe Y de 53.39 cm | IMPORTANT | [N4](n4.png) | Vérifier la référence d’implantation avant de modifier la forme. |
| P058 | 4 | palmier.002 | Objet en dessous du sol | -6.468 / 2.977 / -0.055 | Enfoncement de 5.48 cm | IMPORTANT | [N4](n4.png) | Confirmer l’ancrage ou revoir la cote après accord. |
| P059 | 4 | palmier.002 | Dépassement de l’emprise | -8.177 / 3.679 / 3.267 | Axe X de 117.73 cm | IMPORTANT | [N4](n4.png) | Vérifier la référence d’implantation avant de modifier la forme. |
| P060 | 4 | palmier.002 | Dépassement de l’emprise | -6.815 / 4.569 / 3.310 | Axe Y de 106.95 cm | IMPORTANT | [N4](n4.png) | Vérifier la référence d’implantation avant de modifier la forme. |
| P061 | 4 | Portail.003 / Toiture.003 | Intersection de surfaces à examiner | 1.629 / -2.477 / 3.273 | 24 couples de triangles BVH, 24 coupes franches | IMPORTANT | [N4](n4.png) | Examiner la jonction puis demander accord pour toute modification. |
| P062 | 4 | Portail.003 / jardiniere.004 | Intersection de surfaces à examiner | 5.640 / -2.578 / 0.666 | 267 couples de triangles BVH, 267 coupes franches | IMPORTANT | [N4](n4.png) | Examiner la jonction puis demander accord pour toute modification. |
| P063 | 4 | Structure.007 / jardiniere.003 | Intersection de surfaces à examiner | -5.990 / -2.700 / 0.040 | 115 couples de triangles BVH, 108 coupes franches | IMPORTANT | [N4](n4.png) | Examiner la jonction puis demander accord pour toute modification. |
| P071 | 4 | Structure.006 / sortie 4 | Passage tangent au gabarit du visiteur | 1.720 / -1.830 / 0.100 | Marge latérale de -1.00 cm pour un rayon de 22.0 cm | IMPORTANT | [N4](n4.png) | Vérifier la largeur réelle du personnage en mouvement avant décision. |
| P073 | 4 | Toiture.003 / sortie 4 | Passage tangent au gabarit du visiteur | 1.720 / 0.180 / 0.100 | Marge latérale de -1.00 cm pour un rayon de 22.0 cm | IMPORTANT | [N4](n4.png) | Vérifier la largeur réelle du personnage en mouvement avant décision. |
| P127 | 4 | billetterie | Recouvrements possibles entre parcelles voisines | -0.225 / -3.625 / 2.990 | 2856 / 3840 enveloppes, 528 du bâti · toboggans N5 côté -Y à 0° et 90° · 0.625 m · sommet proche | IMPORTANT | [N4](n4.png) | Confirmer le cas témoin sur les maillages avant de modifier un modèle. |
| P041 | 4 | Portail.003 | Sommets coïncidents entre pièces distinctes | 1.960 / -2.750 / 4.136 | 126 sommets supplémentaires dans une tolérance de 0.01 mm | MINEUR | [N4](n4.png) | Conserver les séparations de pièces et vérifier les coutures avant toute fusion. |
| P042 | 4 | Portail.003 | Bords libres sur des surfaces ouvertes | 2.076 / -2.594 / 3.968 | 192 arêtes sur 48 pièce(s) | MINEUR | [N4](n4.png) | Confirmer la fonction de surface mince ou proposer une fermeture si le volume doit être plein. |
| P043 | 4 | Structure.006 | Bords libres sur des surfaces ouvertes | -6.150 / -1.725 / 1.630 | 44 arêtes sur 11 pièce(s) | MINEUR | [N4](n4.png) | Confirmer la fonction de surface mince ou proposer une fermeture si le volume doit être plein. |
| P044 | 4 | Toiture.003 | Sommets coïncidents entre pièces distinctes | -3.193 / -1.050 / 3.830 | 190 sommets supplémentaires dans une tolérance de 0.01 mm | MINEUR | [N4](n4.png) | Conserver les séparations de pièces et vérifier les coutures avant toute fusion. |
| P045 | 4 | drapeau | Sommets coïncidents entre pièces distinctes | 6.190 / -3.000 / 4.100 | 10 sommets supplémentaires dans une tolérance de 0.01 mm | MINEUR | [N4](n4.png) | Conserver les séparations de pièces et vérifier les coutures avant toute fusion. |
| P046 | 4 | drapeau | Bords libres sur des surfaces ouvertes | 6.765 / -2.994 / 3.650 | 20 arêtes sur 2 pièce(s) | MINEUR | [N4](n4.png) | Confirmer la fonction de surface mince ou proposer une fermeture si le volume doit être plein. |
| P047 | 4 | palmier.001 | Sommets coïncidents entre pièces distinctes | 6.729 / 2.687 / 3.250 | 179 sommets supplémentaires dans une tolérance de 0.01 mm | MINEUR | [N4](n4.png) | Conserver les séparations de pièces et vérifier les coutures avant toute fusion. |
| P048 | 4 | palmier.002 | Sommets coïncidents entre pièces distinctes | -6.687 / 3.186 / 3.650 | 179 sommets supplémentaires dans une tolérance de 0.01 mm | MINEUR | [N4](n4.png) | Conserver les séparations de pièces et vérifier les coutures avant toute fusion. |
| P064 | 4 | Structure.007 / arrivée 1 | Axe des pieds sous la surface praticable | -4.412 / -2.671 / 0.090 | Écart vertical maximal de 4.86 cm | MINEUR | [N4](n4.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P065 | 4 | Structure.007 / sortie 1 | Axe des pieds sous la surface praticable | -4.730 / -1.959 / 0.090 | Écart vertical maximal de 4.91 cm | MINEUR | [N4](n4.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P066 | 4 | Structure.007 / arrivée 2 | Axe des pieds sous la surface praticable | -3.492 / -3.240 / 0.100 | Écart vertical maximal de 6.33 cm | MINEUR | [N4](n4.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P067 | 4 | Structure.007 / sortie 2 | Axe des pieds sous la surface praticable | -1.407 / 2.200 / 0.090 | Écart vertical maximal de 2.86 cm | MINEUR | [N4](n4.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P068 | 4 | Structure.007 / arrivée 3 | Axe des pieds sous la surface praticable | -3.339 / -3.240 / 0.100 | Écart vertical maximal de 2.67 cm | MINEUR | [N4](n4.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P069 | 4 | Structure.007 / sortie 3 | Axe des pieds sous la surface praticable | -0.111 / 2.200 / 0.090 | Écart vertical maximal de 2.86 cm | MINEUR | [N4](n4.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P070 | 4 | Structure.007 / arrivée 4 | Axe des pieds sous la surface praticable | -3.189 / -3.240 / 0.100 | Écart vertical maximal de 9.00 cm | MINEUR | [N4](n4.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P072 | 4 | Structure.007 / sortie 4 | Axe des pieds sous la surface praticable | 0.412 / -2.019 / 0.090 | Écart vertical maximal de 4.94 cm | MINEUR | [N4](n4.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P074 | 4 | Structure.007 / voie 3–11 | Axe des pieds sous la surface praticable | 3.500 / -3.240 / 0.100 | Écart vertical maximal de 10.00 cm | MINEUR | [N4](n4.png) | Contrôler la pose des pieds sur la marche dans Unity. |

</details>

<details><summary>Niveau 5 · autres contrôles</summary>

| ID | Niveau | Objet | Problème | Position XYZ (m) | Mesure | Gravité | Image | Correction proposée |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| P083 | 5 | Portail.004 | Recouvrement coplanaire partiel | 1.993 / -3.059 / 0.223 | 26 paire(s) · cumul 1.317e+04 cm² · 26 entre matériaux distincts (1.317e+04 cm²) | IMPORTANT | [N5](n5.png) | Vérifier la visibilité et le risque de scintillement avant toute modification des faces. |
| P084 | 5 | Structure.008 | Recouvrement coplanaire partiel | -6.540 / -1.707 / 3.300 | 2 paire(s) · cumul 128 cm² · 1 entre matériaux distincts (80 cm²) | IMPORTANT | [N5](n5.png) | Vérifier la visibilité et le risque de scintillement avant toute modification des faces. |
| P085 | 5 | Structure.009 | Recouvrement coplanaire partiel | -6.969 / -3.200 / 0.032 | 6 paire(s) · cumul 98 cm² · 4 entre matériaux distincts (66 cm²) | IMPORTANT | [N5](n5.png) | Vérifier la visibilité et le risque de scintillement avant toute modification des faces. |
| P086 | 5 | drapeau.001 | Faces géométriquement doublées | 6.382 / -2.934 / 4.233 | 4 paire(s) · cumul 8634 cm² · même matériau | IMPORTANT | [N5](n5.png) | Vérifier la visibilité et le risque de scintillement avant toute modification des faces. |
| P090 | 5 | drapeau.001 | Dépassement de l’emprise | 7.340 / -2.951 / 4.300 | Axe X de 34.00 cm | IMPORTANT | [N5](n5.png) | Vérifier la référence d’implantation avant de modifier la forme. |
| P092 | 5 | palmier.003 | Objet en dessous du sol | 6.437 / 2.832 / -0.055 | Enfoncement de 5.48 cm | IMPORTANT | [N5](n5.png) | Confirmer l’ancrage ou revoir la cote après accord. |
| P093 | 5 | palmier.003 | Dépassement de l’emprise | 7.825 / 2.825 / 2.699 | Axe X de 82.46 cm | IMPORTANT | [N5](n5.png) | Vérifier la référence d’implantation avant de modifier la forme. |
| P094 | 5 | palmier.003 | Dépassement de l’emprise | 6.440 / 4.468 / 2.908 | Axe Y de 96.81 cm | IMPORTANT | [N5](n5.png) | Vérifier la référence d’implantation avant de modifier la forme. |
| P095 | 5 | palmier.004 | Objet en dessous du sol | -6.332 / 2.623 / -0.055 | Enfoncement de 5.49 cm | IMPORTANT | [N5](n5.png) | Confirmer l’ancrage ou revoir la cote après accord. |
| P096 | 5 | palmier.004 | Dépassement de l’emprise | -7.769 / 2.608 / 3.277 | Axe X de 76.92 cm | IMPORTANT | [N5](n5.png) | Vérifier la référence d’implantation avant de modifier la forme. |
| P097 | 5 | palmier.004 | Dépassement de l’emprise | -6.202 / 3.858 / 3.279 | Axe Y de 35.81 cm | IMPORTANT | [N5](n5.png) | Vérifier la référence d’implantation avant de modifier la forme. |
| P098 | 5 | Portail.004 / Toiture.004 | Intersection de surfaces à examiner | 1.459 / -2.925 / 3.000 | 24 couples de triangles BVH, 24 coupes franches | IMPORTANT | [N5](n5.png) | Examiner la jonction puis demander accord pour toute modification. |
| P099 | 5 | Portail.004 / jardiniere.006 | Intersection de surfaces à examiner | 5.651 / -2.575 / 0.690 | 267 couples de triangles BVH, 267 coupes franches | IMPORTANT | [N5](n5.png) | Examiner la jonction puis demander accord pour toute modification. |
| P100 | 5 | Structure.009 / guichet.010 | Intersection de surfaces à examiner | -5.495 / -1.150 / 0.090 | 48 couples de triangles BVH, 28 coupes franches | IMPORTANT | [N5](n5.png) | Examiner la jonction puis demander accord pour toute modification. |
| P101 | 5 | Structure.009 / guichet.012 | Intersection de surfaces à examiner | -2.921 / -1.180 / 0.060 | 46 couples de triangles BVH, 28 coupes franches | IMPORTANT | [N5](n5.png) | Examiner la jonction puis demander accord pour toute modification. |
| P102 | 5 | Structure.009 / guichet.014 | Intersection de surfaces à examiner | 0.807 / -1.180 / 0.060 | 48 couples de triangles BVH, 28 coupes franches | IMPORTANT | [N5](n5.png) | Examiner la jonction puis demander accord pour toute modification. |
| P103 | 5 | Structure.009 / jardiniere.005 | Intersection de surfaces à examiner | -6.440 / -2.700 / 0.040 | 85 couples de triangles BVH, 85 coupes franches | IMPORTANT | [N5](n5.png) | Examiner la jonction puis demander accord pour toute modification. |
| P104 | 5 | Toiture.004 / palmier.004 | Intersection de surfaces à examiner | -5.260 / 1.391 / 3.336 | 8 couples de triangles BVH, 8 coupes franches | IMPORTANT | [N5](n5.png) | Examiner la jonction puis demander accord pour toute modification. |
| P116 | 5 | guichet.013 / sortie 4 | Passage tangent au gabarit du visiteur | -0.595 / -1.730 / 1.035 | Marge latérale de 0.95 cm pour un rayon de 22.0 cm | IMPORTANT | [N5](n5.png) | Vérifier la largeur réelle du personnage en mouvement avant décision. |
| P119 | 5 | Structure.008 / sortie 5 | Passage tangent au gabarit du visiteur | 1.720 / -1.756 / 1.534 | Marge latérale de -1.00 cm pour un rayon de 22.0 cm | IMPORTANT | [N5](n5.png) | Vérifier la largeur réelle du personnage en mouvement avant décision. |
| P121 | 5 | Toiture.004 / sortie 5 | Passage tangent au gabarit du visiteur | 1.720 / 0.027 / 0.227 | Marge latérale de -1.00 cm pour un rayon de 22.0 cm | IMPORTANT | [N5](n5.png) | Vérifier la largeur réelle du personnage en mouvement avant décision. |
| P130 | 5 | billetterie | Recouvrements possibles entre parcelles voisines | -6.800 / -0.520 / 3.300 | 2828 / 3840 enveloppes, 1000 du bâti · toboggans N5 côté -X à 0° et 0° · 0.827 m · sommet proche | IMPORTANT | [N5](n5.png) | Confirmer le cas témoin sur les maillages avant de modifier un modèle. |
| P075 | 5 | Portail.004 | Sommets coïncidents entre pièces distinctes | 1.960 / -2.750 / 4.286 | 126 sommets supplémentaires dans une tolérance de 0.01 mm | MINEUR | [N5](n5.png) | Conserver les séparations de pièces et vérifier les coutures avant toute fusion. |
| P076 | 5 | Portail.004 | Bords libres sur des surfaces ouvertes | 2.076 / -2.594 / 4.118 | 192 arêtes sur 48 pièce(s) | MINEUR | [N5](n5.png) | Confirmer la fonction de surface mince ou proposer une fermeture si le volume doit être plein. |
| P077 | 5 | Structure.008 | Bords libres sur des surfaces ouvertes | -6.600 / -1.725 / 1.680 | 44 arêtes sur 11 pièce(s) | MINEUR | [N5](n5.png) | Confirmer la fonction de surface mince ou proposer une fermeture si le volume doit être plein. |
| P078 | 5 | Toiture.004 | Sommets coïncidents entre pièces distinctes | -3.484 / -1.050 / 4.056 | 190 sommets supplémentaires dans une tolérance de 0.01 mm | MINEUR | [N5](n5.png) | Conserver les séparations de pièces et vérifier les coutures avant toute fusion. |
| P079 | 5 | drapeau.001 | Sommets coïncidents entre pièces distinctes | 6.190 / -3.000 / 4.500 | 10 sommets supplémentaires dans une tolérance de 0.01 mm | MINEUR | [N5](n5.png) | Conserver les séparations de pièces et vérifier les coutures avant toute fusion. |
| P080 | 5 | drapeau.001 | Bords libres sur des surfaces ouvertes | 6.765 / -2.994 / 4.050 | 20 arêtes sur 2 pièce(s) | MINEUR | [N5](n5.png) | Confirmer la fonction de surface mince ou proposer une fermeture si le volume doit être plein. |
| P081 | 5 | palmier.003 | Sommets coïncidents entre pièces distinctes | 6.517 / 3.070 / 3.250 | 179 sommets supplémentaires dans une tolérance de 0.01 mm | MINEUR | [N5](n5.png) | Conserver les séparations de pièces et vérifier les coutures avant toute fusion. |
| P082 | 5 | palmier.004 | Sommets coïncidents entre pièces distinctes | -6.262 / 2.339 / 3.650 | 179 sommets supplémentaires dans une tolérance de 0.01 mm | MINEUR | [N5](n5.png) | Conserver les séparations de pièces et vérifier les coutures avant toute fusion. |
| P105 | 5 | Structure.009 / arrivée 1 | Axe des pieds sous la surface praticable | -5.660 / -2.150 / 0.090 | Écart vertical maximal de 5.00 cm | MINEUR | [N5](n5.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P106 | 5 | Structure.009 / sortie 1 | Axe des pieds sous la surface praticable | -5.632 / -1.988 / 0.090 | Écart vertical maximal de 4.87 cm | MINEUR | [N5](n5.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P108 | 5 | Structure.009 / arrivée 2 | Axe des pieds sous la surface praticable | -3.565 / -3.240 / 0.100 | Écart vertical maximal de 5.50 cm | MINEUR | [N5](n5.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P109 | 5 | Structure.009 / sortie 2 | Axe des pieds sous la surface praticable | -4.276 / -2.020 / 0.090 | Écart vertical maximal de 4.98 cm | MINEUR | [N5](n5.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P111 | 5 | Structure.009 / arrivée 3 | Axe des pieds sous la surface praticable | -3.430 / -3.240 / 0.100 | Écart vertical maximal de 5.50 cm | MINEUR | [N5](n5.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P112 | 5 | Structure.009 / sortie 3 | Axe des pieds sous la surface praticable | -0.912 / 2.484 / 0.090 | Écart vertical maximal de 3.26 cm | MINEUR | [N5](n5.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P114 | 5 | Structure.009 / arrivée 4 | Axe des pieds sous la surface praticable | -3.297 / -3.240 / 0.100 | Écart vertical maximal de 1.54 cm | MINEUR | [N5](n5.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P115 | 5 | Structure.009 / sortie 4 | Axe des pieds sous la surface praticable | 0.104 / 2.380 / 0.090 | Écart vertical maximal de 3.11 cm | MINEUR | [N5](n5.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P118 | 5 | Structure.009 / arrivée 5 | Axe des pieds sous la surface praticable | -3.170 / -3.240 / 0.100 | Écart vertical maximal de 7.78 cm | MINEUR | [N5](n5.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P120 | 5 | Structure.009 / sortie 5 | Axe des pieds sous la surface praticable | 0.807 / -1.988 / 0.090 | Écart vertical maximal de 4.88 cm | MINEUR | [N5](n5.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| P122 | 5 | Structure.009 / voie 3–11 | Axe des pieds sous la surface praticable | 3.500 / -3.240 / 0.100 | Écart vertical maximal de 10.00 cm | MINEUR | [N5](n5.png) | Contrôler la pose des pieds sur la marche dans Unity. |
| V006 | 5 | palmier.003 | Taches sombres dans le feuillage | À vérifier | Observation visuelle | MINEUR | [N5](n5.png) | Vérifier sur la caméra Unity avant toute retouche. |
| V008 | 5 | Billetterie | Le cinquième guichet se distingue peu du niveau 4 à la taille initiale | À vérifier | Observation visuelle | MINEUR | [N5](n5.png) | Vérifier sur la caméra Unity avant toute retouche. |

</details>

Empreinte de la source contrôlée en SHA-256 · `82313c8667b1c461204bd104da25aefd0ea7cae034ee3dd2c79f729f7e5f3c9b`
