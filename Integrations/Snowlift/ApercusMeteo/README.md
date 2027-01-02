# Aperçus météo · recette archivée de Ski Tycoon

Flo a validé la pluie et les météorites. Les trois boutons ont été retirés du jeu de ski. La neige automatique reste active dans [Guide V7](../GuideV7/README.md).

La copie Windows de recette partait de Guide V7 avec l’aide de Léa. Le correctif ajoute **Simuler la pluie** et **Simuler les météorites** à côté de **Simuler la neige**. Chaque aperçu ferme le panneau, dure cinq minutes de jeu et peut être arrêté dans les réglages. Choisir un autre effet arrête l’aperçu en cours. Quand l’aperçu se termine, une chute de neige prévue peut reprendre si son créneau est toujours ouvert.

Les deux effets sont purement visuels et se lancent à la demande dans cette recette. Les assets réutilisables sont dans le [paquet Mobile Tycoon](../../../MOBILE_TYCOON_FRAMEWORK/EFFETS-METEO.md). Ils sont disponibles pour les futurs jeux dès l’intégration du paquet.

## Rejouer l’ancienne recette

Appliquer [ReglagesWindows.patch](ReglagesWindows.patch) sur une copie de la [révision Aide Léa](https://github.com/Flombt/tycoon/tree/fc1b77ca7f224a9e358671340c96d12b5a322ccf/Integrations/Snowlift/GuideV7). Elle contient le bouton de simulation de neige requis par le correctif. Depuis la racine du projet Unity, indiquer le chemin du correctif.

```powershell
git apply --check --ignore-space-change CHEMIN_VERS_REGLAGESWINDOWS.patch
git apply --ignore-space-change CHEMIN_VERS_REGLAGESWINDOWS.patch
```

Copier les fichiers C# et les métadonnées du dossier d’assets Runtime/Weather dans Assets/Snowlift/Weather de cette copie, ainsi que Weather.meta à côté du dossier. Les effets rejoignent ainsi la bibliothèque Snowlift du lecteur Windows Mono. La recette est un supplément aux sources Guide V7 vérifiées.

Pour retirer les deux boutons ajoutés à cette copie d’archive, appliquer le patch en sens inverse avec git apply --reverse --ignore-space-change. Le lecteur Guide V7 actuel contient les chutes de neige automatiques. Les assets météo restent dans le paquet commun.

## Vérification

Les contrôles Mono couvrent les cinq minutes d’aperçu, son arrêt, le passage entre effets et les trois premières fenêtres de neige. Le lecteur Windows instrumenté vérifie l’activation des trois boutons, la priorité de l’aperçu, la reprise de la neige planifiée et les mouvements réduits. Captures vérifiées à 486 × 864, 390 × 844 et 360 × 640, avec texte agrandi dans le petit portrait.
