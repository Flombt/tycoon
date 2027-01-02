[Sommaire](../README.md) · [05 - Décor et véhicules](../05-decor-et-vehicules/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# E06 · Le véhicule de visite traverse le banc du parvis

**Visuel** · Le Grand Cabas

## Pour reproduire ou vérifier

Prendre une entrée large (plus de 12 m), laisser venir le véhicule de l’événement, puis refuser l’offre ou attendre son départ. Regarder son demi-tour.

## Cause ou mécanisme

La dalle avec banc, bac et lanterne se place selon la largeur de l’entrée. La boucle du véhicule se place selon l’arrêt du car. Rien ne comparait les deux.

## Correction

`ParkWorld.DeliveryCourt` décrit toute la cour balayée par le demi-tour. `ParkArrival.Build` ne pose plus la dalle qui s’y trouverait.

## À reprendre dans un autre jeu

Rien à régler : la règle vaut pour chaque jeu de l’usine. Un nouveau meuble près de l’entrée doit passer par la même cour.

## Critère de vérification

La revue suit le véhicule pendant tout son départ et refuse un contact avec le mobilier du parvis.

[E05 Un raccourci traverse les filets du jardin](../05-decor-et-vehicules/e05-un-raccourci-traverse-les-filets-du-jardin.md)
