# Économie et reprise

[Sommaire](README.md)

## J04 · Le prix des pièces suit une affluence exceptionnelle

*Défaut chiffré*

### Reproduire

Comparer un échange d’une heure avant et après 50 ventes supplémentaires de 20 pièces en deux minutes, pour un niveau initial de 80 pièces par minute.

### Cause

Une moyenne courte prise au moment du clic peut faire passer le devis de 4 800 à 34 800 pièces. C’est une borne théorique pour cette fenêtre.

### Correction réutilisable

Dans `GuestWallet.SampleIncome`, corriger la référence d’un cinquième de l’écart toutes les deux minutes. Limiter le taux au plus faible de cette référence et du revenu récent, avec un plancher d’ouverture. Figer le devis. Les primes, achats, cadeaux et multiplicateurs ne comptent pas dans les ventes.

### Contrôle

Premier devis après le pic théorique de 580 pièces par minute, 10 800 pièces pour une heure. Ouvrir la boutique cent fois ne change rien. Vérifier la baisse immédiate en cas de retour au calme.

## J05 · Une seconde absence réduit le bonus en attente

*Défaut reproduit*

### Reproduire

Fermer sur le choix du retour après deux heures, puis revenir trente minutes plus tard. Comparer les deux bases avant de valider.

### Cause

La dernière base remplaçait systématiquement la précédente. Pour 80 pièces par minute, la majoration vidéo chutait de 1 920 à 480 pièces.

### Correction réutilisable

Verser chaque base une fois. Conserver la meilleure proposition encore disponible, son prix et son numéro. N’invalider l’ancien numéro que lors d’un remplacement effectif. Fermer le droit dès qu’un choix est enregistré.

### Contrôle

Attendre deux bases cumulées et une seule majoration, de 1 920 ou 3 840 pièces. Vérifier les retours à 29 min 59 s, 30 min, 1 h, 2 h et 8 h, l’horloge reculée et le double appui.

## J06 · Le total du ×3 ressemble à un crédit supplémentaire

*Défaut visuel et comptable*

### Reproduire

Revenir après une heure avec assez de joyaux. Comparer le premier montant, le total annoncé et le mouvement réel du compte.

### Cause

Un signe plus sur la confirmation laissait croire que le jeu ajoutait encore trois fois la base déjà reçue.

### Correction réutilisable

Montrer le signe plus sur la seule base. Écrire les totaux sans ce signe, puis confirmer le nombre exact de joyaux. `Collect` ajoute seulement une ou deux fois la base déjà versée, selon le choix.

### Contrôle

Pour 960 pièces acquises, la vidéo donne un total de 1 920. Le ×3 donne un total de 2 880 en échange de 25 joyaux. Sans solde suffisant ou après annulation, garder les 960 pièces.

## J07 · Les récompenses gratuites se renouvellent après une remise à zéro

*Prévention*

### Reproduire

Prendre le cadeau quotidien, recommencer la station, changer de profil puis revenir à la première partie.

### Cause

Recréer un portefeuille avec la carte accorderait de nouveau le cadeau, ou ferait perdre des joyaux déjà acquis.

### Correction réutilisable

Enregistrer le portefeuille dans le profil. Copier le solde, les achats, les échéances et le dernier jour déjà récompensé. Arrêter le compteur lors des suspensions et des vidéos. Retirer les bonus liés à l’ancienne économie.

### Contrôle

Migrer un ancien profil, vivre 300 secondes actives et prendre cinq joyaux une seule fois. Reculer l’horloge, recharger, changer de saison, vérifier le solde. Garder Essai et carrière indépendants.
