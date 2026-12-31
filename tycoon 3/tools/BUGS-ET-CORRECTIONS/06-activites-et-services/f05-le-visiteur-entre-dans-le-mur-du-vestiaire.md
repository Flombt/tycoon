[Sommaire](../README.md) · [06 - Activités et services](../06-activites-et-services/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# F05 · Le visiteur entre dans le mur du vestiaire

**Visuel** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Suivre une personne qui quitte les caisses des bains et change de tenue. Observer la porte à l’aller puis au retour.

## Cause ou mécanisme

Le premier point du modèle se situait derrière la paroi. Le passage entre les deux apparences intervenait dans le mur.

## Correction dans Snowlift

Placer le changement au seuil. Ne masquer la représentation que pendant le passage intérieur et garder l’identité du visiteur pendant le changement.

## À reprendre dans un autre jeu

Séparer le point de contact extérieur du repère interne du modèle. Ne jamais détruire la référence logique pour masquer une apparence.

## Critère de vérification

Observer entrée et sortie avec plusieurs clients, reprendre la partie et confirmer que la caméra retrouve la même personne.

## Repères dans le code du ski

**Code concerné**  
`Pool.cs` · `Actors.cs` · `StationControls.cs`

**Suites de tests à consulter**  
`PoolPlay` · `Pool22Play`

[F04 Les clients des bains se bloquent devant les caisses](../06-activites-et-services/f04-les-clients-des-bains-se-bloquent-devant-les-caisses.md) · [F06 Le détour du restaurant renvoie les visiteurs vers le parking](../06-activites-et-services/f06-le-detour-du-restaurant-renvoie-les-visiteurs-vers-le-parking.md)
