---
name: tycoon-bugs
description: Bugs déjà rencontrés et corrigés dans les jeux tycoon, avec leur cause et le test qui les empêche de revenir. À consulter avant d'écrire ou de modifier une file, un guichet, un parking, un transport, une activité, une sauvegarde, un paiement, une publicité, une boutique, une caméra ou un modèle animé, et dès qu'un visiteur se bloque, traverse un objet, attend sans raison ou qu'une partie se charge mal.
---

# Bugs déjà rencontrés

Chercher avant d'écrire, pas après. Trois sources, de la plus courte à la plus détaillée :

| Besoin | Où |
| --- | --- |
| Ce que l'usine empêche et contrôle déjà | [defauts.json](../../../IDLE_GAME_FACTORY/defauts.json) : vu, cause, prévention, contrôle |
| Règles par sujet, en une page | [lecons.md](../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/lecons.md) |
| Un cas précis : reproduction, cause, correction, test | [les 52 fiches du ski](../../../BUGS-ET-CORRECTIONS/README.md), huit familles |
| Boutique, groupes offerts, retours, profils et paiements | [15 cas de correction et de prévention](../../../IDLE_GAME_FACTORY/validation/commerce/corrections/README.md) |
| Ce qui se voyait mal à l'écran | [carnet visuel](../../../BUGS-ET-CORRECTIONS/carnet-visuel.md) |
| Quoi éprouver pour une mécanique nouvelle | [plan de tests](../../../BUGS-ET-CORRECTIONS/09-prevention/01-plan-de-tests-pour-un-autre-jeu.md) |

[Inventaire des scénarios historiques](../../../IDLE_GAME_FACTORY/validation/snowlift/README.md) · [Références visuelles actuelles et textes à supprimer](../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/snowlift.md)

## Méthode

1. Chercher le symptôme par mot dans ces fichiers (`grep`), n'ouvrir que la fiche utile.
2. Reprendre la section « À reprendre dans un autre jeu ». Les distances et les durées citées valent pour le ski.
3. Reproduire le défaut avant de corriger, sur une partie courte et une graine notée.
4. Corriger la cause dans le squelette ou l'usine si d'autres jeux peuvent l'avoir, avec un contrôle qui échoue sans la correction.
5. Ajouter une ligne à `defauts.json`, puis `python -m usine controle`.
