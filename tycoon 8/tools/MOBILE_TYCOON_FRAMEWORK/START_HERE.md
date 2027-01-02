# Mobile Tycoon Framework

Pour créer ou reprendre un tycoon mobile Unity, intégrer des modèles ou vérifier une livraison, consulter le [skill commun Mobile Tycoon](.agents/skills/mobile-tycoon/SKILL.md).

## Lancer

Ouvre `Builds/Windows/Tycoon.exe` si le joueur est fourni, ou ajoute ce dossier à Unity Hub avec **6000.2.13f1**. Ouvre [Starter.unity](Assets/Tycoon/Scenes/Starter.unity), puis **Play**. La scène contient un témoin fonctionnel à deux bâtiments.

Glisse pour déplacer la carte, pince ou utilise la molette pour zoomer. Touche un bâtiment ou ouvre **Bâtiments**. Le pavillon sert dès le départ. À quatre visites, l’atelier peut être acheté si le solde le permet. Les travaux, les visiteurs et le portefeuille sont enregistrés dans `Application.persistentDataPath/Tycoon/<id>`.

Pour compiler depuis PowerShell, ferme l’éditeur ouvert sur ce projet, puis lance la commande suivante.

```powershell
pwsh -NoProfile -File Tools/Build-Windows.ps1 -Launch
```

Dans Unity, utilise **Mobile Tycoon → Compiler Windows** ou **Vérifier le socle**.

## Démarrer un autre jeu

Pour un jeu complet à partir d'une phrase, utiliser l'[IDLE GAME FACTORY](../IDLE_GAME_FACTORY/START_HERE.md). La commande ci-dessous crée seulement un projet de départ à deux bâtiments.

Depuis le **framework**, Python 3.10+ suffit pour produire une copie autonome. Le dossier dérivé apparaît par défaut dans `../Futurs_jeux/<id>`. Utilise un identifiant unique par jeu.

```powershell
python Tools/NewTycoon.py --name "Prototype" --id prototype
python Tools/NewTycoon.py --name "Mon tycoon" --id mon-tycoon --config scenario.json
```

Le JSON optionnel remplace les blocs fournis de [Site.json](Assets/Tycoon/Config/Site.json). Utilise `--theme`, `--art-direction`, `--environment` ou `--mechanic` pour consigner le brief. Ouvre ensuite le **nouveau dossier** dans Unity et dans le prochain chat Codex. Ces deux copies ont leurs propres assets, code embarqué, identifiants produit et sauvegardes.

## Modifier selon la tâche

| Besoin | Point d’entrée |
| --- | --- |
| Bâtiments, activités, tarifs, objectifs, mécaniques propres au jeu | [Configuration](Docs/CONFIGURATION.md) |
| Modèles, textures, lumière, caméra, animation, HUD | [Art](Docs/ART.md) |
| Files, état, sauvegarde et méthode de vérification | [Technique](Docs/TECHNIQUE.md) |
| Décisions et preuves tirées de Snowlift | [Capitalisation](Docs/CAPITALISATION.md) |
