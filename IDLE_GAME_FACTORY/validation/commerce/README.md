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
