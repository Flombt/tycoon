[Sommaire](../README.md) · [06 - Activités et services](../06-activites-et-services/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# F07 · La file des Sorbiers est prise du mauvais côté

**Circulation** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Changer la longueur du serpentin, tester file vide puis pleine et surveiller la sortie des deux rangées de la cabine rouge.

## Cause ou mécanisme

Le côté ouvert change avec le niveau. Viser directement le premier marqueur depuis le village pouvait couper une barrière. Les rangées de sortie pouvaient converger en même temps.

## Correction dans Snowlift

Calculer l’approche depuis la configuration du serpentin, passer par le bas et rejoindre la dernière marque ouverte. Faire sortir les personnes côté quai avant la rangée suivante.

## À reprendre dans un autre jeu

Exposer l’entrée réelle de chaque variante au système de trajet. L’ordre de sortie dépend de la porte et de la rangée occupée.

## Critère de vérification

Vérifier l’entrée à chaque changement de file, puis la libération des dix places au réglage le plus rapide avant la fermeture de la cabine.

## Repères dans le code du ski

**Code concerné**  
`SorbiersLine.cs` · `SorbiersRide.cs` · `FirstRide.cs`

**Suites de tests à consulter**  
`SorbiersTests` · `CabinPassageTests`

## Repère visuel

![La file des Sorbiers est prise du mauvais côté](../images/battantssorbiers.jpg)

Capture de la version corrigée.

[F06 Le détour du restaurant renvoie les visiteurs vers le parking](../06-activites-et-services/f06-le-detour-du-restaurant-renvoie-les-visiteurs-vers-le-parking.md) · [F08 Les élèves se superposent en classe](../06-activites-et-services/f08-les-eleves-se-superposent-en-classe.md)
