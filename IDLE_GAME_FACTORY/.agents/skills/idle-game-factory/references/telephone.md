# Version téléphone

Ne compiler ni tester un APK sans une demande explicite pour la tâche en cours. La mention d’un jeu mobile ou une ancienne demande ne suffit pas. **Rien de cette page n'a été essayé avec un jeu de l'usine** : la seule version livrée est celle de Windows. Le dire avant de commencer.

## Ce qui est déjà prêt

- Écran vertical, gestes à un doigt et à deux doigts, sauvegarde à la mise en pause.
- L'interface est contrôlée sur plusieurs tailles d'écran simulées.
- Les personnages, les arbres et le décor sont dessinés par lots, pour ménager l'appareil.

## Ce qu'il faut faire

1. Unity Hub, Installs, ajouter le module Android avec son SDK, son NDK et OpenJDK.
2. Travailler dans le jeu, pas dans le squelette : identifiant propre (`com.<nom>.<jeu>`), nom, icône, version.
3. Ajouter à `ParkAuthoring` une compilation Android séparée. L'usine ne compile que Windows : ne pas remplacer cette étape.
4. Produire d'abord un APK d'essai. La clé de signature d'une publication est créée et gardée par la personne : ni dans le dépôt, ni dans une conversation.
5. Installer sur un vrai appareil.

## À vérifier sur l'appareil

- Encoche et barre de gestes : aucun bouton dessous.
- Lisibilité à bout de bras, appuis au pouce, zoom à deux doigts.
- Fluidité et chaleur après dix minutes avec « Tout au maximum ».
- Appel reçu, écran éteint, application fermée : la partie revient au même point.
- Son coupé par le bouton de l'appareil, reprise après un casque débranché.

Un défaut trouvé là rejoint [defauts.json](../../../../defauts.json).
