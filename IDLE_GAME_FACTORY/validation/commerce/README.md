# Validation du commerce

Contrôles hors ligne du portefeuille, de la boutique et du serveur de reçus. Python 3 suffit, sans rien installer. À lancer depuis la racine du dépôt.

**Équilibrage** : gains hors ligne, échanges, cadeau quotidien, sur 1, 7 et 30 jours.

```
python IDLE_GAME_FACTORY/validation/commerce/equilibre.py
python IDLE_GAME_FACTORY/validation/commerce/equilibre.py --taux 23500 --rendement 1/5 --plafond 120
```

**Reprise des paiements** : 22 tests avec des reçus fictifs, réseau bloqué.

```
python IDLE_GAME_FACTORY/validation/commerce/test_retours.py
python IDLE_GAME_FACTORY/validation/commerce/test_retours.py --serveur DOSSIER -v
```

Sans argument, les tests utilisent `MOBILE_TYCOON_FRAMEWORK/Tools/Commerce/serveur`. Tant que ce dossier n'est pas dans le dépôt, indiquer avec `--serveur` celui qui contient `service.py`. Résultat attendu : `OK (expected failures=1)`. L'échec attendu est un défaut connu, décrit avec son correctif dans la vérification.

| Fichier | Contenu |
|---|---|
| [equilibre.md](equilibre.md) | Prix à garder, deux corrections conseillées, tableaux |
| [interface.md](interface.md) | Relevé des écrans du commerce et correctifs |
| [verification.md](verification.md) | Résultats des tests, défaut trouvé, limites |

Pour un autre jeu, régler `--taux`, `--rendement` et `--plafond`. Si les prix changent dans `GuestWallet.cs`, reporter les nouveaux en tête de `equilibre.py`.
