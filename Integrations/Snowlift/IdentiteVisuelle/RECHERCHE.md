# Recherche · Snow Life Tycoon

## Échantillon du marché

Lecture des visuels présents dans les fiches publiques, du plus proche thématiquement aux repères généraux de gestion. Examen du sujet, de la silhouette et des masses couleur sur fiche et après réduction. Les images du marché sont restées des références d’analyse.

| Référence | Observations visuelles | Décision pour Snow Life |
| --- | --- | --- |
| [Ski Resort: Idle Tycoon](https://apps.apple.com/us/app/ski-resort-idle-tycoon/id1592079752) | Écusson alpin fait de peaks blancs, titre jaune très présent, ciel bleu pâle. La chaleur du jaune distingue le thème hivernal. En réduction, le bloc de lettres domine et les mots secondaires se perdent. | Garder le contraste chaud/froid et faire porter la reconnaissance par un équipement précis. |
| [Idle Theme Park – Tycoon Game](https://apps.apple.com/us/app/idle-theme-park-tycoon-game/id1460772578) | Une carte dense de manèges saturés, titre central jaune et plage corail au pied. La diversité des attractions promet un parc riche. Les zones de couleur et la typographie rivalisent en très petit. | Réserver la diversité visuelle aux captures magasin. Donner à l’icône une seule installation et un fond uni. |
| [Tiny Tower](https://apps.apple.com/us/app/tiny-tower-tap-idle-evolution/id422667065) | Visuel de fiche observé avec un personnage pixel art posé devant une masse sombre rouge. Le personnage reste identifiable grâce au visage clair. La saison et le personnage peuvent prendre le dessus sur la promesse de construction. | Adopter un motif stable, suffisamment représentatif pour demeurer le même d’une saison à l’autre. |
| [Pocket City 2](https://apps.apple.com/us/app/pocket-city-2/id1533709428) | Silhouette compacte en blocs géométriques isométriques, encrage épais, cyan et verts sur bleu clair. La petite grille urbaine se lit en masses, puis les divisions et le chiffre deviennent secondaires. | Utiliser la projection et les aplats de tranche comme indices de simulation, avec une seule hiérarchie. |

## Lecture du projet

| Source de projet | Ce que l’on retrouve dans le système proposé |
| --- | --- |
| `Snow_Life_Tycoon/Projet Unity/Création 3D/FBX/SV_ChairliftSeat.fbx`, `SV_LiftPylon.fbx`, `SV_ChairliftTerminal.fbx` et panorama de la carte | Remontée constituée d’un axe de câble, d’une suspente et d’un fauteuil, entourée de lignes de pistes. L’icône reprend cette mécanique et l’inclinaison vers le haut à droite dans A et C. Les maillages de B sont neufs. |
| Panorama de la station et captures `Descente.png`, `Carte.png`, `Réglages` | Neige claire en ombre bleue, résineux sombres, bois chaud, accents orange, toits bleus. Les fiches en bleu et crème offrent déjà un contraste fort dans une vue isométrique. Le système garde ces repères et réduit le décor à un fond de couleur. |
| `ValleyHud.uss`, `HudIcon.cs`, panneau Forfait dans `ValleyHud` | Encre `#17354A`, crème `#FFF9EC`, accent jaune de focus, boutons à coins arrondis. L’encre et la crème sont conservées comme valeurs de référence. Les nouveaux pictogrammes conservent une silhouette propre sur les fonds d’interface existants. |
| `TradeArt.cs` | Pièce or et joyau cyan à facettes. Les devises restent séparées simultanément par leur forme et leur couleur, avec un nombre placé à côté. |
| `Via_Ferrata_Tycoon/Jeu/Assets/Tycoon/UI/Hud.uxml` et `Hud.uss` | Conventions des commandes et teintes partagées. Le standard réutilise la grille et la hiérarchie, chaque jeu choisit son emblème et sa palette thématique. |

L’ouverture des trois FBX dans Blender confirme l’assemblage du fauteuil en 14 maillages, dont cadre, accoudoirs et dossier, ainsi que les traverses du pylône et les poulies de la gare. Ces formes motivent la séparation nette entre câble, suspente et siège dans les trois pistes. Le pylône et la gare sont écartés de l’icône pour libérer la silhouette du fauteuil.

## Exigences vérifiées

- Apple préconise un sujet reconnaissable, peu d’éléments, une identité constante entre apparences et des couches de 1024 px pour iPhone et iPad. Les mesures de la charte sont des choix du projet. Les formes sont sur une toile carrée et le système réalise le masquage. [Human Interface Guidelines · App icons](https://developer.apple.com/design/human-interface-guidelines/app-icons/)
- Pour Xcode, le catalogue peut inclure les variantes sombre et teintée. Les couches SVG ou PNG sont importables dans Icon Composer et la configuration du verre et des apparences se réalise dans cet outil. [Catalogue Xcode](https://developer.apple.com/documentation/xcode/configuring-your-app-icon) · [Préparer une icône dans Icon Composer](https://developer.apple.com/documentation/xcode/creating-your-app-icon-using-icon-composer)
- Google Play attend un carré 512 × 512 en PNG 32 bits sRGB, au maximum 1 024 Ko. Play produit ses coins et son ombre. Le lanceur Android utilise un autre jeu d’actifs, en 108 dp avec le motif important dans la zone centrale de sécurité de 66 dp et une couche monochrome pour le thème. [Spécifications Google Play](https://developer.android.com/distribute/google-play/resources/icon-design-specifications) · [Play Console](https://support.google.com/googleplay/android-developer/answer/9866151) · [Icônes adaptatives Android](https://developer.android.com/develop/ui/compose/system/icon_design_adaptive)
- Pour les commandes, l’objectif interne est un contraste de 3:1 pour les signes fonctionnels et 4,5:1 pour les textes courants. La couleur accompagne une forme ou un libellé porteur d’information. [W3C · Contraste non textuel](https://www.w3.org/WAI/WCAG22/Understanding/non-text-contrast.html) · [W3C · Contraste minimum](https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html)
