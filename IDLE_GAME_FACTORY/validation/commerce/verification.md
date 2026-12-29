# Vérification de la reprise des paiements

**Aucun double crédit ni crédit sans reçu valide dans les cas testés.** Un défaut trouvé dans `service.py` : plusieurs services lancés ensemble sur un registre neuf peuvent planter au tout premier démarrage. Aucun achat n'est perdu, et le correctif ci-dessous a été essayé avec succès.

## Résultats

| Suite | Résultat |
|---|---|
| `test_retours.py`, 22 tests | 21 réussis, 1 échec attendu (le défaut ci-dessous) |
| `test_service.py` d'origine, 7 tests | 7 réussis |
| `equilibre.py`, contrôles internes | réussis |

Python 3.14 sous Windows, environ 3 secondes. Le réseau est bloqué pendant les tests ; comptes, jetons et reçus sont fictifs. Aucun fournisseur contacté.

```
python test_retours.py --serveur DOSSIER_DU_SERVEUR -v
```

`DOSSIER_DU_SERVEUR` contient `service.py`. Dans le dépôt, l'argument est facultatif une fois `MOBILE_TYCOON_FRAMEWORK/Tools/Commerce/serveur` présent. La sortie attendue se termine par `OK (expected failures=1)`.

## Ce qui est couvert

| Demande | Cas testés |
|---|---|
| Redémarrage entre validation et livraison | nouveau service, processus tué net, réponse de livraison perdue, fournisseur en panne, registre occupé, livraison sans validation |
| Reçu consommé ou remboursé | avant validation, entre validation et livraison, après livraison, achat annulé, reçu incomplet |
| Commande simultanée | 12 demandes sur deux services, validation pendant la livraison, 16 commandes différentes, deux comptes pour un jeton, 4 processus au redémarrage |
| Jeux et environnements | même jeton dans deux jeux, registres séparés, reçu d'essai en réel et inversement, redémarrage dans le mauvais mode, ni jeton ni compte en clair dans le registre |

**Les tests savent échouer.** 14 défauts ont été introduits un par un dans des copies de `service.py` (contrôle du remboursement retiré, jeu ignoré, clé unique retirée, etc.) : 14 détectés. **Ils sont stables** : 24 passages sur 24.

## Défaut : premier démarrage simultané

`PRAGMA journal_mode=WAL` n'attend pas quand un autre service prépare le même registre neuf : `create` s'arrête sur « database is locked ». Mesure avec 4 processus : 345 démarrages en échec sur 600 avec un registre neuf, 0 sur 600 avec un registre existant.

Correctif essayé, 0 échec sur 600 :

```python
    limit = time.monotonic() + 5
    while True:
        try:
            with closing(sqlite3.connect(path)) as db:
                ...  # PRAGMA et CREATE TABLE inchangés
            break
        except sqlite3.OperationalError:
            if time.monotonic() > limit:
                raise
            time.sleep(.05)
```

Une fois `service.py` corrigé, `test_registre_neuf_occupe_au_premier_demarrage` signalera un « succès inattendu ». Il suffira de retirer la ligne `@unittest.expectedFailure`.

## Comportements à connaître

- **Remboursement après validation.** `/verify` refuse alors le reçu, mais `/complete` répond encore 200 : il ne réinterroge pas le magasin. C'est cohérent avec le client, qui appelle `/complete` après avoir enregistré les joyaux. En revanche, rien ne retire les joyaux d'un achat remboursé plus tard.
- **Deux validations avant la livraison.** Elles reçoivent toutes deux `delivered: false` avec le même identifiant. L'absence de double crédit repose donc sur la liste `orders` de la sauvegarde. À la lecture, `DeliverOrder` reconnaît bien une commande déjà enregistrée et termine la livraison.
- **Réinstallation avant livraison.** L'identifiant d'installation change, donc le serveur refuse le reçu : le joueur ne reçoit pas les joyaux de cet achat.
- **Sauvegarde ancienne restaurée après livraison.** Le serveur répond `delivered: true` et le client confirme sans recréditer.

## Limites

- Aucun échange avec Google Play, ni achat réel ou de test, ni Android, ni Unity. Le format des reçus est celui attendu par `service.py`, pas un reçu observé.
- Le client C# a été lu, pas exécuté.
- Non testés : coupure de courant pendant l'écriture, disque plein, registre sur un disque réseau, charge élevée.
