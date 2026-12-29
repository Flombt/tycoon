[Sommaire](../README.md) · [04 - Remontées et pistes](../04-remontees-et-pistes/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# D02 · Le tourniquet heurte le client suivant

**Visuel** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Placer deux personnes rapprochées dans la même voie, dont une avec planche. Observer le bras qui remonte derrière le premier et essayer le mode de mouvement réduit.

## Cause ou mécanisme

La longueur et la phase du bras permettaient au trépied d’atteindre les jambes ou les skis du client suivant. Changer de colonne au dernier moment coupait aussi le garde-corps.

## Correction dans Snowlift

Ajuster la longueur et l’inclinaison, anticiper la rotation et replier le bras en mouvement réduit. Choisir la colonne sur le parvis et la conserver jusqu’au-delà du pupitre.

## À reprendre dans un autre jeu

Vérifier le volume balayé pendant toute l’animation pour le client servi et pour celui qui suit. La pose ouverte ne suffit pas.

## Critère de vérification

Quatre couples de positions observées sont rejoués dans les deux modes. Sur les relevés mobiles, minimum de 20,28 cm entre l’axe du corps et les arêtes, pour un rayon de contrôle de 18,5 cm.

## Repères dans le code du ski

**Code concerné**  
`PassReader.cs` · `Network.cs` · `Actors.cs`

**Suites de tests à consulter**  
`GroupArrivalTests` · `TurningPlay`

## Repère visuel

![Le tourniquet heurte le client suivant](../images/tourniquetbas.jpg)

Capture de la version corrigée.

[D01 Les skieurs traversent les portillons fermés](../04-remontees-et-pistes/d01-les-skieurs-traversent-les-portillons-fermes.md) · [D03 Les pieds entrent dans le platelage](../04-remontees-et-pistes/d03-les-pieds-entrent-dans-le-platelage.md)
