# Rappels Android · Snowlift Valley 1.3.0

En carrière, **« On ouvre la piste noire ? »** est programmé à 18 h 30 si la Noire reste à ouvrir et que les gains hors ligne suffiront à couvrir les 30 000 pièces. La saison et l’accès doivent être prêts. L’ouverture après validation dure 24 pas de simulation, soit 0,8 seconde à vitesse normale.

Le joueur active **Rappels à 18 h 30** dans les réglages. Le toucher restaure la partie, crédite l’absence et cadre la Noire avec sa fiche d’ouverture. Le bouton d’achat reste sous le contrôle du joueur. [Règles communes des tycoons](../../../IDLE_GAME_FACTORY/.agents/skills/tycoon-notifications/SKILL.md)

Pour vérifier les deux ouvertures sur un téléphone en quelques minutes, utiliser la [variante d’essai Snowlift](Telephone/README.md).

## Rejouer sur un émulateur isolé

Avec l’APK de développement et la partie d’essai déjà préparés, une commande lance une instance en lecture seule de l’AVD avec son propre serveur ADB. Utiliser un AVD Android 15 AOSP x86-64 débogable, le rendu GPU hôte et un SDK avec `emulator`, `adb` et les outils de build Android. Si les outils de build se trouvent dans le SDK de Unity, indiquer leur exécutable `aapt` avec `--aapt`.

```powershell
python -B Integrations/Snowlift/Notifications/verifier_android.py --sdk "SDK_ANDROID" --avd "AVD_AOSP" --apk "APK_X86_64" --profil "normale.sav" --ancre SECONDES_UTC --sortie "DOSSIER_PREUVES"
```

`--ancre` reprend la valeur utilisée pour créer la partie d’essai. L’outil préautorise les rappels sur la copie et règle l’horloge de l’AVD sur `Etc/UTC`. Il attend la fin du chargement de la carrière et avance l’horloge avant de revenir à l’accueil Android. Il vérifie ensuite l’alarme, attend la publication du rappel dans Android et ouvre le volet. Il arrête le processus du jeu, touche la carte et vérifie l’ouverture de la fiche Noire avec zéro dépense dans un nouveau processus. Le dossier de sortie reçoit les captures et le bilan. Ajouter `--plan` pour prévisualiser le scénario avant de lancer un émulateur.

Sur Android 15, l’alarme était programmée à **18 h 30** et le script a repéré la carte à **18 h 30 min 37 s**. Le toucher a démarré Snowlift, ouvert la fiche de la Noire au niveau 0 et affiché **30 025,20 pièces**, avec **zéro pièce dépensée**. [Carte Android du rejeu](preuves/rejeu/notification.png) · [Fiche ouverte par le rejeu](preuves/rejeu/piste-noire.png)

Les contrôles sans APK sont intégrés à `python -B -m usine controle` et à GitHub. Ils couvrent le plafond journalier, les doublons, la fenêtre après l’heure programmée, le consentement et l’expiration.

## Rejouer sur une copie d’essai

Avec Python, Git et Unity 6000.2.13f1 équipé du module Android, préparer une copie puis produire un APK x86-64 pour Android Emulator.

```powershell
python appliquer.py "PROJET_SNOWLIFT_1.3.0" "NOUVELLE_COPIE"
& "CHEMIN_DE_UNITY.EXE" -batchmode -nographics -quit -projectPath "NOUVELLE_COPIE" -buildTarget Android -executeMethod Snowlift.EssaiAndroid.Build -sortie-apk "CHEMIN_APK"
```

Le témoin est généré par `Snowlift.EssaiAndroid.Seed` avec `-dossier-partie-essai` et `-horodatage-partie-essai` en secondes UTC. Choisir un dossier neuf et une heure d’ancrage un peu avant le créneau local. Le témoin acquiert la saison 2 par la simulation, fixe le solde d’essai à 29 990 pièces et vérifie que le rappel devient pertinent après 25 secondes au taux de test. La prévision laisse le solde et l’ancre de sauvegarde intacts.

1. Installer l’APK sur un appareil virtuel Android 15 et autoriser les rappels depuis les réglages du jeu.
2. Sur cet appareil d’essai, placer le fichier `normale.sav` dans `Application.persistentDataPath/Stations-Joyaux/` et ouvrir la carrière. Régler l’horloge de l’appareil virtuel près du créneau choisi.
3. Revenir à l’accueil Android. Vérifier la notification dans le volet, puis toucher sa carte pour lancer le jeu et voir la fiche de la Noire. Le niveau et le total dépensé doivent demeurer identiques avant tout achat.

## Essai Android de la première version

Les captures et les mesures ci-dessous proviennent du parcours manuel validé lors de la première intégration. [Révision de l’essai sur émulateur](https://github.com/Flombt/tycoon/commit/b59fd03336eaa31c5e4c988f36ee36607dbdcb17)

APK d’essai IL2CPP x86-64, Android 15, écran de 390 × 844 dp. Le réglage commence sur **Non**. L’autorisation a été refusée puis accordée depuis le dialogue Android.

L’alarme a été programmée pour **18 h 30**. Android a affiché la carte silencieuse vers **18 h 31**. Le processus du jeu était absent au moment du toucher dans le volet. L’APK a lancé la carrière et affiché la ligne **Noire** en tête de la fiche. Le solde est passé de **29 992** à **30 058** pièces. Le niveau de la piste et le total dépensé sont restés à zéro. [Carte Android](preuves/notification.png) · [Fiche ouverte au toucher](preuves/piste-noire.png)

Un retour ordinaire avant le créneau a supprimé l’alarme programmée. Lors d’un autre essai avec le jeu en arrière-plan, le toucher a ouvert la même fiche dans le processus déjà actif. Le niveau de la piste et le total dépensé sont restés à zéro.

Le journal d’erreurs Unity est resté vide au lancement froid de l’APK corrigé. Les ombres de contact référencent le `MeshCollider` créé nativement par le Quad, afin qu’IL2CPP le conserve.
