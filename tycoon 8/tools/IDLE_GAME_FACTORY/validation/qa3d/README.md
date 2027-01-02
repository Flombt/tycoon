# Admission 3D des bâtiments

Chaque installation de la fabrique passe cinq contrôles avant la compilation Unity, y compris si une ancienne compilation existe. Un refus concerne la version du bâtiment. Les fichiers de travail, les modèles et les parties restent dans leur jeu.

[Rapport de la billetterie](Billetterie.md) · [Paramètres du cas réel](billetterie.json) · [Tests courts](../equipe/test_qa3d.py) · [Répartition de l’équipe](../../.agents/skills/idle-game-factory/references/equipe.md)

## Procédure du pilote

Pour inspecter une première géométrie ou une correction avant les rendus, utiliser `python -B -m usine.qa3d mesurer ../Futurs_jeux/parc tous`. Les mesures seules vont dans `Fabrique/Mesures3D`. Cette étape de diagnostic facultative ne donne aucun avis et ne remplace jamais l’admission complète.

Depuis `IDLE_GAME_FACTORY`, sur un projet dont la carte et les modèles sont produits, lancer les commandes suivantes. Pour un ancien projet, conserver une copie de `Fabrique/Parametres3D` et identifier les exceptions manuelles avec `"manuel": true` avant `declarer`. Les autres exceptions seront recalculées. Remplacer le dossier du jeu et l’identifiant. Utiliser `tous` pour parcourir les installations du concept ou une liste sans doublon comme `billetterie,kiosque`. Le traitement répartit les bâtiments entre quatre processus Blender au maximum, avec une copie par bâtiment.

~~~powershell
python -B -m usine equipe --mission qa3d --places 3
python -B -m usine.qa3d declarer ../Futurs_jeux/parc billetterie
python -B -m usine.qa3d analyser ../Futurs_jeux/parc billetterie
~~~

1. Le pilote lance `declarer` sans image. Si les déclarations, le verdict VALIDÉ, les sources et toutes les preuves sont encore intacts, le programme réutilise le dossier sans relancer Blender. Regrouper les retouches avant de demander une nouvelle analyse. Examiner les points restants, les corriger ou les justifier avant la mesure complète. L’outil appelle Blender en arrière-plan sur une copie identifiée par SHA-256. L’exécution automatique des scripts embarqués est désactivée. Le chemin du rapport imprimé mène au dossier `Fabrique/Qualite3D/<identifiant>/<empreinte>/`. Il conserve les anciennes versions. Une nouvelle exécution des mêmes entrées vérifie le dossier existant. L’option `--sortie` crée un dossier de diagnostic séparé pour un bâtiment, sans autoriser la mise en production.
2. Relire les mesures, puis les images, dans l’ordre des cinq responsabilités ci-dessous. Les confier à des agents quand la session le permet. Transmettre à la relecture Vision les images de `vues.json`, les références du jeu et la taille d’affichage. La commande Python produit les vues. Sans lecture effective, laisser les niveaux en attente. Aucun appel de service payant ou de modèle par le script. Pour rapprocher les sept vues natives d’un même niveau sans les redimensionner, lancer (Pillow est signalé par `usine poste` s’il manque) `python -B -m usine.qa3d planches ../Futurs_jeux/parc tous`. Examiner aussi les zooms d’anomalie. Une réserve de lisibilité peut indiquer sa vue exacte sans attribuer de coordonnées fictives.
3. Compléter `vision.json` à partir de la relecture : `"levels": {"1": {"status": "vu", "note": "<ce qui se voit à ce niveau>", "vues": ["jeu", "avant", "arriere", "droite", "gauche", "dessus", "echelle"]}}`. Ne citer que les vues ouvertes : il les faut toutes les sept, avec une note propre à chaque niveau. Une même justification ne ferme pas plus de cinq alertes. Garder la valeur générée de `stamp`. Le pilote rassemble les résultats, puis confie au chef la relecture de la décision et du tableau après les commandes suivantes.

~~~powershell
python -B -m usine.qa3d conclure ../Futurs_jeux/parc billetterie
python -B -m usine.qa3d verifier ../Futurs_jeux/parc billetterie
~~~

4. Ouvrir `Rapport.html`. Le tableau exporté dans `problemes.csv` contient objet, problème, position, mesure, gravité, image et correction, ainsi que l’identifiant, l’agent, le statut et le niveau. Les preuves regroupées restent dans `chef.json`. Les fichiers bruts conservent les positions détaillées. Les mesures d’un groupe de faces renvoient à une position représentative.
5. Pour une nouvelle création, préparer le jeu avec `python -B -m usine produire ../Futurs_jeux/parc --jusque modeles`. Suivre ce protocole pour toutes les installations, puis reprendre à l’étape 6 du [skill](../../.agents/skills/idle-game-factory/SKILL.md) avec `--jusque paysage`. Les étapes indépendantes déjà vérifiées restent acquises. En cas de refus, reprendre uniquement les versions affectées.

| Commande | Interprétation du résultat |
| --- | --- |
| `mesurer` | 0 si aucun signalement, 1 si un point est à examiner. La commande laisse les paramètres et les avis intacts. |
| `declarer` | 0 lorsque les déclarations sont écrites. Lire aussi le nombre de points restant à examiner. |
| `analyser` | 0 lorsque la mesure réussit. Un défaut grave mesuré peut interrompre cette étape avant les images. Pour étudier ce cas, relancer avec `--images`. |
| `planches` | 0 lorsque les vues sont assemblées. Les images sources et les zooms restent les preuves à lire. |
| `conclure`, `verifier` | 0 pour VALIDÉ, 1 pour À CORRIGER ou REJETÉ. |

Un dossier invalide renvoie 2. La production relit la décision et les preuves, y compris les empreintes des fichiers Blender, FBX, paramètres, diagnostics, vues et zooms. Le cadrage tient compte des niveaux ouverts et de la course des mobiles. Pour les autres bâtiments, seules les enveloppes de voisinage spatialement possibles sur la carte réelle sont conservées dans les paramètres. Le disque conservateur couvre les parcelles, coins extrêmes, mobiles et trajets, à tous les niveaux et toutes les orientations. Une nouvelle taille ou implantation recalcule la sélection. Les rotations théoriques restent contrôlées pour ces candidats ; les nouvelles vues et les preuves périmées sont obligatoires. Une relecture périmée ne donne aucune autorisation. En cas de dossier incomplet, conserver le dossier sous un autre nom et relancer l’analyse.

Après l’assemblage Unity, le [contrôle dans le moteur](../unity/README.md) permet de retrouver un risque signalé par Blender avec les maillages importés et les poses réellement utilisées.

## Comparer deux fabrications

Les octets d’un FBX peuvent différer entre deux exports qui donnent le même modèle. Pour comparer le résultat géométrique de deux jeux régénérés, exécuter depuis `IDLE_GAME_FACTORY` avec la même version de Blender et un chemin de rapport neuf.

~~~powershell
blender --background --factory-startup --python-exit-code 1 --python validation/qa3d/comparer_imports.py -- PROJET_A PROJET_B RAPPORT.json
~~~

Le contrôle réimporte chaque paire de fichiers dans des scènes vides. Il compare strictement les objets, leur parent, la matrice monde, les sommets, les indices de triangles, les normales des coins, les UV et les affectations de matériaux. Un fichier manquant ou une différence fait échouer la commande. Un simple réordonnancement peut donc demander une inspection. Le test ne compare ni les pixels des textures ni les animations jouées. Conserver les empreintes des fichiers bruts pour l’admission individuelle et la reprise de fabrication.

## Les cinq responsabilités

| Agent | Contrôle | Limite à conserver dans le rapport |
| --- | --- | --- |
| [Géométrie](../../usine/qa3d/geometrie.py) | Source et graphe évalué, orientation des volumes fermés, doublons, arêtes libres, faces superposées, origines, échelle et triangles | Séparer les panneaux à deux faces, les coutures et les interfaces de solides. Un chevauchement seul ne démontre aucun scintillement. |
| [Collisions](../../usine/qa3d/collisions.py) | BVHTree en coordonnées monde, inclusions, contacts, sol, limites et balayage du gabarit sur les accès et sorties. Animation Blender toutes les cinq images et à la fin | L’analyse porte sur des objets entiers. Un gabarit est une approximation du corps. Vérifier les poses et les animations pilotées par Unity dans le jeu. |
| [Compatibilité](../../usine/qa3d/compatibilite.py) | Transitions, pivots, comparaison à la fiche, chaque niveau contre les niveaux des bâtiments spatialement voisins possibles, quatre côtés et quatre orientations pour chacun | Les voisinages théoriques utilisent les enveloppes du bâti et du décor. Confirmer tout cas potentiel sur les maillages avant de proposer une modification. |
| [Vision](../../usine/qa3d/vues.py) | Vue du jeu, quatre côtés, dessus, échelle initiale à 486 × 864 et zoom par zone. Les points distants de 65 cm au plus peuvent partager un zoom | Examiner matériaux, étirements, ombres, cohérence et lisibilité. La lumière neutre de Blender peut différer de celle du moteur. En cas de doute, écrire « à vérifier ». |
| [Chef qualité](../../usine/qa3d/chef.py) | Comparer les constats de même niveau, code, objet et position. Relier une observation par `related_id`. Conserver les preuves, faire primer les mesures | BLOQUANT donne REJETÉ. IMPORTANT, doute ou revue manquante donnent À CORRIGER. Seuls des points mineurs confirmés peuvent rester dans un dossier VALIDÉ. |

Les scripts couvrent les bâtiments de `concept.installations` exportés avec `atelier/batir.py`. Le parking, les personnages et les décors communs ont leurs propres formats. Les visiteurs sont pris en compte ici comme gabarits de passage. Aucune intervention sur un original. La commande de mesure ne change aucun maillage. Les formes et les designs du jeu en cours se corrigent dans le gabarit, sans accord préalable et sans limite d’essais, jusqu’au [niveau attendu](../../.agents/skills/idle-game-factory/references/niveau-attendu.md#le-regard-qui-bloque-la-livraison). Retester après chaque correction et consigner ce qui a changé.

## Déclarer les assemblages mesurés

`python -B -m usine.qa3d declarer <jeu> <id|id,id|tous>` mesure sans produire d'image et remplit `Fabrique/Parametres3D`. Chaque entrée porte sa mesure et sa raison. Les seuils et le verdict ne changent pas.

| Déclaré quand la mesure le prouve | Toujours refusé |
| --- | --- |
| Marche de 25 cm au plus, ou plancher de 40 cm au plus sur lequel un trajet passe (`walkable`), avec contrôle des pieds conservé | Obstacle dans un passage, même bas ; plante au travers du bâti |
| Dernier pas vers un siège (`seat`), 80 cm au plus | Reste du trajet vers ce siège |
| Ancrage de 25 cm au plus sous le terrain (`ground`) | Pièce enterrée plus bas |
| Emboîtement mince ou peu profond de deux pièces fixes (`joint`) | Pièce mobile, pièce cachée dans une autre, volumes mélangés |
| Nappe mince dont toutes les faces regardent du même côté (`open_materials`) | Volume percé |

`analyser` ajoute ensuite les contre-mesures des sommets confondus, seulement si aucune face superposée ni arête défectueuse n'est mesurée sur l'objet. Une entrée portant `"manuel": true` est conservée d'une mesure à l'autre. La relecture des images reste due pour chaque niveau. `validation/equipe/test_declarer.py` vérifie que de vrais défauts injectés restent refusés.

## Paramètres et preuves

Un fichier facultatif `Fabrique/Parametres3D/<identifiant>.json` ajuste `camera` (inclinaison et cap), `camera_height` (hauteur orthographique complète), `radius`, `height`, `tolerance`, `weld`, `budget` ou `budget_lod1`. Les valeurs par défaut figurent dans [dossier.py](../../usine/qa3d/dossier.py). Les distances sont en mètres, Z vers le haut. La parcelle est prise dans `carte.json`. Les coordonnées de trajet des fiches Unity sont converties en coordonnées locales du bâtiment.

Déclarer sous `levels` les pivots individuels connus, les matériaux des panneaux ouverts et les contacts intentionnels, avec une raison par entrée. Un contact `joint` exige les deux noms et une boîte locale en XYZ. `ground` borne l’ancrage sous le sol. `walkable` fixe la hauteur maximale d’un support praticable et maintient le contrôle des pieds. Ne jamais recopier les exceptions d’un autre jeu. Le cas billetterie illustre aussi une sonde facultative d’épaule sur une portion droite.

Dans `vision.json`, ajouter une entrée par niveau dans `levels`. Le format est celui de l’étape 3 ci-dessus, `vues` compris. Utiliser le statut `à vérifier` pour une revue incomplète. Les constatations précises vont dans `issues`. Exemple de constat relié à une mesure existante du même niveau, en conservant un chemin de la liste de vues.

~~~json
{
  "id": "V001", "agent": "vision", "level": 2, "code": "MARQUES",
  "object": "Toiture.001", "problem": "Deux marques brunes sur la toile",
  "position": null, "measure": "Observation visuelle", "status": "à vérifier",
  "severity": "IMPORTANT", "image": "images/n2-jeu.png", "related_id": "P012",
  "correction": "Vérifier le raccord dans Unity avant de proposer une retouche."
}
~~~

Pour un défaut visuel indépendant, omettre `related_id`. L’exemple ne vaut jamais approbation automatique d’une autre version.

### Lever un doute sans perdre la trace du contrôle

Une couture intentionnelle ou un risque déduit de deux boîtes peut être confirmé sans danger par un contrôle complémentaire. Dans ce cas seulement, créer `contre-mesures.json` à côté de `vision.json`. Recopier son empreinte `stamp`. Dans `points`, utiliser l’identifiant exact du signal comme clé et fournir `methode`, `resultat`, `justification` et `image` du même niveau. Indiquer l’instrument, la mesure ou la preuve de construction obtenue et la raison technique. Le pilote doit vérifier cette preuve. La simple opinion visuelle ne suffit jamais.

Seuls les points explicitement marqués « à vérifier » concernant une couture, une ouverture, une boîte voisine, un appui ou un gabarit d’essai sont admissibles. Tout point bloquant, défaut établi ou désaccord visuel reste ouvert. Le chef garde les contrôles clos et les mesures initiales dans le rapport. La version d’essai de la billetterie n’utilise aucune contre-mesure.
