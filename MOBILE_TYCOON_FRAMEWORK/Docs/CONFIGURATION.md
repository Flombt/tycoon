# Configurer un tycoon

Le générateur accepte un JSON partiel ou complet du schéma 1. Les clés fournies remplacent celles de [Site.json](../Assets/Tycoon/Config/Site.json). Une liste fournie remplace la liste entière. Le titre et l’identifiant proviennent de `--name` et `--id`. Pour écrire un scénario, pars du fichier d’exemple et modifie uniquement les paramètres nécessaires.

| Clés | Effet |
| --- | --- |
| `startingCents`, `offlineLimitSeconds` | Portefeuille initial en centimes et plafond d’absence en secondes. Zéro désactive le crédit d’absence. |
| `facilities[].id`, `label`, `activity` | Identifiant stable pour la sauvegarde et l’habillage, nom et action visibles. |
| `x`, `z` | Position au sol. Le point de service se trouve devant le bâtiment, sur l’axe −Z. |
| `initialLevel`, `maxLevel`, `queueSlots` | Niveau initial, plafond d’amélioration et nombre de places de départ. Le niveau zéro garde le lieu en forêt, sans parcelle visible. Un bâtiment initialement ouvert est requis. |
| `unlockAfterServed`, `buildCents`, `workSeconds` | Seuil de visites, prix et durée des travaux. |
| `fareCents`, `upgradeCents`, `arrivalSeconds`, `serviceSeconds` | Tarif, coût de base, intervalle d’arrivée et temps de service. Prix et durées sont saisis dans les unités indiquées par leur nom. |
| `milestones[]` | Texte et seuil `served` du prochain objectif. Les seuils de la liste montent strictement. |
| `theme`, `artDirection`, `environment`, `mechanics` | Brief pour l’agent et les créateurs. L’habillage réel se règle dans Unity. Une mécanique décrite dans le brief reste à implémenter. |

Chaque bâtiment gère un point de service. La capacité augmente la réserve de file jusqu’à huit, la vitesse réduit le délai du service suivant et le tarif change pour les visites qui n’ont pas encore commencé à payer. Les objectifs utilisent le nombre total de visites servies. Préserve l’ordre et les identifiants des bâtiments lorsque tu fais évoluer un jeu publié. Pour déplacer un bâtiment sous une partie existante, prévois une migration de ses parcours et de ses visiteurs. Pour réorganiser librement une scène pendant le prototypage, utilise un nouvel identifiant de site.

## Donner une forme au jeu

Dessine l’implantation avec une zone libre d’environ 5 m de large sur 8 m devant chaque bâtiment. Dans le témoin, les deux parvis sont côte à côte. Contrôle le croisement des trajectoires si tu changes l’implantation. Les trajectoires standards sont calculées depuis `FacilitySpec`. Associe un prefab à chaque identifiant dans [Theme.asset](../Assets/Tycoon/DemoArt/Theme.asset). Sans entrée dédiée, le bâtiment prend le prefab générique.

## Ajouter une mécanique propre à un jeu

Place le code spécifique sous `Assets`. Un composant de scène peut lire `TycoonGame.Session`, écouter `SessionChanged` pour la première ouverture et les reprises, et réagir à `SiteChanged` pour les ventes, achats et fins de travaux. Détache les abonnements à la désactivation du composant. Ces événements sont destinés aux réactions de présentation. Passe les règles ayant un effet sur le portefeuille ou l’état durable par le modèle, à un pas déterminé. Si la règle ajoute un champ persistant, migre le format et vérifie une partie antérieure.

Chaque dérivé emporte une copie du package embarqué. Répercute les corrections communes par mise à jour explicite de la version et du package dans chaque dérivé concerné. Vérifie la sauvegarde et la scène de chaque jeu après cette opération.
