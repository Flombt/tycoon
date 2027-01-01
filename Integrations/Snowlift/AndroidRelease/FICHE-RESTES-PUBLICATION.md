# Fiche de contrôle des restes de publication

**Statut :** champs préparés localement, jamais déclarés ou soumis à Google. Le propriétaire confirme toutes les valeurs réelles. Toute évolution du produit nécessite de vérifier le binaire et de mettre à jour les déclarations.

## Identité et accès

| Champ | Valeur proposée / pièce | État |
|---|---|---|
| Nom public | `Snowlift Valley: Tycoon de ski` (30 caractères) | Préparé, à confirmer. |
| Langue principale | Français (France) | Préparé ; ne pas annoncer un support anglais partiel. |
| Catégorie et tags | Jeu / Simulation ; sélectionner les tags de la liste Play réellement pertinents | À confirmer. |
| Package définitif | À choisir, par exemple `com.flombt.snowliftvalley` si disponible et validé | Bloquant. Ne pas utiliser `.candidate`. |
| Version | 1.3.0 et versionCode choisi pour l'AAB de production ; SHA-256 à consigner | Bloquant, à vérifier sur le fichier signé. |
| Identité de l'éditeur et contacts | [À renseigner par propriétaire] | Bloquant. Les informations privées et codes de validation restent hors projet. |
| E-mail d'assistance | [Adresse joignable, destinée à être publique] | Bloquant. Contrôler réception réelle. |
| URL d'assistance | [Page HTTPS publique] si choisie | À configurer ou fournir l'e-mail réel sur la fiche. |
| URL de confidentialité | [Politique finalisée sur page HTTPS publique] | Bloquant ; renseigner aussi `SnowliftPublicLinks.json` du projet final. |
| Type de compte | Personnel ou organisation selon statut réel | À confirmer ; voir [Parcours testeurs](PARCOURS-TESTEURS-PLAY.md). |
| Distribution | Gratuit, hors ligne, pas d'achat/publicité active pour cette édition | Direction de sortie ; vérifier le binaire. Une application déjà proposée gratuitement ne peut plus devenir payante au téléchargement sous le même package. |
| Pays et appareils | Marchés choisis par Flo, appareils effectivement compatibles | À confirmer ; ne pas promettre tablette/pliables sans vraie recette. |

## Déclarations, à faire sur le binaire exact

| Déclaration | À préparer | Contrôle |
|---|---|---|
| Sécurité des données | Binaire, fichiers et sauvegarde Android conditionnelle, rappels locaux, inventaire SDK et accès réseau, politique | Ne pas cocher « aucune collecte » sur seule hypothèse hors ligne. Google demande ce formulaire dès la piste fermée, ouverte ou production même si rien n'est collecté/partagé. Le test exclusivement interne est une exception au formulaire. |
| Confidentialité | Modèle `Fiche-Play/Politique-confidentialite-MODELE.md` | Compléter contact, éditeur, date et gestion réelle de l'assistance ; réviser si SDK activés. |
| Publicités et achats | Édition locale gratuite sans services marchands actifs | Confirmer sur manifeste et écrans finaux ; aucun faux prix, achat ou publicité simulée. |
| Accès à l'application | Parcours attendu sans compte de jeu | Confirmer ouverture, progression et accès aux fonctions sans authentification ; fournir accès d'examen si requis. |
| Audience et classification | Age cible et questionnaire de contenu | Réponses réelles selon le jeu, ses éléments et public visé ; ne pas attribuer arbitrairement 3+ ou PEGI. |
| Permissions | Liste des permissions du manifeste fusionné final | Justifier chaque permission présente, vérifier le refus non bloquant des rappels, niveau d'API et compatibilité 16 Kio. |
| Retours et support | E-mail réel, page si disponible, canal testeurs | Tester réception et gestion des données. Ne déclarer aucun délai de réponse non confirmé. |

## Visuels et textes de fiche

| Asset | Fichier / dimension | Statut |
|---|---|---|
| Icône Google Play | `Fiche-Play/Icone-512-Play-RGBA.png` — PNG 32 bits RGBA 512 × 512, 66 242 o, visuellement opaque (alpha 255) | Conforme au format actuel (≤1024 Ko) vérifié localement. Utiliser cet export ; `Icone-512.png` est l'ancienne version RGB, à conserver comme référence seulement. |
| Icône launcher Android | `IconLegacy.png` et `IconBackground.png` / `IconForeground.png` dans Branding | Fichiers présents dans Unity, mais rendu et inclusion AAB à tester (rond, carré, adaptive). Ce ne sont pas l'upload de la fiche. |
| Image de présentation | `Fiche-Play/Banniere-1024x500.png` — PNG RGB 24 bits 1024 × 500 | Illustration marketing originale, non capture ; contrôler aperçu et recadrage Console. |
| Description courte | `Fiche-Play/Fiche-FR.md` — au plus 80 caractères | Préparée ; aucun classement, prix, promesse ou fonctionnalité fictive. |
| Description longue | Même document — au plus 4 000 caractères | Préparée, à relire sur le binaire final. |
| Notes de release | Même document | Brouillon ; adapter au contenu réellement livré. |
| Captures par appareil | 2 à 8 captures téléphone, JPEG ou PNG 24 bits sans alpha, dimensions 320 à 3840 px, rapport max 2,3 pour téléphones/tablettes | **Manquantes pour Android final.** Viser six vraies captures portrait 1080 × 1920 pour la fiche ; au moins trois images à ce format répondent à la recommandation Play pour les jeux. Les six captures Windows sont des références, PAS des visuels à soumettre. |
| Textes alternatifs | Une description concrète et localisée par asset/capture, ≤140 caractères selon recommandations Google | Brouillons ci-dessous, adapter aux images exactes. |
| Vidéo de présentation | Facultative, captée réellement en jeu Android | Non produite. Ne pas retarder la sortie pour cette vidéo si toute la recette minimale est prête. |
| Tablette/pliables | Captures réelles selon exigences Console et appareils distribués | Conditionnel, support testé uniquement. |

### Ordre des six captures proposées et alternatives textuelles

Après installation et progression du candidat de **production** en carrière normale, sans Max/Essai, données personnelles ni fausses monnaies. Ne pas transformer une illustration en capture. Associer uniquement à un état que l'image montre réellement.

1. Station : « Vue de la station enneigée avec remontées, pistes et village. »
2. Arrivées : « Des visiteurs arrivent au parking et passent par les guichets de la station. »
3. Remontée : « Skieurs et remontées mécaniques en mouvement sur un domaine de montagne. »
4. Amélioration : « Fiche d'amélioration d'une piste, avec niveau, capacité et prix de l'action. » Adapter aux champs réellement visibles.
5. Village : « Services de la station et activité des visiteurs dans le village enneigé. »
6. Retour : « Écran des gains disponibles après une absence du joueur. »

Bannière : « Gondole turquoise et orange devant des sommets enneigés et le titre Snowlift Valley. »

### Relecture avant téléversement

- Ouvrir les fichiers finaux, vérifier dimensions, modes de couleur, orientation, poids. Refaire une image non conforme dans un format natif, ne pas l'étirer.
- Contrôler absence d'e-mails, de Max/Essai, de debug, de publicité simulée, de fausse promesse ou de mentions d'un autre jeu. Conserver les preuves originales à part et indiquer les éventuels recadrages qui ne changent pas le gameplay visible.
- Comparer les trois premières images avec la réalité de progression. Ne pas suggérer une station déjà débloquée au démarrage.
- Vérifier l'aperçu Play sur petit écran, défilement, recadrage bannière et texte. Ne marquer « validé sur Play » qu'après vérification de la fiche effectivement rendue.

## Porte finale avant demande/examen

- [ ] Licence Unity active ; AAB généré, contrôlé et signé selon piste de test/production. État de construction indiqué honnêtement dans le README.
- [ ] Package et versionCode confirmés, clé d'upload et gestion locale des clés établies sous responsabilité du propriétaire.
- [ ] [Plan de recette Android](PLAN-RECETTE-ANDROID.md) : résultats P0 réels, P1 documentés, captures et problèmes liés à l'AAB exact.
- [ ] Compte développeur vérifié ; accès au test/production confirmé ; test fermé éligible si requis, selon [Parcours testeurs](PARCOURS-TESTEURS-PLAY.md).
- [ ] URL de confidentialité finalisée et accessible, assistance joignable, déclarations complétées d'après le binaire et permissions clarifiées.
- [ ] Assets de fiche au bon format, vraies captures, texte et classifications validés.
- [ ] Rapports Play de pré-lancement traités, installation/mise à jour/sauvegarde testées, aucun problème bloquant.
- [ ] Soumission puis décision Google observées ; l'accès production n'équivaut pas à une publication.

## Sources officielles (à revoir le jour de soumission)

- [Assets, tailles et contenu](https://support.google.com/googleplay/android-developer/answer/9866151) ; [Création et fiche](https://support.google.com/googleplay/android-developer/answer/9859152) ; [Préparation de la révision](https://support.google.com/googleplay/android-developer/answer/9859455).
- [Sécurité des données](https://support.google.com/googleplay/android-developer/answer/10787469) ; [Prix gratuit/payants](https://support.google.com/googleplay/android-developer/answer/6334373) ; [Niveau d'API requis](https://support.google.com/googleplay/android-developer/answer/11926878).
- [Tests nouveaux comptes](https://support.google.com/googleplay/android-developer/answer/14151465).

**Ne cocher aucune porte en avance.** Ce document complète le README de livraison et sépare création de fichiers, recette locale, conformité et opérations de compte. Ne rien téléverser si les préconditions nécessaires ne sont pas confirmées.
