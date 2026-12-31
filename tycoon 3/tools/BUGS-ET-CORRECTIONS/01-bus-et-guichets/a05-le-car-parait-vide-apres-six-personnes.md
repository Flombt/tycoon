[Sommaire](../README.md) · [01 - Bus et guichets](../01-bus-et-guichets/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# A05 · Le car paraît vide après six personnes

**Visuel** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Observer le toit vitré et l’allée après les six premières sorties, puis près du dernier passager.

## Cause ou mécanisme

Les six représentations visibles étaient liées aux mêmes sièges alors que le car transporte un effectif bien supérieur.

## Correction dans Snowlift

Faire avancer les six prochains passagers visibles au fil des descentes. Réutiliser leur tenue réelle et aligner la marche vers la porte sur la cadence de dépose. Retirer les silhouettes au fur et à mesure à la fin.

## À reprendre dans un autre jeu

Distinguer le nombre d’agents logiques du nombre de modèles affichés. Lier chaque représentation à un identifiant actif.

## Critère de vérification

Contrôler les sorties 1, 6, 7, 199 et 200. Une personne sort à la fois, le car ne doit paraître vide qu’à la fin. Vérifier aussi les petites navettes.

## Repères dans le code du ski

**Code concerné**  
`BusMotion.cs` · `BusView.cs` · `RiderMotion.cs`

**Suites de tests à consulter**  
`SimBusTests` · `HudTransit15Play`

## Repère visuel

![Le car paraît vide après six personnes](../images/bus-35.jpg)

Capture de la version corrigée.

[A04 Les voitures attendent derrière tout le car](../01-bus-et-guichets/a04-les-voitures-attendent-derriere-tout-le-car.md) · [A06 Quand autoriser la commande suivante](../01-bus-et-guichets/a06-quand-autoriser-la-commande-suivante.md)
