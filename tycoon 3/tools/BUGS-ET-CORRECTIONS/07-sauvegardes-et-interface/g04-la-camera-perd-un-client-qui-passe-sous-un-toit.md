[Sommaire](../README.md) · [07 - Sauvegardes et interface](../07-sauvegardes-et-interface/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# G04 · La caméra perd un client qui passe sous un toit

**Interface** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Cliquer sur un passager, le suivre sous l’abri, dans la galerie du parking ou au vestiaire et observer sa réapparition.

## Cause ou mécanisme

La sélection dépendait de la visibilité du modèle. Masquer un personnage à l’intérieur rompait son suivi même si sa visite continuait.

## Correction dans Snowlift

Séparer le droit au suivi de la visibilité. Conserver l’identifiant tant que la personne est dans un espace couvert admissible. Appliquer le même critère lors de la reprise du suivi.

## À reprendre dans un autre jeu

Conserver l’identité de l’agent indépendamment de son modèle 3D. Tester les transitions visibles, masquées et terminées.

## Critère de vérification

Le scénario Windows suit successivement 21 visiteurs. À chaque contrôle, un visiteur encore suivi doit garder le même identifiant jusqu’à la fin de sa phase de suivi.

## Repères dans le code du ski

**Code concerné**  
`Actors.cs` · `StationControls.cs` · `ValleyHud.cs` · `StationStorage.cs`

**Suites de tests à consulter**  
`GroupArrivalTests` · `HudTransit15Play`

[G03 Deux éditions interprètent différemment la même case](../07-sauvegardes-et-interface/g03-deux-editions-interpretent-differemment-la-meme-case.md) · [G05 Les libellés confondent paiement, attente et activité](../07-sauvegardes-et-interface/g05-les-libelles-confondent-paiement-attente-et-activite.md)
