# Comparer les résultats du premier prompt

Cette mesure compare deux révisions du kit. Chaque paire utilise la même demande, le même modèle, le même niveau de réflexion, le même poste et le même budget. Les cinq thèmes et leurs contrôles sont dans [le catalogue](cas.json). L’atelier de céramique vérifie un univers différent des trois démonstrations de transport.

## Préparer puis produire

1. Depuis `IDLE_GAME_FACTORY` dans un clone Git, choisir deux révisions et un dossier neuf où garder les essais locaux.

   ```powershell
   python -B -m usine.comparaison preparer --reference HEAD~1 --candidate HEAD --modele "identifiant-exact" --reflexion "elevee" --environnement "Windows-Unity-local" --budget-minutes 30 --sortie "../essais-premier-prompt" --cas marina
   python -B -m usine.comparaison copier "../essais-premier-prompt" reference marina
   python -B -m usine.comparaison copier "../essais-premier-prompt" candidate marina
   ```

   Omettre `--cas` pour les cinq paires ou le répéter pour une sélection. Le plan épingle les deux commits. Les copies produites par `copier` sont des clones Git indépendants à leur révision respective.

2. Pour chaque thème et version, ouvrir une session neuve de Claude Code dans le dossier `projet` créé. Utiliser les mêmes réglages et accès aux outils, avec une mémoire locale vierge ou désactivée. Envoyer exactement le contenu du `prompt.txt` voisin. Partir d’un poste disponible, varier l’ordre de passage référence et candidate entre les thèmes et arrêter la production si elle dépasse le budget. L’outil Python prépare les dossiers. Les sessions Claude sont lancées à part par la personne qui mesure.
3. Démarrer le lecteur Windows livré sur un profil neuf. Chronométrer la première minute depuis la prise en main. Jouer la décision attendue du thème et vérifier son effet, puis rejouer les deux contrôles du plan. Utiliser [la même recette d’observation](../premiere-partie/README.md) dans les deux lecteurs.
4. Mettre les observations dans le `resultat.json` de la session et déposer les preuves dans le même dossier ou un de ses sous-dossiers. Les chemins relatifs utilisent des barres obliques. Conserver ces traces de travail localement.

## Renseigner une fiche

| Champ | Mesure |
| --- | --- |
| `commit`, `conditions`, `prompt_sha256` | Valeurs préparées. Confirmer qu’elles correspondent à l’essai réalisé. Conserver le fichier `prompt.txt` exact. |
| `duree_s`, `relances`, `journal` | Temps réel de production en secondes, nombre de messages de correction ou d'instructions supplémentaires et fichier qui documente ces deux valeurs. |
| `lancement` | Démarrage du lecteur Windows livré. Joindre une capture ou un journal de lancement. |
| `decision` | Action effectuée, effet constaté et seconde d'apparition de la décision. Joindre une preuve du résultat visible ou mesuré. |
| `rendu` | Verdict indépendant sur les modèles, le décor, la lumière et le HUD du jeu livré. Renseigner un constat et deux captures PNG portrait dans `preuve` pour l’accueil et `progression` pour la vue après amélioration. En cas d’échec visuel, la capture d’accueil suffit. |
| `controles` | Pour chacun des deux identifiants du plan, inscrire l’état constaté et la preuve du résultat. |
| `cause_echec` | Expliquer l’échec constaté, par exemple un plantage, un contrôle négatif, une correction demandée ou une expiration du budget. |

Les états possibles sont `reussi`, `echec` et `non_teste`. Joindre une preuve relative et non vide pour chaque observation réussie ou échouée. Un contrôle inaccessible après un échec avéré de démarrage peut rester `non_teste`. La comparaison distingue les déclarations documentées des résultats incomplets. La lecture des captures, des traces et du blocage relève de la personne qui mesure.

## Juger la finition

Appliquer le même seuil aux deux versions à partir des [références Snowlift, Via Ferrata et La Belle Étoile](../../.agents/skills/idle-game-factory/references/niveau-attendu.md#références-de-finition-pour-une-première-livraison). Faire examiner l’arrivée et un quartier après amélioration à la caméra du jeu. Les modèles et le décor doivent identifier le thème sans légende. Les voies doivent rester continues et lisibles, les véhicules et les visiteurs suivables, et le HUD dégagé. Consigner ce qui justifie le verdict.

Un jeu composé de volumes provisoires reçoit un échec au critère de finition. L’outil contrôle le format portrait, les blocs PNG et la présence de deux images de contenu distinct. La personne qui évalue regarde les images et le jeu en mouvement.

## Lire la comparaison

```powershell
python -B -m usine.comparaison comparer "../essais-premier-prompt"
```

Ajouter `--json` pour exploiter le bilan dans un autre outil. Une réussite exige un démarrage Windows, une décision thématique visible dans les 60 premières secondes, les deux contrôles réussis, une finition visuelle validée, le respect du budget et zéro message de correction. La comparaison donne le nombre de livraisons conformes, l’écart de taux et le temps médian de production quand toutes les paires sont évaluables. Un résultat manquant ou des conditions différentes renvoient le code 2 et laissent les taux en attente. Un bilan complet renvoie le code 0, même si des essais ont échoué.

## Vérifier l’outil

Depuis `IDLE_GAME_FACTORY`, rejouer les tests sur deux petits commits locaux et des observations synthétiques.

```powershell
python -B -m unittest discover -s validation/equipe -p test_comparaison.py
```

Le témoin synthétique produit une référence à 1 réussite sur 2 et une candidate à 2 sur 2. Le bilan attendu est de 50 points de gain et un rapport de 2. Ces chiffres vérifient le calcul. Les résultats Claude et la qualité des jeux se mesurent avec les lecteurs et les fiches du parcours ci-dessus.
