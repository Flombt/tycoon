# Essayer un jeu sans gêner

## Tester en priorité ce qui peut casser le jeu

Appliquer [le mode Qualité par défaut](production-rapide.md) (120 à 150 min). Dans tous les modes, garder le budget indicatif commun de 12 min pour contrôles ciblés hors création et intégration ; l'enveloppe supplémentaire est artistique, jamais un prétexte pour répéter un banc valide. L'objectif de réduction porte sur le temps réel répétitif, pas sur la durée fictive des parties. Dépasser le budget si une preuve obligatoire manque ou si un défaut bloquant l'exige. Vérifier la première minute puis 3 minutes, un état intermédiaire et le parc au maximum. Ne pas attendre en temps réel un déblocage que l'on peut préparer avec un état d'essai.

Le banc de circulation conserve les six états importants (parking 1, 2, 3, 5, 10 et parc complet) sur une graine, et une seconde graine au parc complet. Les 30 min accélérées par scénario restent nécessaires pour les seuils de séjour et de vidange. Après un changement de moteur détecté, le banc passe automatiquement à 30 cas. Pour un risque lié aux graines, un défaut temporel ou une demande explicite de couverture approfondie, lancer `python -B -m usine circulation-complete <jeu>` (30 cas sur cinq graines) si la preuve requise manque ou est périmée. Le rapport approfondi ne remplace pas le rapport standard. La progression économique finale conserve ses sept profils complets.

Lors d’une retouche des arrivées, conserver le relevé précédent avec son `Site.json` dans un dossier distinct. Comparer les résultats existants avec `python -B -m usine comparer-flux <avant> <apres>`. Chaque argument est le dossier d’un jeu ou de sa fabrique (la commande prend alors `circulation-complete.json`), ou le fichier de relevés choisi. Les résultats doivent concerner le même jeu, les mêmes cas et les mêmes graines. La commande ne lance aucun banc et n’écrit rien. Avec `--json`, elle retourne les moyennes et les écarts appariés, dont le minimum et le maximum. Conserver les sorties avec leurs deux révisions.

Le cycle d’une voiture mesure le temps entre sa première présence et le début du départ, stationnement compris. Le séjour suit un visiteur jusqu’à sa sortie. Les deux colonnes donnent les moyennes des médianes de chaque essai. Un arrêt avec descente correspond à un arrêt terminé ayant déposé au moins un passager. Ces valeurs ne mesurent pas la durée d’un trajet routier. Ne pas attribuer une variation à un réglage particulier si d’autres paramètres ont changé.

Le relevé `plein_part` indique la fraction de la durée pendant laquelle le parking est plein. Le rapport JSON et le CSV conservent les fractions à quatre décimales. Dans le tableau de lecture, comparer des pourcentages et exprimer les écarts en points de pourcentage. Une moyenne qui passe de 0,0378 à 0,0048 correspond à un recul de 3,30 points. Calculer les écarts de chaque paire avant tout arrondi.

Pour des anciennes mesures sans empreinte de site, `--archives` produit un diagnostic distinct. L’ancien protocole sans suivi du cycle des visiteurs ni de l’intervalle entre admissions reste identifiable dans les sorties. Ces relevés n’apportent aucune preuve d’admission et ne peuvent pas remplacer le contrôle actuel. Un essai en échec ou interrompu reste refusé.

En cas de refus ou d’interruption de la série approfondie, reprendre normalement la production. Le dossier garde le cas refusé, même si les sources ou le site sont corrigés. Les trente scénarios doivent réussir sur les entrées actuelles avant livraison. La reprise recopie alors les résultats du même passage dans les deux rapports. Le contrôle courant redevient ensuite ciblé. Un ancien succès sur un autre site reste une information historique. Ne pas supprimer le rapport en échec pour accélérer une reprise.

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

- Le lecteur récent permet la revue hors écran, avec le GPU actif. La variable `USINE_REVUE=fenetre` demande une fenêtre. Les anciens lecteurs dépourvus de composition hors écran l’emploient aussi. Prévenir la personne avant de l’ouvrir.
- Seul le parcours complet inscrit `integrale` dans le rapport de revue à la fin de la mesure de charge. Les visites limitées au démarrage, au répertoire, à la boutique ou à l’exploration servent au diagnostic. Une ancienne copie du paquet dépourvue de cet indicateur demande une mise à jour explicite du lecteur de revue pour une nouvelle validation.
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

Si le jeu conserve une version propre du paquet, vérifier `paquet_fige` dans `Fabrique/etat.json` et la présence de `Packages/com.flo.mobile-tycoon/Core`. Le banc et le lecteur doivent utiliser les mêmes règles. Préserver les modifications locales quand une mise à jour est proposée. Les résultats d’étape et les lecteurs sont comparés par contenu. Une date ou un exécutable isolé ne suffisent pas à réutiliser une preuve.

Lors d’un changement de shader, vérifier le journal Unity de la plateforme visée. Le contrôle C# ne compile pas les programmes graphiques. Conserver le nom du matériau, le moteur graphique et la ligne de l’erreur dans l’historique.

Si le jeu conserve son paquet local, le banc essaie d’abord la compilation complète avec ce moteur. Des erreurs limitées aux sondes de charge absentes de l’ancien moteur autorisent les quatre commandes économiques. Consulter le bilan, la première minute et les profils, y compris après remise en cache.

| État du banc | Interprétation et action |
|---|---|
| Complet | Les calculs utilisent le moteur du jeu. Contrôler séparément le résultat des épreuves. |
| `mode_banc=economie_seule` et `ouverture_panorama=true` | L’ancien lecteur préparait les arrivées dans `ParkPanorama.Open`. Le banc a reconnu cette implémentation et reproduit sa préparation. |
| `mode_banc=economie_seule` et `ouverture_approximative=true` | La préparation de ce lecteur est inconnue. Utiliser les chiffres comme estimation et revoir le départ dans le lecteur d’origine. |

Le banc réduit laisse `epreuves_disponibles=false`. Conserver l’original, rapprocher le paquet du socle sur une copie et rejouer les épreuves avant toute validation de charge. Une autre erreur de compilation reste bloquante. Les signatures du cache couvrent le moteur, le banc et les sources du lecteur qui décident de l’ouverture.

Lors d’une évolution du banc, garder les mesures réservées aux essais dans `banc/`. Vérifier le [test de compilation](../../../../validation/equipe/test_banc_compile.py) sur le socle et les deux archives Git. Les commandes `circuler` et `cycle-visiteurs` exigent le socle courant, car le cycle des familles peut manquer sur la copie figée. Le mode réduit refuse aussi `eprouver`. Un test ignoré localement faute de SDK ou d’historique reste à exécuter sur la CI du dépôt de référence.

En cas de changement du moteur détecté sur un parc, le contrôle passe automatiquement à trente cas. Si cet essai échoue, garder les trente cas pour sa reprise. Une demande explicite de contrôle approfondi produit `circulation-complete.json` à part. Après trente minutes, attendre aussi les déposes engagées, les visiteurs de la navette et les voitures encore présentes. Exiger une fermeture en quinze minutes au plus. Contrôler les capacités, les seuils, les doublons et les cas manquants à la relecture. L’essai distinct de quarante minutes suit notamment les [promenades](../../tycoon-exploration/SKILL.md#promenade-de-fin-de-visite).

En revue complète, vérifier les temps moyens et au 95e centile en vue proche et large, la mémoire, les lots de foule et les sons joués. Ces sept mesures sont obligatoires. Les deux compteurs peuvent être nuls. Si `rendu hors écran` vaut 1, les durées excluent la présentation à l’écran. Un geste simulé dans le lecteur ne valide pas le tactile sur appareil.

Les vues qui doivent être distinctes sont comparées par dimensions et pixels RGBA décodés. Réencoder une vue en changeant le filtre, la compression, la palette ou les métadonnées ne constitue pas une nouvelle preuve. Rejouer l’état manquant. Le lecteur de preuve accepte les PNG portrait statiques non entrelacés de la chaîne, y compris sans Pillow. Une image recadrée ou dont un seul pixel change reste distincte. Comparer les états attendus aux mesures et à la vue du jeu.

## Ce que chaque contrôle prouve

| Contrôle | Prouve | Ne prouve pas |
| --- | --- | --- |
| Modèles | places, tailles, trajets qui évitent les murs, niveaux différents | que c'est beau |
| Économie | progression gratuite de sept profils, dont cinq chronométrés, et comparaison des premiers achats au témoin sans achat | plaisir et lisibilité de l’arbitrage |
| Épreuves | absence de blocage et de contact prolongé au-delà du seuil sur les trajets testés, reprise des états contrôlés | l'image |
| Revue | gestes, fiches, tailles d’écran, bords de carte, premier et dernier cycle des attractions collectives, reprise et temps mesurés sur ce PC | un téléphone |
| Captures regardées | thème, sol, chemins, lisibilité | le mouvement |

Ce qui n'est dans aucune ligne se dit « non vérifié » : sons écoutés, téléphone, autre PC.

### Relevé de charge d’une archive

Lorsqu’un paquet figé empêche la compilation des épreuves pour les seules sondes connues, le pilote de production tente automatiquement un relevé avec le moteur du jeu. La production reste bloquée. Une autre erreur de code est renvoyée immédiatement.

Dans `Fabrique/charge-archive.json`, vérifier les empreintes des entrées, la présence de `charge_partielle` et la valeur fausse de `epreuves_completes`. Ce champ décrit le contenu du relevé. Il ne préjuge pas des sondes dont le moteur dispose. Le parc entièrement construit se remplit dix minutes. Le banc observe ensuite huit minutes à raison d’un relevé toutes les deux secondes, avec les mêmes calculs que la commande `occuper`. Les services sont comptés sur toute la fenêtre. Les pics de présence, de file et de réservation sont échantillonnés. La vérification des réservations est commune aux épreuves complètes et à ce diagnostic.

La commande ne crée jamais `epreuves.json` à partir de ces observations. Un contrôle de charge concluant ne prouve ni la fermeture des arrivées, ni la jauge de travaux du parking, ni les scénarios complets de sortie. En cas d’échec, lire le diagnostic courant dans le refus. Si un rapport antérieur existe, `economie.charge_archive(dossier, relire=True)` vérifie sa concordance avec le site, le moteur et le banc actuels avant comparaison.
