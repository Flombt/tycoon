---
name: mobile-tycoon
description: Créer, reprendre et vérifier un jeu mobile de gestion Unity de la famille Mobile Tycoon. À utiliser pour démarrer depuis le framework, intégrer un lot de modèles, reprendre les rôles de production ou modifier économie, caméra portrait, parcours et sauvegardes.
---

# Mobile Tycoon

Pour chaque nouveau jeu IDLE et toute reprise d’interface, appliquer le skill global [tycoon-interface](../../../../.claude/skills/tycoon-interface/SKILL.md). Reprendre les écrans du jeu de ski, les petits personnages, les réglages, les positions des boutons et les textes courts. Exclure la commande du bus de 200 visiteurs.

Repérer la racine qui contient `Assets`, `Packages` et `ProjectSettings`. Lire son [guide](../../../START_HERE.md) et le suivi du jeu s'il existe. À la reprise, vérifier d'abord ce qui tourne, le dernier contrôle et les changements locaux. Repartir du premier point incomplet.

- **Prévenir les régressions dès la création.** Avant de concevoir les mécaniques ou de générer le projet, ouvrir le dossier des corrections et le plan de tests depuis le [retour d’expérience](../../../RETOUR-EXPERIENCE.md). Lire les fiches des systèmes présents dans le nouveau jeu et reprendre leurs critères avec ses propres capacités, trajets et règles. Avant de livrer, vérifier ces cas dans les essais du jeu.

- **Créer un jeu complet depuis une phrase.** Suivre le skill [idle-game-factory](../../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/SKILL.md), qui produit concept, modèles, économie, Unity et contrôles.
- **Créer un projet de départ.** Depuis le framework, lancer `python Tools/NewTycoon.py --name "Nom du jeu" --id nom-du-jeu` avec un identifiant neuf. Le nouveau projet embarque le paquet, ce skill et le guide de production. Vérifier le nom du produit, les identifiants de plateforme, le GUID et le dossier de sauvegarde. Conserver les identifiants déjà publiés.
- **Prévoir les rappels Android.** Pour chaque nouveau tycoon, appliquer [tycoon-notifications](https://github.com/Flombt/tycoon/blob/main/IDLE_GAME_FACTORY/.agents/skills/tycoon-notifications/SKILL.md). Partir du transport commun dans le paquet, choisir un déclencheur du jeu et une destination accessible au toucher.
- **Organiser l'équipe.** Pour reprendre les profils ou répartir des chantiers, lire [Équipe et responsabilités](references/equipe.md). Reprendre les agents disponibles quand la délégation est demandée et permise. Pour une tâche courte, ne charger que le profil utile.
- **Implémenter.** Dans `Packages/com.flo.mobile-tycoon/Runtime`, partir de `SiteDefinition` pour la validation, `TycoonSession` et `FixedStepper` pour la simulation, `RoadPath` pour les trajets, `SiteArchive` pour la persistance. `TycoonGame` relie `TycoonWorld`, `VisitorVisual`, `TycoonCamera`, `WorldGestures` et `TycoonHud`. La scène, le catalogue, les tests et l'art du jeu sont dans `Assets/Tycoon`.
- **Ajouter au paquet commun.** Placer les sources et leurs métadonnées dans le paquet. Garder les guides Markdown dans le dossier du framework, hors du dossier Packages. Exécuter le [contrôle de copie téléphone](../../../../IDLE_GAME_FACTORY/validation/equipe/test_telephone.py) après tout ajout au paquet.
- **Placer et faire interagir les personnages.** Pour une arrivée en véhicule, un guichet ou une répartition dans les ateliers, appliquer les [préférences de la personne sur les parcours des visiteurs](references/production.md#parcours-des-visiteurs).
- **Intégrer ou diagnostiquer.** Lire les sections utiles de [Production et régressions](references/production.md) sur les appuis, les postes physiques, le transport collectif, le premier achat et la comparaison des stratégies. Pour une décision historique, consulter le [retour d'expérience](../../../RETOUR-EXPERIENCE.md). Garder les particularités d'un jeu dans sa copie.
- **Livrer.** Pour la personne, privilégier la version Windows verticale 486 × 864 et les contrôles ciblés. Compiler ou tester un APK seulement sur demande explicite pour la tâche. Distinguer les résultats de simulation, de l'éditeur, du lecteur Windows et du matériel mobile. Ne publier aucun fichier sans instruction.

## Économie et interface des jeux idle

Pour chaque nouveau jeu idle ou tycoon et chaque reprise de ces mécaniques, appliquer par défaut `tycoon-initiative`, `tycoon-evenements`, `tycoon-boutique`, `tycoon-retour`, `tycoon-publicites` et `tycoon-interface`. Adapter l’événement au décor réel du jeu, conserver un parcours gratuit complet et une seule offre latérale discrète. Retirer des écrans les sous-titres explicatifs, les conversions en euros approximatives et les soldes répétés. Respecter les choix explicites de la personne et vérifier visuellement les écrans avant livraison. Les services marchands restent inactifs sans configuration dédiée.
