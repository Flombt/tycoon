[Sommaire](../README.md) · [04 - Remontées et pistes](../04-remontees-et-pistes/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# D01 · Les skieurs traversent les portillons fermés

**Visuel** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Observer le passage au tapis, au fil neige, au téléski et aux Sorbiers avec plusieurs voies et des arrivées rapprochées.

## Cause ou mécanisme

Le modèle des battants restait dans l’ouverture au moment où la simulation autorisait le passage. Le trajet et l’animation ne décrivaient pas le même état.

## Correction dans Snowlift

Utiliser des battants mobiles pilotés par la voie empruntée et l’avancement du visiteur. Aligner la trajectoire sur le lecteur avant les séparateurs.

## À reprendre dans un autre jeu

Faire dépendre le passage physique et l’animation de la même décision de service. Tester l’ouverture réelle des deux vantaux.

## Critère de vérification

Mesurer les sommets du modèle en mouvement au lieu d’utiliser uniquement sa pose au repos. Distance minimale observée entre l’axe du corps et les arêtes des battants de 32,8 cm.

## Repères dans le code du ski

**Code concerné**  
`GateLeaves.cs` · `SurfaceView.cs` · `SorbiersView.cs` · `SurfaceRide.cs`

**Suites de tests à consulter**  
`SurfacePlay` · `SurfaceClearanceTests`

## Repère visuel

![Les skieurs traversent les portillons fermés](../images/battantscarpet.jpg)

Capture de la version corrigée.

[D02 Le tourniquet heurte le client suivant](../04-remontees-et-pistes/d02-le-tourniquet-heurte-le-client-suivant.md)
