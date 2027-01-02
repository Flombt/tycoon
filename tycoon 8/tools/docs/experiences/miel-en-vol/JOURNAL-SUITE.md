# Journal de la deuxième passe · Montgolfières du Miel

[Lire le bilan](PROGRES.md) · [Retrouver les 58 constats](SUIVI.md#index-constats) · [Voir la grille](PROGRESSION.md) · [Accéder aux 36 révisions](#revisions)

La première production s’achève à la révision [888a349](https://github.com/Flombt/tycoon/commit/888a349509933ea3f747898df776a3dfb45671c7). Son [journal](JOURNAL.md), sa [grille commentée](AUDIT.md) et ses [résultats](PREUVES.md) sont conservés. Le présent journal reprend les seize opérations partielles et celle qui n’avait pas d’outil. Il décrit aussi les difficultés apparues en les automatisant.

## Choix et motifs

### 1. Garder la même unité de comparaison

Ajouter un test n’ajoute pas automatiquement une opération complète. Un relevé porte sur 58 questions fixes, un domaine sur toutes les activités qu’il recouvre et un constat sur un problème rencontré. Ces trois unités servent des décisions différentes.

La deuxième grille reprend les questions de la première et remet à zéro les verdicts, preuves et constats du nouveau travail. Les preuves conservées sur les opérations stables sont réexaminées et identifiées dans le texte quand elles viennent du premier bilan. Deux noms équivalents, une question disparue ou une comparaison de périmètres différents rendent la comparaison invalide. Les quatre choix artistiques restent ouverts à l’auteur.

- [Reprise sans héritage du verdict](SUIVI.md#constat-178)
- [Ancienne réponse liée à une question qui a changé](SUIVI.md#constat-176)
- [Deux intitulés qui se confondent après normalisation](SUIVI.md#constat-180)

### 2. Séparer ce qui se mesure de ce qui se décide

L’atelier choisit des cadrages, récupère les teintes et projette les plantations. Les comparaisons sur 84 zones montrent où regarder. Sur le témoin, les trois essais d’éclairage donnent des médianes de luminance de 145, 172 et 199 sur 255. Un score moyen ne dit pas lequel raconte le mieux le parc.

La première décision créative a été de conserver le verger et ses aéronefs comme motif commun. Pour les deux étals, une gaufre en relief et un gobelet avec paille ont remplacé des formes trop peu distinctes. Les lecteurs voient d’abord les petits modèles anonymes. Ils reconnaissent la gaufre et la boisson aux niveaux 1 et 5. Le parfum et le petit fruit ne sont pas identifiables avec la même assurance.

Les trois quartiers cadrent respectivement cinq, trois et deux bâtiments. Les centres peuvent être contrôlés. L’attrait de chaque détour suppose encore d’examiner la composition et l’usage des chemins. Sur quatre boucles disponibles, deux sont terminées dans l’essai de quarante minutes du Verger avec promenade. Ce comptage complète le [constat historique 106](AUDIT.md#constat-106).

- [Lecture de l’intention visuelle](SUIVI.md#constat-146)
- [Cadrages des quartiers](SUIVI.md#constat-147)
- [Visibilité des produits au premier niveau](SUIVI.md#constat-164)
- [Trajets réellement parcourus](SUIVI.md#constat-154)

### 3. Conserver les échecs au redémarrage

Une interruption au cours du traitement des anciens moteurs a coïncidé avec de nouvelles révisions du dépôt. Les travaux encore locaux ont été conservés à part. La reprise s’est effectuée sur une copie de travail actualisée. Les corrections compatibles ont été réappliquées et testées au lieu de renvoyer en bloc une ancienne branche. La [liste des révisions parallèles](#parallele) préserve l’attribution de ces apports.

Le banc de circulation pouvait aussi perdre un échec au 28ᵉ scénario après un essai court. Un témoin modifié au niveau 5, avec le tirage 15485863, doit rester refusé jusqu’à la réussite de la série complète. Les sept résultats de contrôle court sont alors relus. Une reprise ne transforme plus une vérification interrompue en résultat vert.

- [Compatibilité avec les anciens moteurs](SUIVI.md#constat-145)
- [Résultat après une reprise interrompue](SUIVI.md#constat-157)
- [Invalidation après changement de caméra](SUIVI.md#constat-184)

### 4. Distinguer une recette qui échoue d’un outil défaillant

Sur les cinq anciennes recettes, avec et sans promenade, les dix recherches de prix échouaient avant l’adaptation du Verger. L’ouverture du Verger dépassait le délai de première vente d’une offre et restait à sept achats au lieu des huit attendus. Le banc commun essaie dorénavant trois minutes sans intervention, puis cherche un réglage justifié. **Seule la recette du Verger** a reçu un premier guichet de cinq secondes au lieu de huit. Les réglages de véhicules ont été laissés à leur auteur.

Après la modification des cabines, le premier réglage a de nouveau manqué la cible. La recherche a retrouvé huit achats avec un facteur de 0,75. La validation porte sur cette version du parc. Les autres recettes historiques n’ont pas été déclarées prêtes à publier. Sur le parc aquatique, garder les refus et expliquer l’occupation réelle a plus de valeur que de baisser les seuils.

<a name="essai-aquatique"></a>

#### Ce que montre la simulation du parc aquatique

Les deux charges de quarante minutes échouent sur la recette initiale. Un essai distinct a fait varier le nombre de places et l’attrait des activités **sur une copie en mémoire**, avec les mêmes arrivées. Deux services de transats s’achèvent dans chacun des sondages de huit minutes et l’occupation mesurée atteint 8 %. Les deux charges de quarante minutes de cette variante passent. L’équilibre de la progression dépend encore de la promenade.

| Variante exploratoire | Charge de 40 min | Contrôles sur sept profils |
| --- | --- | --- |
| Promenade active | Réussie | Aucune anomalie relevée |
| Promenade inactive | Réussie | Occupations insuffisantes des transats (4 %), de la tour (8 %) et de la boutique (2 %) |

Pour retrouver cette piste, les capacités des niveaux 1 à 5 retenues étaient de 6/10/14/18/24 au lagon, 2/3/4/5/7 aux vagues, 1/1/1/2/2 aux transats, 1/2/2/2/3 à la tour, 1/2/3/4/6 aux bains et 1/1/1/1/2 à la boutique. La rivière, le restaurant et les sanitaires avaient chacun 1/2/3/4/5 places. Les coefficients d’attrait testés pour le lagon, les toboggans, les vagues, la rivière, la tour et les bains étaient respectivement de 1,48, 1,36, 1,37, 1,93, 1,78 et 2,06. Le banc a recalculé les prix. Les durées de service et les trajets de véhicules ont été conservés.

Le sondage d’occupation, la charge et la progression correspondent à des scénarios différents. Les places ont été prises parmi celles du modèle existant, sans reconstruire le mobilier ou les descriptions. La variante n’est pas admise comme recette. Il faudrait résoudre les trois refus, reconstruire et vérifier les modèles et les accès avant de l’utiliser.

- [Première vente de chaque service ouvert](SUIVI.md#constat-158)
- [Choix du premier guichet](SUIVI.md#constat-159)
- [Ancienne recette aquatique](SUIVI.md#constat-161)
- [Présences, services et arrondis par profil](SUIVI.md#constat-185)

### 5. Ne pas corriger le mauvais objet

Une voiture semblant toucher un piéton sur la vue du cinquième parking a conduit à une mesure dans la simulation. À cet instant, la séparation calculée était de 800,14 mm. Le minimum de la série, 88,66 mm, appartenait au niveau 8. La mesure porte sur les volumes de circulation. Déplacer la route à partir d’une seule projection aurait été arbitraire.

À l’inverse, les mâts de parasol ne touchaient pas les longues-vues, mais coupaient la ligne de regard. Les déplacer a levé les réserves sur les cinq niveaux. Les mêmes principes ont été appliqués à la vitrine de l’office et aux caisses. Chaque problème reçoit un contrôle dans l’espace où il se produit.

- [Séparation des voitures et des passants](SUIVI.md#constat-168)
- [Axes de visée de la terrasse](SUIVI.md#constat-174)
- [Écrans des caisses après finition](SUIVI.md#constat-188)

### 6. Comparer les relevés sans modifier les transports

Deux versions du moteur ont été rejouées sur les mêmes tirages. Le [tableau de circulation](PROGRES.md#circulation) montre les écarts et distingue le stationnement, le séjour et les arrêts avec descente. Le protocole d’archives est explicite et ne valide pas une livraison.

La vérification du fichier final a révélé une autre difficulté. Les fractions étaient arrondies comme des secondes. Trente-huit moyennes de saturation positives semblaient nulles. Le comparateur conserve désormais quatre décimales pour les fractions. Un recalcul indépendant retrouve exactement les 3 000 valeurs agrégées pour 300 paires. Les mesures d’origine restent limitées au millième.

- [Appariement et mode d’archives](SUIVI.md#constat-181)
- [Perte des petites occupations du parking](SUIVI.md#constat-191)

### 7. Publier sans inclure le dossier de travail

Le partage a d’abord exposé un risque de reprise du nom local d’un dossier et d’informations de contact. L’export public exclut le journal, dissocie la grille des constats et contrôle les chemins des sources citées. Un lien direct vers un guide reconnu est accepté. Un chemin privé, arbitraire ou indirect est refusé. Un échec garde la dernière édition valide.

La première synthèse est conservée à côté du nouveau bilan. Les images du rapport sont des captures de revue et des vues de l’atelier. L’édition HTML du dépôt utilise le dossier voisin `preuves`. Le PDF emporte les sept paires et ses liens pointent sur GitHub.

- [Protection du journal](SUIVI.md#constat-136)
- [Édition interactive partageable](SUIVI.md#constat-179)
- [Contrôle des guides cités](SUIVI.md#constat-190)
- [Copie des vues sans textes ni EXIF](SUIVI.md#constat-192)

Le contrôle Git et les relecteurs ont bloqué la première édition avant envoi. Deux profils de l’enseigne gardaient le chemin local du fichier Blender. La commande `python -B -m usine.comparaison partager-png rendu.png copie.png` prépare une copie neuve, sans modifier l’original. Les deux vues ont chacune perdu 605 octets de métadonnées. Le lecteur du dépôt et Pillow ont vérifié l’identité des 656 640 pixels. Les profils de couleur sont conservés et les images du rapport ont été intégrées à partir des copies.

Lors de la séparation des deux envois, les pages d’accueil de travail annonçaient déjà les rapports. Les copies de test Git reprenaient uniquement les fichiers suivis, dont ces pages modifiées, et omettaient les nouveaux rapports encore en préparation. Trois tests ont refusé les liens incomplets. Le contrôle en ligne de la révision technique seule est passé. Pour les rapports de tous les projets, réunir les pages et toutes leurs cibles dans la sélection documentaire, vérifier cette sélection et relancer la suite sur l’ensemble avant envoi. Aucun lien ni contrôle n’a été supprimé.

## Sept corrections en images

Les vues sont présentées entières. Cliquer sur une image pour examiner le détail. Les numéros de série distinguent les passages de revue. Les instants et les charges peuvent varier d’une prise à l’autre.

<a name="arrivee"></a>

### 01 · La première voiture est-elle visible ?

| Avant · série 3 | Après · série 15 |
| --- | --- |
| ![Un véhicule existe déjà dans la simulation. La route est vide à l’écran.](preuves/arrivee-avant.png) | ![La voiture violette apparaît à gauche. Un P permanent et des flèches indiquent l’accès au parking.](preuves/arrivee-apres.png) |
| Un véhicule existe déjà dans la simulation. La route est vide à l’écran. | La voiture violette apparaît à gauche. Un P permanent et des flèches indiquent l’accès au parking. |

Sur la série 15, la voiture est créée à 0,13 s. Elle entre dans le cadre à 2,63 s et la capture est faite à 3,30 s, une fois la marge suffisante. [Lire le constat 165](SUIVI.md#constat-165).

<a name="cabines"></a>

### 02 · Qui ferme les cabines ?

| Avant · série 8 | Après · série 15 |
| --- | --- |
| ![Deux personnes sont visibles depuis la caméra. Le symbole sur le toit évoque une fontaine.](preuves/cabines-avant.png) | ![Les cinq stores sont abaissés pendant l’occupation. Le panneau WC lève le doute sur le service.](preuves/cabines-apres.png) |
| Deux personnes sont visibles depuis la caméra. Le symbole sur le toit évoque une fontaine. | Les cinq stores sont abaissés pendant l’occupation. Le panneau WC lève le doute sur le service. |

Deux situations de charge différentes au niveau 5. Chaque store suit son propre occupant. Le contrôle observe aussi la réouverture au départ. [Lire le constat 169](SUIVI.md#constat-169).

<a name="cadrans"></a>

### 03 · Les jauges laissent-elles lire le nom ?

| Avant · série 11 | Après · série 15 |
| --- | --- |
| ![Les indicateurs des deux clients recouvrent des lettres du nom, au-dessus du guichet.](preuves/cadrans-avant.png) | ![Le titre est au-dessus de l’abeille. Les jauges restent liées aux clients servis.](preuves/cadrans-apres.png) |
| Les indicateurs des deux clients recouvrent des lettres du nom, au-dessus du guichet. | Le titre est au-dessus de l’abeille. Les jauges restent liées aux clients servis. |

Au niveau 4 du parking, le même cadrage met le défaut en évidence. Le calcul signale 15 postes à risque sur les cinq versions de l’ancien panneau et aucun sur le nouveau. [Lire le constat 175](SUIVI.md#constat-175).

<a name="portique"></a>

### 04 · Pourquoi vérifier dans le jeu ?

| Avant · série 12 | Après · série 15 |
| --- | --- |
| ![Le toit du portique couvre les premières lettres. Ce toit n’existe pas sur le modèle isolé.](preuves/portique-avant.png) | ![Les deux bornes restent en place. Le nom est visible en entier dès l’ouverture.](preuves/portique-apres.png) |
| Le toit du portique couvre les premières lettres. Ce toit n’existe pas sur le modèle isolé. | Les deux bornes restent en place. Le nom est visible en entier dès l’ouverture. |

Le jeu retire la seconde toiture seulement devant une entrée dotée de sa propre plaque déclarée au premier niveau. Les anciennes entrées gardent leur portique. [Lire le constat 182](SUIVI.md#constat-182).

<a name="appuis"></a>

### 05 · Les pièces se touchent-elles vraiment ?

| Avant · série 13 | Après · série 14 |
| --- | --- |
| ![De profil, un jour sépare le bois de la plaque et le renfort du montant.](preuves/appuis-avant.png) | ![Le montant épouse les deux pentes. La jambe de force rejoint la plaque et le bois.](preuves/appuis-apres.png) |
| De profil, un jour sépare le bois de la plaque et le renfort du montant. | Le montant épouse les deux pentes. La jambe de force rejoint la plaque et le bois. |

Le contrôle d’ensemble acceptait la liaison entre deux objets composés. Le nouvel essai vérifie les quatre raccords de chaque montant sur trois inclinaisons et cinq niveaux. [Lire le constat 183](SUIVI.md#constat-183).

<a name="office"></a>

### 06 · La vitrine est-elle dégagée ?

| Avant · série 14 | Après · série 15 |
| --- | --- |
| ![La façade est reconnaissable. Le store cache les carreaux derrière la jardinière.](preuves/office-avant.png) | ![Le comptoir vitré avance vers le bord de la galerie. Les brochures colorées apparaissent derrière les fleurs.](preuves/office-apres.png) |
| La façade est reconnaissable. Le store cache les carreaux derrière la jardinière. | Le comptoir vitré avance vers le bord de la galerie. Les brochures colorées apparaissent derrière les fleurs. |

Deux rayons par vitrine. Douze trajectoires sur quatorze étaient bloquées, les quatorze sont maintenant libres. Un volet interposé pendant le test déclenche quatorze alertes. [Lire le constat 186](SUIVI.md#constat-186).

<a name="personnel"></a>

### 07 · Peut-on voir les employés en pleine vente ?

| Avant · série 16 | Après · série 17 |
| --- | --- |
| ![Deux cadrans recouvrent le personnel de gauche. Les visages et les gestes sont difficiles à distinguer.](preuves/guichet-avant.png) | ![Les cadrans restent au-dessus des clients, à la hauteur de l’auvent. Les cinq employés sont dégagés.](preuves/guichet-apres.png) |
| Deux cadrans recouvrent le personnel de gauche. Les visages et les gestes sont difficiles à distinguer. | Les cadrans restent au-dessus des clients, à la hauteur de l’auvent. Les cinq employés sont dégagés. |

Deux ventes simultanées. Sur cinq employés, le torse et la main gauche des deux premiers étaient touchés. Les vingt points sont désormais dégagés. La revue relit aussi les gestes à l’écran. [Lire le constat 189](SUIVI.md#constat-189).

Sur cette dernière paire, le changement de question a eu un effet direct. La série 15 avait reçu un avis favorable avec une réserve sur les employés. La série 16, avec examen explicite des visages et des mains, a été refusée. Le contrôle automatique localisait les deux mêmes postes. La série 17 dégage les vingt repères et un autre lecteur confirme les sept critères. Si un bouton force le retour à l’ancrage initial au bord de l’écran, une relecture reste nécessaire.

<a name="revisions"></a>

## Révisions techniques et preuves de publication

Les 36 révisions de cette passe correspondent à 50 fiches de suivi. Les lots communs et ceux propres au jeu sont séparés. Huit lots ont été envoyés avec la révision suivante. Leur lien de contrôle pointe vers l’exécution qui contient les deux. Les 28 exécutions GitHub ont réussi. L’index ci-dessous s’arrête au dernier changement technique. L’édition du présent rapport fait l’objet d’une fiche documentaire distincte.

| N° | Portée | Modification | Révision et vérification | Fiches |
| ---: | --- | --- | --- | --- |
| 01 | Commun | Détecter les captures réencodées et produire le bilan chiffré sans notes privées | [13476f9](https://github.com/Flombt/tycoon/commit/13476f946be473bbd37f51b218e7f8d5d7847f51) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/52840249559) | [couverture-captures](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-captures.json)<br>[couverture-partage](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-partage.json) |
| 02 | Commun | Expliquer les essais de calibration et refuser les mesures non finies | [674f78e](https://github.com/Flombt/tycoon/commit/674f78e8a3ea017dcecf2a277e077aed43809b27) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/52841917468) | [couverture-calibration](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-calibration.json) |
| 03 | Commun | Mesurer les sorties, dégager les portiques et confronter le paysage aux vues Unity | [2d3ea57](https://github.com/Flombt/tycoon/commit/2d3ea575948e1b30df39d8a745942a34abf8f241) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/52846429610) | [couverture-passages](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-passages.json)<br>[couverture-paysage](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-paysage.json)<br>[couverture-sorties](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-sorties.json) |
| 04 | Commun | Décliner les enseignes en relief et reprendre les calculs historiques du lecteur | [97602c3](https://github.com/Flombt/tycoon/commit/97602c386a474268ecdb6ef2d828d4b0278cc877) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/52848820415) | [couverture-archives](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-archives.json)<br>[couverture-enseignes](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-enseignes.json) |
| 05 | Commun | Contrôler la composition, les gestes et les véhicules dans le lecteur portrait | [38a3f0d](https://github.com/Flombt/tycoon/commit/38a3f0d7d2fe3cfd245203b2788edfda62217afa) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/52853083127) | [couverture-ecrans](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-ecrans.json)<br>[couverture-intention](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-intention.json)<br>[couverture-vehicules](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-vehicules.json) |
| 06 | Commun | Préparer une copie mobile isolée et analyser la charge sans confondre PC et téléphone | [d375e36](https://github.com/Flombt/tycoon/commit/d375e365f605a92f760dc4ce4541765caf2e8130) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/52855791962) | [couverture-diagnostic](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-diagnostic.json)<br>[couverture-telephone](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-telephone.json) |
| 07 | Commun | Conserver les mesures de charge comparables sur les moteurs archivés | [3509947](https://github.com/Flombt/tycoon/commit/35099471ef9cd5e48a43b1d3ac331f671b346cfe) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/52856906160) | [couverture-charge-archive](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-charge-archive.json) |
| 08 | Commun | Vérifier les allées parcourues, les fermetures et la compatibilité des moteurs archivés | [cff574f](https://github.com/Flombt/tycoon/commit/cff574f3455408974d7b17257ce91943ad15ef76) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/53083604926) | [couverture-banc](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-banc.json)<br>[couverture-fermeture](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-fermeture.json)<br>[couverture-promenades](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-promenades.json) |
| 09 | Commun | Sonder les prix initiaux et refuser un commerce sans première vente | [aa13439](https://github.com/Flombt/tycoon/commit/aa134391bd7edcd74fac96696e1a0c783b4140f7) · [avec 10](https://github.com/Flombt/tycoon/actions/runs/53086460619) | [couverture-amorce](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-amorce.json) |
| 10 | Verger | Miel en vol · servir un billet en cinq secondes au premier guichet | [a4b80e9](https://github.com/Flombt/tycoon/commit/a4b80e9b59ca7fce02c3ea5f194ec32e35e77927) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/53086460619) | [couverture-ouverture-miel](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-ouverture-miel.json) |
| 11 | Commun | Dégager la sortie du bureau et les commandes de carte à tous les formats | [a2817d2](https://github.com/Flombt/tycoon/commit/a2817d26c30768599dfc98136096995dfe4d9443) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/53087572282) | [couverture-marges](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-marges.json)<br>[couverture-portique](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-portique.json) |
| 12 | Commun | Vérifier les vitrines à taille réelle et décliner deux produits en relief | [fcc0474](https://github.com/Flombt/tycoon/commit/fcc0474befeff3892cb4729e174f2e573862c421) · [avec 13](https://github.com/Flombt/tycoon/actions/runs/53088497758) | [couverture-produits-relief](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-produits-relief.json)<br>[couverture-vitrines](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-vitrines.json) |
| 13 | Verger | Miel en vol · rendre les deux produits reconnaissables sur le toit et au comptoir | [fd40244](https://github.com/Flombt/tycoon/commit/fd402443d38c810a5b06ea12d821e0d44d14ecc5) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/53088497758) | [couverture-miel-vitrines](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-miel-vitrines.json) |
| 14 | Commun | Vérifier l'arrivée à l'écran et garder un repère de parking permanent | [c3d2204](https://github.com/Flombt/tycoon/commit/c3d22049abc6a5a8163871206267a7088d1c37ec) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/53089553864) | [couverture-repere-parking](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-repere-parking.json)<br>[couverture-route-visible](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-route-visible.json) |
| 15 | Commun | Expliquer l'occupation arrondie par les présences et les services réellement terminés | [37b3c6e](https://github.com/Flombt/tycoon/commit/37b3c6e6ac0a71a205d6eea1e2fccb2d6cbbbdae) · [avec 16](https://github.com/Flombt/tycoon/actions/runs/53089978441) | [couverture-charge-nette](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-charge-nette.json) |
| 16 | Commun | Comparer les trois états d'une même grille d'audit et publier les seuls comptages | [2159508](https://github.com/Flombt/tycoon/commit/2159508d673a473b2ae94d6f7437757f6109ec39) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/53089978441) | [couverture-comparaison](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-comparaison.json) |
| 17 | Commun | Vérifier la pose des passagers et mesurer les passages à la capture | [e02bf26](https://github.com/Flombt/tycoon/commit/e02bf26c413699e320f80c31dfbf80c94498cb8f) · [avec 18](https://github.com/Flombt/tycoon/actions/runs/53092235285) | [couverture-gestes](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-gestes.json)<br>[couverture-juge](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-juge.json)<br>[couverture-passage-parking](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-passage-parking.json) |
| 18 | Verger | Alterner les postures des passagers des deux nacelles du Verger | [c5ae12e](https://github.com/Flombt/tycoon/commit/c5ae12eba7b5a17ae7baa615f49b367de081e931) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/53092235285) | [couverture-poses-miel](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-poses-miel.json) |
| 19 | Commun | Garder un contrôle de circulation refusé jusqu'à la réussite des trente cas | [f657dfa](https://github.com/Flombt/tycoon/commit/f657dfa2e6611785622a82286bacd26b9010281d) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/53092650679) | [couverture-reprise-approfondie](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-reprise-approfondie.json) |
| 20 | Commun | Occulter les cabines pendant le service et contrôler chaque passage | [5e11040](https://github.com/Flombt/tycoon/commit/5e110408a5255132b928242484d50a82e4a7e5f5) · [avec 21](https://github.com/Flombt/tycoon/actions/runs/53097772757) | [couverture-stores](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-stores.json) |
| 21 | Verger | Fermer et identifier les sanitaires du Verger | [edb3921](https://github.com/Flombt/tycoon/commit/edb3921d197d374d5b5a7cfe055d79cdf7f78bfe) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/53097772757) | [couverture-pavillon-miel](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-pavillon-miel.json) |
| 22 | Commun | Contrôler le personnel rendu, les enseignes et les marquages du parking | [4942726](https://github.com/Flombt/tycoon/commit/49427264792c0b8c03bd1f6ded9c9ec72f5e2913) · [avec 23](https://github.com/Flombt/tycoon/actions/runs/53099344043) | [couverture-accueil](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-accueil.json) |
| 23 | Verger | Nommer le pavillon du Verger et dégager les longues-vues | [e449d4b](https://github.com/Flombt/tycoon/commit/e449d4b993de222c41affa743bea51c76cc92216) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/53099344043) | [couverture-enseigne-miel](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-enseigne-miel.json) |
| 24 | Commun | Produire une grille de reprise et un rapport interactif sans journal local | [76a784e](https://github.com/Flombt/tycoon/commit/76a784e64c51812fc26f7beb59cca0592ff2e86a) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/53099615413) | [couverture-grille](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-grille.json) |
| 25 | Commun | Lier chaque avis à ses questions et fermer trois lacunes de validation | [2d39be3](https://github.com/Flombt/tycoon/commit/2d39be36a4f256ced2e3cc83b06be127314485a2) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/53100413600) | [couverture-relecture](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-relecture.json) |
| 26 | Commun | Comparer deux séries de circulation sur les mêmes niveaux et graines | [ab86bac](https://github.com/Flombt/tycoon/commit/ab86bacfa5354773e4fac9312c37255f4216ef04) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/53100782385) | [couverture-comparer-flux](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-comparer-flux.json) |
| 27 | Commun | Contrôler les enseignes de guichet, leurs appuis et les masques du lecteur | [7958828](https://github.com/Flombt/tycoon/commit/7958828b0a265fae5e4838dc7f16718fe73e5318) · [avec 28](https://github.com/Flombt/tycoon/actions/runs/53103450972) | [couverture-enseigne-cadrans](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-enseigne-cadrans.json) |
| 28 | Verger | Dégager le nom du Verger au-dessus des guichets sur cinq niveaux | [13344df](https://github.com/Flombt/tycoon/commit/13344df5e238a2762a3b1a8122aaeed64c6eaf02) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/53103450972) | [couverture-faitage-miel](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-faitage-miel.json) |
| 29 | Commun | Comparer les profils et les arrondis avant d’expliquer une faible occupation | [28d6bf7](https://github.com/Flombt/tycoon/commit/28d6bf761888a1227e6dd06edb7c034db0490e6b) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/53104441436) | [couverture-occupation-profils](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-occupation-profils.json) |
| 30 | Commun | Projeter les lignes de vue des vitrages et des modèles depuis la caméra commune | [57848de](https://github.com/Flombt/tycoon/commit/57848de524dbd702c36ca0be8a543d8f75fd3fc0) · [avec 31](https://github.com/Flombt/tycoon/actions/runs/53105519541) | [couverture-visees-office](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-visees-office.json) |
| 31 | Verger | Vérifier trois points par écran de caisse sur les pavillons du Verger | [bd0519a](https://github.com/Flombt/tycoon/commit/bd0519a08950026084fad5e4b4ca5939c453f928) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/53105519541) | [couverture-visees-verger](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-visees-verger.json) |
| 32 | Commun | Relier l’audit partagé aux guides de production cités par le kit | [ceff17f](https://github.com/Flombt/tycoon/commit/ceff17f10580e95e68d8ba496bea65558365d8cf) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/53105736054) | [couverture-guides-partage](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-guides-partage.json) |
| 33 | Commun | Repérer les employés masqués par les cadrans pendant la revue de caisse | [04e75e2](https://github.com/Flombt/tycoon/commit/04e75e264394230ecba930ada415eec323a905b8) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/53107643938) | [couverture-masques-caisse](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-masques-caisse.json) |
| 34 | Commun | Dégager les employés en relevant les cadrans dans l’axe des clients | [e5bc4ca](https://github.com/Flombt/tycoon/commit/e5bc4ca1f71c6515499a075d44e0682740fb7a12) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/53108530358) | [couverture-placement-cadrans](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-placement-cadrans.json) |
| 35 | Commun | Conserver les faibles durées de saturation dans les comparaisons de parking | [e49d778](https://github.com/Flombt/tycoon/commit/e49d778c3c7197d89586c064673784efa44e872a) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/53109550039) | [couverture-precision-occupation](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-precision-occupation.json) |
| 36 | Commun | Préparer les copies de rendus sans textes ni EXIF et vérifier les pixels | [768d307](https://github.com/Flombt/tycoon/commit/768d307babce3eb0ee8fe543a3d718a798337752) · [contrôle](https://github.com/Flombt/tycoon/actions/runs/53111323918) | [couverture-partage-png](../../../IDLE_GAME_FACTORY/validation/equipe/taches/couverture-partage-png.json) |

<a name="parallele"></a>

## Apports parallèles conservés sur la branche

Neuf autres révisions sont présentes entre la première livraison et la dernière correction. Elles appartiennent à d’autres travaux. Elles sont prises en compte lors des reprises sans entrer dans le nombre de lots ni de fiches attribués à cette passe.

- 30/12/2026 · [357fe64](https://github.com/Flombt/tycoon/commit/357fe64e41304f1dd5a36e1847c05a01b8709fee) · Brancher MoviePy pour le montage vidéo
- 30/12/2026 · [0e84230](https://github.com/Flombt/tycoon/commit/0e842303f47411069189778c5b8c0972715b8c55) · Intégrer les outils de production et actualiser le prompt type
- 30/12/2026 · [b7c924d](https://github.com/Flombt/tycoon/commit/b7c924d9a9166b66a1f04f214a97a59a7ca699e0) · Rétablir les repères du prompt de création
- 31/12/2026 · [a47aa0b](https://github.com/Flombt/tycoon/commit/a47aa0b6b461461a2539dd51e4c9b72da35bc5e3) · Corriger à la source les sept défauts du karting et bloquer la livraison sur un défaut visuel
- 31/12/2026 · [d3a3592](https://github.com/Flombt/tycoon/commit/d3a3592c312b622e199ac1ad89a410e2338b27bc) · Exiger une preuve à chaque étape et inscrire les défauts du karting
- 31/12/2026 · [3c4ec11](https://github.com/Flombt/tycoon/commit/3c4ec11ab62e942aee7d669baeb8240d18edaaeb) · Rendre le test du paysage indépendant du verrou Windows
- 01/01/2027 · [f32b5e2](https://github.com/Flombt/tycoon/commit/f32b5e20e2c9b1a8108cd3ea8cf3ef54a5cf5181) · Accélérer la fabrique de tycoons et privilégier la création
- 01/01/2027 · [54a3f45](https://github.com/Flombt/tycoon/commit/54a3f45cad16c0e6bc120af6e4198beccebb6a8e) · Rendre durable le cycle des visiteurs et espacer les navettes
- 01/01/2027 · [483688d](https://github.com/Flombt/tycoon/commit/483688da900157636446259391276a31cea0fddd) · Adopter le mode Qualité artistique de 120 à 150 minutes

## État de reprise

Dernier état technique contrôlé [768d307](https://github.com/Flombt/tycoon/commit/768d307babce3eb0ee8fe543a3d718a798337752). La suite locale s’achève sur **433 tests réussis sans omission**. La revue visuelle Windows est celle de la série 17, produite au changement de placement des cadrans. Les deux révisions suivantes améliorent la précision d’un rapport et retirent les métadonnées descriptives des copies de rendus. Les trois sujets encore à traiter sont consignés dans les [limites du bilan](PROGRES.md) et les constats [152](SUIVI.md#constat-152), [153](SUIVI.md#constat-153) et [161](SUIVI.md#constat-161).

Pour reprendre, créer une nouvelle grille à partir de [cette référence](grille.json), rattacher les nouveaux relevés à leur propre site et rappeler les preuves qui restent pertinentes. Les anciens journaux privés et les sauvegardes ne sont pas nécessaires pour ouvrir ce dossier.
