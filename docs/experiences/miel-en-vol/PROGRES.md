# Montgolfières du Miel · les améliorations de l’usine

**52 opérations sur 58 sont couvertes, soit 89,7 %.** Le premier bilan en comptait 41. Sur les 16 opérations alors partielles, 11 ont désormais un contrôle complet dans le périmètre défini. Cinq restent partielles. Une sixième, la mesure sur téléphone, est passée d’absente à partielle.

Le progrès le plus utile pour un prochain jeu se voit au guichet. La revue mesurait la géométrie des caisses et la lisibilité du panneau. Les deux contrôles réussissaient pendant que les jauges recouvraient les employés. Le lecteur de revue contrôle maintenant aussi les poses affichées en pleine vente. Il a retrouvé **quatre repères masqués sur vingt**, puis **zéro** sur la version corrigée. Un second lecteur a confirmé que les visages et les mains étaient visibles. [Voir les deux captures et la décision](JOURNAL-SUITE.md#personnel).

| Pour… | Ouvrir… |
| --- | --- |
| Lire la synthèse illustrée | [Rapport PDF archivé de 12 pages](https://github.com/Flombt/tycoon/blob/6e59c885309e1c9bc385b173f1bd693f7c44c6a9/docs/experiences/miel-en-vol/RAPPORT.pdf) |
| Filtrer les 58 opérations, examiner les sept comparaisons, changer de parc et rechercher un constat | [Rapport interactif](https://github.com/Flombt/tycoon/blob/6e59c885309e1c9bc385b173f1bd693f7c44c6a9/docs/experiences/miel-en-vol/RAPPORT.html) (édition archivée ; télécharger la révision liée avec son dossier `preuves` pour l'utiliser localement) |
| Retrouver la cause, l’impact, le dépannage, la prévention, les projets bénéficiaires et les sources | [58 constats de la deuxième passe](SUIVI.md#index-constats) ou [édition HTML autonome archivée](https://github.com/Flombt/tycoon/blob/6e59c885309e1c9bc385b173f1bd693f7c44c6a9/docs/experiences/miel-en-vol/SUIVI.html) |
| Refaire les calculs de couverture ou lancer un nouvel audit | [Trois relevés sur dix domaines](PROGRESSION.md) et [grille de référence](grille.json) |
| Examiner les essais de circulation | [600 lignes de résultats agrégés](FLUX.csv) et [protocole de lecture](#circulation) |
| Retrouver les arbitrages, les erreurs et les révisions | [Journal de la deuxième passe](JOURNAL-SUITE.md) |
| Consulter la première production | [Bilan initial](README.md), [134 constats](AUDIT.md#index-constats), [preuves](PREUVES.md) et [journal](JOURNAL.md) |

## Comment lire les chiffres

La grille compte chacune des 58 opérations une fois. **Complète** signifie que l’action annoncée se rejoue avec un résultat contrôlable dans les conditions indiquées. **Partielle** signifie qu’un choix, une vérification ou un équipement manque encore. **Absente** signifie que la procédure correspondante manque. L’évaluation est argumentée par le responsable de l’audit. Le calcul et les comparaisons sont automatiques. Le dépôt ne se décerne pas lui-même un verdict positif.

| Relevé | Complètes | Partielles | Absentes | Couverture stricte |
| --- | ---: | ---: | ---: | ---: |
| À la première rencontre des besoins | 4 | 33 | 21 | 6,9 % |
| Fin de la première production | 41 | 16 | 1 | 70,7 % |
| Après la deuxième passe | 52 | 6 | 0 | 89,7 % |

Gain de **19 points** depuis le premier bilan. Les 41 opérations déjà complètes le restent. Douze opérations progressent d’un cran, dont onze jusqu’au niveau complet. Les six restantes sont identifiées ci-dessous. Si l’on exige une trace issue d’un appareil pour considérer la mesure thermique comme commencée, on obtient 52 complètes, 5 partielles et 1 absente. La proportion complète ne change pas.

Ce pourcentage n’est ni une mesure du temps économisé, ni un taux de finition du jeu, ni une estimation de la part de tout futur projet qu’une machine pourrait réaliser seule. Les dix domaines restent partiels à l’échelle d’une production entière. Par exemple, les six contrôles d’économie peuvent tous fonctionner et conduire au refus justifié d’un ancien parc.

## Ce qui manquait dans chaque domaine

Les trois nombres comptent les opérations complètes à l’origine, à la fin de la première production et après les corrections. La dernière colonne précise une intervention qui reste utile même si tous les contrôles du domaine sont couverts.

| Domaine | Complètes | Lacune rencontrée et apport du dépôt | Intervention restante |
| --- | --- | --- | --- |
| Direction artistique | 0 → 2 → **3 sur 4** | Le paysage des premières images ne correspondait pas toujours à celui du moteur. Palette, essences et positions sont rapprochées des vues réelles. | Faire reconnaître l’intention et la vedette sans donner le titre. |
| Carte et quartiers | 2 → 6 → **6 sur 7** | Le plan pouvait tenir dans les limites sans que ses points forts soient visibles. Trois cadrages contrôlent les centres des quartiers. | Choisir le relief, les repères et les parcours les plus intéressants. |
| Implantation et circulation | 0 → 4 → **6 sur 6** | Une allée continue pouvait être coupée par un objet du lecteur. Les faces du décor et la proximité entre deux instants sont testées. | Examiner l’usage réel des détours et les situations hors scénario. |
| Modèles, matériaux et textures | 0 → 5 → **5 sur 6** | Une famille de modèles pouvait passer le contrôle malgré un panneau détaché ou un store devant la fenêtre. Les appuis et lignes de vue sont maintenant testés. | Créer les formes originales et examiner les cinq niveaux dans leur décor. |
| Caméra, lumière et environnement | 0 → 1 → **2 sur 3** | La hauteur au repos ne prédisait pas celle du ballon en vol. Le sommet du mouvement est projeté selon le format. | Choisir l’éclairage et la densité de végétation. |
| Interface et gestes | 0 → 2 → **4 sur 4** | Une option activée en théorie pouvait laisser le texte à sa taille normale. Le lecteur vérifie l’état, les gestes et l’affichage final. | Confirmer sur téléphone la prise en main et les zones masquées. |
| Économie et progression | 1 → 5 → **6 sur 6** | Une recherche de prix pouvait réussir sans expliquer ses décisions. Elle restitue son cheminement et vérifie les premières ventes. | Régler l’intérêt de la progression et reprendre les anciens parcs refusés. |
| Animations et interactions | 0 → 3 → **4 sur 4** | Un rôle ou un siège attribué ne garantissait pas la pose visible. Les contrôles relisent les postures et les gestes transmis au rendu. | Examiner les gestes complets et le contact des membres en mouvement. |
| Optimisation et performances | 1 → 3 → **3 sur 4** | Les chiffres Windows ne renseignaient pas sur la chauffe d’un téléphone. Une sonde isolée et un lecteur de traces sont disponibles. | Mesurer sur un appareil identifié. |
| Validation et exportation | 0 → 10 → **13 sur 14** | Une image recompressée pouvait compter deux fois. Une publication demandait de retirer le journal à la main. Le partage et la reprise ont des contrôles dédiés. | Relire les contenus diffusables et qualifier la livraison mobile. |

## Que sont devenues les seize opérations partielles ?

Les numéros de gauche suivent la grille, ceux des liens suivent le registre des constats. Le [rapport interactif](https://github.com/Flombt/tycoon/blob/6e59c885309e1c9bc385b173f1bd693f7c44c6a9/docs/experiences/miel-en-vol/RAPPORT.html) permet d’ouvrir les preuves de chacune des 58 opérations, y compris les 41 déjà complètes. Lorsqu’une preuve est reprise du premier bilan, le texte le précise.

| N° | Opération de la première grille | État actuel | Preuve et limite |
| ---: | --- | --- | --- |
| 02 | [Comparer l’accueil à une intention visuelle](SUIVI.md#constat-146) | **Partielle** | 84 zones sont rapprochées à la même échelle. Un regard extérieur choisit si l’ouverture correspond au projet. |
| 04 | [Refléter les essences du paysage dans les maquettes](SUIVI.md#constat-141) | Complète | Les essences et leurs proportions passent du plan à la scène. Deux projections de 6 678 bases vérifient les écarts. |
| 07 | [Choisir la composition des quartiers et points de vue](SUIVI.md#constat-147) | **Partielle** | Trois vues sont calculées et les centres dégagés. Un auteur choisit encore relief, trajet et points forts. |
| 15 | [Éviter les proximités prolongées en sortie de groupe](SUIVI.md#constat-138) | Complète | L’interpolation entre deux pas repère une proximité que les photos manquent. Le maximum mesuré reste sous 0,5 s. |
| 17 | [Contrôler les décors créés par le lecteur le long des voies](SUIVI.md#constat-139) | Complète | Le lecteur teste les faces des décors sur la même bande que le sol visible. Un portique mal placé a été détecté. |
| 20 | [Créer un décor spécifique, cinq variantes et leur palette](SUIVI.md#constat-183) | **Partielle** | Les gabarits contrôlent formes, panneaux et appuis. Concevoir un motif et juger la silhouette exigent un auteur. |
| 24 | [Prévoir la hauteur d’une attraction à course verticale au départ](SUIVI.md#constat-142) | Complète | Le sommet exporté est confronté au lecteur sur trois formats. Un décalage d’un pixel provoqué est refusé. |
| 26 | [Choisir l’éclairage et la densité de végétation](SUIVI.md#constat-148) | **Partielle** | Trois expositions et la densité par zone sont mesurées. Le choix de l’ambiance reste artistique. |
| 27 | [Vérifier les boutons, textes agrandis et tailles portrait](SUIVI.md#constat-149) | Complète | Le lecteur vérifie les gestes et le texte normal ou agrandi sur trois formats. Cette preuve vaut pour le lecteur Windows. |
| 29 | [Reporter la fin des travaux à la libération effective](SUIVI.md#constat-150) | Complète | La jauge attend à 99 % tant que le dernier client ou la navette occupe la zone. Le niveau et son bouton sont relus ensuite. |
| 34 | [Expliquer les essais de calibration](SUIVI.md#constat-137) | Complète | La recherche indique ce qui freine les achats et pourquoi elle s’arrête. Elle détecte aussi un service sans vente initiale. |
| 39 | [Concilier la visite spéciale et la navette](SUIVI.md#constat-151) | Complète | Le contrôle confronte les véhicules et l’événement aux trajets et cadrages concernés. Il observe aussi la navette régulière. |
| 49 | [Distribuer sur un appareil mobile](SUIVI.md#constat-153) | **Partielle** | La copie de diagnostic est isolée. L’icône, la cible de plateforme et les essais sur un appareil restent à traiter. |
| 54 | [Repérer les copies d’une capture sous différents noms](SUIVI.md#constat-135) | Complète | La comparaison porte sur les pixels décodés. Renommer ou recomprimer le même portrait ne crée plus de preuve distincte. |
| 57 | [Réutiliser les calculs avec un paquet antérieur](SUIVI.md#constat-145) | Complète | Quatre commandes rejouées sur cinq parcs et quatre versions donnent 80 réussites. Les modes historiques restent séparés de la livraison. |
| 58 | [Préparer une publication sans le journal brut](SUIVI.md#constat-179) | Complète | Les chiffres, les textes publics et la grille sont exportés séparément. La grille suivante conserve les questions et recommence sans verdict. |

**L’opération 43 était absente.** La préparation du diagnostic et le traitement d’une série de temps d’image sont désormais possibles. Une trace synthétique de 22 500 intervalles sur 600 secondes donne 37,5 images par seconde et un 95ᵉ centile à 40 ms. Il s’agit d’un test de calcul. Aucune mesure de fluidité ou de chauffe sur un téléphone n’a été réalisée. [Protocole et statut](SUIVI.md#constat-152).

## Ce qui peut être repris dès le jeu suivant

Les [36 révisions techniques](JOURNAL-SUITE.md#revisions) se répartissent en **29 lots communs et 7 lots réservés à l’exemple**. Ces sept lots touchent uniquement le [concept](../../../IDLE_GAME_FACTORY/exemples/miel-en-vol.json) ou les [modèles du Verger](../../../IDLE_GAME_FACTORY/exemples/modeles/abeilles.py), en plus de leurs fiches de suivi. Un futur jeu garde ses propres durées de service, ses formes et ses prix.

Sur ces révisions, le [registre de prévention](../../../IDLE_GAME_FACTORY/defauts.json) reçoit **34 nouvelles fiches et 18 fiches existantes enrichies**. Les 52 entrées distinctes renvoient à 11 responsabilités et 11 guides. Neuf familles de guides ont été modifiées directement. Les 58 constats de la deuxième passe renvoient à 59 fichiers du dépôt. Plusieurs constats peuvent dépendre d’une même prévention. Ces nombres ne s’additionnent donc pas à ceux de la grille.

| Besoin | Solution commune | Exemple qui déclenche ou vérifie la règle |
| --- | --- | --- |
| Préparer les premières vues | Plan, projection des essences et comparaison sur 84 zones. Les principales différences de lumière et de couleur sont localisées. | [Une maquette de végétation simplifiée](SUIVI.md#constat-141) |
| Décliner des modèles | Gabarits de volumes, appuis adaptés à la pente, stores par poste et repères de lecture reliés à la caméra. | [Douze rayons sur quatorze bloqués avant correction](SUIVI.md#constat-186) |
| Vérifier les trajets | Interpolation des sorties, contrôle des bandes de passage, distinction entre boucles disponibles et réellement parcourues. | [Une proximité invisible sur deux photographies](SUIVI.md#constat-138) |
| Sécuriser l’ouverture | Mesure du premier véhicule à l’écran, essai de 180 secondes sans achat et contrôle des premières ventes de chaque service ouvert. | [La route était vide malgré la présence d’une voiture](SUIVI.md#constat-165) |
| Contrôler une scène en activité | Poses des passagers et employés, plaques de guichet, cadrans, portes et repères des caisses. | [Le masque des employés est testé pendant la vente](SUIVI.md#constat-189) |
| Expliquer un refus | Les sept profils distinguent présence, service terminé, taux brut et arrondi. Les échecs de circulation survivent à une interruption. | [Un refus au 28ᵉ scénario](SUIVI.md#constat-157) |
| Reprendre un ancien moteur | Quatre commandes, cinq parcs et quatre versions, soit 80 exécutions. La compatibilité des calculs est distincte de l’admission d’un jeu. | [La reprise du banc historique](SUIVI.md#constat-145) |
| Publier des preuves | Comparaison des pixels décodés, liaison de l’avis aux questions et aux images, puis export du seul contenu public. | [Un avis ancien pouvait survivre à une question modifiée](SUIVI.md#constat-176) |

<a name="circulation"></a>

## Circulation · ce que disent les 300 paires

Les états [f32b5e2](https://github.com/Flombt/tycoon/commit/f32b5e20e2c9b1a8108cd3ea8cf3ef54a5cf5181) et [54a3f45](https://github.com/Flombt/tycoon/commit/54a3f45cad16c0e6bc120af6e4198beccebb6a8e) ont été comparés sur copie avec les ajouts de mesure de [cff574f](https://github.com/Flombt/tycoon/commit/cff574f3455408974d7b17257ce91943ad15ef76). Ce sont deux états historiques du moteur. Les versions comparées intègrent plusieurs différences de séjour et de transport. Les outils de cette passe n’ont pas réécrit les réglages de trajet de la branche active.

Le protocole croise cinq parcs, deux modes de promenade, six situations et cinq tirages. Les niveaux du parking sont 1, 2, 3, 5 et 10. Le sixième scénario charge le parc complet, sans introduire de onzième niveau de stationnement. Chaque essai dure 1 800 secondes avant fermeture. Les tirages sont `7919`, `104729`, `1299709`, `15485863` et `2463534242`. Les rapprochements se font par scénario et tirage au sein du même parc et du même mode.

| Parc complet | Sans promenade, avant → après | Écart moyen | Avec promenade, avant → après | Écart moyen |
| --- | ---: | ---: | ---: | ---: |
| Montgolfières du Miel | 435 → 337,2 | −97,8 | 438,4 → 330,6 | −107,8 |
| La Ferme aux Tilleuls | 408,6 → 295 | −113,6 | 407 → 286,8 | −120,2 |
| La Fête des Lampions | 419,2 → 312,6 | −106,6 | 418,4 → 314,8 | −103,6 |
| Lagon Tycoon | 436,4 → 314 | −122,4 | 427,6 → 318,6 | −109 |
| Le Val des Fossiles | 421,4 → 308 | −113,4 | 398,4 → 304,8 | −93,6 |

**Montgolfières du Miel, parc complet sans promenade.** La fréquentation moyenne baisse de 97,8 visiteurs, soit 22,48 %. La baisse se retrouve dans les cinq tirages. Le nombre de voitures arrivées augmente, alors que le nombre de passagers déposés par les navettes baisse. Cet essai ne permet pas de chiffrer isolément l’effet des horaires de passage.

| Indicateur | Avant | Après | Écart moyen | Écart min. à max. |
| --- | ---: | ---: | ---: | ---: |
| Visiteurs | 435 | 337,2 | −97,8 | −115 à −81 |
| Voitures arrivées | 93,2 | 102,6 | +9,4 | +9 à +10 |
| Arrêts avec descente | 34,8 | 8 | −26,8 | −30 à −25 |
| Voyageurs déposés | 213,2 | 89,4 | −123,8 | −130 à −119 |
| Cycle voiture (s) | 500,12 | 422,02 | −78,1 | −88 à −64,3 |
| Séjour des visiteurs (s) | 421,32 | 378,42 | −42,9 | −45,3 à −41 |
| Pic de visiteurs | 111,8 | 86,6 | −25,2 | −31 à −20 |
| Plus longue pause (s) | 27,08 | 27,3 | +0,22 | −4,6 à +3,7 |
| Parking plein (fraction) | 0 | 0 | 0 | 0 à 0 |
| Évacuation après fermeture (s) | 534,28 | 487,52 | −46,76 | −98,3 à −6,3 |

Le **cycle voiture** va de la première présence au début du départ et inclut le stationnement. Le séjour ne retient que les visiteurs dont le parcours s’est terminé dans la fenêtre. Ces deux chiffres sont des moyennes des cinq médianes par essai. Les arrêts comptabilisés pour les descentes exigent au moins un passager déposé. Un passage de reprise seul peut en revanche mettre fin à la plus longue pause entre arrivées.

Le [CSV](FLUX.csv) contient 60 groupes de dix indicateurs, avec le point pour séparateur décimal. Les minimums et maximums sont ceux des **différences par paire**. Le taux de parking plein est une fraction. [Le dernier contrôle de précision](SUIVI.md#constat-191) a retrouvé 38 moyennes positives affichées à zéro. Au niveau 3 du Verger sans promenade, 3,78 % deviennent 0,48 %, soit −3,30 points. Les relevés d’origine sont au millième et leurs moyennes gardent quatre décimales. Une lecture indépendante en arithmétique décimale retrouve les **1 200 moyennes et les 1 800 écarts** du tableau.

Les sources de ces essais sont antérieures au rattachement complet des relevés aux fichiers du site. La comparaison passe par le mode d’archives. Elle ne délivre aucun certificat de conformité rétroactif.

## Contrôles finaux et limites

- **Code commun** · 433 tests Windows, sans omission dans la suite locale complète. Les exécutions isolées sur GitHub sont distinctes et peuvent omettre les essais nécessitant un composant local. Les liens de chaque révision figurent dans le [journal](JOURNAL-SUITE.md#revisions).
- **Jeu témoin** · Dix bâtiments examinés sur cinq niveaux. Les trois lecteurs 3D ont étudié 350 vues et 50 planches au total. La série 17 du lecteur Windows comprend 98 images, 64 contrôles et 276 mesures. Un lecteur indépendant a examiné 52 vues sélectionnées avec trois références et validé les sept critères. Le petit fruit du gobelet reste difficile à identifier à distance, bien que la boisson et la gaufre soient reconnues dès le niveau 1.
- **Évacuation** · Les 300 cas approfondis du moteur actualisé se terminent sans personne ni voiture restante. Ces cas comprennent les 70 cas ciblés. Ces mêmes 300 relevés forment le volet « après » des comparaisons. L’évacuation la plus longue a pris 567,1 secondes après la borne des 30 minutes, contre 644,9 secondes dans la série antérieure. Le contrôle a refusé les 880 altérations de rapports soumises.
- **Progression** · Les sept profils et l’essai de charge passent sur la recette actualisée du Verger. Sur les entrées historiques, huit essais de charge sur dix réussissent. Les deux autres concernent les transats du parc aquatique. Le passage à un autre moteur nécessite une reprise économique, même quand les trajets se terminent.
- **Reprise des constats historiques** · Le [constat 33](AUDIT.md#constat-33) a conduit à la vérification des écrans de caisse et à la lecture des petites silhouettes avant les gros plans. Le [constat 106](AUDIT.md#constat-106) a conduit à séparer les allées reliées des parcours effectivement choisis. Deux boucles sur quatre ont été terminées dans l’essai de quarante minutes avec promenade facultative. Les autres ne sont pas déclarées couvertes par cet essai.

Les 134 observations de la première passe et les 58 de la seconde forment **192 constats documentés**. Les statuts d’origine restent dans leur archive. Sur les 58 nouveaux, **55 sont vérifiés**. Les trois restants comportent chacun une prochaine vérification précise. Les 58 constats de cette passe et les 58 opérations de la grille sont deux décomptes indépendants. Une opération peut donner lieu à plusieurs constats.

| Constat | Pourquoi il reste en attente | Critère pour le reprendre |
| --- | --- | --- |
| [152 · cadence et chauffe](SUIVI.md#constat-152) | Les données de temps d’image sont synthétiques. | Sur demande explicite, enregistrer une trace sur appareil avec version, durée, centiles et état du capteur. Un capteur absent ne peut pas valider le comportement thermique. |
| [153 · distribution mobile](SUIVI.md#constat-153) | 547 fichiers comparés entre deux lecteurs et quatre substitutions refusées, mais l’icône et la cible d’API restent à régler. | Définir les paramètres du jeu puis contrôler l’installation et la reprise sur un appareil autorisé. Aucun APK ni IPA n’a été construit ou testé. |
| [161 · ancienne recette aquatique](SUIVI.md#constat-161) | Sur la recette initiale, aucun service de transat ne s’achève pendant les deux charges de quarante minutes. Sur deux autres séries de sept profils, six puis sept terminent un service. Aucun n’atteint 5 % d’occupation brute. | Une [variante simulée](JOURNAL-SUITE.md#essai-aquatique) passe les deux charges. Corriger les trois refus restants sans promenade, puis reconstruire et vérifier les modèles et les accès. Conserver les seuils. |

Dans la seconde série de profils aquatiques, 131 présences sur 2 880 donnent 4,5486 %, soit 5 % affichés. Les deux séries utilisent aussi des prix différents. Le [diagnostic des arrondis](SUIVI.md#constat-185) garde les six puis cinq motifs de refus observés. Un taux arrondi ou une vente isolée ne justifie pas une réédition.

## Reproduire sur un autre projet

Depuis `IDLE_GAME_FACTORY`, sur un nouveau projet disposant de son propre dossier `Fabrique`, adapter les chemins ci-dessous. Conserver la référence hors du dossier de sortie. L’outil reprend les questions et les niveaux de référence. Une opération sans preuve sur le nouveau projet reste à évaluer.

```powershell
python -B -m usine audit "<jeu>" --reference "../docs/experiences/miel-en-vol/grille.json" --partage
python -B -m usine comparer-flux "<avant>" "<apres>" --json
```

Le premier appel initialise une grille si nécessaire. Après saisie des constats et des preuves dans `Fabrique/audit.json`, relancer le même appel. Relire les exports avant de les publier. Le second appel lit deux séries existantes avec leur `Site.json`. Il ne lance aucune simulation. Réserver `--archives` à l’analyse des anciens relevés. Les [consignes d’essai](../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/essais.md) détaillent le protocole.

**Essai de transfert.** Deux exécutions successives de la commande d’audit ont été faites sur des copies temporaires des concepts Ferme aux Tilleuls, Fête des Lampions, Val des Fossiles et Lagon Tycoon. Chacun a conservé les 58 questions et la référence de 52 opérations complètes et 6 partielles. Les 58 nouveaux verdicts sont restés non évalués. Aucun constat n’a été importé. Les concepts et la grille source sont restés identiques octet pour octet. Cet essai vérifie l’initialisation et le partage, sans conclure sur la qualité de ces quatre jeux.

Les documents partagés excluent les sauvegardes, les journaux locaux, les exécutables et les projets Unity générés. Les contrôles ont utilisé une copie isolée du jeu. La livraison Windows précédente reste disponible telle quelle. Le dépôt contient les améliorations communes et la recette qui permet de générer un nouveau témoin.
