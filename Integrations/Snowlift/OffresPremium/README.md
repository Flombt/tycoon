# Snowlift Valley — offres premium

> **Version à jour :** après HorsLigne puis OffresPremium, appliquer [Interface30](../Interface30/README.md). Les anciennes quantités et commandes ci-dessous sont historiques ; les nouvelles offres sont de 30 visiteurs après achat et ouverture de l’arrêt, sans commande publique de 200 visiteurs.

Cette refonte se pose **après** [HorsLigne](../HorsLigne/README.md), qui conserve le démarrage à 100 €, parking vide, circulation à droite, remplissage en quatre minutes, sauvegarde automatique et calendrier 5 + 5 minutes.

- Raccourci 74 × 74 à droite, illustration originale, gain et échéance.
- Fiche compacte ivoire avec image 3D générée, seul bouton vidéo avec gain exact, croix visuellement discrète et toucher extérieur qui refuse l'offre. Aucun bouton Passer.
- Les deux illustrations IA originales sont dans le [paquet commun](../../../MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Park/Commerce/Resources/TycoonCommerce/Offers). Remplacer ces illustrations par des visuels adaptés à chaque nouveau thème.
- Le lecteur Windows existant peut charger les PNG depuis StreamingAssets/TycoonCommerce/Offers lorsque le DLL recompilé est installé ; une nouvelle compilation Unity importe directement Resources. L'édition Android publique reste sans offre indisponible.

![Référence de direction visuelle](reference-offres.jpg)

```powershell
python -B Integrations/Snowlift/OffresPremium/appliquer.py SOURCE_HORS_LIGNE DESTINATION --platform Windows
python -B Integrations/Snowlift/OffresPremium/appliquer.py SOURCE_HORS_LIGNE DESTINATION --platform Android
```

Compiler et contrôler la fermeture hors carte et le gain exact sur les deux offres, au format portrait normal et agrandi. La compilation C# Windows/Android public et les assemblies du paquet commun ont été vérifiées ; le rendu complet de la fiche en lecteur et l'appareil Android physique restent à contrôler. La référence IA est une direction visuelle, pas une capture du jeu réel.
