# Équipe de production

Le pilote est la conversation principale. Il porte le résultat jusqu’à la remise du jeu. La commande `python -B -m usine equipe` dénombre les profils actuels. Chacun peut intervenir sur plusieurs tâches. La capacité de l’outil détermine combien de personnes peuvent travailler en même temps.

## Lancer le bon travail

Pour créer un jeu, un seul agent extérieur est **obligatoire** : le regard de l’étape 10, qui n’a rien construit. Le reste de cette page est facultatif. Déléguer les lots indépendants quand la session le permet et que le gain est net. Pour une correction, séparer au minimum l’analyse du risque et la modification si deux intervenants sont disponibles. Une simple question ou la consultation de la mémoire se traite directement. Respecter les restrictions de la session et la demande du jour.

1. Le pilote consulte la mémoire, les choix déjà validés et [les essais prioritaires](essais.md). En reprise, lire l’état et le journal du jeu exact. Préserver le travail local et les sauvegardes. Vérifier quels profils et combien de places sont réellement disponibles.
2. Depuis `IDLE_GAME_FACTORY`, demander le plan par `python -B -m usine equipe --places 3`. Remplacer 3 par le nombre de places disponibles hors pilote. Pour un travail ciblé, ajouter `--mission flux`, `car` pour le car récompensé, `commerce`, `modele`, `interface`, `reprise` ou `livraison`. Les missions `son`, `evenement` et `depot` isolent les autres interventions. Pour un bassin ou une rivière, ajouter `eau`. Si des embarcations se déplacent, choisir `maritime`, qui inclut aussi le rendu de l’eau. Le plan complet s’appelle `jeu`. Croiser les plans si le défaut touche plusieurs systèmes. Ne compter qu’une fois une intervention commune.
3. Cette commande locale vérifie les profils et prépare les lots. **Pour déléguer, le pilote appelle ensuite les agents** avec l’outil de délégation disponible. Ne jamais présenter le plan comme une exécution. Si un nom est indisponible, confier sa fiche à un agent disponible. À défaut, traiter les responsabilités dans le même ordre et signaler l’absence de regard indépendant. Aucune hypothèse de conversation partagée entre Claude et Codex.
4. Donner à chacun le jeu, la version de départ, le but, les seuls fichiers modifiables, la dépendance à attendre, le résultat observable et le contrôle confié au pilote. L’agent indique les fichiers touchés, la preuve, les limites et la prochaine dépendance. Pour un regard neuf, fournir uniquement les images du parc dans une conversation sans historique si possible.
5. Le pilote suit chaque lot dans le journal existant du jeu. Pour chaque lot, conserver responsable, version, statut, preuve et réserve. Si un agent s’arrête, vérifier ses changements avant de réattribuer le reliquat. Ne jamais maintenir deux propriétaires actifs. Un blocage n’arrête que les lots dépendants.
6. Rassembler les retours, corriger ou renvoyer les écarts au responsable, puis faire vérifier la version intégrée. Réutiliser les preuves encore à jour. Signaler les tâches non applicables et le motif. Ne pas annoncer de livraison si une responsabilité requise reste ouverte.

## Admission des bâtiments

La mission `qa3d` est incluse dans `modele` et `jeu`. Appliquer le [protocole des cinq agents](../../../../validation/qa3d/README.md) après génération de la carte et des modèles, avant compilation. Le pilote rassemble les mesures de `qa-geometrie`, `qa-collisions` et `qa-compatibilite`. Il transmet les rendus à `qa-vision`, puis les preuves à `qa-chef`. La lecture des images reste indispensable.

## Contrôle dans le moteur

Après l’assemblage, `qa-integration-unity` reprend un écart Blender ou un changement d’import et vérifie le modèle réellement utilisé. `reproduction-jeu` prépare une sauvegarde d’essai, une graine, les actions et une trace que l’on peut rejouer. Les missions `qa-unity` et `reproduction` isolent ces lots. Pour un risque entre le mouvement du visiteur et le modèle, utiliser le [cas de billetterie](../../../../validation/unity/README.md). Limiter le premier passage aux scénarios choisis.

## Eau et navigation

Confier les raccords de rive, les accès et le rendu de la surface à `qa-eau-visuelle`. Confier les trajectoires entre relevés, les vagues et les contacts d’accostage à `qa-navigation`. Appliquer le [protocole eau et navigation](../../../../validation/maritime/README.md) à l’échelle et à la caméra du jeu.

## Exploration, accueil et cycles

Pour une production complète, les deux relectures indépendantes suivent les contrôles du moteur dans la mission `jeu`. Pour une correction, utiliser la mission ciblée et transmettre les preuves dès qu’elles sont disponibles.

| Mission | Skill et lot | Contrôle indépendant |
| --- | --- | --- |
| `exploration` | [Carte et zoom](../../tycoon-exploration/SKILL.md). Confier le plan à `terrain-parking`, les lointains à `direction-artistique`, les gestes à `interface-son` et les bornes du moteur à `integration-unity`. | `qa-exploration` compare les quartiers ouverts et la molette en jeu. Dans les réglages, contrôler aussi le déplacement réel d’une ligne, le retour à sa position, la stabilité de la caméra et l’absence d’achat aux trois formats de revue. |
| `accueil` | [Entrée et parking](../../tycoon-accueil/SKILL.md). `terrain-parking` choisit l’implantation avec la route. `modeleur` réalise l’entrée et `flux-visiteurs` suit les arrivants. | `qa-exploration` examine l’arrivée au niveau 1 et l’extension. `qa-collisions` contrôle les passages. Pour un modèle modifié, ajouter le protocole 3D complet. |
| `parking` | [Bibliothèque de parkings](../../tycoon-parking/SKILL.md). `terrain-parking` tient le plan, `modeleur` l’habillage, `flux-visiteurs` les priorités. | `qa-parking` relit le choix, les niveaux et les trajets. `qa-integration-unity` rejoue les trajets sur les modèles importés. |
| `premiere-minute` | [Témoin jouable](../../../../mecaniques/README.md). `concepteur` choisit le cycle, `flux-visiteurs` vérifie les réservations et `integration-unity` assemble la scène. | `reproduction-jeu`, `qualite-tests` et `regard-exterieur` observent l’effet du premier achat et le rendu. |
| `capitalisation` | [Prévention](../../tycoon-capitalisation/SKILL.md). `reproduction-jeu` isole le cas et `qualite-tests` vérifie le témoin. | `qa-capitalisation` confirme la prise en charge par défaut et la preuve du spécialiste. |
| `cycles` | [Embarquement et jauges](../../tycoon-cycles/SKILL.md). `flux-visiteurs` fixe les états, `interface-son` projette les indicateurs et `reproduction-jeu` prépare les cas plein et partiel. | `qa-cycles` rapproche la trace et les images du même groupe. |

## Qui s’occupe de quoi ?

| Intervenant | Responsabilité | À transmettre |
| --- | --- | --- |
| Pilote | Priorités, interfaces entre lots, contrats partagés, contrôle des versions, arbitrage et remise | Liste des décisions, résultats intégrés et limites |
| `concepteur` | Lieu, première minute, rythme, événement, paliers et concept | Concept accepté, capacités et identifiants stables |
| `direction-artistique` | Palette, silhouettes, décor et visite du lieu | Gabarits et cadrages, avant et après amélioration |
| `terrain-parking` | Quartiers, parvis, route et dix niveaux du parking | Choix du module, emprises et passages dégagés |
| `qa-exploration` | Orientation, accès, lointains et zoom | Vues aux extrêmes, déplacement et résultat de la molette |
| `qa-parking` | Plan retenu, dix niveaux, trajets, route et entrée | Sorties de contrôle et de circulation, vues des niveaux 1, 5 et 10 |
| `qa-cycles` | Départs et synchronisation des jauges | Horodatage du premier écart et image associée |
| `evenements` | Gabarit, arrivée et départ de la visite thématique | Implantation, enveloppe du mouvement et comportement après refus |
| `modeleur` | Attractions et ancrages 3D | Une source par modèle, planche des cinq niveaux |
| `flux-visiteurs` | Arrivées, affectations, files, réservations, trafic | Trace d’un visiteur jusqu’à la sortie sous charge |
| `animation-visiteurs` | Articulations, appuis, embarquement et rendu de la foule | Contacts et transitions reliés au trajet logique |
| `simulation-economie` | Débits, prix, progression gratuite et durée | Comparaison des profils, point de blocage |
| `commerce-retour` | Portefeuille, boutique, absences et offres récompensées | Transaction unique, refus, retour gratuit et reprise |
| `sauvegardes` | Révisions, profils séparés, migrations et récupération | Comparaison avant et après sur une copie |
| `interface-son` | Caméra, gestes, accessibilité, textes et déclenchement des sons | Écrans à deux formats et gestes |
| `audio-jeu` | Sources sonores, lecture, volume et silence | Fichiers attendus et état au retour de pause |
| `integration-unity` | Poste, imports, assemblage, versions et compilation | Dépendances et chemin exact du lecteur |
| `qa-integration-unity` | Modèle importé et contacts avec la tenue animée | Pivot, cotes, changement de LOD et témoin d’intersection |
| `reproduction-jeu` | État d’essai, actions et répétition d’un bug de gameplay | Graine, acteur, premier tick de l’écart et trace rejouable |
| `qa-eau-visuelle` | Surface animée, silhouettes contre la berge et accès au bassin | Rendus à deux instants, vue rasante et sondes localisées |
| `qa-navigation` | Enveloppes des bateaux, niveau d’eau et zones d’accostage | Intervalles à risque, dégagement de la quille et contacts prévus |
| `qualite-tests` | Banc, tests ciblés, régressions et contrôles de preuve | Un ou deux scénarios à risque, constat avant et après |
| `performance` | Analyse des mesures en lecture seule | Charge, temps et limite observée |
| `regard-exterieur` | Première impression en lecture seule, puis [verdict avant livraison](niveau-attendu.md#le-regard-qui-bloque-la-livraison) | Sept points jugés sur captures. Un défaut bloque la livraison |
| `coherence-depot` | Versions, conflits et attributions en lecture seule | Écarts et ordre de résolution avant remise |
| `revue-commit` | Contenu indexé et périmètre de la modification | Arbre examiné et écarts avant commit |
| `revue-push` | Destination et révisions réellement envoyées | Avis avant l’envoi et comparaison de la branche après publication |
| `suivi-publication` | Une fiche et des livrables par tâche confiée | Liste confrontée à l’index puis à la branche GitHub, avec CI séparée |
| `livraison` | Relecture indépendante du dossier final | Pièces présentes, absentes ou périmées, avis motivé |

## Éviter les écrasements

- Le pilote fixe les contrats, notamment positions, événements et identifiants. Le concepteur est seul à modifier le concept du jeu. Le pilote arbitre les fichiers communs comme `ParkSession.cs`, le registre des défauts et les règles. Les sources réservées au framework ne changent que pour un besoin commun. Pour un projet hors de `Futurs_jeux`, établir explicitement le même partage dans sa propre copie.
- Vérifier les propriétaires avant l’écriture avec des chemins relatifs à la racine du dépôt. Exemple depuis la fabrique, `python -B -m usine equipe IDLE_GAME_FACTORY/usine/carte.py IDLE_GAME_FACTORY/usine/economie.py`. Un doublon, une source inconnue ou une attribution ambiguë doit être résolu avant de répartir le travail. Les règles figurent dans [equipe.py](../../../../usine/equipe.py). Elles contrôlent le plan, elles ne verrouillent pas les fichiers d’un éditeur.
- Travail parallèle sur des sources distinctes une fois leurs entrées fixées. Exemple pour un parc, préparer les bâtiments sur des fichiers séparés pendant que les trajets et les transactions avancent. Pour une arrivée bloquée, faire examiner en parallèle le plan d’accès et la réservation, puis comparer la pose du même personnage. Si le car est une récompense, faire aussi vérifier la remise unique des 50 passagers par le commerce et les repères du véhicule par l’intégration. Les correctifs sensibles aux mêmes données attendent le contrat commun.
- Seul le pilote lance les commandes qui produisent des fichiers communs, notamment les modèles, le contrôle global, Unity et la revue. Grouper les identifiants dans une seule commande de modèles. L’usine parallélise déjà Blender, la carte et les sons. Ne jamais effacer `production.mutex` ou `production.verrou` pendant un travail. Le premier peut rester vide après la fermeture. Le verrou protège un dossier sur un même poste. Ne pas travailler simultanément sur un dossier synchronisé depuis deux PC.
- Ne pas corriger les fichiers générés à la main. Aucun agent spécialisé ne délègue à son tour, publie, active des paiements ou tourne des essais sur une partie personnelle. Seul le pilote envoie, selon [tycoon-publication](../../tycoon-publication/SKILL.md). Aucun APK sans demande explicite pour la tâche en cours.

## Réserver les sources avant une écriture en parallèle

Le pilote ouvre un lot par intervenant pour les fichiers gérés par [la répartition](../../../../usine/equipe.py). Les observateurs ne prennent aucun lot. Depuis `IDLE_GAME_FACTORY`, voici un exemple pour une correction partagée du plan du parc. Employer un identifiant neuf à chaque fois et utiliser les chemins du vrai projet.

```powershell
python -B -m usine.lots etat
python -B -m usine.lots ouvrir acces-01 terrain-parking IDLE_GAME_FACTORY/usine/carte.py
```

Vérifier le code de sortie de chaque réservation avant toute écriture. Un script PowerShell peut poursuivre après une erreur d’un programme externe. Utiliser `if ($LASTEXITCODE -ne 0) { throw 'Réservation refusée' }` juste après la commande. Après un refus, lire l’état et reprendre une fois le travail concurrent terminé.

Attendre la fin du travail et la liste des fichiers effectivement changés. Le pilote marque alors la remise, examine la différence, puis accepte la révision retenue.

```powershell
python -B -m usine.lots rendre acces-01
python -B -m usine.lots integrer acces-01
```

- Le lot reste réservé entre remise et intégration. Un changement après remise empêche son acceptation. Examiner les deux versions, conserver le travail utile et rouvrir un nouveau lot si nécessaire. `python -B -m usine.lots abandonner acces-01` libère la réservation sans modifier les sources. Une réservation n’est jamais annulée automatiquement à cause de son âge.
- La commande d’intégration compare les empreintes des fichiers. Le pilote reste responsable de relire les changements, de réunir les versions dans Git et de décider des tests. La commande ne fait aucune fusion, aucun commit et aucun envoi.
- Un lot ouvert ou remis bloque la production du jeu concerné. Une modification du socle commun concerne tous les jeux de la copie. Clore les lots touchés avant de regrouper les modèles ou de produire. Une production active empêche la réservation des sources correspondantes.
- Le registre reste dans le cache local de la copie. Tous les agents doivent utiliser la même copie et le même cache pour ces réservations. Un éditeur extérieur peut toujours écrire dans un fichier. Pour des clones séparés, attribuer les chemins par écrit et comparer les révisions et le diff avant intégration. Ne jamais écraser une branche pour résoudre un désaccord.
- Si l’état d’un lot est inconnu, consulter le registre et le journal avant de le reprendre. Pour une suppression ou une ressource hors inventaire, le pilote coordonne explicitement l’accès exclusif. Une ancienne attribution ne donne jamais le droit de publier.

## Révisions Git

Les spécialistes Git interviennent sur les opérations Git. Pour chaque avancée et toute mention de push, appliquer [tycoon-publication](../../tycoon-publication/SKILL.md) et mobiliser `suivi-publication` avant et après publication. Pour une relecture du contenu indexé, utiliser la mission `commit`. Pour un envoi, utiliser `push` ou `publication` pour la séquence complète. Garder les contrôles de conflits et la revue des changements indépendants. Suivre le [guide des hooks et de confirmation distante](../../../../validation/equipe/GIT.md). Les réservations locales restent distinctes des opérations Git.

## Contrôle de sortie

Le pilote compare les résultats à la version testée avec `python -m usine etat <jeu>`. Pour une livraison complète de la fabrique, exécuter aussi `python -B -m usine.preuves "../Futurs_jeux/<jeu>"` avec le chemin du dossier. Une anomalie déclenche la reprise du point concerné. Sur un ancien projet, examiner la différence de version avant d’agir. Ne pas remplacer ses sources pour faire passer un contrôle.

La présence de fichiers ne garantit pas la jouabilité. Vérifier le lecteur concerné et les [captures de référence](snowlift.md). Un changement après la revue invalide les preuves touchées. Distinguer preuves historiques, résultats du jour et simulations. Conserver les enseignements durables dans les fiches et [le registre](../../../../defauts.json).

[Répartition du framework](../../../../../MOBILE_TYCOON_FRAMEWORK/.agents/skills/mobile-tycoon/references/equipe.md) · [Rapport et contrôles de l’équipe](../../../../validation/equipe/README.md)
