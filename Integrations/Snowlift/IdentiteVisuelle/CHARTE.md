# Charte · Snow Life Tycoon

## Identité

Le fauteuil suspendu représente l’installation que le joueur construit, améliore et fait fonctionner. Le signe se construit autour de la ligne du câble, d’une suspente courte, d’un arceau ouvert, d’une barre et d’une assise. Pour les visuels de marque, la diagonale monte vers la droite. La neige et la station sont exprimées par la lumière et les couleurs. L’icône de lancement est une signature. Les scènes, personnages et bâtiments complets ont leur place dans les captures et visuels de campagne.

## Couleurs

| Couleur | Valeur sRGB | Usage |
| --- | --- | --- |
| Encre | `#17354A` | Légendes, contours de devise, symboles sur fond clair. Valeur reprise du HUD. |
| Neige | `#F5FAFF` | Arceau et câble sur cobalt, signes sur fond sombre. |
| Crème | `#FFF9EC` | Solde, commandes et fiche claire. Valeur reprise du HUD. |
| Cobalt | `#1958C5` | Fond de marque de C, panneaux et mise en avant. |
| Nuit alpine | `#10284F` | Fond sombre de C. |
| Glacier | `#BFE5FA` / `#75A9ED` | Champ clair de B / dossiers en relief de C. |
| Orange laque | `#FF794D` | Accent d’assise et remontées. Variante encre chaude sur fond pâle `#C4492E`. |
| Tranche orange | `#BA3E2A` | Volume bas de l’assise C. |
| Pin | `#23684F` | Réussite associée à la coche ou à un court libellé. |
| Or | `#FFBB23` | Pièce circulaire et états liés à la monnaie ordinaire. |
| Cyan | `#32DFDE` | Joyau à facettes et son contour encre. |
| Terre cuite | `#A73531` | Erreur ou action destructive, avec libellé explicite. |

Encre sur crème **12,17:1**, neige sur cobalt **6,17:1**, neige sur nuit **13,90:1**, encre sur cyan **7,75:1**, encre sur or **7,53:1**. L’orange sur cobalt forme un accent visuel à **2,50:1**. Sur C, la barre et l’arceau blancs, qui portent la reconnaissance, dépassent 6:1. L’orange seul convient à une surface de décoration. Réserver les paires qui dépassent **4,5:1** aux textes courants et **3:1** aux limites et signes nécessaires à la compréhension.

## Construction du signe

| Paramètre | Règle |
| --- | --- |
| Toile | Carré 256 unités sur le master SVG, export 1024 px. Fond à bord perdu. |
| Proportion | Mesurer largeur et hauteur sur le sujet entier. Dans C, le câble occupe environ 68 % de la largeur. L’assise est légèrement sous le centre, le vide au-dessus assure la séparation. |
| Inclinaison | Câble et assise montent dans le même sens. Pour C, pente de 19 % sur le câble et d’environ 13 % sur l’assise. |
| Traits | Câble 13 unités, barre 8 unités dans C. Extrémités rondes. A utilise des traits de 13 à 19 unités. |
| Rayons | Assise C arrondie par les courbes du tracé. À l’interface, rayon de 12 unités pour une commande de 44, 16 pour une carte et 22 pour une fiche autonome. Apple et Android appliquent leurs propres rayons à l’icône. |
| Profondeur | C utilise une tranche dessinée et un décalage d’environ 8 unités bord droit. B utilise une clé large, un rebond froid et un liseré modéré. Une ombre d’interface est limitée à un seul niveau (0/2/6 unités, encre 18 % maximum), à supprimer dans les signes fonctionnels. |
| Variantes | Conserver câble, suspente, arceau et assise. Réduire les facettes en monochrome puis vérifier les contreformes autour de la barre. Adapter les couleurs de fond ou de sujet selon le mode. |
| Zone de sécurité | En statique, préserver des marges sur chaque bord et contrôler un masque rond et un carré arrondi. Sur Android, placer le motif centré dans 66 dp sur des couches de 108 dp. Éprouver le câble et la suspente au bord du cercle. |

## Pictogrammes fonctionnels

Chaque source occupe `viewBox="0 0 24 24"`. Tracer dans une zone d’environ **18 × 18** centrée, avec **1,8 unité** de trait, bouts et jonctions arrondis. Réserver une marge d’environ **2 unités après contour**. Arrondir les cadres de 16 unités de côté avec un rayon de **3 unités**. Un décalage optique inférieur à 1 unité est autorisé pour équilibrer flèches et profils. Garder les espaces les plus fins dégagés à la taille réelle, notamment entre les roues, les têtes et les pointes des couverts.

| Famille | Signification et emploi |
| --- | --- |
| Devises | Pièce or ronde pour la monnaie courante. Joyau cyan à facettes pour la devise premium. Placer le nombre après le signe et donner un nom accessible à la devise. |
| Visiteurs | Buste seul pour une personne, deux bustes pour un groupe. Les distinguer de la capacité totale par le libellé. |
| Installations | Chalet pour bâtiment générique, couverts pour restaurant, lacet de piste, panneau Parking. Grue pour construire et flèche verticale pour améliorer une installation existante. |
| Transports | Fauteuil suspendu, voiture basse et navette haute, à différencier par le volume du toit et la relation au sol. |
| Statistiques | Barres pour ouvrir les mesures, courbe ascendante pour les revenus, chrono pour une durée. |
| Commandes | Curseurs de réglage, haut-parleur, retour, fermer, valider, informations, recentrer et carnet. Associer les noms accessibles aux actions et différencier les états par forme ou texte. |

Icône ordinaire **20–24 unités**, jusqu’à **26–34** pour les devises ou les commandes principales. **16 unités** servent aux actions simples et à la comparaison, pas aux groupes, aux couverts ou au télésiège utilisé seul. Les cibles interactives mesurent au moins **44 × 44 unités UI** dans les maquettes, indépendamment du dessin. À 24 unités, laisser environ 8 unités entre le signe et son libellé. Pour le thème sombre, appliquer la couleur neige aux contours mono. Les devises gardent leur accent avec un contour adapté au fond. Les éléments d’interface conservent la police du jeu et des chiffres tabulaires si la police le permet.

## Revue

Examiner chaque piste à 16, 32, 48, 64, 128, 512 et 1024 px. À 16 px, contrôler d’abord l’installation et la continuité de la suspente. Dès 32 px, les deux marques de dossier de A et C commencent à distinguer le fauteuil d’un simple bloc. Au format natif, inspecter raccords, bords et obliques. Les planches testent les teintes et deux types de grille d’accueil. Elles ne reproduisent pas les effets matériels du système.
