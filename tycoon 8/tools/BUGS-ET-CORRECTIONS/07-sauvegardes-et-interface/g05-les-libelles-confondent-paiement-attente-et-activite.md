[Sommaire](../README.md) · [07 - Sauvegardes et interface](../07-sauvegardes-et-interface/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# G05 · Les libellés confondent paiement, attente et activité

**Interface** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Observer un client payé qui attend du matériel, un passager sous l’abri et un élève. Ouvrir la fiche de la piste pendant une activité directe.

## Cause ou mécanisme

Un état technique pouvait couvrir une transaction en cours et l’attente qui suit. Le numéro de piste utilisé pour le retour faisait apparaître sur la piste un client déjà occupé ailleurs.

## Correction dans Snowlift

Afficher l’état réel du paiement, de la location, des cours et des Épicéas. Compter séparément l’accueil et le quai. Retirer des effectifs de piste les activités directes tant qu’elles ne skient pas.

## À reprendre dans un autre jeu

Associer chaque libellé à une condition observable. Ne pas déduire une occupation d’un simple code d’itinéraire.

## Critère de vérification

Contrôler la fiche avant et après la vente, le départ du car, l’entrée en cours et le retour. Le message d’attente après paiement reste différent du message d’achat.

## Repères dans le code du ski

**Code concerné**  
`HudText.cs` · `HudTransit.cs` · `HudWaitingLine.cs` · `HudRowInfo.cs`

**Suites de tests à consulter**  
`GroupArrivalTests` · `HudRowsTests` · `HudTransit15Tests`

[G04 La caméra perd un client qui passe sous un toit](../07-sauvegardes-et-interface/g04-la-camera-perd-un-client-qui-passe-sous-un-toit.md) · [G06 Les réglages se chevauchent sur petit écran](../07-sauvegardes-et-interface/g06-les-reglages-se-chevauchent-sur-petit-ecran.md)
