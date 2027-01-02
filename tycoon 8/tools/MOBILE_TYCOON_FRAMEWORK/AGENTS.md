# Mobile Tycoon Framework

Pour créer ou reprendre un tycoon mobile Unity, intégrer des modèles ou vérifier une livraison, consulter le [skill commun Mobile Tycoon](.agents/skills/mobile-tycoon/SKILL.md).

Projet Unity 6000.2.13f1, portrait, Built-in Render Pipeline et Input System. Ouvre [START_HERE.md](START_HERE.md) pour lancer le témoin ou créer un projet dérivé.

- Mécaniques communes dans `Packages/com.flo.mobile-tycoon/Runtime`. Jeu, profil, scène, interface et art dans `Assets/Tycoon`.
- La simulation avance à 30 Hz et possède les visites, transactions et paliers. Les vues interpolent et répondent aux événements.
- Conserve les identifiants de sauvegarde publiés. Teste achat, file et reprise sur une copie de partie quand tu changes ces systèmes.
- Windows portrait pour la vérification locale. Android uniquement sur demande explicite.

| Tâche | Lire |
| --- | --- |
| Configurer un jeu, brancher une mécanique | [Configuration](Docs/CONFIGURATION.md) |
| Caméra, interface, modèles, matériaux et animations | [Art](Docs/ART.md) |
| État, économie, persistance, régressions | [Technique](Docs/TECHNIQUE.md) |
| Historique, preuves et dette du jeu source | [Capitalisation](Docs/CAPITALISATION.md) |
