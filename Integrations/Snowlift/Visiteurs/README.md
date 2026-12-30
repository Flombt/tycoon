# Visiteurs du parvis de Val des Pins

Ce lot ajoute deux tenues hivernales au skieur articulé de Snowlift Valley 1.3.0 et stabilise ses appuis au virage, à l’arrêt et à la reprise de la marche. Les positions et états de référence viennent de la simulation. La même géométrie sert aux deux tenues et le jeu recycle ses visiteurs avec les trois niveaux de détail existants.

## Essayer sur une copie

Depuis la racine du dépôt, avec Python 3.9 ou plus récent et Git, indiquer un projet 1.3.0 déjà assemblé. Pour obtenir cette base depuis la 1.2.0, suivre d’abord le [guide d’intégration de la station](../README.md).

```powershell
python Integrations/Snowlift/Visiteurs/appliquer.py "PROJET_1.3.0" "COPIE_VISITEURS"
```

L’application vérifie les empreintes des fichiers qu’elle doit remplacer et de leurs `.meta`, puis crée une nouvelle copie du projet. Les dépendances de scène utilisent les GUID existants. La copie inclut les ressources générées nécessaires et utilise le nom de produit `Snowlift Valley Visiteurs` pour isoler ses profils d’essai. Ouvrir cette copie avec Unity 6000.2.13f1 et la scène `Assets/Snowlift/Scenes/ValDesPins.unity`.

## Réviser le modèle

Le [Blender éditable](Blender/Skieurs-ValDesPins-04.blend) et le [FBX d’échange](Blender/SV_Rider-04.fbx) utilisent les quinze pivots du skieur et la palette de la station. Le [script d’export](Blender/exporter.py) rouvre le `.blend`, vérifie les pièces et leurs UV et exporte uniquement le personnage articulé. Copier le script et le `.blend` dans un dossier de travail neuf puis y exécuter la commande suivante.

```powershell
blender --background --factory-startup --disable-autoexec --offline-mode --python-exit-code 1 --python exporter.py -- 04
```

Le [script de fabrication](Blender/tenues.py) reproduit la variante depuis `Skieurs-ValDesPins-03.blend` de la bibliothèque de création 3D de Snowlift. Après un changement de FBX, conserver le `.meta` de `SV_Rider.fbx` et passer par le générateur Unity existant sur une copie pour mettre à jour les ressources `Generated/Skieurs`.

## Vérifications

- Rejouer `RiderTests` et `ApronTests` en Edit Mode. En Play Mode, `GaitPlay` contrôle les appuis, le regard à la première pose, le recyclage de la tenue et le raccord avec l’escalier. `RiderPlay`, `Pool22Play` et `ValleyDetailPlay` couvrent l’équipement, le recyclage et le niveau de détail.
- Sur la référence de Claude, graine 420 et visiteur 15 entre les ticks 380 et 830, le glissement cumulé passe de 91,8 cm à 1,7 cm et le pire appui de 24,6 cm à 0,11 cm. Les 3 343 lignes de position, d’état, de vitesse et de distance comparées concordent. Les tenues ont été examinées depuis la caméra de jeu et en vue rapprochée.
- Le lot publié, appliqué à une copie neuve de la 1.3.0, passe 9 cas Edit Mode et 22 cas Play Mode de ses suites et de leurs voisines. La version Windows compilée depuis cette copie a tourné 70 secondes sur une partie d’essai, sans erreur au journal.
- L’escalier du parking souterrain a été filmé à l’angle de la caméra du jeu, à la montée et à la descente. Les bottes se posent sur les marches et le passage au sol plat ne saute pas. Pour photographier un personnage animé dans un test, passer à l’image suivante avant chaque capture. Unity ne recalcule sa peau qu’une fois par image et une pose figée passerait pour correcte.
- Le scénario du car de 50 montre jusqu’à 21 de ses passagers simultanément. Dans l’éditeur, sur une paire de passes avec le processeur sous 20 % au départ, la mise à jour du jeu passe de 0,91 à 1,02 ms par image en médiane et le rendu de 4,64 à 4,71 ms. Trois paires sous charge donnent de −4 à +5 % pour la mise à jour, en médiane par passe, et aucune hausse du rendu. La nouvelle marche coûte donc au plus environ un dixième de milliseconde par image dans ces relevés. Au même instant, la scène compte environ 73 000 triangles de moins, un appel de rendu et sept changements d’état du rendu de plus.
