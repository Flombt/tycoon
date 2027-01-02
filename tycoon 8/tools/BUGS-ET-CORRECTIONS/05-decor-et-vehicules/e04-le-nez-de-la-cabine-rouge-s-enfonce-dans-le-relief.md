[Sommaire](../README.md) · [05 - Décor et véhicules](../05-decor-et-vehicules/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# E04 · Le nez de la cabine rouge s’enfonce dans le relief

**Visuel** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Suivre la sortie de gare des Sorbiers avec une vue de trois quarts basse. Contrôler le point le plus avancé de la cabine, puis les galets du câble.

## Cause ou mécanisme

Le nez dépasse la pince de 1,27 m. Le sol remontait trop tôt. Un raccord trop direct du câble ne suivait pas tous les galets.

## Correction dans Snowlift

Prolonger le replat sous la montée, conserver la cabine sous sa pince et arrondir les raccords du câble. Actualiser le versant et le maillage commun du câble rouge et des balises orange.

## À reprendre dans un autre jeu

Mesurer le volume complet du véhicule pendant le mouvement. Refaire le calcul du support, du relief et de l’équipement animé après une modification de courbe.

## Critère de vérification

Observer le départ et le sommet avec plusieurs cabines en circulation. Vérifier la continuité sur les galets et l’écart au sol hors de la station.

## Repères dans le code du ski

**Code concerné**  
`DomainLayout.cs` · `SorbiersLine.cs` · `SorbiersBuilder.cs`

**Suites de tests à consulter**  
`SorbiersTests` · `CabinPassageTests`

## Repère visuel

![Le nez de la cabine rouge s’enfonce dans le relief](../images/suivi-78-sorbiers-activity-ascent.jpg)

Capture de la version corrigée.

[E03 Une voiture et un piéton se coupent dans le garage](../05-decor-et-vehicules/e03-une-voiture-et-un-pieton-se-coupent-dans-le-garage.md) · [E05 Un raccourci traverse les filets du jardin](../05-decor-et-vehicules/e05-un-raccourci-traverse-les-filets-du-jardin.md)
