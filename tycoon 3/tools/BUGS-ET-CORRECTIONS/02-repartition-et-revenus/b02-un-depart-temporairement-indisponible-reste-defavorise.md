[Sommaire](../README.md) · [02 - Répartition et revenus](../02-repartition-et-revenus/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# B02 · Un départ temporairement indisponible reste défavorisé

**Circulation** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Remplir une file puis la rouvrir au milieu du car. Ajouter des voitures et comparer les affectations du car seul.

## Cause ou mécanisme

Une rotation simple oublie le temps pendant lequel une destination était pleine. Une suite de tirages commune aux voitures masque aussi le déséquilibre propre au groupe.

## Correction dans Snowlift

Conserver huit compteurs de premières affectations pour le car. Parmi les départs admissibles choisir le moins servi puis départager les ex æquo à tour de rôle. Les voitures utilisent la rotation sans modifier ces compteurs.

## À reprendre dans un autre jeu

Définir l’unité de mesure avant de répartir une foule. Un lieu fermé ou complet ne doit pas recevoir un visiteur pour satisfaire un quota.

## Critère de vérification

Au maximum, rechercher de 23 à 27 affectations sur les huit sites pour le cas de référence. Sur une partie neuve, les 200 personnes utilisent le seul départ ouvert. Ne pas imposer 25 à tous les scénarios.

## Repères dans le code du ski

**Code concerné**  
`FirstRide.cs` · `Bus.cs` · `BusRestore.cs`

**Suites de tests à consulter**  
`GroupArrivalTests` · `SimHighSaturationTests`

[B01 Le télésiège bleu concentre les premiers trajets](../02-repartition-et-revenus/b01-le-telesiege-bleu-concentre-les-premiers-trajets.md) · [B03 Écarter les accès incompatibles](../02-repartition-et-revenus/b03-ecarter-les-acces-incompatibles.md)
