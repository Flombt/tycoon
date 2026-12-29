[Sommaire](../README.md) · [07 - Sauvegardes et interface](../07-sauvegardes-et-interface/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# G06 · Les réglages se chevauchent sur petit écran

**Interface** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Ouvrir une fiche complète, passer aux réglages, tester un nom long et faire défiler jusqu’aux commandes du bas sur un écran étroit.

## Cause ou mécanisme

Un affichage forcé du bandeau pouvait contredire les règles de mise en page. Le bouton de retour pouvait également rétrécir au profit du contenu.

## Correction dans Snowlift

Masquer le bandeau dans les réglages et préserver une hauteur minimale de 46 px pour le retour. Vérifier la lisibilité des offres, des boutons et du nom.

## À reprendre dans un autre jeu

Tester les transitions de page et les textes longs à la largeur minimale. Une capture de la seule ouverture ne vérifie pas le défilement.

## Critère de vérification

Contrôler les formats de 360 et 390 px ainsi que 486 × 864. La commande du car et le son restent accessibles et l’écran se ferme normalement.

## Repères dans le code du ski

**Code concerné**  
`ValleyHud.Sheets.cs` · `ValleyHud.uss`

**Suites de tests à consulter**  
`HudSettings21Play` · `HudControls14Play`

## Repère visuel

![Les réglages se chevauchent sur petit écran](../images/controle-reglages.jpg)

Capture de la version corrigée.

[G05 Les libellés confondent paiement, attente et activité](../07-sauvegardes-et-interface/g05-les-libelles-confondent-paiement-attente-et-activite.md)
