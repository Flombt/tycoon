---
name: tycoon-retour
description: Créer ou corriger les gains hors ligne et l’écran de retour d’un idle ou tycoon. S’applique par défaut aux sessions interrompues, reprises après absence, bonus vidéo ×2, dépense rare ×3, calcul du revenu et persistance.
---

# Gains hors ligne

Lire les [seuils et cas de calcul](../idle-game-factory/references/commerce.md). Vérifier que la monnaie est exprimée en pièces ou en centimes et identifier la dernière sauvegarde durable par profil.

1. Prendre l'heure UTC la plus récente déjà traitée. Ignorer une durée négative et les simples changements d'écran ou de profil. Au retour, borner la durée à deux heures et retenir 20 % du revenu ordinaire observé. Appliquer un seul arrondi. Une activité immature ou sans revenu ne crée aucune rente.
2. Créditer la base une seule fois dans la révision qui avance l'horloge. Dès 30 minutes avec une base positive, conserver une offre numérotée. Afficher un en-tête court, un montant, le total ×2 avec la vidéo, le total ×3 avec le joyau et le coût, et l'action gratuite. Retirer descriptions de formule, récapitulatif du plafond, solde répété et conversion en euros.
3. Fermer, refuser ou perdre le réseau conserve la base. Pour ×2, attendre la récompense du fournisseur et ajouter une base. Pour ×3, demander confirmation, vérifier le solde et ajouter deux bases en débitant les joyaux dans la même sauvegarde. Invalider les anciens boutons et rappels si le profil ou le numéro a changé.
4. Utiliser 15 à 50 joyaux selon la durée. Comparer le supplément à l'échange direct, au ×2 gratuit et au nombre de jours nécessaires pour reconstituer le solde. Garder le ×3 facultatif. Ne déclencher aucune vente à la place du joueur.
5. Rejouer 0, 29, 30, 60, 90, 120 et 480 minutes, deux reprises consécutives, une horloge reculée, une suspension pendant la vidéo, un revenu boosté et une fermeture après paiement. Lire la sauvegarde et vérifier le total, le coût et la disparition de l'offre.

## Jeu hors connexion et sauvegarde continue

Le premier lancement et toute la carrière sont jouables sans réseau, y compris en mode avion. Conserver des ressources locales et des profils indépendants. Sauvegarder automatiquement avec un intervalle maximal de 5 secondes de jeu normal (horloge du snapshot durable), dès les décisions économiques, en suspension et à la fermeture. Une écriture atomique, une copie de secours, reprise après échec et état d’erreur lisible sont obligatoires. Supprimer la commande manuelle « Sauvegarder la partie ». Recette : lancement sans réseau, achat, fermeture forcée d’une instance de test, relecture du dernier tick durable, relance et non-duplication des gains. Sans fournisseur de publicité prêt, ne pas afficher d’offre vidéo ni inventer de récompense publicitaire.
