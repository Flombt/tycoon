# Chutes de neige dans Snowlift Valley

Sous Windows, la neige tombe de 20:00 à 25:00 de temps joué, puis de 50:00 à 55:00, de 80:00 à 85:00 et ainsi de suite. Le calendrier suit le compteur sauvegardé du profil. Le temps passé hors jeu ne compte pas.

Dans **Réglages**, **Simuler la neige** ouvre la carte et déclenche un aperçu de cinq minutes. Le même bouton permet de l’arrêter. Les chutes prévues gardent leurs créneaux. L’animation passe derrière l’interface et respecte les préférences de particules et de mouvements réduits.

Le correctif fait partie de l’[assemblage Guide V7](../GuideV7/README.md), qui l’applique avec la variante de réglages mobile et le contrôle des empreintes.

## Appliquer sur une copie Économie 1.4.0

Ouvrir une copie du projet privé Windows **Économie 1.4.0**, sur Unity 6000.2.13f1. Depuis la racine du projet Unity, indiquer le chemin vers [Station.patch](Station.patch).

```powershell
git apply --check --ignore-space-change CHEMIN_VERS_STATION.patch
git apply --ignore-space-change CHEMIN_VERS_STATION.patch
```

## Contrôles effectués

- Cinq essais C# sous Mono couvrent les bornes exactes de 20, 50 et 80 minutes, le chevauchement avec un aperçu, son expiration et son arrêt. Les tests sont livrés dans le correctif, sous Tests/EditMode.
- Le lecteur Windows instrumenté a vérifié la commande, le retour à la carte, l’arrêt, le réglage de particules et les mouvements réduits en 486 × 864, 390 × 844 et 360 × 640. Les captures montrent le déplacement des flocons et les deux libellés dans les réglages.
- Le correctif a été réappliqué aux fichiers de départ et comparé aux six fichiers source validés.
