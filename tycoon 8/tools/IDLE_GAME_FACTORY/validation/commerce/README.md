# Validation du commerce

Contrôles hors ligne du portefeuille, de la boutique et du serveur de reçus. Python 3 suffit, sans rien installer. À lancer depuis la racine du dépôt.

Commencer par les [15 cas classés](corrections/README.md). Ils couvrent les arrivées, les saisons, les soldes, l’interface, les enregistrements et les commandes.

## Mesurer les gains sur 1, 7 et 30 jours

```
python IDLE_GAME_FACTORY/validation/commerce/equilibre.py
python IDLE_GAME_FACTORY/validation/commerce/equilibre.py --taux 23500 --rendement 1/5 --plafond 120
```

## Vérifier les paiements sans connexion

Les 22 tests de reprise utilisent des reçus fictifs et bloquent tout accès réseau.

```
python IDLE_GAME_FACTORY/validation/commerce/test_retours.py
python IDLE_GAME_FACTORY/validation/commerce/test_retours.py --serveur DOSSIER -v
```

Sans argument, les tests utilisent `MOBILE_TYCOON_FRAMEWORK/Tools/Commerce/serveur`. Les 22 tests doivent aboutir sans exception attendue. Le [guide illustré](../../.agents/skills/idle-game-factory/references/commerce.md) décrit les choix appliqués au jeu.

| Fichier | Contenu |
|---|---|
| [equilibre.md](equilibre.md) | Prix à garder, deux corrections appliquées, tableaux |
| [interface.md](interface.md) | Relevé des écrans du commerce et correctifs |
| [verification.md](verification.md) | Résultats des tests, défaut trouvé, limites |

Pour un autre jeu, régler `--taux`, `--rendement` et `--plafond`. Si les prix changent dans `GuestWallet.cs`, reporter les nouveaux en tête de `equilibre.py`.

## Bilan Windows de Snowlift Valley 1.3.0

Sur les compilations successives de la 1.3.0, les séries terminées couvrent 625 cas Unity distincts. Le décompte réunit 493 cas de logique, 88 en mode jeu et 44 d’endurance. Les répétitions interrompues sont exclues. Les trajets et les captures précèdent les dernières retouches. La compilation livrée a été ouverte en 486 × 864 sans son après vérification de l’archive.

| Scénario | Mesure |
|---|---|
| Car de 200 en station maximale, voitures en circulation | 200 descentes, 200 forfaits, 100 locations, 200 retours, 21 suivis de caméra |
| Derniers événements après l’appel | Forfait à 10 min 05 s, location à 10 min 37 s et retour à 23 min 57 s |
| Huit départs ouverts | De 24 à 26 premiers départs par installation. Aucune vente, location ou sortie en double par passager |
| Car offert avec sauvegarde et reprise | 50 forfaits et 50 retours au démarrage puis à la station maximale, en 659 s et 984 s de simulation |
| Jeu généré avec un autre thème | 29 contrôles réussis au parc aquatique et 29 à la fête foraine, y compris les refus d’écriture |
| Serveur et configuration | 22 tests de reprise, 7 tests du service et 7 de l’installation avec données fictives |

### Choisir les contrôles selon le changement

- Si le quai ou les itinéraires changent, vérifier l’arrivée de tous les passagers, la répartition des premiers trajets et les retours individuels. Un compteur global seul peut masquer un doublon.
- Si le portefeuille ou la sauvegarde change, interrompre un groupe en cours, reprendre la partie, changer de saison et provoquer un refus d’écriture dans un profil jetable.
- Pour une retouche de texte, relire la petite fenêtre avec les deux tailles de texte. Éviter de relancer une endurance complète quand les règles de circulation sont inchangées.

Ces mesures sont des repères pour la station de ski. Adapter les seuils au parc créé. Les essais locaux ne valident pas la facturation ni la diffusion publicitaire en production. Voir le [guide des services](../../../MOBILE_TYCOON_FRAMEWORK/Tools/Commerce/README.md) et les [contrôles de reprise](verification.md).
