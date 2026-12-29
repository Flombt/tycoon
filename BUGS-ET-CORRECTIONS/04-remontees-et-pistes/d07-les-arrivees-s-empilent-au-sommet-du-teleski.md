[Sommaire](../README.md) · [04 - Remontées et pistes](../04-remontees-et-pistes/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# D07 · Les arrivées s’empilent au sommet du téléski

**Blocage** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Fermer la Noire pendant que plusieurs perches montent. Examiner la place restante au palier avant de prendre un nouveau passager.

## Cause ou mécanisme

L’embarquement tenait compte du départ libre sans réserver assez de longueur pour tous les skieurs déjà engagés en cas de fermeture du raccord.

## Correction dans Snowlift

Réserver l’espace nécessaire en amont du stop, à raison de 1,60 m par skieur et trois places au palier. Suspendre les nouvelles prises si la sortie ne pourra pas absorber les arrivées.

## À reprendre dans un autre jeu

Un transport continu doit garantir un débouché à ceux déjà en route. La capacité de réception limite le débit d’entrée.

## Critère de vérification

Surveiller le sommet du téléski et celui du fil neige à 10 Hz. Le test du groupe échoue si deux visiteurs contrôlés sont à moins de 29 cm. Reprendre le trafic après réouverture.

## Repères dans le code du ski

**Code concerné**  
`SurfaceRide.cs` · `SurfaceLine.cs` · `Grooming.cs`

**Suites de tests à consulter**  
`GroupArrivalTests` · `SurfaceTests`

## Repère visuel

![Les arrivées s’empilent au sommet du téléski](../images/suivi-76-tow-activity-ascent.jpg)

Capture de la version corrigée.

[D06 Deux utilisateurs du fil neige partagent la même prise](../04-remontees-et-pistes/d06-deux-utilisateurs-du-fil-neige-partagent-la-meme-prise.md) · [D08 Les deux sorties de corde coupent le retour du cours](../04-remontees-et-pistes/d08-les-deux-sorties-de-corde-coupent-le-retour-du-cours.md)
