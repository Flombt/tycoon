---
name: tycoon-notifications
description: Définir et intégrer par défaut les rappels Android des nouveaux jeux idle et tycoon. Couvre le choix du jalon, le créneau local, le consentement, le quota et la reprise de l’APK sur la bonne fiche.
---

# Rappels Android

Dès le concept, choisir le jalon que le joueur attend et l’action qu’il pourra faire au toucher. Donner au titre la voix du jeu et nommer le lieu, l’objectif ou le gain réel. Pour un chantier de quelques secondes, privilégier l’accès devenu abordable, la récompense utile ou l’événement déjà disponible. Garder les promotions dans la boutique.

## Programmation

- Dans les réglages Android, proposer **Rappels à 18 h 30**, désactivés par défaut. Demander l’autorisation système à l’activation volontaire et publier sur un canal silencieux. Une désactivation ou un refus annule le rappel.
- Viser **18 h 30, heure du téléphone**, et limiter l’application à **deux notifications par jour civil local**, tous profils et canaux confondus. Garder un seul rappel programmé. Si des jalons coïncident, choisir le plus utile. Chaque envoi correspond à un jalon nouvellement atteint. Laisser expirer un rappel différé de plus d’une heure.
- À la mise en arrière-plan, partir d’une sauvegarde réussie et de la formule d’[absence](../tycoon-retour/SKILL.md). Vérifier que le gain prévu franchit réellement le seuil et que l’action a tous ses prérequis. À une ouverture ordinaire ou à un changement de profil, annuler le rappel en attente. Recalculer au prochain départ après sauvegarde.
- Utiliser `TycoonNotifications` dans `Core/Notifications` du [paquet partagé](../../../../MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon). Calculer l’échéance avec `NextSlot`, puis appeler `Schedule` avec le profil et l’identifiant stable de la fiche. Un événement distant exige un service configuré et le même quota.

## Toucher la notification

Lire le profil et la destination avec `TryTakeRoute` après restauration et crédit des gains éventuels, au démarrage comme à la reprise. Vérifier de nouveau la destination dans la partie. Ouvrir directement la fiche et cadrer le lieu. Le joueur garde la décision d’achat. Une destination devenue obsolète ramène à la partie normale.

Dans Snowlift Valley, la piste Noire coûte 30 000 pièces. L’ouverture après achat dure 0,8 seconde. « On ouvre la piste noire ? » convient au profil Carrière si les gains d’absence couvrent l’achat et si les conditions de saison 2 et d’accès sont satisfaites. Au toucher, cadrer la Noire et présélectionner son action d’ouverture.

## Vérification d’un APK demandé

Le [banc des rappels](../../../validation/notifications/) s’exécute dans `python -B -m usine controle` et dans le contrôle GitHub. Il vérifie les règles utilisées par Android, notamment le troisième envoi du jour, le doublon et l’expiration, avec le JDK du poste.

Pour vérifier l’ouverture réelle sur un APK, reprendre le [rejeu automatisé de Snowlift](../../../../Integrations/Snowlift/Notifications/README.md#rejouer-sur-un-émulateur-isolé). Il lance une instance d’essai, touche la carte Android et garde la capture de la destination. Pour un témoin horodaté en UTC, passer le fuseau Android `Etc/UTC` et vérifier le décalage de l’AVD avant de programmer l’alarme. Adapter le profil et l’action au jeu concerné.

Isoler le serveur ADB et utiliser une paire de ports hors de la plage de détection habituelle. Charger le profil par le parcours ordinaire du jeu. Avant de passer par l’accueil Android, attendre la fin du chargement Unity et régler l’horloge de la copie. Ensuite, laisser Android délivrer l’alarme programmée.

Sur un profil de test dans Android Emulator, vérifier le refus de permission, la désactivation, le créneau et le quota. Couvrir un solde sous le seuil et un gain qui le franchit. Toucher la notification Android avec l’APK fermé et constater le bon profil, la bonne fiche et un solde sans débit d’achat. Rejouer avec l’APK en arrière-plan et une notification devenue obsolète. Conserver une preuve du toucher et de la destination.

Au premier chargement de l’APK IL2CPP, lire le journal Unity. Quand une primitive est créée à l’exécution, référencer explicitement les composants natifs dont elle dépend. Dans Snowlift, le Quad d’ombre requiert `MeshCollider`.
