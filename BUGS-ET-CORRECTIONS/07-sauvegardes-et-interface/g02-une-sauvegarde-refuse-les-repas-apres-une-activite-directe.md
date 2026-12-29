[Sommaire](../README.md) · [07 - Sauvegardes et interface](../07-sauvegardes-et-interface/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# G02 · Une sauvegarde refuse les repas après une activité directe

**Régression corrigée** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Faire partir un client sans remontée principale, le laisser manger puis enregistrer et recharger sa partie.

## Cause ou mécanisme

L’ancienne borne sur les repas supposait une descente principale par visite. Un repas légitime pouvait ainsi apparaître sans descente et faire échouer la validation.

## Correction dans Snowlift

Enregistrer le nombre de visites directes terminées et en tenir compte dans les contrôles de cohérence. Conserver séparément les descentes et les ventes de chaque service.

## À reprendre dans un autre jeu

Quand on ajoute un chemin court, rechercher les anciennes hypothèses dans les validations de sauvegarde, les statistiques et les objectifs. Ne pas supprimer le contrôle pour accepter un nouveau parcours.

## Critère de vérification

Répéter le cycle capture, sérialisation, décodage et restauration pendant l’affluence et après un repas. Vérifier que les compteurs restent identiques après reprise.

## Repères dans le code du ski

**Code concerné**  
`StationSave.cs` · `Restore.cs` · `FirstRide.cs` · `Restaurant.cs`

**Suites de tests à consulter**  
`GroupArrivalTests` · `SimResumeTests` · `RestaurantTests`

[G01 Le groupe change de file après rechargement](../07-sauvegardes-et-interface/g01-le-groupe-change-de-file-apres-rechargement.md) · [G03 Deux éditions interprètent différemment la même case](../07-sauvegardes-et-interface/g03-deux-editions-interpretent-differemment-la-meme-case.md)
