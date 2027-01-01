# Boutique, retours et offres de visite

Ces réglages constituent une hypothèse de départ, à mesurer dans le jeu produit. Toute la progression du parc reste accessible gratuitement. Le joueur peut masquer les propositions. Sur Windows, les vidéos sont des démonstrations annulables et les commandes simulées sont réservées au profil Essai.

Consulter les [15 cas classés de correction et de prévention](../../../../validation/commerce/corrections/README.md) pendant la conception et avant la vérification du jeu.

## Barème de départ

| Objet | Coût | Résultat |
| --- | --- | --- |
| Bienvenue | Une fois | 10 joyaux |
| Cadeau | 5 minutes actives par jour UTC | 5 joyaux |
| Petit lot | 0,49 € | 25 joyaux |
| Lot moyen | 1,89 € | 100 joyaux |
| Grand lot | 5,29 € | 300 joyaux |
| Petit échange | 25 joyaux | 10 minutes de recettes ordinaires |
| Échange moyen | 70 joyaux | 30 minutes |
| Grand échange | 125 joyaux | 60 minutes |
| Visite thématique | Vidéo facultative | 90 secondes de recettes ordinaires |
| Car de groupe | Vidéo facultative | 30 visiteurs effectivement simulés, arrêt préalablement acheté et ouvert |

Pour un échange, le taux de référence évolue toutes les deux minutes de jeu d'un cinquième de l’écart avec la recette ordinaire récente. Retenir la plus petite valeur entre cette référence et le taux récent, avec un plancher d’ouverture. La simple consultation de la boutique ne change jamais le cours. En cas de retour répété avant validation, conserver le meilleur supplément disponible et son coût d'origine, sans cumuler les multiplicateurs. Les bases déjà acquises restent sur le compte. [Simulations et tests de reprise](../../../../validation/commerce/README.md).

Le prix par joyau diminue d'environ 3,6 % puis 10,0 % par rapport au petit lot. Les deux grands échanges rendent environ 7 % et 20 % de pièces supplémentaires par joyau. Les prix en euros sont les cibles de configuration. Le magasin réel fournit les prix localisés. Une offre sans prix réel reste désactivée. Le code de référence se trouve dans [GuestWallet.cs](../../../../../MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Core/GuestWallet.cs).

## Retour sur le jeu

Soit R la recette ordinaire par minute et t le nombre de minutes écoulées, plafonné à 120. La base vaut 0,20 × R × t. Le jeu crédite automatiquement cette base et ne propose de supplément qu'à partir de 30 minutes et d'un revenu positif. Une action rapporte uniquement la différence avec la base déjà acquise. Le coût du ×3 est de 5 joyaux par tranche de 12 minutes entamée, entre 15 et 50.

| Absence | Base gratuite | Total vidéo | Total ×3 | Coût du ×3 | Jours de cadeaux |
| --- | --- | --- | --- | --- | --- |
| 29 min | 5,8 R | — | — | — | — |
| 30 min | 6 R | 12 R | 18 R | 15 | 3 |
| 60 min | 12 R | 24 R | 36 R | 25 | 5 |
| 90 min | 18 R | 36 R | 54 R | 40 | 8 |
| 120 min | 24 R | 48 R | 72 R | 50 | 10 |
| 8 h | 24 R | 48 R | 72 R | 50 | 10 |

À 1 h, le ×3 donne 12 minutes de plus que la vidéo, pour 25 joyaux qui valent normalement 10 minutes dans la boutique. L'avantage est limité à la reprise. Même en ×3, la somme reste à 60 % du revenu actif au maximum. Avec 10 joyaux initiaux puis 5 par jour, le premier ×3 d'une heure arrive au troisième cadeau. Ensuite, il faut cinq nouveaux cadeaux. En 30 jours assidus, 160 joyaux permettent au plus six ×3 d'une heure ou trois de deux heures si le joueur ne fait aucun autre achat. Les tranches créent de petits écarts de valeur. Mesurer les choix au-dessus et au-dessous de chaque seuil avant d'ajuster un jeu en production.

## Fréquence et présentation

La première visite devient possible après 24 secondes sur une carte dégagée. Le car devient éligible après 3 minutes seulement si l’arrêt de bus a été acheté et ouvert, et si ses places sont disponibles ; vérifier à l'affichage, au lancement et au rappel vidéo. Une seule offre illustrée et détaillée est affichée au maximum 5 minutes, avec gain et compte à rebours lisibles. Après consommation, expiration ou refus, attendre 5 minutes avant toute nouvelle offre (délai commun). Une publicité est toujours facultative ; sans fournisseur disponible, ne pas afficher de fausse vidéo ni bloquer la progression. Attendre la place disponible et la disponibilité de la vidéo. Ne pas interrompre un achat ou le suivi d'une personne.

Sur la carte, mettre le joyau dans le portefeuille en haut et limiter le bord droit à une seule action temporaire compacte (74 × 74 unités de référence). La fiche d’offre, centrée et ivoire, ne dépasse pas 76 % de largeur (292 unités), utilise une illustration 3D générée et propre au thème, et contient un unique bouton vidéo avec le gain exact et la contrepartie. Pas de bouton Passer ni de croix massive ; croix discrète (cible de 44 unités), toucher au-dessus ou au-dessous ferme et refuse l'offre. [Référence visuelle Snowlift](../../../../../Integrations/Snowlift/OffresPremium/reference-offres.jpg). Afficher l'objet thématique dans le jeu dès la zone de départ. Conserver les quantités, le prix exact de l'action, la validation et la sortie. Supprimer la phrase qui réexplique le gain, le solde en pied de carte et les conversions supposées. Une capture normale et une capture agrandie doivent permettre de choisir d'un seul regard.

| Boutique | Reprise après une heure | Arrivée du groupe |
| --- | --- | --- |
| ![Pièces et joyaux](captures/commerce/boutique.png) | ![Gains au retour](captures/commerce/retour.png) | ![Car à la station](captures/commerce/car.png) |

| Montagne | Parc aquatique | Fête foraine |
| --- | --- | --- |
| ![Hélicoptère](captures/commerce/heliport.png) | ![Chariot](captures/commerce/bouees.png) | ![Roulotte](captures/commerce/parade.png) |

## Ce qu'indiquent les références

- [Idle Miner Tycoon, Instant Cash](https://kolibri-games.helpshift.com/hc/es-419/3-idle-miner-tycoon/faq/94-what-is-instant-cash/?l=en&p=ios) utilise une valeur liée au revenu. Ici la fenêtre mesurée exclut les multiplicateurs pour éviter les effets cumulatifs.
- [Idle Theme Park Tycoon, fiche française](https://apps.apple.com/fr/app/idle-theme-park-tycoon-game/id1460772578?platform=ipad) montre le principe des lots de plusieurs tailles. Les quantités et les prix ci-dessus sont propres à ce kit.
- [Google, règles des récompenses](https://support.google.com/admob/answer/7313578) et [API des annonces récompensées](https://developers.google.com/admob/unity/rewarded) motivent l'action volontaire, le refus et la validation par rappel.
- [Principes européens des monnaies virtuelles](https://commission.europa.eu/document/download/8af13e88-6540-436c-b137-9853e7fe866a_en?filename=Key+principles+on+in-game+virtual+currencies.pdf) à vérifier pour chaque territoire avant distribution. Ne pas considérer le prototype local comme une validation commerciale. Prévoir l'information exacte sur le coût en monnaie réelle requise au point de décision dans les marchés concernés. Une estimation fondée sur le plus petit lot n'est pas une preuve du prix effectif.
- [Activation technique et contrôles](../../../../../MOBILE_TYCOON_FRAMEWORK/Tools/Commerce/README.md). Les essais Windows ne valident ni la facturation réelle ni le consentement en situation réelle.
