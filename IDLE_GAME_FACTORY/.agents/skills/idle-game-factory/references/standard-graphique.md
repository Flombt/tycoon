# Standard graphique des jeux Tycoon

Appliquer ce standard dès le concept de chaque jeu et lors d’une refonte d’identité. Les contraintes du mandat et les valeurs établies du jeu déterminent le style final.

## Identifier le sujet

1. Relever une installation emblématique réellement visible et exploitable. Observer une capture du jeu, un modèle ou une source de son interface. Conserver la morphologie ou le geste qui permet de la reconnaître à petite taille.
2. Examiner des références publiques de la même catégorie. Évaluer l’emprise du sujet, la lisibilité à petite taille, les contrastes et la différence avec les captures de jeu. Consigner les principes retenus et les liens.
3. En cas de création ou de refonte d’identité, présenter trois pistes originales éditables. Une piste en formes simples, une en volume stylisé et une intermédiaire permettent de comparer lisibilité et fidélité au projet. Obtenir le choix artistique avant de remplacer les actifs en service.

## Construire les sources

| Élément | Règle de départ |
| --- | --- |
| Icône de lancement | Toile carrée 1024 px, une silhouette dominante et un fond à bord perdu. Construire sur une grille explicite, faire porter la reconnaissance à la forme et réserver les détails de décor aux visuels magasin. Le fond, le motif et la profondeur restent éditables séparément. |
| Palette | Nommer les couleurs par usage. Fournir teintes de surface, d’encre, d’accent, d’état et de devise, avec valeurs sRGB. Coordonner les ressources avec les couleurs du jeu. Différencier les significations par forme ou étiquette en plus de la couleur. |
| Pictogrammes | Grille SVG 24 × 24. Zone utile proche de 18 × 18. Trait de 1,8 unité, extrémités et jonctions arrondies. Employer une marge optique de 2 unités et un rayon de 3 sur les cadres de 16 unités. Ajuster optiquement par famille. Prévoir une version monochrome. |
| Interface mobile | Tracer à 20–24 unités en usage courant et viser une cible de 44 × 44 unités UI au minimum. Les valeurs 16 et 48 servent à la revue des petites et grandes tailles. Montrer les actions importantes avec un libellé et un nom accessible. Viser 3:1 pour les signes fonctionnels et 4,5:1 pour le texte courant. |
| Lumière et volumes | Utiliser un plan de lumière simple, des volumes lisibles sans texture et une ombre motivée au plus. Donner priorité aux contreformes et à la silhouette. |

Une charte par jeu fixe les proportions exactes, la palette, les états, les épaisseurs, les rayons, les ombres et la famille des signes. Pour les sources, fournir SVG éditables ou scène 3D avec objets, matériaux et caméra nommés. Placer les sources, les exports et la revue dans un dossier distinct des assets Unity actifs pendant l’approbation.

## Vérifier et livrer

- Examiner **16, 32, 48, 64, 128, 512 et 1024 px** sur clair et sombre, puis en grille d’accueil avec des icônes voisines. Tester un cercle et un carré arrondi, vérifier le monochrome, puis comparer avec les visuels de jeu. Examiner les signes à leur taille réelle dans une fiche de gestion. Consigner un échec observé et la correction lorsqu’une itération est nécessaire.
- Vérifier les exports Google Play en **512 × 512**, PNG sRGB 32 bits carré, au maximum **1 024 Ko**. Pour le lanceur Android, vérifier les couches en **108 dp**, leur sujet dans la zone de sécurité de **66 dp** et les calques fond, premier plan et monochrome. [Google Play](https://developer.android.com/distribute/google-play/resources/icon-design-specifications) · [Android](https://developer.android.com/develop/ui/compose/system/icon_design_adaptive)
- Vérifier le master iOS de **1024 × 1024** et les apparences avec les outils Apple. Fournir au minimum les couches prêtes pour Icon Composer et, si retenu, le catalogue Xcode. Examiner les éventuels effets de matière, le mode sombre et le mode teinté sur des outils Apple avant distribution. [Apple HIG](https://developer.apple.com/design/human-interface-guidelines/app-icons/) · [Icon Composer](https://developer.apple.com/documentation/xcode/creating-your-app-icon-using-icon-composer)
- Identifier quelles épreuves sont simulées, lesquelles sont natives et le choix artistique à valider. Versionner le dossier approuvé selon le [contrôle Git](../../../../validation/equipe/GIT.md).

Le dossier Snow Life Tycoon fournit le cas complet, les mesures et les sources éditables. [Dossier de référence dans le dépôt Tycoon](https://github.com/Flombt/tycoon/tree/main/Integrations/Snowlift/IdentiteVisuelle)
