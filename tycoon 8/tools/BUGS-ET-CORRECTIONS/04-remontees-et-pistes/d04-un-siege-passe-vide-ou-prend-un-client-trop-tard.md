[Sommaire](../README.md) · [04 - Remontées et pistes](../04-remontees-et-pistes/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# D04 · Un siège passe vide ou prend un client trop tard

**Blocage** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Combiner une remontée lente avec des sièges de grande capacité. Former une file complète puis changer la vitesse et le nombre de places indépendamment.

## Cause ou mécanisme

Une fenêtre fixe ne couvrait pas toujours la marche depuis le dernier rang et l’arc intérieur du siège. Un client pouvait rater chaque fenêtre ou devoir couper le virage.

## Correction dans Snowlift

Calculer la fenêtre à partir de la vitesse, de la distance restante et de la marche d’approche. Garder une marge au lecteur et reporter au siège suivant quand le mouvement est trop tardif.

## À reprendre dans un autre jeu

Balayer les combinaisons extrêmes de capacité et de vitesse, en particulier la capacité maximale avec la vitesse minimale.

## Critère de vérification

Contrôler la progression, les rangs, le contact avec le siège et l’absence de double embarquement. Les configurations lentes ont été vérifiées en plus de la station maximale.

## Repères dans le code du ski

**Code concerné**  
`Network.cs` · `Apron.cs` · `Visitors.cs`

**Suites de tests à consulter**  
`SimBoardingTests` · `SimSeatComfortTests` · `SeatingPlay`

[D03 Les pieds entrent dans le platelage](../04-remontees-et-pistes/d03-les-pieds-entrent-dans-le-platelage.md) · [D05 Les skieurs se rattrapent au freinage](../04-remontees-et-pistes/d05-les-skieurs-se-rattrapent-au-freinage.md)
