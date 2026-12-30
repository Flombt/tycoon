# Candidats à la consolidation

Base de mesure `fdbacaab8fdbccb3f485084d4f1f2ced41218232`. Les fichiers de ce dossier ne modifient pas le kit. Exécuter depuis la racine, sur la copie du jeu assemblée. Le SDK .NET 10 est nécessaire. Le test écrit dans ses propres dossiers bin et obj. Le second script travaille dans un répertoire temporaire voisin du site.

## Départ pendant des travaux

Dans une attraction collective, lancer les travaux de niveau 2, faire asseoir le dernier client au pas relatif 120 et restaurer au pas 125. Le chantier finit au pas 135. La condition de vidange annulait alors le délai de deux secondes. Le départ arrivait 45 pas trop tôt. Le [correctif proposé](cycle.patch) conserve ce délai pour les activités cycliques. Il laisse les services ordinaires terminer leur vidange. `git apply --check` passe sur la base. Seul l’adaptateur du jeu applique cette différence dans sa propre copie.

```powershell
$jeu = "Futurs_jeux/space-discovery"
$site = "$jeu/Fabrique/Site.json"
$ici = "docs/experiences/space-discovery/propositions"
$test = "$ici/TestCycles/TestCycles.csproj"
$core = (Resolve-Path "$jeu/Packages/com.flo.mobile-tycoon/Core").Path
dotnet run --project $test -- $site
dotnet run --project $test "-p:CorePath=$core" -- $site
python -B "$ici/rejouer_car.py" $site $core
```

Le [test](TestCycles/Program.cs) échoue uniquement sur `late-boarding-upgrade` avec le moteur commun. Sur le moteur corrigé, les cinq cas passent. Le départ partiel est au pas 180 avec ou sans travaux. Un dernier embarquement à 45 donne 105 pour deux sièges sur quatre et 45 pour les groupes pleins de quatre et six. Deux réservations sont conservées lors de la reprise du groupe plein. Quatre ventes de 6 et un seul débit de 20 donnent 94 sur un solde initial de 90.

Proposition pour le skill cycles et son agent de test. Ajouter ce voisin du cas partiel aux tests par défaut quand un changement de capacité est possible pendant le service. Paramétrer le site et le nombre de sièges avant de porter le témoin. Risque de généralisation si un jeu prévoit explicitement une évacuation immédiate. Voir aussi les cas C04 et G01 de la station.

## Ordre d'affectation sur un anneau

Le [rejeu du car](rejouer_car.py) conserve les 50 passagers, la durée de 45 minutes, les rechargements et le scénario du banc. Il exécute deux fois chaque variante et vérifie leur déterminisme. Le premier essai non équilibré avec l'ancien tracé plafonnait à 47 retours. Après correction des balises seules, 48. Les clients restaient actifs, mais la file avançait très lentement.

À économie finale identique, la variante angulaire met 1 990,6 s et effectue 100 départs à deux. La variante qui affecte le fond en premier met 1 854,03 s pour 58 départs de 1 à 11. Les deux terminent avec 50 retours, soit un gain de 136,57 s simulées pour cette visite. Les minima et maxima concernent les départs de toute la station sur la centrifugeuse, y compris les autres visiteurs.

Proposition pour le skill déplacements. Comparer les temps d'accès des sièges avant d'allonger automatiquement une séance peu occupée. Essayer de réserver en premier les sièges au long trajet. Conserver les identifiants de voie et les courbes associées. Vérifier les rangs après restauration. Le tri par indice de voie est spécifique à l'anneau symétrique. Sur un autre tracé, comparer les durées réelles et le risque de croisements. Changer les indices de places en cours de partie demanderait une migration.

## Mesures 3D sur copies

Le premier contrôle de modèle n'avait pas détecté le bord des balises. [prevol.py](prevol.py) réutilise le mode mesures de Blender avant les rendus. Il ne valide aucun bâtiment. [revue_parallele.py](revue_parallele.py) répartit l'analyse officielle entre deux copies indépendantes sous le verrou du pilote. Le script ne signe aucun avis. Pour rejouer, copier les deux fichiers sous Fabrique, puis depuis IDLE_GAME_FACTORY lancer les commandes suivantes.

```powershell
python -B ../Futurs_jeux/space-discovery/Fabrique/prevol.py orbite
python -B ../Futurs_jeux/space-discovery/Fabrique/revue_parallele.py
```

Mesure sur le niveau 5, entrées et sorties 4 à 9. Avant correction, 12 pénétrations du gabarit de rayon 22 cm. Après retrait radial du trajet de 19 cm, marge minimale aux balises de 13,24 cm et au rotor de 10,96 cm. Rattacher au contrôle E02 et au spécialiste collisions. Essayer par défaut les mesures seules sur les modèles comportant un arc extérieur. Limiter les processus sur un poste partagé. Le gain de temps de la parallélisation n’a pas été isolé. Conserver les preuves liées à la version et toutes les lectures visuelles.
