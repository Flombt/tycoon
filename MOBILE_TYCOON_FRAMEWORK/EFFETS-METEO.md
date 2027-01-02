# Effets météo réutilisables

[RainOverlay](Packages/com.flo.mobile-tycoon/Runtime/Weather/RainOverlay.cs) dessine des gouttes obliques et des éclaboussures. [MeteorOverlay](Packages/com.flo.mobile-tycoon/Runtime/Weather/MeteorOverlay.cs) dessine des météores aux traînées chaudes, suivies de braises. Les deux effets utilisent des formes générées dans UI Toolkit. Ils font partie du paquet Mobile Tycoon et s’adaptent à la taille de la vue.

Instancier l’effet sélectionné, l’ajouter derrière le HUD, puis lui transmettre le temps écoulé depuis son démarrage. Respecter les réglages Particules et Mouvements réduits du jeu.

```csharp
using MobileTycoon;

WeatherOverlay weather = new RainOverlay(); // ou new MeteorOverlay()
root.Insert(root.IndexOf(hud), weather);
weather.SetTime(elapsedSeconds);
```

Ici, root contient le HUD et couvre la zone de jeu. Appeler SetTime avec le temps de jeu en secondes pendant l’effet et RemoveFromHierarchy lors de son arrêt. Le calque s’adapte à la zone disponible et laisse passer les clics. Le jeu choisit le calendrier et la durée de l’effet.

[Recette historique dans Ski Tycoon](../Integrations/Snowlift/ApercusMeteo/README.md)
