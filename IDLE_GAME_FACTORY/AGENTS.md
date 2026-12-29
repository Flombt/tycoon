# IDLE GAME FACTORY

Lire [le skill](.agents/skills/idle-game-factory/SKILL.md) avant toute action ici. Au premier message, consulter la mémoire indiquée dans les consignes du dossier parent. Pour une reprise, vérifier ensuite `python -m usine etat` et le journal du jeu concerné.

Ce dossier sert tous les jeux. Une modification de `usine/`, `atelier/`, `banc/` ou du paquet du framework se termine par `python -m usine controle`.

## Économie et interface des jeux idle

Pour chaque nouveau jeu idle ou tycoon et chaque reprise de ces mécaniques, appliquer par défaut `tycoon-initiative`, `tycoon-evenements`, `tycoon-boutique`, `tycoon-retour`, `tycoon-publicites` et `tycoon-interface`. Adapter l’événement au décor réel du jeu, conserver un parcours gratuit complet et une seule offre latérale discrète. Retirer des écrans les sous-titres explicatifs, les conversions en euros approximatives et les soldes répétés. Respecter les choix explicites de la personne et vérifier visuellement les écrans avant livraison. Les services marchands restent inactifs sans configuration dédiée.
