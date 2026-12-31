# Sauvegardes et achats

[Sommaire](README.md)

## J13 · Deux services ouvrent le registre en même temps

*Défaut reproduit par Claude*

### Reproduire

Démarrer plusieurs processus sur une base SQLite vierge ou conserver un verrou temporaire pendant le démarrage.

### Cause

L’activation du journal WAL pouvait renvoyer immédiatement une erreur de verrouillage. Le service devenait indisponible avant de traiter la première demande.

### Correction réutilisable

Dans `service.py`, réessayer seulement les verrous transitoires pendant une fenêtre de cinq secondes. Fermer la connexion entre deux tentatives. Laisser remonter les erreurs de configuration ou de disque. Ne jamais rejouer un achat pendant le démarrage.

### Contrôle

Le test `test_registre_neuf_occupe_au_premier_demarrage` doit réussir normalement, sans annotation d’échec attendu. Relancer les 22 tests sur données fictives et les sept tests de base.

## J14 · Un reçu rejoué crédite deux fois les joyaux

*Prévention*

### Reproduire

Couper la communication après l’écriture locale puis soumettre le même reçu. Réessayer avec un autre jeu ou un autre environnement.

### Cause

La validation du magasin, l’enregistrement local et la confirmation de livraison peuvent être interrompus entre deux étapes.

### Correction réutilisable

Vérifier côté serveur et enregistrer dans une seule révision le solde et l’identifiant d’attribution. Reconnaître la commande à la reprise. Confirmer après l’écriture durable. Appliquer le délai de réessai à chaque reçu séparément pour conserver l’accès aux autres commandes.

### Contrôle

Vérifier le refus des reçus annulés, incomplets, remboursés avant validation ou déjà consommés. Tester la reprise après coupure et deux services concurrents. Une restauration de compte ou un remboursement ultérieur nécessite un rapprochement serveur dédié.

## J15 · La progression change alors que l’écriture échoue

*Prévention et correction*

### Reproduire

Bloquer l’écriture des fichiers de travail sur une sauvegarde de contrôle, essayer d’attribuer des joyaux puis de recommencer le parc.

### Cause

Changer la session active avant de vérifier l’écriture peut rendre visible un nouveau solde ou une nouvelle carte qui disparaissent au prochain lancement.

### Correction réutilisable

Faire la modification sur une copie. Conserver l’ancienne session jusqu’à la confirmation de la sauvegarde. Restaurer ensemble le portefeuille et la caisse si la publication échoue. Protéger les copies de la version précédente lors de la migration.

### Contrôle

Comparer le solde, les identifiants enregistrés, les visiteurs et la progression avant et après l’échec. Après libération du dossier, enregistrer puis recharger. Ne jamais utiliser un profil personnel pour cet essai.
