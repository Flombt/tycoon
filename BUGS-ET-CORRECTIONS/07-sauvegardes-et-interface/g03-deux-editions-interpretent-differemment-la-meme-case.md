[Sommaire](../README.md) · [07 - Sauvegardes et interface](../07-sauvegardes-et-interface/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# G03 · Deux éditions interprètent différemment la même case

**Sauvegarde** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Essayer un ancien profil du domaine classique et une carrière 1.1.0 des Épicéas. Comparer les tableaux avant d’accepter une conversion.

## Cause ou mécanisme

Les branches n’emploient pas la même définition des services. L’index 12 peut désigner une boucle achetée séparément. Copier aveuglément le tableau risquerait de le transformer en achat de luge et de décaler les caisses auxiliaires.

## Correction dans Snowlift

Au premier démarrage seulement, copier les profils de Stations vers Stations-Groupes. Pour chaque profil absent, accepter une partie compatible de Stations-Epiceas. Vérifier que l’extension est inutilisée, remapper les tableaux et conserver les originaux. Une partie ayant acheté cette extension reste jouable dans la 1.1.0.

## À reprendre dans un autre jeu

Versionner le sens des données et la longueur des tableaux. Copier avant migration et distinguer un profil incompatible d’un profil neuf.

## Critère de vérification

Des copies des profils existants ont été décodées puis rejouées et sauvegardées. Une seconde ouverture doit retrouver le même répertoire sans réimporter l’original. Ne jamais utiliser un profil personnel comme sortie d’un test.

## Repères dans le code du ski

**Code concerné**  
`StationStorage.cs` · `StationSave.cs` · `Restore.cs`

**Suites de tests à consulter**  
`ArchiveBasicsTests` · `ArchiveRecoveryTests` · `StationStoragePlay`

[G02 Une sauvegarde refuse les repas après une activité directe](../07-sauvegardes-et-interface/g02-une-sauvegarde-refuse-les-repas-apres-une-activite-directe.md) · [G04 La caméra perd un client qui passe sous un toit](../07-sauvegardes-et-interface/g04-la-camera-perd-un-client-qui-passe-sous-un-toit.md)
