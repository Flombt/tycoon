# Essayer un jeu sans gêner

## Tester en priorité ce qui peut casser le jeu

1. **Choisir un ou deux scénarios critiques en premier.** Partir du changement, des bugs connus et de leur impact sur le joueur. Priorité aux plantages, pertes de sauvegarde, achats ou récompenses en double, visiteurs bloqués et progression impossible. Définir le résultat attendu avant de lancer le test.
2. **Prendre le chemin le plus court qui expose le risque.** Repartir d’une sauvegarde d’essai, d’une graine connue ou d’une horloge simulée lorsque cela reproduit le problème. Après correction, rejouer le cas défaillant et la variante voisine la plus exposée.
3. **Réutiliser les résultats pertinents.** Consulter le journal et `python -m usine etat`. Vérifier que le code, les données et les conditions du scénario n’ont pas changé. Éviter les doublons, y compris entre agents. Conserver les contrôles requis par la production.
4. **Réserver l’endurance à un risque précis.** Expliquer en une phrase ce que la durée peut révéler et quand arrêter. Un blocage après plusieurs cycles, une fuite mémoire ou une demande explicite peuvent justifier un essai long. Si un test court tranche déjà la question, s’arrêter là. Élargir en cas d’échec ou de doute concret.
5. **Rapporter les résultats réellement observés.** Distinguer les tests exécutés, les résultats antérieurs réutilisés et les points non vérifiés. Un essai interrompu ou un succès supposé ne compte jamais comme une réussite.

| Risque | Premier contrôle utile |
| --- | --- |
| Un groupe bloque l’entrée | Charger le quai à capacité maximale, suivre le dernier visiteur et compter les passages uniques. Attendre les retours seulement si leur trajet ou la libération des places est en cause. |
| Le retour hors ligne paie deux fois | Avancer l’horloge de test, réclamer le gain, rouvrir le profil et vérifier le solde exact. |
| Une sauvegarde perd la progression | Interrompre la partie pendant l’action modifiée, recharger et comparer l’état avant et après. |
| Un prix déborde du bouton | Regarder le plus petit écran avec le texte agrandi et le montant le plus long. Inutile de simuler le trafic pendant des heures. |
| Une fiche promet plus de places | Maintenir une file au service et comparer le nombre de clients servis simultanément au premier palier et après l’achat. Fixer le niveau du personnel et comparer aussi le débit et les positions dans le monde. |

Ventiler les effets du premier achat sur le **jeu livré** depuis le même état initial. Rejouer le parcours sans achat et avec chaque choix possible, puis relever la première recette, la capacité réellement utilisée, le débit brut et le solde après dépense. Pour une progression longue, relever le plus grand temps d’attente entre deux achats utiles et le jalon de fin effectivement atteint. Séparer temps simulé et durée passée à jouer. [Exemple du port](../../../../validation/maritime/PORT-AZUR.md)

## Le son est faible par défaut

Pendant un essai lancé par Claude, le jeu joue à 8 % du volume normal. La personne est souvent à côté : un essai trop fort l'a déjà dérangée.

- La revue de `produire` applique ce volume seule, et refuse un essai trop fort.
- Pour ouvrir le jeu soi-même : `python -m usine essayer <jeu>`. Volume faible, fenêtre 486 × 864, partie à part dans `Fabrique/essai`.
- Ne pas lancer `Jouer.cmd` ni `Tycoon.exe` directement pour un essai : c'est la version de la personne, à son volume et avec sa partie.
- Si le silence est demandé, utiliser `python -m usine essayer <jeu> --volume 0` pour chaque essai concerné, y compris les relances. Ne toucher ni au volume du système ni aux autres applications. Monter le volume seulement si la personne veut écouter.
- Le volume d'essai ne change ni les réglages du jeu ni le volume de Windows. Ne pas baisser la musique dans le jeu pour obtenir un essai discret.

## Une seule fenêtre à la fois

- La revue ouvre une fenêtre pendant deux à trois minutes. Prévenir la personne avant.
- Fenêtre masquée : les gestes sont perdus et l'essai recommence, trois fois au plus.
- Ne rien lancer de lourd en même temps, ni Blender ni une autre compilation : le jeu ralentit et des gestes échouent sans vrai défaut.
- Fermer seulement les programmes qu'on a lancés soi-même.

## Choisir le contrôle adapté

| Changement | Premier contrôle |
| --- | --- |
| Documentation ou skill uniquement | Vérifier les liens, le format du skill et les consignes concernées. Aucune compilation du jeu. |
| Un modèle | `python -m usine modeles <jeu> <id> --vue <dossier>`, regarder la planche, puis `produire` |
| Prix, durées, places | `produire --jusque epreuves`, sans ouvrir de fenêtre |
| Écran, caméra, son, sol | `produire`, puis regarder les captures touchées |
| Moteur, circulation, usine | `controle`, puis `produire` sur un jeu existant |

Ne pas fabriquer un nouveau jeu pour vérifier une correction : reprendre un jeu existant. `produire` ne refait que les étapes touchées.

## Ce que chaque contrôle prouve

| Contrôle | Prouve | Ne prouve pas |
| --- | --- | --- |
| Modèles | places, tailles, trajets qui évitent les murs, niveaux différents | que c'est beau |
| Économie | achats possibles pour cinq profils de joueur | que c'est amusant |
| Épreuves | aucun visiteur figé, aucun contact, sauvegarde fidèle | l'image |
| Revue | gestes, fiches, tailles d'écran, reprise, fluidité sur ce PC | un téléphone |
| Captures regardées | thème, sol, chemins, lisibilité | le mouvement |

Ce qui n'est dans aucune ligne se dit « non vérifié » : sons écoutés, téléphone, autre PC.
