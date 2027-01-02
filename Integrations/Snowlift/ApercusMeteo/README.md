# Aperçus météo · Ski Tycoon

La copie Windows de recette part de Guide V7 avec l’aide de Léa. Elle ajoute **Simuler la pluie** et **Simuler les météorites** à côté de **Simuler la neige**. Chaque aperçu ferme le panneau, dure cinq minutes de jeu et peut être arrêté dans les réglages. Choisir un autre effet arrête l’aperçu en cours. Quand l’aperçu se termine, une chute de neige prévue peut reprendre si son créneau est toujours ouvert.

Les deux effets sont purement visuels et se lancent à la demande dans cette recette. Les assets réutilisables sont dans le [paquet Mobile Tycoon](../../../MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Runtime/Weather/README.md). Ils sont disponibles pour les futurs jeux dès l’intégration du paquet.

## Reproduire sur une copie Windows Guide V7

Appliquer [ReglagesWindows.patch](ReglagesWindows.patch) après l’assemblage Guide V7 à partir de la révision Aide Léa. Depuis la racine du projet Unity, indiquer le chemin du correctif.

```powershell
git apply --check --ignore-space-change CHEMIN_VERS_REGLAGESWINDOWS.patch
git apply --ignore-space-change CHEMIN_VERS_REGLAGESWINDOWS.patch
```

Copier les fichiers C# et les métadonnées du dossier d’assets Runtime/Weather dans Assets/Snowlift/Weather de cette copie, ainsi que Weather.meta à côté du dossier. Les effets rejoignent ainsi la bibliothèque Snowlift du lecteur Windows Mono. La recette est un supplément aux sources Guide V7 vérifiées.

Après validation par Flo, revenir au lecteur Guide V7 standard. Pour retirer l’interface d’essai de la copie, appliquer le patch en sens inverse avec git apply --reverse --ignore-space-change. Les assets restent disponibles dans le paquet commun.

## Vérification

Les contrôles Mono couvrent les cinq minutes d’aperçu, son arrêt, le passage entre effets et les trois premières fenêtres de neige. Le lecteur Windows instrumenté vérifie l’activation des trois boutons, la priorité de l’aperçu, la reprise de la neige planifiée et les mouvements réduits. Captures vérifiées à 486 × 864, 390 × 844 et 360 × 640, avec texte agrandi dans le petit portrait.
