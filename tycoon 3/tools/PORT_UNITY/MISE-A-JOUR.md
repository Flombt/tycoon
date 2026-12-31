# Mettre à jour un tycoon porté avec les nouveautés du dépôt

Demande de la personne : utiliser la nouvelle version du dépôt `Flombt/tycoon` (révision `4c1342a`, 30/12/2026) pour mettre à jour les 7 tycoons, et corriger ou améliorer les points relevés. Le [guide de portage](GUIDE.md) reste valable : rangement, file d'attente `tour.py`, pièges, [trouvailles](NOTES.md).

Le socle à jour est dans `tycoon 3/tools`. Les règles utiles sont dans `IDLE_GAME_FACTORY/.agents/skills/tycoon-accueil/SKILL.md`, `tycoon-premiere-minute/SKILL.md` et `tycoon-cycles/SKILL.md` ; les défauts connus dans `IDLE_GAME_FACTORY/defauts.json` ; les corrections détaillées dans `BUGS-ET-CORRECTIONS`. Ce sont des références écrites pour des parcs à visiteurs sous Windows : on en prend le principe, on l'adapte au jeu.

## Ce qui change, et où

- **Une règle ou un prix** se corrige des deux côtés, `js/` et C#, à l'identique : le web reste la référence des contrôles. Les épreuves des deux côtés sont complétées, puis comparées.
- **L'affichage et l'accueil** se font dans la version Unity seulement.
- **Les sauvegardes existantes doivent rester lisibles**, web et Unity. Essayer une sauvegarde d'avant la mise à jour.
- Un jeu déjà conforme ne change pas : le dire suffit. Ne pas ajouter une nouveauté qui n'a pas de sens pour le thème, et expliquer pourquoi en une ligne.

## À contrôler sur une partie neuve, puis à corriger si besoin

1. **Gel.** Tout tampon `Index` ou `Vertex` se crée avec `GraphicsBuffer.UsageFlags.None` (voir `NOTES.md`).
2. **Première image.** Du mouvement, du relief et le métier reconnaissable sans lire le titre. Aucun grand vide ni terrain uniforme autour de la carte, y compris au zoom le plus large. Pas le même arbre ou objet répété partout.
3. **Orientation.** La profondeur de la carte monte vers le haut à droite : 46° et −11,5°, environ 28 pixels à droite pour 100 de montée. Ne concerne pas un jeu dont la vue n'est pas une carte.
4. **Deux sources de revenu au départ**, distinctes et améliorables, là où le jeu s'y prête.
5. **Premier geste.** Un repère montre un achat possible avec le solde de départ et dit ce qu'il apporte. Il ouvre la fiche sans rien dépenser.
6. **La suite.** La prochaine étape importante est visible, avec son prix ou sa condition réelle. Un point d'accès unique liste tout ce qui existe, ouvert d'abord.
7. **Attente.** Pas plus de 90 secondes sans achat possible dans les dix premières minutes. À mesurer par la simulation. Si c'est plus long, baisser les premiers prix, sans changer la durée totale de plus de 5 %.
8. **Blocages.** Une file ou un véhicule en attente n'arrête jamais les autres ; un départ groupé ne part pas presque vide devant une file pleine. Jouer quatre tirages au niveau maximal.
9. **Points restés ouverts** dans le dernier compte rendu de ce portage, quand ils se corrigent sans matériel absent.

## Mesurer

Une mesure de fluidité ne vaut que si le Mac est libre : noter `uptime` et le programme le plus gourmand à côté du résultat. Si un autre travail occupe le processeur, ne pas l'arrêter ; mesurer aussi le temps de calcul par image, et le dire.

## C'est fini quand

- les épreuves web et C# passent et concordent, le jeu est recompilé et son scénario passe sans échec ;
- une ancienne sauvegarde s'ouvre ;
- des captures avant et après de la première image, à 486 × 864, sont dans `unity/Validation/mise-a-jour/` et ont été regardées ;
- `START_HERE.md` et `README.md` sont à jour ;
- le compte rendu dit, pour chacun des neuf points : déjà conforme, corrigé (quoi), ou sans objet (pourquoi), puis ce qui n'a pas été vérifié.

Écrire seulement dans son `tycoon N`, plus une ligne par trouvaille dans `NOTES.md`. Une copie complète d'avant la mise à jour existe dans `~/Library/Application Support/Sauvegardes tycoons/2026-12-30 avant mise a jour/`. Ne pas la modifier.
