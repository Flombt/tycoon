# Sauvegarde système Android — édition gratuite hors ligne

Ce module Android de ressources ne contient aucun service, SDK, compte, chemin réseau ni permission. Il n’écrit pas de sauvegarde et ne modifie pas le jeu. Android Auto Backup prend en charge les sauvegardes système et les transferts Android vers Android.

## Périmètre précis

Unity Android résout `Application.persistentDataPath` à partir de `Context.getExternalFilesDir()`, donc les règles visent le domaine `external`. Android 11 et antérieurs utilisent `snowlift_backup_rules.xml` ; Android 12 et ultérieurs ciblant l’API 31+ utilisent `snowlift_data_extraction_rules.xml`. Les deux disposent d’une liste d’inclusion exhaustive, limitée aux trois fichiers de carrière de `Stations-Joyaux` : `normale.sav`, `normale.sav.reprise`, `normale.sav.bak`. La restauration reprend le mécanisme existant de ValleyArchive, selon les révisions valides et les secours disponibles.

Pas de sauvegarde du profil d’essai, de `partie.lock`, des autres répertoires, des préférences globales, des SDK, identifiants, jetons ou autorisations. Aucun transfert iOS n’est configuré.

**Ce module est destiné à l’édition gratuite sans achats ni publicité.** Les achats, reçus ou valeurs payantes éventuellement ajoutés à l’avenir constituent un autre périmètre : réexaminer ou désactiver ce module avant d’activer des services marchands ; ne pas présenter cette sauvegarde locale comme une restauration de transactions réelles.

## Limites

C’est une sauvegarde fournie par Android, pas un service de synchronisation en temps réel ni une sauvegarde garantie. Les réglages système, le compte et le transport, le modèle et la version du téléphone, le réseau, la fréquence et le quota de sauvegarde (25 MB pour Auto Backup cloud) affectent la disponibilité. Une réinstallation peut reprendre une sauvegarde antérieure, ou aucune. Ne pas supprimer volontairement une partie sans vérifier une récupération réelle. La restauration entre appareils exige une application compatible et une identité d’application permanente (nom de package et signature cohérents) ; une candidature avec un autre identifiant n’est pas une migration de production. Les trois copies de carrière devront rester sous le quota de sauvegarde cloud cumulé ; aucun contrôle de taille n'est ajouté au jeu.

## Contrôles de livraison

- La fusion du manifeste final doit avoir `android:allowBackup="true"`, `android:fullBackupContent="@xml/snowlift_backup_rules"` et `android:dataExtractionRules="@xml/snowlift_data_extraction_rules"`. Une bibliothèque a une priorité inférieure au manifeste de l’application : en cas de conflit, résoudre explicitement dans le manifeste de l’application, sans écraser ses autres déclarations. Ne pas activer un backup global ni faire d'exclusion annexe globale qui neutraliserait la liste.
- Contrôler que les deux ressources XML sont réellement présentes dans l'AAB et que la fusion ne leur a pas substitué d’autres règles ; après ajout d’un SDK, refaire cette vérification.
- Sur un compte de test et un appareil Android 11 puis Android 12+, vérifier une sauvegarde/installation propre et un transfert direct si disponible : créer une progression de carrière reconnaissable, laisser Android sauvegarder, restaurer sur l’appareil prévu, confirmer la révision, le solde, les achats de gameplay et le profil. Ne jamais tester avec une partie personnelle. Vérifier également l’absence de restauration des fichiers du profil Essai et des préférences globales. Ces essais matériels sont des conditions de validation, non des résultats de ce module.

## Documentation officielle

- [Android Auto Backup et règles d’inclusion](https://developer.android.com/identity/data/autobackup)
- [Fusion des manifestes Android](https://developer.android.com/build/manage-manifests)
- [Unity Application.persistentDataPath](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Application-persistentDataPath.html)
