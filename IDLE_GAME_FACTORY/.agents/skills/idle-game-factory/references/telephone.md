# Version téléphone

La chaîne habituelle produit le lecteur Windows. Compiler ou recompiler un APK Android ou une IPA iOS uniquement si Flo le demande explicitement pour la tâche en cours, y compris pour Ski Tycoon (Snowlift Valley). Une demande antérieure ne s’étend pas aux tâches suivantes. Pour une diffusion Android demandée de Ski Tycoon, suivre la [procédure de diffusion](../../../../../Integrations/Snowlift/GuideV7/README.md#publier-lapk-android). Un essai sur appareil requiert une demande explicite. Les contrôles hors ligne ci-dessous sont indépendants du matériel. La voie de diagnostic Android doit encore être éprouvée sur appareil.

## Vérifier le projet sans compilation

Depuis `IDLE_GAME_FACTORY`, après assemblage du projet, exécuter `python -B -m usine telephone <jeu>`. Consulter `Fabrique/telephone/preparation.json`. Ce contrôle ne lance aucun SDK, éditeur ou appareil. Il n’installe rien.

- Vérifier le site effectivement embarqué, son identité, la version, l’orientation portrait, le moteur IL2CPP, ARM64 et les niveaux d’API déclarés. La lecture cible la sérialisation des projets Unity produits par le kit. Une option absente, répétée ou non reconnue doit être examinée.
- Une référence d’icône signifie seulement qu’une ressource est citée. Contrôler sa présence effective et sa lisibilité aux tailles et aux formes du lanceur. Un niveau d’API automatique dépend de l’éditeur installé.
- Relire les blocages avant de préparer une copie. Conserver les modifications locales et les paquets figés. Une ancienne révision dépourvue de sonde reste jouable. Générer séparément un projet récent si un diagnostic est nécessaire.
- Pour préparer les entrées, ajouter `--copie <nouveau-dossier>` hors du jeu. L’outil retient les ressources du parc, l’interface, le paquet, les dépendances Unity et les réglages. Il écarte les caches, les parties, l’historique, les sorties et le pont marchand. Les fichiers d’entrée des deux arbres sont comparés avant création des marqueurs. Utiliser uniquement des projets générés et neutres. Les différences avec un projet de production enrichi doivent être consignées.

Cette copie est locale, sans compilation. Conserver `preparation.json` et le projet source inchangé pendant l’essai. L’empreinte porte sur le manifeste `Entrees.sha256` et les fichiers copiés. Le point d’entrée Unity les vérifie avant l’assemblage. Une modification dans la copie, même automatique lors d’une mise à niveau de Unity, demande une nouvelle préparation. Ne pas réécrire les empreintes à la main. Le manifeste ne prouve ni l’identité du matériel ni l’intégrité d’un binaire ultérieur.

## Réunir plusieurs lots avant un assemblage

Quand une version combine plusieurs lots de sources, vérifier leurs entrées communes dans le projet que l’éditeur ouvre effectivement. Préparer une copie dont le manifeste couvre la scène et les fichiers de chaque lot. Faire refuser un fichier manquant ou différent au point d’entrée de production. Une révision Git peut contenir plusieurs lots publiés séparément alors que la copie compilée n’en contient qu’un. Le [montage Snowlift Guide V7](../../../../../Integrations/Snowlift/GuideV7/README.md) fournit le contrôle de référence.

## Essai à autoriser séparément

Uniquement après une demande explicite de compilation Android pour ce jeu, utiliser le module Android, son SDK, son NDK et son JDK, dans la version de Unity du projet. Cibler la copie jetable. L’entrée `MobileTycoon.Park.ParkAuthoring.ProducePhoneDiagnostic` s’adresse au mode batch sur cible Android, avec `-park-phone-diagnostic` suivi de l’empreinte affichée lors de la préparation. Elle n’est reliée à aucun menu ni à la commande `produire`.

Cette entrée exige les deux marqueurs, refuse le projet de travail et une sortie existante, change temporairement l’identifiant en lui ajoutant `.diagnostic`, utilise la [signature de développement](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerSettings.Android-useCustomKeystore.html) et réserve le [symbole de compilation](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/BuildPlayerOptions-extraScriptingDefines.html) `PARK_PHONE_DIAGNOSTIC` à cet essai. La sortie prévue est `Builds/Diagnostic/Parc.apk`. Ni installation, ni envoi, ni signature de publication ne sont effectués. Ne copier aucune clé, aucun mot de passe ni compte de magasin dans le dépôt ou le dialogue.

Si un essai d’APK est demandé, confirmer qu’aucune autre application n’utilise cet identifiant et utiliser un appareil physique de test. Lancer sans interaction, sans toucher ni changer d’orientation. La sonde ouvre « Tout au maximum » à vitesse normale sur une partie temporaire, stabilise la scène pendant 25 secondes, puis échantillonne dix minutes à caméra fixe. Changement de caméra, geste, interruption, perte du premier plan ou trou de plus de deux secondes invalident la série. L’application de diagnostic écrit localement un nouveau fichier `parc-*.csv` dans son répertoire persistant puis quitte. Un arrêt brutal peut ne produire aucune trace.

## Lire une mesure fournie

Exécuter `python -B -m usine telephone <jeu> --trace <fichier.csv>` sur la révision source du diagnostic. Chaque trace acceptée a son fichier `Fabrique/telephone/mesures-<empreinte>.json`. Une nouvelle préparation conserve les analyses antérieures. Le lecteur vérifie l’application, la version, les entrées, le profil portrait, la cohérence des temps et la fin. Un relevé synthétique est identifié. Le mot `android` dans un en-tête ne suffit pas à prouver la provenance.

- Les [temps d’horloge du lecteur](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Time-realtimeSinceStartupAsDouble.html) donnent les intervalles entre deux appels successifs, y compris les blocages. Ne pas les assimiler aux temps du processeur graphique. Les centiles se calculent sur les intervalles entiers contenus dans chaque fenêtre. L’alerte sur une dégradation du 95e centile de plus de 20 % et celle sur un écart de simulation de 5 % sont des repères du kit.
- Le [statut thermique Android](https://developer.android.com/reference/android/os/PowerManager#getCurrentThermalStatus()) est interrogé à partir de l’API 29 environ toutes les cinq secondes. La valeur −1 signale une lecture indisponible. Dès le statut sévère, la sonde arrête l’essai. Un tel relevé conserve sa cause et sa durée courte. Ne pas conclure sur dix minutes. Un état faible ou stable ne mesure aucune température en degrés. Le [comportement varie selon l’appareil](https://developer.android.com/games/optimize/adpf/thermal).
- La [mémoire allouée par Unity](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Profiling.Profiler.GetTotalAllocatedMemoryLong.html) peut être indisponible. Une suite de zéros reste inconnue.

Une trace normale comporte au plus 72 002 échantillons, avec un temps initial nul et au plus quatre pas de simulation par image. La charge exige au moins 300 secondes distinctes avec du public, dont une dans la dernière minute. Un arrêt pour cause thermique reste enregistré même pendant le préchauffage. Ces limites décrivent la sonde de diagnostic, elles ne s’appliquent pas à une partie ordinaire.

## Avant distribution

Sur une version normale dédiée, vérifier l’encoche et la barre de gestes, le toucher au pouce, le pincement, la reprise après appel ou extinction, le retour à la même partie et le son après débranchement d’un casque. Rapprocher les preuves de la révision, du matériel, des conditions et de la configuration de publication. Les clés, le contrôle du magasin et les accords de diffusion restent séparés. Inscrire les défauts réutilisables dans [le registre](../../../../defauts.json).
