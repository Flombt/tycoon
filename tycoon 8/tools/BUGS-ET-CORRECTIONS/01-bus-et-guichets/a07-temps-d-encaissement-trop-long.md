[Sommaire](../README.md) · [01 - Bus et guichets](../01-bus-et-guichets/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# A07 · Temps d’encaissement trop long

**Réglage** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Chronométrer la vente, depuis le début de l’encaissement jusqu’à la validation du forfait. Séparer la marche et l’attente après paiement.

## Cause ou mécanisme

Le temps allait de six à trois secondes. Accélérer la seule animation ou multiplier le temps par 0,5 aurait donné un résultat différent de la demande.

## Correction dans Snowlift

Diviser la durée par 1,5, ce qui donne deux tiers du temps initial. Les extrêmes sont 4 et 2 secondes. Conserver le pas de simulation et le lien entre le chronomètre visible et le paiement.

## À reprendre dans un autre jeu

Exprimer la règle en débit puis en durée. Contrôler le calcul de chaque niveau et la transaction réellement terminée, sans modifier la vitesse globale.

## Critère de vérification

Comparer les cinq guichets et les 400 valeurs de vitesse. Vérifier les extrêmes, un niveau intermédiaire et l’unicité du paiement. Le guichet initial affiche 4 s sur les deux petits formats contrôlés.

## Repères dans le code du ski

**Code concerné**  
`Balance.cs` · `Visitors.cs` · `StationSimulation.cs`

**Suites de tests à consulter**  
`GroupArrivalTests` · `SimCounterTests` · `HudRowsTests`

## Repère visuel

![Temps d’encaissement trop long](../images/controle-guichets360.jpg)

Capture de la version corrigée.

[A06 Quand autoriser la commande suivante](../01-bus-et-guichets/a06-quand-autoriser-la-commande-suivante.md)
