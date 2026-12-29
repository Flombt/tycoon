# Aide

Pour une personne qui découvre. Si un point bloque, copier le message affiché et l'envoyer à Claude : c'est toujours la bonne première réponse.

## Avant de commencer

| Il faut | À savoir |
| --- | --- |
| Un PC Windows 10 ou 11 | Mac et Linux n'ont pas été essayés |
| De la place sur le disque | Unity et Blender sont volumineux ; `python -m usine poste` donne la place libre |
| Un compte Unity | gratuit, à créer soi-même, puis activer la licence personnelle dans Unity Hub |
| Un dossier court | `C:/tycoon` plutôt qu'un dossier OneDrive |

## Ce qui se passe pendant la fabrication

1. Claude imagine le parc et modèle les attractions vedettes.
2. L'usine construit la carte, les bâtiments, les sons et les prix. Rien ne s'affiche, c'est normal.
3. Une fenêtre s'ouvre et le jeu joue seul deux à trois minutes, **à faible volume**. La laisser devant.
4. Claude regarde les images, corrige, puis donne le chemin de `Jouer.cmd`.

## Problèmes fréquents

| Ce qu'on voit | Quoi faire |
| --- | --- |
| « Unity introuvable » | demander à Claude de lancer `python -m usine poste` et de suivre l'aide affichée |
| « Unity n'a pas pu ouvrir le framework » | ouvrir Unity Hub, Preferences, Licenses : la licence personnelle doit être active |
| « Blender introuvable » | installer Blender 5.3, la version essayée |
| « Le moteur ne compile pas » | le SDK .NET 10 manque souvent |
| « La revue a perdu le premier plan trois fois » | laisser la fenêtre du jeu devant, puis demander à Claude de reprendre |
| « Production déjà en cours » | une fabrication tourne encore : attendre sa fin |
| « Une autre revue occupe l'écran » | un autre jeu est en cours de contrôle : attendre |
| Le PC a été éteint au milieu | « Reprends la production. » Les étapes terminées sont gardées |
| Windows prévient au lancement de `Jouer.cmd` | le jeu vient d'être fabriqué sur ce PC et n'a pas de signature : vérifier que le chemin est bien celui du jeu |
| La partie a disparu après une mise à jour | un bâtiment a été ajouté : l'ancienne partie est mise de côté, pas effacée |

## Les mots

| Mot | Sens |
| --- | --- |
| Dépôt | ce dossier, tel qu'il est rangé sur GitHub |
| Usine | les programmes qui transforment une phrase en jeu |
| Squelette | la partie commune à tous les jeux : visiteurs, argent, interface |
| Concept | la description du jeu, écrite par Claude dans un fichier |
| Vedette | l'attraction modelée exprès pour ce jeu |
| Niveau | une amélioration d'un bâtiment ; son modèle change à chaque fois |
| Revue | le contrôle où le jeu s'ouvre et joue tout seul |
| Skill | une fiche de savoir-faire que Claude lit au bon moment |
| APK | le fichier d'installation d'un jeu sur Android |

## Bien demander

- Un thème et un lieu suffisent : « un zoo dans une ancienne carrière ».
- Pour un défaut : une capture d'écran et une phrase.
- Pour un changement : le résultat voulu, pas la façon de faire. « Je veux voir la grande roue depuis l'entrée. »
- Sans idée : « Propose-moi trois thèmes. » Claude a une [liste de pistes](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/idees.md).
