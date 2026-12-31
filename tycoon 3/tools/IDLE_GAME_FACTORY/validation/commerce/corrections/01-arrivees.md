# Arrivées et saisons

[Sommaire](README.md)

## J01 · Le car offert ne vient pas au début

*Défaut reproduit*

### Reproduire

Gagner une visite de 50 personnes sans avoir débloqué la navette régulière. Attendre au quai.

### Cause

La mise à jour des transports dépendait uniquement de l’achat de la ligne. Le compteur de réservation changeait, mais aucun véhicule ne partait.

### Correction réutilisable

Dans `StationSimulation` et `Bus`, faire avancer le transport dès qu’un car existe ou qu’un groupe est attendu. Attendre que le quai se libère. Déplacer la réservation vers un seul manifeste puis la remettre à zéro.

### Contrôle

Charger la sauvegarde avant le départ, puis à 17 et 44 secondes. Contrôler 50 identifiants distincts, 50 forfaits et 50 retours, en début de partie et au maximum. Refuser un second car spécial pendant la visite.

## J02 · Une nouvelle saison oublie le groupe en cours

*Défaut identifié dans le code*

### Reproduire

Changer de saison ou recommencer pendant la vente des 50 forfaits. Refaire le test après le départ du véhicule quand des clients attendent sous l’abri.

### Cause

Le compteur des réservations passe à zéro au départ du car. Remplacer la station supprimait aussi la liste de ses passagers, y compris les personnes qui attendaient encore de payer.

### Correction réutilisable

Distinguer le groupe offert du car manuel et des lignes ordinaires. Recompter les clients non servis de la réservation avant de changer de station, y compris ceux au guichet. Réserver exactement ce reliquat dans la nouvelle station. Accepter un car partiel même si sa taille est celle d’une navette classique.

### Contrôle

Après 1, 7 ou 49 forfaits, attendre 49, 43 ou 1 voyageur à la reprise. Passer en saison 2 après huit ventes et compter 42 voyageurs. Réinitialiser pendant le car manuel de 200 et vérifier qu’aucune réservation publicitaire ne naît.

## J03 · Deux offres se partagent la chaussée

*Prévention*

### Reproduire

Dans un parc généré, faire arriver l’événement pendant que le groupe utilise encore son arrêt. Passer rapidement du menu à la carte.

### Cause

Le décor mobile, le car et les voitures peuvent viser la même position si chaque événement connaît uniquement son propre horaire.

### Correction réutilisable

Réserver la voie de desserte et un second emplacement. Un seul bouton temporaire. Retarder la manœuvre en cas de sortie du car, séparer les trajectoires et garder libre le passage piéton. En montagne, placer l’aire de vol hors de la route.

### Contrôle

Revoir le début et le maximum avec le parking, les voitures, les visiteurs et une animation réduite. Suivre une personne du débarquement jusqu’au retour. Relever les déposes réelles et les passages uniques au guichet.
