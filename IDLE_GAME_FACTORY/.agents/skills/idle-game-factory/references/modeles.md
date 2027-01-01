# Modèles 3D

`python -m usine modeles <jeu> <id> --vue <dossier>` construit un bâtiment et produit une seule planche avec ses cinq niveaux et des visiteurs en place. La regarder après chaque lot de corrections, jusqu’au niveau attendu.

En [mode Qualité](production-rapide.md), prévoir 45 à 58 minutes de modélisation sur un parc de taille comparable au Karting. Construire en six couches (volumes, structure, fonction, matières, finitions, progression et vie), en commençant par l'office, l'attraction du départ et la vedette. Adapter aussi les modèles réutilisés ; traiter les formes et accessoires liés au métier, pas uniquement leur teinte. Une planche de travail sert à créer ; les preuves formelles intactes restent réutilisables.

## Dessiner une enseigne

Au-dessus de clients servis, appeler `enseigne_guichet` à la position finale dans le repère du bâtiment. Ses arguments sont ceux de `enseigne_inclinee`. Garder les montants dans une pièce à part. Pour une plaque dessinée autrement, placer sa seule surface dans `with part(ENSEIGNE_CAISSE)`. À chaque niveau, la construction projette les sommets après finition et les confronte aux places de mode `guichet`. Elle réserve tout le diamètre de la jauge jusqu’à la limite de visibilité de 58 m, même si le lecteur le réduit déjà, plus une unité pour l’ombre. La remontée des cadrans devant les employés reste dans cette enveloppe. Si la taille ou le zoom change, rejouer les essais de projection du lecteur et ceux de l’atelier. Une alerte indique les postes à dégager. Déplacer le panneau ou sa traverse en gardant la jauge liée au client. Relire le titre en vue rapprochée et en vue de parking pendant l’encaissement. Le calcul ne détecte pas les lettrages non déclarés ni les masques causés par un autre bâtiment.

Au premier niveau d’une entrée munie de cette pièce, le lecteur encadre le bâtiment de deux montants lumineux. Il conserve les essais d’emprise et de circulation des appuis et retire la couverture additionnelle qui recouvrirait l’enseigne. Les modèles sans cette pièce gardent leur portique habituel. Vérifier le résultat en jeu, car le rendu Blender isolé ne montre pas le portique.

Sur deux pans inclinés, `montant_enseigne((x, y, z), hauteur, pente, pied, pente_toit)` taille le pied, la tête et le renfort dans les plans exacts. Passer le centre du dos à l’abscisse du montant, la hauteur du panneau, sa pente, la cote du toit au même aplomb et la pente du toit. Exprimer les deux angles en degrés vers +Y. Vérifier la largeur disponible et les deux profils des cinq niveaux. Un contact entre deux objets composés ne garantit pas que chacune de leurs pièces se touche. Un changement de caméra relance la projection des installations et du lot commun contenant l’office, sans invalider les personnages et le parking.

Pour un détail fixe que le joueur doit voir, déposer `point_a_lire("carreau droit", (x, y, z))` sur sa face exposée. Employer le repère du module ou les coordonnées finales du bâtiment si les sommets sont ensuite translatés à la main. Répartir plusieurs points sur un détail allongé. À la construction, chaque point doit être à moins de 2 mm d’une surface et le rayon en direction de la caméra doit rester libre à partir de 3 mm. Le contrôle utilise les maillages de l’installation après finition ou ceux de l’objet commun transformé. Il reste local au modèle dans sa pose initiale. Vérifier séparément les bâtiments voisins, les visiteurs et les jauges en situation. Les deux carreaux de l’office servent de témoin sur chaque style.

Sur un toit ou une façade, `enseigne_inclinee(s.titre.upper(), centre, largeur, hauteur, pente, fond='nuit')` ajuste le nom du parc sans déformer les lettres. Le centre est celui du dos du panneau, en mètres. L’angle en degrés va du sol (0) à une façade tournée vers le parvis (90). Le panneau ajoute 15,1 cm en avant. Prévoir la place du cadre, des arêtiers et du symbole au-dessus. Le centrage utilise les contours réels de la police, accents compris. Choisir un nom court et une encre contrastée. Faire lire le nom sur la vue initiale et au guichet sans le donner au lecteur.

Pour les gabarits de comptoir, choisir un [objet existant](concept.md) quand il représente le produit. Par exemple, `"totem": "gaufre"` donne une plaque dorée à neuf creux et `"totem": "jus"` un gobelet avec fruit, bord clair et paille coudée. Réserver au moins 4,15 m de hauteur dans le concept. Le support et le toit s’adaptent à chaque niveau. Deux lanternons distinguent le dernier étage des petits pavillons. Le test `test_produits_sur_kiosque_bas` rouvre dix modèles à la hauteur minimale, vérifie les faces et cherche un contact avec la toiture.

Le concept compare les couleurs après retouches et l’objet qui sera vraiment construit, y compris quand il est choisi par défaut. Deux stands de rôles différents peuvent donc se confondre. Les recettes personnalisées gardent leurs propres formes. La [lecture à taille réelle](niveau-attendu.md#le-regard-qui-bloque-la-livraison) complète ce contrôle.

Sur une installation `kiosque` ou `boutique` de rôle `food`, `drink` ou `shop`, en mode `guichet` à cinq niveaux, retirer la clé `totem` et ajouter, par exemple, cet objet à la recette.

```json
{
  "motif": {
    "contour": [[0, 2], [1, 1], [0.65, 0], [-0.65, 0], [-1, 1]],
    "fond": "nuit",
    "face": "c"
  }
}
```

Dessiner de face, avec x vers la droite et z vers le haut. Relier 3 à 48 sommets dans l’ordre du pourtour. La fermeture est automatique. Éviter les sommets répétés, alignements inutiles, croisements et contacts entre côtés non voisins. L’atelier centre le motif, le met à l’échelle et construit le relief, le support et ses variantes. Le contour reste éditable dans le concept et les maillages dans Blender.

`fond` et `face` désignent deux rôles de la palette. Par défaut, `nuit` et `c`. Le concept refuse deux couleurs devenues identiques après teinte et retouche, ainsi que deux vitrines identiques. Changer la teinte, l’objet ou sa forme en fonction de ce que vend le lieu. Le modèle sans `motif` conserve sa recette antérieure.

Vérifier sur les planches des cinq niveaux que le produit est identifiable et que le nom reste dégagé, y compris au niveau 5. Le test `validation.equipe.test_finition.Finition.test_motifs_en_relief_sur_cinq_niveaux` rouvre deux séries de modèles et contrôle la séparation à la caméra de référence. Une silhouette ajourée, plusieurs pièces mobiles ou un volume sculpté demandent encore une recette propre.

## Ajouter un modèle propre à un jeu

Créer `Fabrique/modeles/<nom>.py` :

```python
from gabarits import *

@gabarit('fusee')
def fusee(n):              # n : niveau, de 1 à 5
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k      # couleurs, façade (vers -Y), largeur, profondeur, places
    ...
```

`python -m usine atelier` liste toutes les briques, `python -m usine atelier garde poutre` donne leurs paramètres.

Pour une visite à pied surélevée, `coursive(L, demi)` pose le plancher, les garde-corps et les appuis le long de la même ligne que le trajet donné à `place`.

`place(...)` pose un visiteur avec son trajet, `employe(...)` un membre de l'équipe, `mobile(nom, sorte, pivot, vitesse)` une pièce animée (`rotation`, `toupie`, `houle`, `balance`). Un exemple complet et vérifié : [montagnes_russes.py](../../../../exemples/modeles/montagnes_russes.py), circuit à véhicules de cinq niveaux. Pour une autre famille, lire le gabarit voisin de `atelier/gabarits.py` avant d'écrire : quelques fonctions suffisent.

Pour un groupe qui s’élève, conserver le même nom de mobile aux cinq niveaux, donner la hauteur en mètres à `mobile(nom, 'elevation', pivot, hauteur)` puis déclarer le trajet de chaque place avec trois points dans l’ordre bas, haut, bas et `mode='elevation'`. Pour un plateau à rotation rigide employer `mode='manege'` avec le pivot et le nombre de tours du mobile. Le test de silhouette inclut toutes les pièces mobiles. Le sol de marche est calculé sur la partie immobile. Les origines des modules déplacés sont vérifiées dans le repère du terrain.

Dès la première géométrie, utiliser [les mesures sur copie](../../../../validation/qa3d/README.md) pour corriger les contacts et les pivots avant de produire les sept vues par niveau. Vérifier aussi les côtés, l’échelle portrait et l’évolution des niveaux après import.

Dans le concept, l'installation prend `"decor3d": "fusee"`. Sur un `circuit`, `monture` choisit le véhicule de chaque visiteur (`wagon`, `kart`, `bouee`, `barque`, `cheval`…) : il suit la pente et le virage de la ligne donnée à `place`.

Ordre de travail qui marche :

1. Une fonction calcule la ligne de l'action (rail, câble, toboggan) à partir du niveau et de l'emprise. Tout le reste en découle : supports, bords, trajet.
2. Le quai devant, entrée à gauche en `-l/4`, sortie à droite en `+l/4`, aux mêmes endroits à tous les niveaux.
3. Une pièce maîtresse par niveau, avec `with part('Nom'):` pour que les messages la désignent.
4. Construire, regarder la planche, corriger. Compter 10 à 30 secondes par essai.

Si le modèle peut servir à d'autres thèmes, l'ajouter à `atelier/gabarits.py`, à la liste de [concept.md](concept.md) et aux pictogrammes de `usine/unity.py`.

## Ranger les dépendances d’un exemple

Le catalogue copie les gabarits, décors et visites inscrits par des noms littéraux dans `exemples/modeles`. Les utilitaires locaux nécessaires suivent les instructions `import outil` et `from outil import forme`, y compris dans une fonction et avec un alias. Garder les fichiers frères dans le même dossier. L’export les charge à plat. Un import relatif comme `from .outil import forme` est donc refusé. Les paquets, appels d’import dynamique et dépendances externes sortent du périmètre de cette analyse statique. Les documenter et vérifier un export depuis une instance neuve.

## Un aspect fini dès le niveau 1

Un modèle passe s’il se reconnaît à sa silhouette, avec une toiture et une façade travaillées, des matières distinctes et des détails qui se lisent à la caméra du jeu. Le budget est large : 700 triangles pour un bâtiment qui en autorise 70 000 signalent un modèle inachevé.

- **Façades.** `atelier/facades.py` fournit murs, rives, toits longs, frontons, tourelles, comptoirs garnis, étagères, ardoises, lanternes, damiers, treilles et massifs. Le style suit le lieu.
- **Nuances.** `clair(m)` et `fonce(m)` donnent les deux tons voisins d’une matière. Un mur, un toit ou un feuillage d’une seule teinte paraît plat.
- **Personnages.** Proportions, coiffures, tenues et poses variées. `atelier/habitants.py` fabrique les visiteurs, le personnel et le public.

## Lignes de visée

Pour une longue-vue, un panneau ou un étal derrière un montant, vérifier aussi la vue de face dans le sens du regard. `support_degage(x, rayon, visees, limites)` décale le montant au plus près de sa position initiale dans les limites données. Chaque visée est un couple centre et demi-largeur en mètres sur l’axe horizontal. La marge par défaut vaut 2 cm. La fonction refuse un intervalle sans solution. Conserver les ancrages des clients, rattacher les jambes de force et revoir les vues obliques. Un contrôle des contacts seuls ne repère pas un objet placé devant une lentille.

## Personnel et public de décor

Déclarer un `employe` par poste. Avec la pose `travail`, le lecteur alterne cinq gestes sur une même rangée. Les poses explicites sont conservées. Garder assez d’espace pour les bras, les comptoirs et les voisins. La revue compare les ancrages et les gestes transmis à deux images successives en mouvement normal puis réduit. Elle confronte les effectifs du dernier niveau aux fiches Blender. Examiner les mains sur les gros plans et les rangées dans la vue du joueur.

Aucun public ni personnage de décor figé, dans aucun jeu. Ne jamais modeler un spectateur avec des cubes ou des boules soudés au bâtiment : `anc('public', …)` pose une place, le jeu y assied un vrai petit personnage qui respire, tourne la tête, se penche et applaudit, chacun à son rythme. « Mouvements réduits » les calme. La revue mesure la part du public en mouvement et refuse un public immobile.

## Finition automatique

`atelier/finition.py` passe sur chaque niveau avant les contrôles. Elle applique les échelles, remonte les pièces enterrées, ferme les volumes percés, ramène dans la parcelle ce qui dépasse un peu, sépare les faces superposées, dégage une plante posée dans un passage et fixe une enseigne qui flotte. Elle range aussi les planchers sous le nom « Sol » et les sièges occupés sous « Assise ». Inutile de refaire ces réglages dans un gabarit.

## Revue 3D avant l’intégration

1. `python -B -m usine.qa3d declarer <jeu> tous` mesure sans image, inscrit les assemblages démontrés et liste le reste. Sur un ancien projet, conserver une copie des paramètres et vérifier les exceptions à marquer `"manuel": true` avant cette commande.
2. Examiner chaque point signalé et corriger à la source ou documenter une justification mesurée. Changer librement la forme ou le design, autant de fois que nécessaire, selon le [protocole](../../../../validation/qa3d/README.md).
3. Passer à `analyser`, lire les sept vues et les zooms de chaque niveau, puis lancer `conclure` et `verifier`. Si un défaut grave est mesuré, `analyser` évite le rendu. Ajouter `--images` pour examiner ce défaut en détail.

## Contrôles automatiques

Pendant une retouche, lancer `python -B -m usine.qa3d mesurer ../Futurs_jeux/JEU IDENTIFIANT` sur le dernier export. Le rapport dans `Fabrique/Mesures3D` permet de corriger les appuis, intersections, origines et budgets avant de calculer les vues. Une mesure seule ne vaut pas admission. Le [contrôle 3D complet](../../../../validation/qa3d/README.md) reste nécessaire sur la version finale.

Nombre de places, emprise, hauteur, triangles, trajets qui traversent un mur, pieds sur le sol, espacement des visiteurs, silhouette assez différente d'un niveau à l'autre, orientation et taille exactes après import dans Unity.

## Préserver l’intimité pendant un service

Pour une cabine à porte verticale, appeler `store_cabine((x, y, haut), largeur, matiere)` juste avant le `place(..., mode='cabine')` correspondant. Le sommet est le centre du linteau, en mètres. Utiliser une rotation de quart de tour pour une ouverture latérale. Garder au moins 1,60 m de passage sous la toile repliée de 12 cm et 30 cm entre son plan et le poste. Les chemins d’entrée et de sortie traversent sa largeur utile. Le gabarit commun répartit les ouvertures sur la profondeur libre et préserve le seuil et les pignons.

Le lecteur ne ferme le store que pendant le service. Une réservation à venir et la marche de sortie laissent le passage libre. Comparer les vues `5-service-*` aux `6-cabines-*` des niveaux extrêmes. Vérifier la lisibilité du panneau depuis le dessus, le sol et l’occultation, même en mouvements réduits. Un autre type de bâtiment fermé peut employer sa propre solution et garder une vue en activité.

## Ce qui se juge à l'œil

Aux niveaux extrêmes, compter les postes visibles et les comparer aux places promises. Observer de profil la jonction entre soubassement, façade et toiture. Examiner de dessus la plus grande enseigne ou le plus large accessoire, sa prise sur le toit et sa distance aux rebords. À la caméra du jeu, vérifier que les ornements restent lisibles à côté des visiteurs et que le couronnement reste visible en haut de course.

- Le niveau 1 a l'air modeste mais fini, le niveau 5 donne envie.
- Les visiteurs sont dans le bassin, sur le siège, sous la douche, pas à côté.
- La façade et l'action se voient depuis la caméra du jeu.
- Toits, garde-corps, escaliers et eau sont soignés.

Les `.blend` éditables sont dans `Fabrique/Blender`. Une retouche à la main serait perdue à la prochaine construction : la reporter dans le gabarit. Le cache recalcule le groupe concerné si une sortie Blender, une texture ou un FBX diffère. Garder les gabarits propres au jeu dans `Fabrique/modeles` et les primitives partagées dans l’atelier.
