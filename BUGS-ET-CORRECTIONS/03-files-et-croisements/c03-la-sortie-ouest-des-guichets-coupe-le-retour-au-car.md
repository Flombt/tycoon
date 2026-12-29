[Sommaire](../README.md) · [03 - Files et croisements](../03-files-et-croisements/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# C03 · La sortie ouest des guichets coupe le retour au car

**Circulation** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Faire partir un client du guichet le plus à gauche vers les Mélèzes et un autre vers le car. Refaire le test avec la personne de tête arrêtée.

## Cause ou mécanisme

Les deux diagonales partageaient un passage étroit. Un client pouvait attendre dans le sas juste devant la deuxième voie ou au milieu de l’itinéraire du car.

## Correction dans Snowlift

Déplacer l’attente avant le virage. Vérifier également l’extrémité du passage et les personnes encore dans le sas. Réserver un couloir continu derrière les colonnes.

## À reprendre dans un autre jeu

Protéger l’entrée et la sortie d’une intersection. Ne pas s’arrêter à un test de proximité centré sur le prochain point.

## Critère de vérification

Suivre les deux sens depuis les cinq caisses. Fermer les arrivées et vérifier que les voyageurs du car et les clients du garage rentrent tous.

## Repères dans le code du ski

**Code concerné**  
`Bus.cs` · `Visitors.cs` · `FirstRide.cs`

**Suites de tests à consulter**  
`GroupArrivalTests` · `SimHighSaturationTests`

## Repère visuel

![La sortie ouest des guichets coupe le retour au car](../images/guichet-145.jpg)

Capture de la version corrigée.

[C02 Un piéton coupe le virage du précédent](../03-files-et-croisements/c02-un-pieton-coupe-le-virage-du-precedent.md) · [C04 Un chantier déplace un visiteur en pleine marche](../03-files-et-croisements/c04-un-chantier-deplace-un-visiteur-en-pleine-marche.md)
