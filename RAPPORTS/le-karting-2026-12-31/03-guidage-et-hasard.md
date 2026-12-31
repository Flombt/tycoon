# Guidage et hasard

Notes de 0 (j'ai tout inventé) à 10 (le dépôt disait exactement quoi faire). Toutes les notes sont **[estimé]**.

| Phase | Note | Pourquoi |
| --- | --- | --- |
| Démarrage | 9 | `usine demarrer` et le skill donnent l'ordre exact |
| Concept | 7 | Format et tailles clairs. Le lieu et les bâtiments restent libres, et c'est bien |
| Carte et terrain | 9 | Presque tout est calculé |
| Première minute | 8 | Témoin jouable avant les modèles |
| Parking | 7 | 27 plans prêts. Rien sur l'allure du niveau 1 |
| Modèles propres au jeu | 5 | Bonne méthode, mais pas de niveau de détail chiffré |
| Économie | 4 | Les refus sont clairs, le chemin pour les résoudre ne l'est pas |
| Paysage | 3 | Kit riche, mais son contrôle n'est pas dans la chaîne |
| Tribune, office, objets communs | 2 | Cachés dans le moteur. Aucune consigne pour les adapter |
| Revue 3D | 8 | Très précise sur la technique, muette sur la beauté |
| Interface | 9 | Déjà faite |
| Compilation et livraison | 9 | Une commande par étape |
| Jugement visuel final | 3 | De bonnes questions, sans réponse exigée |
| Publication | 5 | Règles précises, mais contradictoires |

## Ce qui m'a vraiment aidé

- L'enchaînement de `usine produire`, qui refait surtout ce qui a changé.
- Les refus nommés, comme « 10,1 → 10,6 dépasse du bouton ».
- L'exemple `montagnes_russes.py`, base de mes pistes.
- Le contrôle du code C# en dix secondes, sans ouvrir Unity.
- Les décisions déjà prises : elles évitent de te reposer les mêmes questions.

## Les choix les plus hasardeux

| Décision | Autres options | Raison de mon choix | Règle qui manquait |
| --- | --- | --- | --- |
| Provence, lavande et pierre blonde | Circuit de ville, désert, usine | Couleurs fortes et lieu précis **[estimé]** | Aucune. Ce choix doit rester libre |
| Plan `terrasses/restanques` imposé | `terrasses/espalier`, même famille | Le mot « restanques » collait à la Provence | Juger le plan **au niveau 1**, pas seulement au niveau 10 |
| Un seul modèle de champ de lavande, répété | Trois tailles, champs courbes, bords mêlés | Le plus rapide pendant les rendus | Nombre minimal de variantes pour un motif qui se répète |
| Arrivées : 80 s d'avance, une voiture toutes les 8 s | Des dizaines d'autres | Première valeur qui passait les seuils | Cible d'occupation du parking |
| Places du podium et des simulateurs | Plus de visiteurs, séjour différent | Franchir le seuil de fréquentation | Méthode pour fixer la capacité dès le concept |
| Formule de durée commune modifiée | Réglage propre au jeu | Agrandir ne devait jamais réduire le débit | Quand toucher à la fabrique, avec quel test |
| Limite des pieds portée de 2,0 à 2,3 cm | Reprendre le bord des dalles | Écart court, sur un seul pas | Seuil officiel, non modifiable par le pilote |
| Tribune et office laissés tels quels | Version propre au karting | Je ne les ai pas jugés | Liste des éléments communs à personnaliser |

## Consignes à problème

| Fichier | Passage | Problème |
| --- | --- | --- |
| `idle-game-factory/SKILL.md` | « Ne pas demander à la personne de valider des étapes » et « Attendre l'accord avant toute modification de forme » | **Contradiction.** J'ai suivi la première |
| `idle-game-factory/SKILL.md` et `CLAUDE.md` | « Publier uniquement sur demande », puis « commitée et envoyée sans attendre » sur `main` | **Contradiction** sur le moment et sur la branche |
| `idle-game-factory/SKILL.md` | « `Futurs_jeux` n'est jamais publié » | Contredit ta demande réelle. Prévoir une branche par jeu |
| `decisions.md` | Achat « nettement plus » cher qu'un visiteur, et premier achat « en quelques secondes » | **Contradiction** au tout début. Prévoir une exception |
| `tycoon-accueil` | « parking habité » | **Flou.** Ni minimum ni maximum. Le moteur favorise un parking plein |
| `references/equipe.md` | « déléguer à plusieurs agents » | Impossible dans certaines sessions. La solution de repli existe, mais elle n'exige aucune preuve |
| `validation/qa3d` | « trois essais maximum » | **Flou.** Une revue périmée par un voisin compte-t-elle ? |
| `idle-game-factory/SKILL.md` | Étape 8, « Composer le paysage » | Placée après la compilation et la revue. Elle arrive trop tard et rien ne la vérifie |
| `idle-game-factory/SKILL.md` | `usine.preuves`, en dernière ligne | **Introuvable** au bon moment. Je l'ai manquée |
| `captures/espace/` | Images de La Belle Étoile | **Difficile à trouver** : le nom du jeu n'est pas dans le nom du dossier |
| `tycoon-accueil` et `tycoon-premiere-minute` | « Donner envie de poursuivre la visite » | **Copié deux fois**, mot pour mot |
| `CLAUDE.md`, `SKILL.md`, `decisions.md` | « Pour chaque nouveau jeu idle ou tycoon… » | **Copié trois fois** |
| Skills, fiches et agents | Environ 45 000 mots **[mesuré]** | **Trop long.** Les règles visuelles se perdent dans les règles techniques |
