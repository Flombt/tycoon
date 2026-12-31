# Bilan de Port d’Azur Tycoon 1.0

Audit du 30 décembre 2026. La livraison Windows est identifiée par l’empreinte applicative `8cd0cccc3ca24caa`. L’examen s’appuie sur le projet local, son journal, le lecteur Windows, le ZIP, les traces et les captures de la revue Unity 6000.2.13f1. La fabrique du port partait de `bcafda9`. La comparaison porte sur le dépôt `724fcb9`, qui inclut depuis un [témoin de marina](../../mecaniques/README.md).

## Ce qui fonctionne

- **Le premier écran introduit le métier.** Le Bella Vita, son ponton, la capitainerie, le parking et le point d’information entrent dans le même cadrage. La palette turquoise, les phares et les façades donnent une identité au port. Le répertoire et la fiche reprennent les conventions de la fabrique. Au petit format, les prix, les places et les seuils des routes restent lisibles. Captures examinées dans `cycle486`, `cycle390` et `cycle360`.
- **Le trajet et la recette se répondent.** Un visiteur réserve, embarque, navigue, paie au retour et peut prolonger sa visite dans un service. La route, la durée et le prix sont fixés au départ. Le Carnet propose un contrat sur un yacht et une route précis. Dans la sonde logique, une modification de route et de tarif suivie d’une sérialisation en mer laisse le retour Rade à 30 pièces avec le contrat Criques à 0/2. Le prochain retour crédite 70 pièces sur Criques et le contrat passe à 1/2.
- **Les preuves vont au-delà du premier yacht.** Le banc Unity a relevé 39 rotations, 73 sorties dont 50 arrivées par le car récompensé, aucun refus pendant ce scénario et 6 654 mesures entre attente et débarquement. Il contrôle aussi l’unicité des places et des ventes et compare la simulation après rechargement. Les groupes complets et partiels ont une épreuve séparée au pas de 50 ms. Sources locales `Checks.cs` et `essais.json`.
- **Les modèles Unity natifs sont inspectables.** Les 71 variantes, dont les dix niveaux du parking, figurent sur 14 planches. La mesure des coques sur 375 couples de niveaux donne au moins 5,970 m de dégagement entre axes parallèles pour les enveloppes mesurées. Le port a aussi échantillonné les appuis du passage ponton–bateau. Source locale `modeles-unity/mesures.tsv`.
- **La reprise et la remise sont concrètes.** Le journal confirme le retour au yacht de niveau 2, au tarif 2/10 et aux Criques après fermeture et réouverture. Le profil Essai est distinct et le mode Tout au maximum est éphémère. Le contrôle réexécuté sur copie a passé les preuves historiques. Le ZIP contient 144 fichiers, dont 143 vérifiés octet pour octet avec le lecteur Windows et le lanceur. Le dernier est le guide. Les vidéos et les commandes de joyaux sont simulées.

## Incidents rencontrés et enseignements

| Écart | Ce que montre la livraison | Ce qui complète le dépôt |
| --- | --- | --- |
| Visiteurs à 10,2 cm l’un de l’autre au débarquement | Le trajet de retour passe à droite, avant le rang d’attente. Le raccord de poupe de 15 cm est mesuré sur le maillage. Les 6 654 comparaisons vérifient un seuil de 55 cm entre les acteurs visés dans la vague. | Tester une file déjà formée pendant le retour, suivre les visiteurs dans les deux sens et contrôler l’appui du chemin. La règle des trajets séparés et la mesure d’appui se complètent. |
| Premier bouton Windows bloqué à l’état enfoncé | Le HUD suit désormais un appui souris jusqu’au relâchement sur sa cible et annule en cas de glissement. L’essai Windows après correction a atteint Criques, tarif 2 et yacht 2. La revue automatisée appelle directement le gestionnaire `Desktop`. | Couvrir les deux échecs du même geste, le clic perdu et l’achat involontaire. Rejouer aussi les événements d’entrée dans le lecteur et vérifier le débit exact. |
| Avertissement de feuille de thème au démarrage | Le message apparaît dans le log historique. Les écrans historiques étaient utilisables et le log du nouveau rejeu en 360 × 640 est exempt de cet avertissement. | Isoler les conditions du démarrage qui émet le message et vérifier le premier rendu des commandes dans ce cas. |
| Le statut générique de la fabrique paraît incomplet | `usine etat` montre le concept mais aucune revue ni livraison standard. Le port possède une chaîne native avec son propre état de validation. | En reprise, déclarer la chaîne utilisée et la preuve de chaque étape. Un statut incomplet dans une chaîne inadaptée ne devrait pas entraîner une reconstruction du jeu. |
| La preuve de livraison peut devenir périmée sans que le vérificateur local le signale | Sur copie, un avis remplacé par « refuse » et une DLL Windows modifiée sont acceptés par `Fabrique/verifier.py`. Il vérifie l’empreinte de sources de l’admission et la présence du binaire. Les captures n’identifient pas le lecteur exact qui les a écrites. | Contrôler explicitement le verdict et les empreintes des lecteurs, des résultats et du ZIP. Conserver le nom du profil et du mode à chaque essai. Le contrôle d’archive ajouté au dépôt détecte la DLL divergente. |

## Économie et progression

Dans le scénario Unity historique, le premier passage en capitainerie intervient à 5,55 s, le premier départ à 13,00 s, l’accostage à 29,00 s et la première sortie à 38,10 s. Le banc qui ouvre les six yachts joue sans primes, objectifs, achats de joyaux ou vidéos. Il compare cinq politiques automatiques jusqu’au déblocage du Palace des mers, à des granularités adaptées à la simulation accélérée.

| Politique simulée | Premier accès au Palace des mers |
| --- | ---: |
| Grand large | 2 h 26 min 22 s |
| Équilibré | 2 h 57 min 30 s |
| Tarifs | 3 h 57 min 43 s |
| Moteurs | 5 h 01 min 55 s |
| Quais | 6 h 55 min 04 s |

L’écart entre les deux extrêmes atteint 4 h 28 min 42 s, soit un facteur de 2,84. Le nom des politiques décrit des heuristiques avec plusieurs achats possibles. Ces résultats établissent un parcours gratuit selon les cinq politiques et s’arrêtent au sixième yacht. Mesurer le plus long intervalle sans achat utile et le temps jusqu’aux objectifs finaux avant de juger l’équilibre, notamment les contrats privés, les primes du Carnet et les retours hors ligne.

### Comparer le premier achat au jeu témoin

Sonde de l’audit sur le fichier `Port.cs` non modifié, avec `concept.json`, dans .NET et une adaptation locale de `Mathf` et `Vector2`. Quatre profils normaux démarrent à 90 pièces, sur la route Rade, à pas de 50 ms. Chaque profil fait au plus un achat, sans bonus. Les temps de cette sonde correspondent à son propre état initial.

| Décision dans la première minute | Coût | Premier retour | Passagers facturés pour le yacht en 60 s | Pièces brutes encaissées | Solde final |
| --- | ---: | ---: | ---: | ---: | ---: |
| Aucun achat | 0 | 29,70 s | 4 | 212 | 302 |
| Tarif 2 dès l’ouverture | 41 | 29,70 s | 4 | 232 | 281 |
| Moteurs 2 dès l’ouverture | 41 | 28,70 s | 4 | 212 | 261 |
| Yacht 2 dès que possible, à 13,25 s | 119 | 31,70 s | 5 | 251 | 222 |

Le moteur fait gagner une seconde au premier retour. Le tarif rapporte 20 pièces brutes de plus sans avancer la croisière. L’agrandissement attend un passager de plus, retarde le premier retour et encaisse davantage sur la minute. Chaque achat a donc un effet visible et un coût de trésorerie différent. La prochaine mesure utile est le nombre de rotations avant amortissement avec les files réelles. Comparer aussi les trois routes au même niveau et à taux de remplissage comparable. Au niveau 4 de Bella Vita, les tarifs unitaires Rade, Criques et Grand large sont 30, 60 et 102 pièces pour 16, 28 et 40 s de navigation, avant le temps à quai. Les contrats et les attentes peuvent modifier la rentabilité d’une route à l’échelle de la partie.

## Prochaines améliorations à éprouver

| Priorité | Sujet | Constat et prochain test |
| --- | --- | --- |
| Haute | Capacité des services | La sonde soumet cinq clients à la Gelateria, avec prix et personnel constants. Aux niveaux 1 et 5, un seul client est servi à la fois et le service dure 2,50 s. L’interface indique pourtant de 1 à 5 places. La capitainerie reste à un client en parallèle même au niveau 5, avec un service plus rapide (1,60 s → 0,74 s). Relier la capacité affichée à des postes et emplacements effectifs ou afficher le paramètre qui change. Comparer, sous charge, le nombre maximal de clients servis et le débit à deux niveaux, puis vérifier leur position rendue. |
| Haute | Chevauchement en bout de file | Dans la sonde à cinq clients de la Gelateria niveau 5, les clients 4 et 5 atteignent la même position monde `x=-12 m, z=-1,60 m` à 1,40 s. Le calcul borne les rangs au même emplacement dès le rang 3 (indices à partir de zéro). Donner une place distincte à chaque client accepté ou reporter l’excédent vers une attente amont. Vérifier également l’espacement après le service du premier client, puis confirmer le chevauchement avec les silhouettes dans Unity. |
| Haute | Réinitialisation et options | `Game.Act("reset")` reconstruit le profil en conservant certains réglages. La taille du texte, les mouvements réduits et les particules reviennent aux valeurs par défaut par construction. Vérifier ce cas dans le lecteur et préserver les préférences lorsque la confirmation annonce l’effacement de la progression. Rejouer sur Port et Essai et contrôler l’autre profil. |
| Haute | Preuve du vrai lecteur | Relier la commande de revue, la résolution, le résultat, les captures et l’empreinte du lecteur de revue. Faire un démarrage, un achat et une réouverture avec le lecteur final empaqueté. Vérifier l’admission et l’archive seulement après ces essais. |
| Moyenne | Plans de navigation et contrats | Rade, Criques et Grand large partagent un chenal rectiligne par yacht. Les deux coques de l’export se croisent en projection sur des voies parallèles, avec 2 810 intervalles et aucune rotation. Les 4 504 sondes utilisent une hauteur d’eau physique et visuelle constante, cohérente avec une surface plane animée par shader. Si une évolution ajoute des caps, des hauteurs d’eau ou un accès partagé, exporter la manœuvre et les cotes du rendu réel correspondant. Côté joueur, un repère de destination et un type de sortie distinct par route rendraient le choix et l’objectif plus lisibles. Rejouer dans le lecteur le changement de route en mer, le retour sur la mauvaise route puis le départ sur la bonne. |
| Moyenne | Geste, zoom et lisibilité | À 390 px, le panorama est lisible mais coupe des éléments aux bords. La rasante derrière le Casino cache une partie de la poupe. Vérifier le port complet en panoramiquant aux deux extrémités, puis reprendre la rasante depuis la mer. Sur la plus petite fenêtre, vérifier l’appui souris, l’appui sur une autre cible, la perte de focus, la molette, l’agrandissement du texte et la navigation au clavier. Garder les gestes tactiles dans une recette distincte. |
| Moyenne | Cadrans et performance | Les traces historiques donnent le nombre d’images et la durée totale de la revue. Cette durée inclut les captures et les reconstructions de la scène. Mesurer les temps médian et p95 par image, la mémoire et les lots de dessin au départ, avec six yachts en activité et après plusieurs changements de vue ou de niveau. Examiner séparément le coût des cadrans dessinés par `OnGUI`. Filmer brièvement le passage caisse–départ–retour pour comparer apparition, progression et disparition au même tick. |
| Moyenne | Fin de partie et contenu | Les objectifs, les contrats privés et les trois routes donnent plusieurs motifs de jouer. Le banc économique s’arrête à l’ouverture du dernier yacht. Rejouer les derniers objectifs jusqu’aux 70 étoiles, avec et sans contrats, et noter les périodes sans décision. L’étape suivante de contenu la plus liée au thème serait d’éprouver des contrats avec des contraintes différentes d’un simple quota de voyages. |
| Ciblée | Audio et arrivée | Le catalogue contient 11 sons. Le chemin de lecture du port utilise les boucles musique et ambiance et deux sons d’action. Vérifier les niveaux à l’écoute, le silence avec les deux interrupteurs, la reprise et la continuité selon le zoom. Les voitures stationnées et les îles sont décoratives. Si les voituriers deviennent une mécanique, donner un trajet au véhicule, une transition vers les piétons et un effet mesurable sur la capacité. |

## Preuves encore ouvertes

Le lecteur de revue a couvert historiquement 486 × 864, 390 × 844 et 360 × 640 sous Windows. Les images historiques examinées couvrent l’accueil, la fiche normale et agrandie, le Carnet, la boutique, le port complet et le débarquement. L’audit a aussi rejoué le lecteur de revue sur une copie muette en 360 × 640, avec un profil neuf. L’achat est passé une seule fois après le glissement annulé, le tarif est monté à 2 et le retour du mode Max a conservé le solde. Les nouvelles captures vérifiées montrent la fiche en grand texte, le voilier de la régate et le débarquement.

| Pièce contrôlée pendant l’audit | SHA-256 |
| --- | --- |
| Assemblage C# du lecteur de revue rejoué | `7300505610dc785f9ed8143f0b7771779199302c72033ca8339c65dc341b40c1` |
| ZIP Windows comparé sur copie | `eb7604d706d3e49a6c9310d2f99e0c583ac436bb8fe85499752156d45ddbe5de` |

Les timings du premier achat, la file de la Gelateria et la reprise du contrat proviennent de la sonde logique. Les gestes tactiles sur téléphone, un autre PC, l’audio écouté, les performances en régime établi, le parcours complet avec les contrats et une nouvelle session manuelle du lecteur distribué restent à vérifier.

[Contrôles communs de navigation](README.md) · [Scénarios Unity et livraison](../unity/README.md) · [Recette de la première partie](../premiere-partie/README.md)
