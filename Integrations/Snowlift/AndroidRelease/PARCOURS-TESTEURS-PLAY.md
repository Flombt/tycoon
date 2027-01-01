# Parcours Google Play Console et testeurs — Snowlift Valley

**Statut : guide de préparation, aucun compte ni test créé.** Les dates J0 à J14 décrivent le parcours à partir du démarrage effectif ; elles ne sont pas un calendrier validé. Ce guide ne prétend pas disposer d'un compte développeur ni d'autorisations Google Play.

## 1. Compte et identité réelle

Le propriétaire se connecte à https://play.google.com/console/ avec son compte Google, choisit le type de développeur conforme à sa situation réelle et termine les demandes de vérification. Il n'est pas nécessaire de créer un second compte ou une organisation fictive. Pour un nouveau compte, Google indique des frais uniques de 25 USD et demande de renseigner la véritable identité, les contacts de vérification et les contacts publics requis. Le propriétaire confirme lui-même frais, type de compte et déclarations. Ne jamais saisir des informations personnelles, des mots de passe, un numéro de carte ou des codes de validation dans les fichiers de projet.

Pour un nouveau compte personnel concerné, la Console demande aussi de vérifier un **appareil Android physique non rooté avec Android 10 ou ultérieur**, via l'application mobile officielle Play Console et le compte propriétaire. Un iPhone seul ou un émulateur ne satisfait pas cette vérification. Utiliser uniquement un appareil accessible avec l'accord de son propriétaire, ne pas divulguer ses identifiants. Le tableau de bord Play Console indique les obligations restantes et le chemin réel.

**Source Google :** [Inscription et vérification](https://support.google.com/googleplay/android-developer/answer/6112435) ; [Vérification d'un appareil](https://support.google.com/googleplay/android-developer/answer/14316361) ; [Informations du compte](https://support.google.com/googleplay/android-developer/answer/13628312).

## 2. Séquence de livraison (ne pas sauter d'étape)

| Étape | Action | Condition de passage |
|---|---|---|
| 0 — application | Choisir le nom de fiche, langue FR, catégorie jeu/simulation et package définitif après accord. Créer la fiche gratuite et compléter les étapes proposées par Play Console. | Package décidé une fois et conservé, identité et e-mail publics cohérents. Aucun package `.candidate` destiné à la production. |
| 1 — AAB | Produire et signer la version définitive de test avec Unity, ARM64/IL2CPP/API exigée et clé d'upload du propriétaire. Vérifier la structure, les SDK, les permissions et liens. | AAB contrôlé localement, pas de débogage ni service marchand simulé, SHA-256 et versionCode consignés. |
| 2 — test interne | Dans la piste de test interne, ajouter quelques personnes de confiance, créer une release, importer l'AAB et transmettre le lien de test. | Installation réelle depuis Play, premiers tests de [recette Android](PLAN-RECETTE-ANDROID.md) sur 2 ou 3 profils matériels. Tester mise à jour et sauvegarde. |
| 3 — test fermé | Terminer les exigences de fiche/applicabilité demandées par Play Console. Créer une piste de test fermé, constituer une liste d'e-mails volontairement fournis ou un Google Group privé, ajouter la release et fournir un canal de retours. Partager le lien d'inscription. | Testeurs authentiques inscrits au test fermé, ayant installé l'application et en mesure de la tester. Ne pas compter les testeurs internes comme testeurs fermés si la Console ne les compte pas. |
| 4 — observation | Faire jouer les testeurs, collecter anomalies et retours, corriger les défauts bloquants et publier des mises à jour de la piste fermée à versionCode croissant. | Jours et nombre de testeurs vérifiés dans la Console, rapports de pré-lancement traités, preuves de retours réels, P0 de recette réussis. |
| 5 — demande d'accès | Dans la Console, lorsque l'exigence affichée est satisfaite, demander l'accès à la production avec un bilan honnête du test et des corrections. | Google confirme l'accès. Ce n'est pas encore une publication publique. |
| 6 — production | Préparer release publique du package exact, compléter fiche, page de confidentialité et déclarations, vérifier pays et version, soumettre à Google. | Acceptation par Google, disponibilité conforme à la configuration et vérification de la fiche en jeu. |

Le test interne est une option utile pour le contrôle initial ; il ne remplace pas l'obligation de test fermé du compte concerné. Dans les tests internes ou fermés, l'application peut ne pas être trouvable par recherche publique. Fournir au testeur le lien exact d'inscription/installation affiché par la Console après publication de la release de test. Utiliser la même adresse Google pour l'inscription et le Play Store ; avec un Google Group, le testeur rejoint d'abord le groupe puis accepte l'inscription.

**Source Google :** [Configuration des tests internes, fermés et ouverts](https://support.google.com/googleplay/android-developer/answer/9845334).

## 3. Nouveau compte personnel : contrainte des 12 testeurs / 14 jours

Google impose actuellement, aux comptes personnels créés après le 13 novembre 2023 concernés, un test fermé avec **au moins 12 testeurs inscrits en continu pendant les 14 jours précédant la demande d'accès à la production**. Google vérifie le nombre de testeurs et la continuité ; une simple invitation ou une installation sans inscription confirmée ne suffit pas. Le tableau de bord du compte fait foi. Les comptes non concernés suivent les étapes affichées dans leur Console.

Recommandation logistique : recruter 15 à 18 personnes réelles et volontaires, si possible avec des téléphones de générations différentes, pour limiter les interruptions. Demander de garder l'inscription pendant la durée requise et de faire réellement des essais. Un testeur peut quitter à tout moment. Ne pas utiliser de comptes fictifs, d'automatisation d'inscription ou de retours inventés. Si le nombre passe sous le minimum, constater la nouvelle échéance affichée par la Console, recruter des volontaires réels, et poursuivre jusqu'à satisfaction de la règle : ne jamais déclarer une durée supposée. La date de départ valable est celle enregistrée par Google, pas l'envoi du premier message d'invitation.

**Source Google :** [Conditions des tests pour nouveaux comptes personnels](https://support.google.com/googleplay/android-developer/answer/14151465).

## 4. Planning indicatif pendant le test fermé

| Période relative | Travail de test | Preuve attendue |
|---|---|---|
| J0 | Inscription effective, téléchargement depuis Play, ouverture à froid, première carrière neuve, premier véhicule, premier achat ; collecte des difficultés de démarrage. | Décompte Play effectif, modèles/OS et anomalies sans données personnelles. |
| J1–J3 | Tester 5 à 15 minutes : zoom, achat, fiche, sortie, jeu offline, vérification sauvegarde et retour Android ; comparer petits/grands écrans. | Cas A01 à A09, premiers retours d'utilisateurs qui découvrent le jeu. |
| J4–J7 | Réglages, texte agrandi, son, vibrations, refus/activation rappels ; reprendre partie et tester batterie sur un sous-groupe de vrais appareils. | E01 à E07, repro des bugs, retours lisibilité/chauffe. |
| J8–J11 | Continuer la progression naturelle ; observer gestion des files, régularité des gains, comportement offline ; corriger les régressions. | Liste des défauts classés P0/P1, captures et notes de versions. Tester l'upgrade Play A12 sans désinstallation. |
| J12–J14+ | Tests de correction, restauration si éligible, derniers retours, questionnaire de synthèse, consultation des compteurs Play. | Rapport honnête des tests, confirmations de l'opt-in et de la durée dans Console. Pas de demande prématurée. |
| Après éligibilité | Demande de production, réponses reposant uniquement sur les vrais tests ; sous réserve d'acceptation Google, soumettre la release publique. | État du compte `accès production` obtenu, puis validation et présence sur Play séparées. |

## 5. Message à copier pour recruter un testeur volontaire

Bonjour, je prépare la première sortie de **Snowlift Valley**, un jeu de gestion de station de ski sur Android. Je recherche des personnes qui souhaitent tester la version et me faire un retour honnête sur l'installation, la première partie, les réglages, la fluidité et les bugs. Il n'est pas nécessaire de jouer longtemps chaque jour ; quelques vraies sessions à différents moments permettront de vérifier les reprises et la progression.

Si tu souhaites participer, inscris-toi au test fermé avec le compte Google que tu utilises sur ton Android : **[LIEN FOURNI PAR PLAY CONSOLE]**, puis installe le jeu depuis le lien Play. Si tu acceptes, tu peux conserver ton inscription pendant au moins 14 jours pour m'aider à remplir les conditions de publication, et tu restes libre de quitter quand tu le souhaites.

Pour tes retours : **[CANAL DE RETOUR PRIVÉ RÉEL]**. Indique simplement ton modèle de téléphone, Android, ce que tu as essayé et le problème éventuel. N'envoie aucune donnée privée, aucun code de connexion ni capture d'un compte Google. Merci !

## 6. Formulaire de retour simple

Collecter seulement ce qui aide à résoudre les anomalies : code testeur non nominatif, date, modèle d'appareil et Android, version du jeu, cas de recette (si donné), description et étapes, résultat attendu et réel, fréquence, gravité ressentie, éventuelle preuve sans information privée. Ne pas demander le mot de passe, l'IMEI, l'identifiant publicitaire, les contacts, l'adresse ou la localisation personnelle. Le consentement au canal de feedback n'est pas le consentement aux notifications du jeu.

Le propriétaire peut conserver les adresses volontairement fournies dans la liste privée Play Console/Google Group nécessaire au test, pas dans Git ni dans les rapports. Le modèle `Modele-retour-testeurs.csv` ne demande pas d'adresse e-mail. Pour les preuves, pseudonymiser les utilisateurs et n'enregistrer que les détails techniques utiles. Informer des modalités réelles de gestion des messages/retours dans le parcours concerné. Enlever à échéance les données qui ne sont plus nécessaires selon la politique retenue.

## 7. Bilan à rédiger avant demande de production

- Combien de testeurs étaient effectivement inscrits et depuis quand (donnée Console), et sur quels profils matériels réels ont-ils testé ? Ne pas inventer de nombre de sessions.
- Où les testeurs ont-ils été recrutés, que leur a-t-on demandé, par quel canal ont-ils donné des retours ?
- Ce qu'une personne a compris ou non dans sa première partie : ouverture, premier gain, amélioration, lecture du carnet.
- Quels défauts ont été observés, quelles corrections ont été réellement réalisées et vérifiées ? Lister versionCode, cas et preuves.
- Pourquoi la version suivante est prête : résultat de la recette, limites connues et compromis de lancement. Déclarer ce qui n'a pas été testé.
- Public cible et valeur du jeu, sans extrapolation de popularité ou nombre d'utilisateurs anticipé non justifié.

**Ne pas envoyer ce brouillon comme résultat.** Les réponses à la demande Google doivent être fondées sur la période de test réellement effectuée. L'accès à la production, la révision de la release et le déploiement public sont des étapes Google distinctes, sans garantie de validation le jour de la demande.