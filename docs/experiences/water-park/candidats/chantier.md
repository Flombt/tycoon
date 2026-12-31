# Départ pendant la fin d'un chantier

Base fdbacaab8fdbccb3f485084d4f1f2ced41218232. Proposition isolée pour le skill cycles et le moteur. Le changement est appliqué uniquement à la copie du jeu par la fonction moteur_local de fabriquer.py. Aucun changement dans le framework partagé.

## Reproduction portable

Dans la configuration des Salines, lancer une partie normale. Acheter immédiatement la vitesse du guichet, puis le niveau du bassin au pas relatif 1 506. Le premier siège est occupé au pas 1 611. Les travaux se terminent théoriquement au pas 1 641. Sur la base, la vidange impose un départ à cet instant, une seconde après le dernier embarquement. L'agrandissement doit attendre l'évacuation du bassin.

Proposition dans Core/ParkSession.cs, méthode StartCycle.

~~~diff
- if (active[i] < Slots(i) && !f.draining && Tick - f.boardAt < BoardingTicks(i, f.speed)) return;
+ if (active[i] < Slots(i) && (!f.draining || IsCyclicRide(i)) && Tick - f.boardAt < BoardingTicks(i, f.speed)) return;
~~~

Le banc verification/Maree.cs utilise la copie locale du moteur. Pour reproduire le défaut sur la base, compiler le même banc avec la propriété MSBuild Core pointant vers le chemin absolu de MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Core dans une sortie distincte. Comparer les lignes Travaux sur le même Site.json. Le départ attendu est au pas 1 671. Vérifier aussi la libération du chantier, le départ à pleine capacité et les embarquements décalés de 45 pas.

Le risque est de retarder une fermeture dont le contrat prévoit un départ forcé. La proposition conserve la règle actuelle pour les lots sans cycle et le départ immédiat des groupes pleins. Vérifier les spectacles à horaire fixe, les véhicules indépendants et les évacuations avant adoption commune. Ajouter ce cas au test de cycles des futures productions.
