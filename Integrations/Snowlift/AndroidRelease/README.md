# Snowlift Valley 1.3.0 — candidat source Android gratuit

Intégration **optionnelle**, sur une nouvelle copie du projet historique. Ne modifie pas la fabrique par défaut, le jeu Windows, les modèles, les scènes, les sauvegardes personnelles ou la simulation. Ne constitue pas un AAB ni une livraison Google Play approuvée.

## Reproduire

Depuis la racine du dépôt, disposer du projet Unity complet Snowlift Valley 1.3.0 (`Assets`, `Packages`, `ProjectSettings`) et choisir un dossier neuf, de préférence près d'une racine courte sous Windows :

```powershell
python -B Integrations/Snowlift/AndroidRelease/appliquer.py "PROJET_1.3.0" "NOUVELLE_COPIE_ANDROID"
```

Le manifeste `sources.json` contrôle les SHA-256 des fichiers d'origine remplacés, des nouveaux fichiers et du module de notifications partagé. Seuls 16 fichiers existants sont remplacés, 43 sont ajoutés (dont 11 résolus depuis le plugin notifications commun). La reproduction contrôlée dans une copie fraîche a retrouvé les 5 558 fichiers de projet à l'octet près. Aucune sauvegarde de joueur, cache, distribution, jeton ou clé n'est embarqué. Un champ hérité réservé à PlayStation a été neutralisé dans la copie Android uniquement.

## Fonctions

- Icône legacy/adaptive, splash original, construction AAB candidate et production séparée.
- Carrière normale exclusivement en production, options de développement inaccessibles. Les profils historiques restent distincts et ne sont pas effacés.
- Qualité graphique à trois niveaux, 30/60 i/s, mode batterie, vibrations facultatives, accessibilité et deux canaux audio indépendants. Navigation Retour Android, accueil et guide réaccessibles, notes de version, assistance, diagnostic copiable sans données personnelles et confidentialité. Réinitialisation de l'affichage et maintien de l'écran allumé facultatif, sous réserve du mode batterie. Le guide ne prend pas la main sur le tutoriel.
- Rappels Android locaux opt-in à 18 h 30 pour l'ouverture de la Noire, quota et durée limitée. Réutilise l'intégration [Notifications](../Notifications/README.md).
- Sauvegarde système Android strictement limitée aux trois fichiers de carrière. Dépend du système, pas de synchronisation instantanée.
- La fermeture explicite est conditionnée à une sauvegarde réellement réussie ; si le disque refuse, le jeu et le dialogue restent ouverts. Le témoin Unity simule un refus de disque avant de réessayer.
- Edition gratuite hors ligne : les offres publicitaires et achats indisponibles n'encombrent pas les menus ; le pont marchand est conservé mais le constructeur refuse son activation dans cette édition. Revoir la sauvegarde et la confidentialité avant toute future monétisation.
- Fiche française, visuels promotionnels et politique de confidentialité à compléter dans [Fiche-Play](Fiche-Play). Les captures Android publiques restent à réaliser ; ne pas utiliser les images historiques de test Max/Essai.

## Vérification du 1er janvier 2027

| Contrôle | Résultat |
| --- | --- |
| Compilation statique Roslyn des 137 sources runtime Snowlift, pont notifications, 3 fichiers éditeur/build, avec références du lecteur historique et Unity 6000.2.13f1 | Réussie, zéro erreur |
| Logique mobile, contrôle de sortie et sélection de profil, via Mono | 28/28 |
| Vérification des interdictions de permissions commerciales dans le vérificateur AAB (données de test) | 6/6 |
| Test Unity ajouté : écriture refusée, reprise et tentative de fermeture sans archive | À exécuter dans Unity |
| Banc Java du module notifications partagé | 22/22 |
| XML Android Auto Backup | Whitelist vérifiée et deux ressources compilées avec aapt2 SDK 36.0.0 |
| Simulation originale vs candidate, même graine sur 9 000 pas, avec comparaisons des gains hors ligne et double réclamation | Sorties identiques ([origine](Controles/Gameplay-Original.txt), [candidat](Controles/Gameplay-Android.txt)) |
| Reproduction du projet depuis la source | 5 558 fichiers identiques |
| Vérification Unity / appareil réel / AAB | **Bloquée par licence Unity locale ; aucun AAB ou APK créé** |

Rejouer les tests gérés indépendamment de la licence Unity avec `Verifier-Sources.py --help` (Roslyn local, lecteur Windows historique Managed, install Unity, répertoire de résultats). Les résultats de cette méthode ne prouvent ni le rendu, ni la compilation IL2CPP, ni la restauration Android sur téléphone. Réexécuter la suite Unity et le parcours de validation Android après rétablissement de la licence.

## Recette et parcours de publication

- [24 scénarios Android et critères de recette](PLAN-RECETTE-ANDROID.md), résultat à remplir avec le modèle CSV.
- [Parcours des testeurs Play Console](PARCOURS-TESTEURS-PLAY.md) et modèle de retour vide.
- [Contrôle des éléments de publication restant à fournir](FICHE-RESTES-PUBLICATION.md).

## Génération Play et limites

Dans Unity 6000.2.13f1 avec Android Support et API 36 : sélectionner Android, lancer `Snowlift.AndroidRelease.BuildCandidate`, passer éventuellement `-snowAab CHEMIN_NEUF.aab`. Le package candidat est provisoire et distinct du produit public. Valider ensuite son contenu avec `Verifier-AAB.py --help`, puis sur de vrais appareils (FPS, pause/reprise, sauvegardes, gestes, back, rappels, permissions, splash et captures).

La méthode `Snowlift.AndroidRelease.BuildProduction` exige le package définitif, versionCode, le keystore d'upload local, alias/mots de passe via paramètres d'environnement et la vraie URL de confidentialité dans `SnowliftPublicLinks.json`. Les valeurs nécessaires sont `SNOWLIFT_ANDROID_PACKAGE`, `SNOWLIFT_ANDROID_VERSION_CODE`, `SNOWLIFT_UPLOAD_KEYSTORE`, `SNOWLIFT_UPLOAD_KEY_ALIAS`, `SNOWLIFT_UPLOAD_KEYSTORE_PASS`, `SNOWLIFT_UPLOAD_KEY_PASS`. Garder ces fichiers/données localement ; ne pas les enregistrer dans Git. La méthode ne publie rien.

La production reste conditionnée au compte Play Console, aux règles de test et de validation Google, à l'URL de confidentialité réelle, au contact de l'éditeur, au choix du package, à la signature et aux essais sur appareil. Pas de traduction anglaise partielle : le jeu reste en français jusqu'à traduction complète des chaînes. Aucun service marchand ni compte de jeu externe n'est activé. Ce dossier garde un **candidat source et ses preuves**, pas une certification Google Play.

