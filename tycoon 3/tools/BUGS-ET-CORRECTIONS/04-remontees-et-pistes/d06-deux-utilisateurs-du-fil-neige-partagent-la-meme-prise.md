[Sommaire](../README.md) · [04 - Remontées et pistes](../04-remontees-et-pistes/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# D06 · Deux utilisateurs du fil neige partagent la même prise

**Visuel** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Ouvrir le fil neige à deux places et observer la poulie basse, le trajet aller et le lâcher en haut. Recharger pendant la montée.

## Cause ou mécanisme

Le calcul de phase ne distinguait pas suffisamment les deux usagers du même brin. La seconde prise et la position du skieur pouvaient être incohérentes.

## Correction dans Snowlift

Décaler la seconde poignée d’un demi-intervalle. Monter en file depuis l’extérieur de la boucle et lâcher la prise avant le carter. Replacer les anciennes parties sur le bon brin lors de la conversion.

## À reprendre dans un autre jeu

Partager la même formule de phase entre objet animé, utilisateur, logique de prise et restauration.

## Critère de vérification

Vérifier la distance main-poignée, le côté de la corde et l’ordre des deux passagers aux niveaux simple et double. Recharger avant et après le passage d’une poulie.

## Repères dans le code du ski

**Code concerné**  
`SurfaceLine.cs` · `SurfaceRide.cs` · `SurfaceView.cs` · `ValleyMigration.cs`

**Suites de tests à consulter**  
`SurfaceTests` · `SurfacePlay` · `SurfaceClearanceTests`

## Repère visuel

![Deux utilisateurs du fil neige partagent la même prise](../images/suivi-68-rope-activity-waiting.jpg)

Capture de la version corrigée.

[D05 Les skieurs se rattrapent au freinage](../04-remontees-et-pistes/d05-les-skieurs-se-rattrapent-au-freinage.md) · [D07 Les arrivées s’empilent au sommet du téléski](../04-remontees-et-pistes/d07-les-arrivees-s-empilent-au-sommet-du-teleski.md)
