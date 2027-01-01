# Checklist fiche et identité — lot graphique

## Assets disponibles

- [x] Icône de fiche `Fiche-Play/Icone-512-Play-RGBA.png` 512 × 512 PNG 32 bits RGBA (visuellement opaque), et bannière 1024 × 500 PNG RGB, illustrations originales. Ne pas téléverser l’ancienne version RGB de l’icône.
- [x] Quatre textures Unity : icône legacy 512, fond et premier plan adaptatifs 432, logo splash transparent 1024 × 512.
- [x] Source reproductible `GenererIdentite.py` (géométrie dessinée à partir de zéro, sans transformation des captures).
- [x] Classe `SnowliftBranding.Apply()` : configure l'import des textures, les emplacements d'icône et le logo du démarrage dans Unity, sans changement de gameplay. Elle doit être intégrée et exécutée dans la copie Android.
- [x] Textes français, notes et plan de captures de la fiche.
- [x] Modèle de confidentialité à personnaliser et vérifier.
- [x] Six captures historiques Windows inchangées, uniquement pour référence : ne pas soumettre les captures qui montrent le mode Max/Essai.
- [ ] Confirmer dans l'AAB final les ressources d'icône Android et tester les masques rond, carré arrondi, forme adaptative ainsi que le splash sur un appareil. La génération n'est pas preuve d'exécution dans Unity.
- [ ] Faire 4 à 8 captures **Android finales** en carrière normale, idéalement 1080 × 1920, sans barre de débogage ni information privée.

## Play Console — informations à obtenir de Flo

- [ ] Compte développeur actif, accès au parcours approprié : interne, fermé ou production. Si le test fermé est requis, respecter la procédure du compte.
- [ ] Nom réel de l'éditeur / identité publique, adresse e-mail de support et pays de distribution.
- [ ] Politique complétée et hébergée sur le Web ; URL finale ajoutée dans la fiche et dans l'application.
- [ ] Vérifier langue principale et disponibilité des traductions. Ne pas promettre l'anglais tant que toute l'interface n'est pas localisée.
- [ ] Renseigner fidèlement l'âge cible, la classification de contenu, les publicités, les achats, les déclarations de la rubrique Sécurité des données et la disponibilité hors connexion, selon le binaire.
- [ ] Publier l'icône, la bannière, les vraies captures Android et le descriptif.
- [ ] Valider le package, le versionCode et l'AAB signé de production ; ne pas soumettre un candidat signé avec une clé de test.
- [ ] Préparer la procédure de test, traiter les défauts du rapport de pré-lancement, puis soumettre au contrôle Google. L'acceptation et son délai relèvent de Google.

## Sources officielles à consulter

- Assets visuels : https://support.google.com/googleplay/android-developer/answer/9866151
- Configuration de l'application : https://support.google.com/googleplay/android-developer/answer/9859152
- Préparation de la révision & politique de confidentialité : https://support.google.com/googleplay/android-developer/answer/9859455
- Tests pour nouveaux comptes personnels : https://support.google.com/googleplay/android-developer/answer/14151465
- Exigences de niveau d'API : https://support.google.com/googleplay/android-developer/answer/11926878

**Périmètre du lot :** aucune publication, aucune vérification d'appareil et aucune validation juridique effectuées. Ce dossier aide à préparer la fiche ; il ne constitue pas un résultat de publication.
## Recette et publication détaillées

- [Matrice et scénarios Android](PLAN-RECETTE-ANDROID.md) + modèle de résultats CSV.
- [Parcours des testeurs et accès production](PARCOURS-TESTEURS-PLAY.md) + modèle de retours CSV.
- [Matrice des champs et visuels restants](FICHE-RESTES-PUBLICATION.md).
