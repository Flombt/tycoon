---
name: tycoon-boutique
description: Concevoir, régler, intégrer ou auditer la boutique de tout idle ou tycoon. Appliquer par défaut à la génération, aux achats intégrés, aux lots de monnaie premium, aux cadeaux gratuits, aux dépenses de joyaux, aux confirmations, aux reçus et aux changements de profil.
---

# Boutique de joyaux

Commencer par le [barème et ses hypothèses](../idle-game-factory/references/commerce.md). Calculer dans la plus petite unité de la monnaie. Un lot rend un nombre entier de joyaux. Un échange rend des pièces. Toute conversion inverse et toute remise en argent réel sont exclues.

1. Mesurer les recettes d'exploitation ordinaires sur une fenêtre d'environ deux minutes. Écarter pubs, bonus, cadeaux, retours, ventes de joyaux et objectifs. Prévoir un minimum prudent au démarrage, fondé sur la capacité du premier guichet. Figer le devis lorsque le panneau s'ouvre. Enregistrer et afficher exactement le même montant.
2. Partir de 10 joyaux de bienvenue, une fois par profil. Après 300 secondes actives par jour UTC, proposer 5 joyaux gratuits. Les suspensions, pubs et retours en arrière de l'horloge ne font jamais gagner du temps. Garder solde, historique et cadeau lors d'une nouvelle saison ou d'une remise à zéro de la progression. Préserver le temps restant d’un bonus actif pendant la préparation de la foule et rendre caducs les devis antérieurs. Recharger avec 60 secondes de bonus, puis vérifier sa fin au dernier pas prévu.
3. Distinguer visuellement Pièces et Joyaux. À chaque ligne, un produit et une action. Mettre le solde dans l'en-tête, le prix unique dans l'action, puis demander confirmation avant dépense. Supprimer explications, équivalents approchés en euros et sous-titres des captures. Les ventes réelles portent le prix localisé exact renvoyé par la plateforme. Si un marché impose une information supplémentaire, la traiter dans le parcours de paiement avant de l'activer.
4. Utiliser [le fournisseur et le registre de vérification](../../../../MOBILE_TYCOON_FRAMEWORK/Tools/Commerce/README.md). En mode local, ne jamais appeler un compte payant. Limiter les commandes fictives au profil Essai. Un produit inaccessible ou un prix modifié invalide le devis.
5. Vérifier annulation, double touche, produit inconnu, panne d'écriture, achat différé, coupure avant confirmation, relecture du même reçu, changement de profil et migration. Un reçu accepté et le solde correspondant doivent survivre ensemble au redémarrage. Évaluer une partie gratuite complète, avec et sans récompenses. Ajuster les paramètres à partir des chiffres observés.
