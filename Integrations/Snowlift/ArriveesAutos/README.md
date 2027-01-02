# Snowlift Valley · Accès Autos

Correctif Windows vérifié sur [Économie 1.4.0](../Economie/README.md) et sur la copie fusionnée du Guide V7. L’onglet Autos affiche « Monter de niveau », puis « Arrivées », puis « Parking ». Au niveau initial, « Arrivées » indique `25,0 s → 24,5 s`.

En carrière neuve, la première voiture apparaît au tick 11. Le délai de base est de 25 secondes dès l’ouverture et après chacun des sept premiers stationnements. Après les huitième, neuvième et dixième stationnements, les délais de 12, 8 et 5 secondes reprennent. Les améliorations d’arrivée et d’agrandissement continuent d’agir sur ce délai. Une partie reprise conserve l’échéance déjà enregistrée.

La commande d’[assemblage Guide V7](../GuideV7/README.md) applique ce correctif avec celui des chutes de neige.

## Appliquer sur un assemblage antérieur et vérifier

Assembler et vérifier le projet de base, puis se placer à la racine d’une copie du projet Unity Windows. Le correctif modifie les empreintes des fichiers vérifiés par le manifeste de la version de base. Indiquer le chemin absolu de [Autos.patch](Autos.patch).

```powershell
git apply --check --ignore-space-change CHEMIN_ABSOLU_VERS_Autos.patch
git apply --ignore-space-change CHEMIN_ABSOLU_VERS_Autos.patch
```

Compiler le lecteur Windows à partir de cette copie. Dans `SimLayoutTests`, rejouer `NewCareerSpacesFirstEightCarsAndKeepsCadenceOnResume`, `OpeningDelayDoesNotAffectTrialLegacyOrSeededScenarios` et `AutosShowsArrivalsAboveCapacityFromTheFirstTick`. Dans le lecteur sur une nouvelle partie de recette, ouvrir la fiche du parking pour vérifier les cartes.
