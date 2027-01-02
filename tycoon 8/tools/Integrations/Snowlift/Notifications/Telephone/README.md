# Tester les deux rappels sur un téléphone

L’APK **Snowlift - Test rappels** s’installe avec l’identifiant `fr.snowlift.valley.rappelstest` et initialise une Carrière d’essai indépendante. La saison 2, la Noire au niveau 0 et un budget de 45 000 pièces permettent de faire quelques améliorations avant le test. La Carrière calcule ses gains d’absence habituels au retour, dans la limite de deux heures.

1. Installe l’APK, ouvre le jeu et fais les améliorations de ton choix.
2. Dans **Réglages**, active **Notifications de test** et autorise les notifications si Android le demande.
3. Si **Alarmes et rappels** apparaît, ouvre ce réglage, autorise les alarmes exactes, puis reviens au jeu. [Autorisation Android](https://developer.android.com/about/versions/14/changes/schedule-exact-alarms)
4. Appuie sur **Armer les 2 rappels**, puis passe à l’accueil Android. Laisse l’écran allumé pendant le test. Android annule les alarmes programmées si tu utilises **Forcer l’arrêt**.
5. Après environ **1 minute**, ouvre le volet des notifications et touche **Test 1/2 · Piste Noire**. La fiche de la Noire s’ouvre. Si tu as réinitialisé la Carrière et que la Noire est encore invisible, le premier rappel mène à l’office du tourisme.
6. Vers **2 min 15 après ton départ initial**, touche **Test 2/2 · Guichets**. Le second rappel reste programmé après le premier toucher. Tu peux revenir à l’accueil entre les deux touches pour vérifier une deuxième reprise du jeu.

Le résultat se vérifie dans les fiches et dans le solde. Les rappels sont silencieux et le joueur valide lui-même les achats. Pour refaire le test, attends d’avoir ouvert les deux cartes ou annule la série dans les réglages, puis arme-la à nouveau.

L’essai sur Android 15 a été fait après l’achat de la piste Rouge. Le journal système a enregistré les cartes à environ 60 et 135 secondes après le départ. Le premier toucher a lancé la Noire depuis une application fermée. Le second a ouvert les guichets après un retour à l’accueil. Les gains d’absence ont été crédités et le total dépensé est resté à 8 000 pièces aux deux touchers.

## Préparer l’APK

Utiliser Unity 6000.2.13f1 et le fichier de Carrière `normale.sav` produit par [la recette Android de Snowlift](../README.md#rejouer-sur-une-copie-dessai). La copie de compilation contient le témoin et le récepteur de test. L’APK embarque ARM64, ARMv7 et x86-64.

```powershell
python -B Integrations/Snowlift/Notifications/Telephone/preparer.py "SOURCE_SNOWLIFT_1.3.0" "NOUVELLE_COPIE_TELEPHONE" "normale.sav"
& "CHEMIN_DE_UNITY.EXE" -batchmode -nographics -quit -projectPath "NOUVELLE_COPIE_TELEPHONE" -buildTarget Android -executeMethod Snowlift.EssaiTelephone.Build -sortie-apk "Snowlift-Valley-Test-Rappels.apk"
```
