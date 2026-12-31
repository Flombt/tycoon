# Revue des 31 captures intermédiaires

Ce relevé précède les derniers changements. Les montants finaux du ×3 ne sont plus préfixés par « + ». Le joyau et le solde remplacent l’horloge dans le bandeau de retour. Le réglage des offres rejoint les autres réglages. La croix remplace les commandes de retour redondantes. Les centimes restent exacts et les prix de démonstration sont désactivés dans la partie normale. [Captures actuelles](../../.agents/skills/idle-game-factory/references/commerce.md).

14 captures en 360 × 640 avec texte agrandi, 17 en 390 × 844. Toutes ont été ouvertes. Coordonnées en pixels, depuis le coin haut gauche.

**Aucune anomalie bloquante.** Aucun texte coupé dans les fenêtres du commerce, aucun sous-titre explicatif, aucune conversion approximative en euros. Une correction compte vraiment : le « + » de l'écran « Tripler les gains ».

Sur la dernière passe, les vues 360 × 640 avec texte agrandi montrent aussi les totaux de 987 654 321,99 à 2 962 962 965,97 et le solde de 1 250 joyaux. Les montants, le titre « Gains ×3 » et la croix restent lisibles. Ces vues complètent le relevé initial qui suit.

## Anomalies initiales

| Nº | Capture et zone | Constat | Gravité | Correctif |
|---|---|---|---|---|
| 1 | 360 `Triple`, montant (90–275, 275–308) | « +8 475,93 » annonce plus que ce qui sera ajouté : 2 825,31 sont déjà versées. `Prime` affiche le même total sans « + » | Moyenne | Sur cet écran seulement, afficher « 8 475,93 » sans « + » |
| 2 | 360 `Prime`, 390 `Retour`, en-tête | Le ×3 coûte des joyaux, mais le solde n'apparaît pas. Dans `Retour`, le ×3 est gris sans que l'on voie les 10 joyaux restants. `Boutique`, `Change` et `Triple` montrent ce solde | Moyenne | Dans `Page`, montrer le joyau et le solde aussi pour l'écran `absence`, à la place de l'horloge. Aucun texte à ajouter |
| 3 | 360 `Prime` et `Triple`, montants | Les centimes (2 825,31) chargent les lignes. Tous les autres montants visibles sont entiers | Faible | Arrondir la base à la pièce inférieure avant de la verser. Perte maximale : 0,99 pièce |
| 4 | 360 `Boutique`, `Cadeau`, `Choix` (29–331, 479–523) ; 390 `Boutique`, `Lots` (32–358, 595–643) | « Offres visibles » occupe toute la largeur pour un réglage rare et se lit comme une information, pas comme un bouton | Faible | Déplacer ce choix dans Réglages, sur une ligne « Offres » avec la pastille Oui / Non déjà utilisée |
| 5 | 360 `Achat`, `Change`, `Triple`, bouton « Retour » | La croix et « Retour » font la même chose sur le même écran | Faible | Retirer « Retour » de ces trois écrans et garder la croix. Garder « Passer » et « Interrompre » |
| 6 | 390 `Lots`, boutons de prix (237–353) | 0,49 €, 1,89 € et 5,29 € sont affichés mais gris : sur PC, l'achat est impossible | Faible | Sur PC, hors essai, masquer les trois lignes de lots |
| 7 | 390 `Accueil` et autres vues de la carte, boutons du bas | « Carnet » finit à 1 pixel de l'encoche droite, « Pistes » à 2 pixels | Faible | Élargir chaque bouton de 6 pixels vers la gauche |
| 8 | 360 `Reglages`, onglet du titre (90, 225) | Un pixel bleu isolé perce le fond blanc sous le second « g » | Très faible | Descendre le fond de l'onglet d'un pixel, ou dessiner le fond d'une seule pièce |

À noter pour le kit : `Reglages` contient « Appeler un bus de 200 visiteurs ». Cette commande ne doit pas passer dans les autres jeux.

## Points demandés

**Nouveau joyau : lisible partout.** Il se reconnaît à 20, 24, 26 et 34 pixels, sur fond crème, blanc, gris, violet et bleu. Sur l'onglet bleu actif, ses facettes basses se rapprochent du fond, mais le contour foncé et le reflet le détachent. Rien à changer.

**Hiérarchie ×1, ×2, ×3 : claire.** Le ×2 est bleu avec le symbole de lecture, le ×3 violet avec le joyau et son prix, « Garder mes gains » vert. Les deux totaux sont alignés. Le choix gratuit reste aussi visible que les autres.

**Essai et paiement réel : bien séparés.** En essai, la boutique affiche « Essai » au lieu d'un prix, puis « Achat d'essai » et « Simuler l'achat ». La carte montre « ∞ Essai ». Hors essai, les prix sont en euros.

**Contrastes mesurés sur les captures : tous au-dessus de 4,5.** Texte gris du ×3 indisponible 4,6 ; prix gris 4,6 ; boutons verts 4,7 ; bouton vidéo 5,9 ; bouton violet 8,3.

**Suite des soldes : cohérente.** En 360 × 640 : 110 joyaux, 115 après le cadeau, 90 après l'échange de 25, 65 après le ×3 à 25.

## Impossible à conclure avec ces captures

| Question | Capture à produire |
|---|---|
| Grands montants. Le plus grand visible est 17 280. D'après les largeurs mesurées et les tailles de repli du code, 999 999 999,99 devrait tenir | 360 × 640 agrandi, `Prime`, `Triple` et `Boutique` avec une base d'environ 987 654 321,99 |
| Titre « Tripler les gains » avec un solde de trois chiffres ou plus. Il finit à 286 et la croix commence à 296 : avec 100 joyaux, il risque d'être coupé | 360 × 640 agrandi, `Triple` avec 1 250 joyaux. Si le titre est coupé, écrire « Tripler » |
| Paiement réel sur téléphone : prix fournis par le magasin, attente, refus | Captures sur un compte de test Android |
| Vidéo indisponible : aspect du ×2 gris | `Retour` sans vidéo prête |
| Message après un achat d'essai, après le cadeau et après « Offres masquées » | Une capture de chaque message |
| Zones tactiles, défilement, animations, encoche de l'écran | Essai sur appareil |
