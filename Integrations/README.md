# Intégrations de production

La fabrique utilise ces outils quand le brief appelle un personnage articulé, une pièce technique, une texture travaillée ou un cycle d’attraction spécifique. Le [skill tycoon-outils-externes](../IDLE_GAME_FACTORY/.agents/skills/tycoon-outils-externes/SKILL.md) relie chaque besoin à une commande et à un contrôle court.

## Atelier Blender

| Extension | Usage | Dépôt source |
| --- | --- | --- |
| MPFB2 2.0.18 | Créer une base humaine éditable avec un squelette de jeu. | [makehumancommunity/mpfb2](https://github.com/makehumancommunity/mpfb2) |
| ND 2.2.1 | Façonner des pièces rigides avec des découpes, des chanfreins et des répétitions modifiables. | [hugemenace/nd](https://github.com/hugemenace/nd) |
| Ucupaint 3.0.2 | Peindre par couches et produire les cartes d’un matériau destiné à Unity. | [ucupumar/ucupaint](https://github.com/ucupumar/ucupaint) |

Depuis la racine du dépôt, ces commandes utilisent la détection Blender de la fabrique. Elles ont été vérifiées avec Blender 5.3.1. Si nécessaire, donne son chemin par `--blender` avant la sous-commande. Les [archives versionnées](Atelier_Blender/extensions.json) sont téléchargées et vérifiées avant installation dans le profil Windows `%LOCALAPPDATA%/Tycoon/Blender`.

```powershell
python -B Integrations/Atelier_Blender/blender_atelier.py installer mpfb nd ucupaint
python -B Integrations/Atelier_Blender/blender_atelier.py verifier
```

La commande suivante crée un fichier neuf avec le corps, ses poids et le rig Game Engine de MPFB2. Elle installe MPFB2 dans l’atelier s’il manque.

```powershell
python -B Integrations/Atelier_Blender/blender_atelier.py personnage Atelier/visiteur-source.blend
```

Donne au personnage une silhouette et une tenue propres au jeu. Prépare une géométrie adaptée à la foule et relève le nombre d’os et de triangles dans l’export réel. Pour un geste d’embarquement, place le repère du siège et de la poignée, puis vérifie la pose de montée et de sortie à la caméra du jeu. Les conditions de redistribution des accessoires et textures se vérifient dans leur source.

Pour finir une pièce rigide avec ND ou travailler un matériau dans Ucupaint, ouvre une copie de travail dans le profil de l’atelier. ND est disponible dans la vue 3D et Ucupaint dans son panneau latéral. Pour Unity, produis des cartes image et associe-les au matériau du moteur utilisé par le projet.

```powershell
python -B Integrations/Atelier_Blender/blender_atelier.py ouvrir Atelier/attraction-travail.blend --outils nd ucupaint
```

Pour une pièce répétée, reporte ses dimensions et ses repères dans le gabarit du jeu. Le [contrat des modèles](../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/modeles.md) décrit les mesures, les vues et l’import Unity.

## Cycle d’attraction

Le module [CycleAttraction](Cycles/CycleAttraction.cs) utilise [Stateless](https://github.com/dotnet-state-machine/stateless) [5.20.1](https://www.nuget.org/packages/Stateless/5.20.1) pour les phases fermé, embarquement, trajet et débarquement. Il s’appuie sur l’état de la simulation pour que la phase puisse être enregistrée et restaurée avec la partie.

```powershell
$cyclesTycoon = Join-Path $env:LOCALAPPDATA 'Tycoon/Cycles'
dotnet publish Integrations/Cycles/Tycoon.Cycles.csproj -c Release --artifacts-path "$cyclesTycoon/build" -o "$cyclesTycoon/dll"
```

Pour une attraction qui utilise ce cycle, place `Tycoon.Cycles.dll` et `Stateless.dll` dans `Assets/Plugins/TycoonCycles` de son projet Unity. L’état sérialisé par le jeu fournit la lecture et l’écriture de la phase. La simulation appelle l’ouverture, le départ, l’arrivée et la fin du débarquement à ses propres échéances. Elle transmet le nombre de visiteurs effectivement montés et l’état des accès avant le départ. La vue joue les gestes et affiche la jauge d’après l’état obtenu.

Vérifie un départ valide, un accès ouvert et une sortie avec un siège encore occupé. Une partie reprise en plein trajet doit pouvoir poursuivre jusqu’à la sortie.

## Montage

Pour une bande-annonce ou un montage de rushes demandé, utilise [le parcours MoviePy](../IDLE_GAME_FACTORY/.agents/skills/tycoon-montage/SKILL.md). [Dépôt MoviePy](https://github.com/Zulko/moviepy)
