# Niveau attendu

La référence est la station de ski (Snowlift Valley), faite à la main, lot après lot. Via Ferrata a repris ses règles et a pris beaucoup moins de temps. L'usine a tiré de ces deux jeux tout ce qui se répète. Ce qui ne se répète pas, le caractère d'un lieu, reste à créer pour chaque jeu : c'est là que se joue l'écart entre un jeu correct et un jeu de ce niveau.

Ouvrir les images avant d'écrire le concept et noter dans `Fabrique/demarche.json` ce que le jeu en reprend. Les comparer aux captures avant de livrer.

Le [mode Qualité](production-rapide.md) vise au-delà d'une scène techniquement correcte : thème reconnaissable sans texte, bâtiments dont les façades et les usages diffèrent, évolution des cinq niveaux lisible, quartiers aux silhouettes propres, transitions soignées et paysage vivant sans répétition criante. Travailler ces points au moment de créer, sur les vues de départ, de progression et du parc maximal. La revue indépendante conserve ses sept points et ses preuves ; le temps artistique supplémentaire ne crée pas une nouvelle campagne de tests.

Commencer par les [captures de Snowlift 1.3.0 et du parc](snowlift.md). Les réglages du nouveau jeu suivent le parc. Les vues de la station gardent leur thème et leurs fonctions propres.

## Le regard qui bloque la livraison

Un jeu a déjà été livré avec un office en toile, des spectateurs en cubes, un parking éparpillé et un paysage vide, alors que tous les contrôles étaient verts. Mettre donc ces trois images à côté des captures du nouveau jeu, même zoom, même format.

| Paysage | Office | Parking |
| --- | --- | --- |
| ![Forêts denses, rochers groupés, clairière](captures/qualite/paysage.png) | ![Chalet avec toit, vitrines et enseigne](captures/qualite/office.png) | ![Rangées continues le long de l’entrée](captures/qualite/parking.png) |

1. Le pilote lance `python -B -m usine regard <jeu>` : la page `Fabrique/regard/regard.html` range les captures par question, à côté du niveau attendu.
2. Un agent qui n’a pas construit le jeu, `regard-exterieur`, écrit une phrase par capture et répond aux sept points par `conforme` ou `defaut`, avec un constat précis. S’il ne peut recevoir que les images, lui transmettre le contenu de `consigne.txt` et le dossier de référence des chemins. Sa réponse identifie alors la série entière par une empreinte unique. Le formulaire `a-remplir.json` reste disponible avec une empreinte par vue.
3. Le pilote enregistre la réponse telle quelle dans `Fabrique/regard/verdict.json`. Un point en défaut, une capture absente ou changée depuis, ou un juge qui a construit le jeu bloque la livraison.

Si deux comptoirs de vente à service individuel partagent un quartier, le pilote prépare d’abord leurs vues 3D à l’échelle au premier et au dernier niveau. La commande les présente sous des noms neutres, avant le quartier et les gros plans. Le lecteur consigne le produit reconnu dès la petite vue. La relecture refuse une vue manquante, dupliquée, redimensionnée ou échangée. Les paquets figés antérieurs conservent leurs captures historiques.

Si un élément manque à l’œil, corriger la source, refaire les captures et refaire juger. Ne jamais adoucir le constat ni la règle.

## Ce que montre le jeu de ski

| Image | À retrouver dans chaque jeu |
| --- | --- |
| ![Carte](captures/snowlift-130/accueil.png) | **Premier écran.** La route, le parking, l’accueil et la première activité tiennent ensemble. Deux soldes groupés, le raccourci de boutique dans le joyau, le centre libre et les commandes en bas. Au plus une offre latérale sur la carte dégagée. |
| ![Fiche](captures/snowlift-130/fiche.png) | **Fiche de service.** Portrait, nom, étoiles, quatre valeurs mesurées, jauge et prix sous le verbe. Pour vérifier le cadrage du bâtiment et le geste, regarder aussi la [billetterie du parc](captures/snowlift-130/billetterie.png). |
| ![Domaine](captures/ski/domaine.jpg) | **Densité.** Forêt épaisse, relief, mobilier, traces au sol : aucune grande surface vide. Les bâtiments se reconnaissent à leur silhouette et à leur toit avant de lire l'enseigne. |
| ![Dameuse](captures/ski/dameuse.jpg) | **Vie.** Les engins et les employés travaillent vraiment. Le chemin parcouru est celui qui est dessiné. |
| ![Embarquement](captures/ski/embarquement.jpg) | **Gros plan.** On peut suivre une personne : elle prend sa perche, monte, descend, revient. Les pieds touchent le sol, les mains touchent l'objet. |
| ![Réglages du parc](captures/snowlift-130/option-parc.png) | **Réglages.** Le parc fournit les deux volumes, le texte agrandi et les mouvements réduits. Ouvrir aussi la partie inférieure de la fiche en jeu. |

## Ce que montre Via Ferrata

| Image | À retenir |
| --- | --- |
| ![Départ](captures/via-ferrata/depart.jpg) | Autre univers, même grammaire : on sait jouer sans rien lire. |
| ![Canyoning au niveau 5](captures/via-ferrata/canyoning-niveau-5.jpg) | Une attraction de niveau 5 est un petit monde : rocher, cascades, toboggan, bassin, cabane, navette. Tout y est utile à quelqu'un. |
| ![Refuge au niveau 5](captures/via-ferrata/refuge-niveau-5.jpg) | Un restaurant n'est pas un cube avec une enseigne : toit, terrasse, parasols, tables occupées, belvédère. |
| ![Accrobranche au niveau 5](captures/via-ferrata/accrobranche-niveau-5.jpg) | La structure est lisible de loin et utilisée partout à la fois. |

## Ce que l'usine produit seule

Ces vues datent d'avant la reprise du paysage, de l'office, du parking et du bouton « Gains ×2 ». Elles montrent la composition d'un écran et la progression d'un parc. Pour juger la finition, se servir uniquement des trois images de « Le regard qui bloque la livraison ».

| Image | Commentaire |
| --- | --- |
| ![Fête foraine, départ](captures/usine/fete-foraine-depart.jpg) | Premier écran d'une fête foraine produite depuis une copie neuve de ce dossier : tout ce qui est ouvert tient dans l'image, la forêt autour. |
| ![Un bâtiment arrive](captures/usine/terrain-agrandi.jpg) | La forêt recule quand on construit. Rien n'annonçait l'endroit. |
| ![Attraction vedette](captures/usine/fete-foraine-vedette.jpg) | La vedette, modélisée pour ce jeu : rails, poteaux et wagons viennent d'une seule courbe. |
| ![Fête foraine terminée](captures/usine/fete-foraine-complet.jpg) | « Tout au maximum ». Les autres bâtiments viennent du catalogue. |
| ![Parc aquatique, départ](captures/usine/parc-aquatique-depart.jpg) | Même commande, autre thème, aucun modèle fait pour ce jeu. |
| ![Parc aquatique terminé](captures/usine/parc-aquatique-complet.jpg) | Propre et vivant, mais tout vient du catalogue : deux jeux faits ainsi se ressembleraient. |

## Références de finition pour une première livraison

- **Snowlift Valley** donne la référence de densité du relief, de lisibilité du guichet et de circulation des personnages. Examiner le [premier écran](captures/snowlift-130/accueil.png) et la [vue de domaine](captures/ski/domaine.jpg).
- **Via Ferrata** donne la référence d’intégration du parking et des installations au relief. Examiner [le départ](captures/via-ferrata/depart.jpg) et [l’installation en progression](captures/via-ferrata/accrobranche-niveau-5.jpg).
- **La Belle Étoile** (dossier `captures/espace`) donne la référence d’un univers reconnaissable à son arrivée et à ses lointains. Examiner [l’arrivée orbitale](captures/espace/accueil.png) et [les quartiers ouverts](captures/espace/panorama.png).

Pour la revue du jeu livré, regarder un premier écran et une vue après amélioration avec la caméra du jeu. Relever les silhouettes propres au thème, l’intégration des voies et du décor, les mouvements observés et la lisibilité du HUD. Un environnement encore composé de volumes provisoires est au stade du témoin. Reprendre le niveau de finition des références en l’adaptant au lieu.

## Franchir l'écart

1. **Deux à quatre modèles faits pour ce jeu**, au moins l'attraction vedette de la dernière zone et celle qu'on voit au départ. Partir de [montagnes_russes.py](../../../../exemples/modeles/montagnes_russes.py) : une centaine de lignes, cinq niveaux, tous les contrôles passés. Méthode dans [modeles.md](modeles.md).
2. **Une seule courbe pour tout ce qui bouge.** Rail, câble, eau, trajet du visiteur et poteaux se calculent à partir de la même ligne. C'est ce qui évite les visiteurs à côté de leur siège.
3. **Chaque niveau ajoute une chose visible de loin**, pas une décoration : une boucle, un étage, un tunnel, une cascade, un second quai.
4. **Le niveau 1 est modeste mais fini.** Pas de chantier vide, pas de bâtiment triste.
5. **Un décor qui raconte le lieu** : palette retouchée dans `ambiance`, objets choisis dans `decor`, noms de lieux précis.
6. **Regarder la planche des cinq niveaux**, corriger, regarder encore, autant de fois que nécessaire. Un premier jet ne se livre pas.

## Avant de livrer, se demander

- Le premier écran donne-t-il envie d'appuyer ?
- Reconnaît-on le thème sans lire un mot ?
- Chaque niveau d'une attraction se distingue-t-il du précédent en une seconde ?
- Le sol est-il d'un seul tenant, sans raccord ni emplacement annoncé ?
- Les chemins sont-ils droits, et le parking visible en bas du premier écran ?
- Deux modèles rentrent-ils l'un dans l'autre ?
- Quelqu'un est-il à côté de son siège, dans un mur, au-dessus du sol ?
- Reste-t-il un texte qu'on pourrait retirer ?
- « Tout au maximum » montre-t-il un parc spectaculaire ?

Une réponse gênante se corrige avant la livraison, pas après le retour de la personne.

## Boutique et carte

Comparer le joyau, le nombre de boutons et les écrans de retour [aux références du commerce](commerce.md). Les anciennes vues de la [carte](captures/ski/carte.jpg), de la [fiche](captures/ski/fiche.jpg) et des [réglages](captures/ski/reglages.jpg) servent à comparer les proportions.

### Groupes en mouvement

La revue compare les positions des visiteurs et la ligne de pose transmise au dessin pour chaque place. Sur deux images séparées de 160 ms, la phase doit progresser après le mélange de poses. Comparer aussi les vues en charge des niveaux extrêmes à la vedette. Le nombre de poses d’un groupe plein doit correspondre aux places prévues. Un siège qui exige la même posture pour tous est légitime. Une phase qui avance ne démontre à elle seule ni le mouvement perceptible des membres, ni la crédibilité des gestes.

Dans les deux formats de verdict, donner une observation distincte par vue, identifier le lecteur indépendant et conserver les trois références remises. Toute nouvelle image ou référence nécessite une nouvelle lecture.
