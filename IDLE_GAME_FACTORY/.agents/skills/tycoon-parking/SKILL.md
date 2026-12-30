---
name: tycoon-parking
description: "Parking, voitures, navette et passage piéton d'un jeu tycoon : bibliothèque de 27 configurations en dix niveaux, choisies selon le thème, le relief, l'espace et l'affluence, avec leur route, leurs allées et leur entrée. À appliquer dès qu'il est question de parking, de voitures, d'arrivées de visiteurs, ou quand un jeu n'a pas de vrai parking."
---

# Parking des tycoons

## Choisir

L'étape `concept` choisit seule et fige le résultat dans `Fabrique/parking.json` : plan, taille, matières, arbres et raison du choix. Un jeu fabriqué avant la bibliothèque garde son parking. Aider le choix en décrivant le terrain dans [concept.json](../idle-game-factory/references/concept.md) :

```json
"parking": {"titre": "Parking du port", "terrain": {"relief": "littoral", "largeur": 48, "profondeur": 36, "visiteurs": 220}}
```

Reliefs : `plat`, `pente`, `ville`, `littoral`, `espace`. Pour imposer un plan : `"modele": "portuaire/quais"`, `"taille": "compact"`, `"moyen"` ou `"grand"`. Les 27 plans et leurs dimensions : `python -m usine parkings`. Le classement pour un jeu : `python -m usine parkings choisir JEU`.

Deux jeux voisins ne reçoivent pas le même plan. Un même plan change de matière, d'arbres, d'abris et de couleurs avec le jeu.

## Ce qui va ensemble

Un plan décrit d'un coup la chaussée, les places, les marches à pied, la rampe d'accès et le portillon. Le modèle Blender, la carte, la simulation et les contrôles lisent les mêmes lignes. La route du parc se courbe avant et après le parking, hors du paysage utile. Ne jamais déplacer un arbre, une place ou un poteau dans le modèle seul : corriger le plan dans `usine/parkings/catalogue.py` ou la règle dans `atelier/parkings3d.py`.

Une place ouverte garde son emplacement et ses trajets jusqu'au niveau 10. Les extensions s'ouvrent autour des voitures sans arrêter la circulation.

Aux heures de sortie, chaque voiture prête réserve son créneau dans l'ordre d'attente. Les autres partent aussitôt si ces créneaux tiennent à deux secondes près, et les piétons respectent les deux premiers. Ne jamais arrêter tout le parking pour une seule voiture. Une allée droite sans issue vise 16 places au plus avant l'ouverture de la voie suivante (`relais`). Juger l'attente sur plusieurs tirages : un seul peut être chanceux. Mesurer aussi le pas de simulation le plus lent, le jeu tourne sur téléphone.

## Règles mesurées

| Règle | Raison |
| --- | --- |
| Marche à 1,43 m de l'axe de la voie | Le moteur garde 1,07 m entre une voiture et un marcheur, qui tient lui-même sa droite à 20 cm. Trois centimètres de moins et chaque piéton arrête la voie |
| Contrôler le marcheur réel, aller et retour | Il coupe les virages et s'écarte de l'axe : l'axe seul ne prouve rien |
| Deux voies se croisent au même niveau ou avec 1,90 m entre elles | Une rampe qui part sur la voie de l'étage la recouvre |
| Aucun retour en arrière à pied | Le visiteur change de côté d'un coup et saute à l'image |
| Le sol suit aussi les paliers réservés aux piétons | Un escalier peut mener à un palier sans aucune place |

## Ajouter une configuration

1. Écrire son tracé dans `catalogue.py` avec `Voie` et l'inscrire dans `CONFIGS`.
2. `python -m usine parkings controle famille/nom` : pentes, virages, manœuvres, capacités, ressemblance avec les autres plans.
3. `python -m usine parkings circulation famille/nom --taille grand` : le vrai moteur, parc plein, aux dix niveaux.
4. `python -m usine parkings exporter famille/nom DOSSIER --vue DOSSIER_VUES` : les dix modèles et le contrôle par rayons. Regarder les niveaux 1, 5 et 10.
5. Demander la relecture de `qa-parking`, puis lancer l'[essai dans Unity](../../../validation/parkings/README.md).

`exporter` sert aussi à prendre un parking pour un projet Unity étranger à l'usine.

Voir les [neuf familles et les contrôles](../idle-game-factory/references/parking.md), puis [l'arrivée complète](../tycoon-accueil/SKILL.md).
