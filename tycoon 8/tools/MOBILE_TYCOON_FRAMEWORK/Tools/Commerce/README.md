# Activer les services de la boutique

Le jeu livré pour Windows fonctionne hors connexion. Aucun débit, aucun identifiant publicitaire et aucun appel au magasin en version locale. Le profil Essai simule les achats. Une vidéo de démonstration dure cinq secondes et peut être fermée. Les données de chaque profil restent distinctes.

## Éléments fournis

- [PlayCommerce.cs](PlayCommerce.cs) relie Unity IAP 5.6.2, Google Mobile Ads 11.8.0 et le formulaire UMP. Les rappels passent sur le fil Unity, avec une seule demande active. Le jeu garde l'accès gratuit lorsque le fournisseur est absent.
- [installer.py](installer.py) dépose le pont inactif par défaut. Il configure le registre limité au paquet publicitaire et les dépendances lors d'une activation explicite. Le programme ne lance ni Unity ni une compilation.
- [service.py](serveur/service.py) vérifie les reçus Google Play et lie chaque attribution à une installation pseudonyme. Le serveur stocke l'empreinte du jeton de commande, l'empreinte d'installation, le produit et les dates. Il ne conserve ni le jeton Play brut ni les identifiants de paiement. La clef d'installation locale ne remplace pas un compte pour restaurer des biens sur plusieurs appareils.
- [test_service.py](serveur/test_service.py) couvre les refus, les reprises et les appels simultanés avec des données fabriquées.

## Essais locaux

Depuis `Tools/Commerce`, lancer `python -B test_installer.py -v` pour contrôler les versions, les paramètres publics, les réglages existants et la conservation du mode local. Ces tests opèrent dans un dossier temporaire sans ouvrir Unity.

Depuis `Tools/Commerce/serveur`, lancer `python -m unittest -v`. Ces essais ne nécessitent aucun compte. Vérifier également l'économie réelle avec les épreuves du générateur et les boutons dans le lecteur Windows.

## Configuration avant une distribution éventuelle

1. Créer sous l'identifiant définitif du jeu les trois consommables `gems_25`, `gems_100` et `gems_300`. Configurer un achat par transaction. Vérifier les prix localisés et les règles de présentation de chaque marché. Choisir le public cible, les territoires et les réglages de confidentialité des annonces avant activation. Activer les messages UMP requis dans AdMob. En cas de public enfant ou mixte, définir le parcours d'âge et les restrictions correspondantes avant toute requête.
2. Héberger le service sur un volume persistant privé avec journal SQLite sauvegardé. Installer `python -m pip install -r requirements.txt`. Attribuer une identité de service avec l'accès nécessaire à la vérification des achats du seul jeu. Utiliser les identifiants par défaut de l'environnement du serveur. Aucun fichier de compte dans Unity ou Git. Régler `PLAY_PACKAGE`, `PLAY_MODE` à `sandbox` ou `live` et `PLAY_LEDGER` au chemin absolu de la base persistante. Séparer jeux et environnements. Depuis `serveur`, lancer `waitress-serve --listen=127.0.0.1:8080 --call service:configured` derrière un frontal HTTPS qui limite le débit et les corps de requête à 8 Kio. Ne pas journaliser les corps ni les en-têtes d'autorisation.
3. Dans un fichier JSON local, fournir `appId` et `rewardedUnit` du même compte AdMob et `verificationUrl`, URL HTTPS de base du service sans barre finale. Laisser cette dernière vide pour n'activer que la publicité. N'utiliser que des identifiants publicitaires de test pendant les essais. Aucun secret dans ce fichier.
4. Depuis `Tools/Commerce`, lancer `python installer.py CHEMIN_PROJET --config FICHIER_PUBLIC.json`. L'installeur conserve les versions incompatibles et s'arrête pour examen. Il écrit le modèle de réglages et les dépendances. Une régénération du parc reprend la configuration déjà installée. Les clients Windows restent en démonstration. La mise en service réelle nécessite une validation séparée sur la plateforme cible et une autorisation de la personne responsable.
5. Contrôler achat annulé, en attente, accepté, refusé, restauré et interrompu à chaque étape. Le serveur valide le produit, la quantité, le statut, le compte, l'environnement et l'éligibilité. Chaque reçu en attente possède son propre délai de réessai, afin de laisser passer les autres livraisons. Le client écrit commande et joyaux dans la même sauvegarde avant de signaler la livraison au serveur puis de confirmer au magasin. Les deux appels serveur sont idempotents. Une sauvegarde perdue après livraison exige un rapprochement avec le registre. Avant exploitation, prévoir sauvegarde de compte, reprise après réinstallation, traitement des remboursements et achats annulés, supervision et assistance. Pour une économie compétitive ou synchronisée, déplacer aussi soldes et dépenses sur un service de comptes autoritaire.
6. Tester une annonce refusée, hors connexion, interrompue, terminée et répétée, puis le retrait de consentement. Les annonces se fondent sur le rappel de récompense du SDK. Pour les enjeux élevés, ajouter la validation serveur des événements publicitaires avant distribution. Les tests de bureau ne certifient pas le fonctionnement d'un réseau publicitaire.

## Documentation officielle

[Installation AdMob](https://developers.google.com/admob/unity/quick-start) · [Consentement UMP](https://developers.google.com/admob/unity/privacy) · [Annonces récompensées](https://developers.google.com/admob/unity/rewarded) · [Unity IAP](https://docs.unity.com/en-us/iap/set-up-in-app-purchasing) · [Validation de reçu](https://docs.unity.com/en-us/iAP/receipt-validation) · [Achats Play](https://developers.google.com/android-publisher/api-ref/rest/v3/purchases.productsv2/getproductpurchasev2) · [Recommandations de Google](https://developer.android.com/google/play/billing/security)
