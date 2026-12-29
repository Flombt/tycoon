[Sommaire](../README.md) · [04 - Remontées et pistes](../04-remontees-et-pistes/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# D09 · La dameuse ou un skieur bloque la traversée

**Blocage** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Fermer une piste au moment où un siège entre en gare. Ajouter des marcheurs à la traversée de la dameuse et ralentir son retour.

## Cause ou mécanisme

Le temps de retour prévu pouvait différer de l’arrivée réelle. Le renvoi d’une rangée déjà engagée vers le siège ou une file en attente sur la chaussée pouvait condamner le passage.

## Correction dans Snowlift

Terminer la rangée déjà engagée, réserver une sortie libre avant la traversée et attendre la réouverture effective au départ de la descente. Distinguer la montée anticipée du droit de skier.

## À reprendre dans un autre jeu

Valider l’état réel du passage avant le mouvement irréversible. L’estimation de temps peut préparer la file, sans garantir à elle seule une voie libre.

## Critère de vérification

Contrôler que personne ne skie pendant le travail sur la piste, qu’une traversée occupée se dégage et que la reprise se fait sans recul.

## Repères dans le code du ski

**Code concerné**  
`Grooming.cs` · `Network.cs` · `Apron.cs`

**Suites de tests à consulter**  
`GroomingTests` · `GroomingPlay` · `SnowNetworkTests`

[D08 Les deux sorties de corde coupent le retour du cours](../04-remontees-et-pistes/d08-les-deux-sorties-de-corde-coupent-le-retour-du-cours.md) · [D10 La Noire attend toujours derrière les autres pistes](../04-remontees-et-pistes/d10-la-noire-attend-toujours-derriere-les-autres-pistes.md)
