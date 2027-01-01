# Snowlift Valley · Économie alpine

La nouvelle fiche conserve les cartes blanches sur fond bleu. Les Mélèzes ouvrent avec deux places, un trajet de 30,7 s et un tarif de 1,10. Le premier niveau coûte 19 pièces et la première vitesse 350. À partir du niveau 50, une troisième place coûte 1 650 pièces. Les places vides ne déclenchent aucune vente.

**[Voir le bilan, les captures et les simulations à 72 heures](BILAN.md)**

## Installer sur une copie

Utiliser la version Windows ou Android du projet privé après [Interface30](../Interface30/README.md) et les [raccords du village](../RaccordOffice/README.md). Python 3.10 ou plus récent. Depuis ce dossier, remplacer les chemins d’exemple. Une divergence dans un fichier remplacé interrompt l’installation. Ne jamais réunir les deux plateformes dans le même projet.

```powershell
python -B appliquer.py PROJET_WIN VERSION_WIN --platform Windows
python -B appliquer.py PROJET_ANDROID VERSION_ANDROID --platform Android
python -B appliquer.py VERSION_WIN --platform Windows --verify-installed
python -B appliquer.py VERSION_ANDROID --platform Android --verify-installed
```

Le manifeste vérifie les empreintes des fichiers avant et après copie, en normalisant les fins de ligne. Les fichiers communs sont dans [Overlay](Overlay). Trois variantes [Android](Android) conservent les règles de l’édition publique, la prévision d’absence et les réglages. Les scripts de test hors projet ne sont jamais importés dans les ressources du jeu. Les exécutables, caches et sauvegardes personnelles restent locaux.

La version 19 ouvre une banque vierge de développement. Le lanceur de test Windows ajoute une clé propre au binaire. Les archives antérieures restent intactes. L’édition publique dispose d’un emplacement distinct. Avant un déploiement sur une population existante, tester une migration explicite des anciennes flottes en cours de trajet. Aucun achat réel ni réseau publicitaire n’est activé.

## Modifier le barème

- [ProgressionCurve.cs](Overlay/Data/ProgressionCurve.cs) calcule les prix et les points par palier sans Unity ni dépendance à la station. Les cumuls en centimes sont sur 64 bits.
- [AlpineEconomy.cs](Overlay/Data/AlpineEconomy.cs) configure les paliers, gains, prix, limites et rendements décroissants. Les entrées de Sites suivent l’ordre de Facility. [Balance.cs](Overlay/Data/Balance.cs) gère les coûts physiques, les spécialisations et les constructions. Les bains, les remontées de surface et les Sorbiers gardent leurs propres tableaux.
- [Transactions](Overlay/Simulation/Transactions.cs) valide le devis au moment du débit. La clé interne Fare désigne désormais le niveau général. Primary garde la capacité ou la construction. Le niveau d’un guichet est indépendant des autres guichets. La saison reste une décision de carrière.
- [Recettes](Overlay/Simulation/AlpineEconomy.cs) totalise la fenêtre mobile des ventes des 60 dernières secondes de jeu. Aucun extrapolateur ne gonfle une première minute incomplète. Les billets de car sont exclus des recettes du parking et des guichets.
- [Fiches](Overlay/UI/HudRowInfo.cs), [icônes](Overlay/UI/AlpineIcon.cs) et [fauteuils](Overlay/Presentation/AlpineChairs.cs) partagent les mêmes étapes. Les sièges occupés terminent leur trajet avant le changement de modèle.

## Rejouer les contrôles

Sous Windows avec le lecteur Mono et les références de Unity 6000.2.13f1, le compilateur Roslyn du SDK .NET et un dossier de sortie neuf, exécuter la commande suivante. Le dossier Managed vient du lecteur Windows de référence. Le compilateur est le fichier Roslyn/bincore/csc.dll. Les tests de simulation utilisent le moteur réel.

```powershell
python -B Tests/verifier.py --windows VERSION_WIN --android VERSION_ANDROID --managed MANAGED --unity-data EDITOR_DATA --compiler COMPILATEUR --out CONTROLE --minutes 5 --captures
```

Pour la mesure longue, passer `--minutes 4320` puis, dans un autre dossier, ajouter `--actives 5`. La première heure est toujours jouée intégralement. Les cinq stratégies achètent sans trésorerie artificielle. Profils accepte aussi un seul nom de stratégie à la place de `all`. Les fichiers CSV utilisent des centimes et le point décimal. Les alertes détectent des seuils à examiner et ne mesurent pas la rétention humaine.

L’option `--captures` crée un lecteur distinct dans CONTROLE/Lecteur. Le lancer deux fois avec une banque d’essai neuve, la seconde fois en mode reprise. Les chemins de sortie des captures doivent exister et être absolus. Le scénario all finance des paliers pour les inspecter, puis le profil maximum. Il ne sert jamais aux chiffres de progression.

```powershell
& ".\CONTROLE\Lecteur\Snowlift Valley.exe" -screen-fullscreen 0 -screen-width 486 -screen-height 864 -popupwindow -snowlift-silence oui -snowlift-banc temoinalpin -snowlift-capture DOSSIER_CAPTURE -snowlift-local-log oui -alpes all
& ".\CONTROLE\Lecteur\Snowlift Valley.exe" -screen-fullscreen 0 -screen-width 486 -screen-height 864 -popupwindow -snowlift-silence oui -snowlift-banc temoinalpin -snowlift-capture DOSSIER_REPRISE -snowlift-local-log oui -alpes reprise
```

Attendre la fermeture du premier lecteur avant de relancer. Vérifier la trace `ALPES TERMINE` et l’absence d’exception. Seule la bibliothèque Windows/Snowlift.dll est destinée à la copie jouable du lecteur Windows compatible. La bibliothèque Recette contient des automatismes de test. La compilation des scripts Android ne produit pas un APK.
