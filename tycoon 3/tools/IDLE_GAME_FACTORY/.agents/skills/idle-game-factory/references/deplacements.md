# Déplacements et collisions

Trois demandes de la personne : **personne ne traverse le décor**, **les modèles ne rentrent pas les uns dans les autres**, **les trajets sont calculés et testés avant de livrer**.

## Règles

1. **Un trajet, une seule source.** La ligne qui guide le personnage est celle qui dessine le chemin et celle qu'on contrôle. Jamais une copie « à peu près » dans l'affichage.
2. **L'image ne décide rien.** Position et orientation viennent de la simulation (`Core/`). `Park/` les dessine.
3. **Des segments réguliers.** Une avenue droite relie les seuils des quartiers latéraux. Contrôler chaque boucle, sa promenade droite, l’accès au parvis et le retour. Conserver la continuité des allées dans les deux sens.
4. **Un parvis rectangulaire devant chaque bâtiment**, de la rue à la façade. La file y tient en entier. Pas de ruban qui serpente, pas de bout de chemin isolé.
5. **Chaque objet compte avec sa taille réelle** : couronne de l'arbre, banc, lampe, bâtiment avec sa cour. Le centre seul ne suffit pas.
6. **Réserver avant de bouger.** On part quand tout le trajet est libre ; on n'improvise pas un évitement au milieu.
7. **Chacun tient sa droite**, sauf entre deux voitures ou devant un ascenseur, où l'on passe un par un.
8. **Rien ne saute.** Un changement de phase commence exactement où la précédente finit, y compris le décalage de côté.
9. **Les appuis suivent le déplacement simulé.** Pour une marche articulée à appuis calculés, placer le pied au sol dans le repère du monde jusqu’au lever et régler la cadence sur la distance parcourue. Vérifier le virage, l’arrêt et la reprise de file. Réinitialiser aussi les mémoires de pose et de regard quand une vue passe à un autre visiteur. [Témoin Snowlift](../../../../../Integrations/Snowlift/Visiteurs/README.md)

## Cycle des familles : contrat persistant

Le cycle complet et les cadences sont définis dans [Accueil](../../tycoon-accueil/SKILL.md#cycle-complet-des-visiteurs-et-véhicules). Un visiteur n'apparaît qu'après le stationnement de son véhicule, puis revient à ce même identifiant. Le groupe, les échéances et la réservation sont conservés à la reprise. Une file quittée se remonte en sens inverse, en se décalant progressivement sur le parvis, sans téléportation ni place fantôme. Les passagers d'une attraction terminent le cycle en cours, même au moment du départ. Le véhicule ne repart qu'une fois tous les passagers remontés. La portière anticipe le retour du piéton et se ferme avant le démarrage. Contrôler une sortie en pleine file, la disparition de son dernier passager à la portière et la réutilisation de sa place.

## Ce que les contrôles mesurent

| Quand | Quoi |
| --- | --- |
| Carte | bâtiments et cours qui se chevauchent, chemin dans un bâtiment, file sur un chemin, cul-de-sac, carrefour manquant, décor contre décor, chemin, bâtiment ou route |
| Modèle | trajet de chaque visiteur à travers les murs, espacement des sièges, pieds au sol, dépassement de l'emprise |
| Épreuves | saut d'une image à l'autre (13 cm au plus), visiteurs superposés, visiteur dans un bâtiment, voiture, navette ou piéton qui se touchent, attentes trop longues |
| Revue | chaque marcheur a un chemin dessiné sous les pieds, dans le vrai jeu, au départ et parc complet |

## En cas de défaut

La sortie donne qui, où et de combien. Corriger **la géométrie ou la règle**, jamais le seuil du contrôle. Quelques causes déjà vues :

| Vu | Cause | Correction |
| --- | --- | --- |
| Une voiture effleure sa voisine en reculant | la voiture dessinée tourne autrement que celle du contrôle | même calcul de cap des deux côtés |
| Un piéton frôle une portière | décalage à droite entre deux voitures | décalage nul près des voitures |
| Un visiteur saute de 80 cm en arrivant au trottoir | décalage de côté perdu au changement de phase | il est transmis |
| Le parking se bloque quand il est plein | les arrivées passaient toujours avant les départs | priorité aux départs après 15 s |
| La navette apparaît au milieu de la route | son horaire change avec le niveau | l'horaire repart de zéro à l'ouverture |
| Deux clients du bout de file occupent la même position | le rang est borné au dernier emplacement tandis que d’autres clients entrent | réserver un emplacement distinct ou gérer l’excédent en amont. Tester la file pleine, un arrivant supplémentaire et l’avancement après le premier service. [Cas du port](../../../../validation/maritime/PORT-AZUR.md) |
