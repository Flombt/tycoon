# Botanical Garden Tycoon · Belle-Rive

Le jardin se parcourt à pied. La roseraie transforme une boucle de petits massifs en deux galeries de treilles réunies par une rotonde. Dans le Clos des semis, l'atelier démarre ses démonstrations en groupe. Au Jardin des géants, la passerelle monte autour du figuier. Le **Convoi de ruches** donne aux apiculteurs une raison de traverser le parc.

[Reconstruction](REPRODUIRE.md) · [Concept et tarifs de conception](sources/Fabrique/concept.json) · [Modèles](sources/Fabrique/modeles) · [Propositions séparées](propositions/README.md)

| [Première partie](preuves/debut.jpg) | [La rotonde](preuves/rotonde.jpg) | [Le figuier](preuves/dome.jpg) |
|---|---|---|
| ![Premier écran](preuves/debut.jpg) | ![Galeries](preuves/rotonde.jpg) | ![Dôme](preuves/dome.jpg) |

## Comparaison à Snowlift Valley 1.3.0

Base commune `fdbacaab8fdbccb3f485084d4f1f2ced41218232`. Les preuves de ski viennent de la [campagne archivée](../../../IDLE_GAME_FACTORY/validation/snowlift/README.md). Elles n'ont pas été remesurées sur le poste du jardin.

| Axe | Résultat et comparaison | Limite |
|---|---|---|
| Direction artistique | À la place des contrastes neige et pistes de l'[accueil ski][ski], les fleurs corail ponctuent les verts. Ferronnerie émeraude, laiton et crème relient [entrée](preuves/accueil-5.jpg) et [canopée](preuves/canopee-5.jpg). | Les massifs du niveau 5 masquent une partie des jalons. Détail et lisibilité varient avec le zoom. |
| Modélisation | Comme les [bains 1][b1] et [5][b5], l'évolution change la silhouette. Voir la roseraie [1](preuves/roseraie-1.jpg) et [5](preuves/roseraie-5.jpg), l'atelier [1](preuves/atelier-1.jpg) et [5](preuves/atelier-5.jpg), le [premier figuier](preuves/canopee-1.jpg). Neuf séries, 45 niveaux, 13 346 volumes fermés. | 106 121 triangles proches et 40 900 lointains au N5 cumulé, hors décor, véhicules et foule. Niveau lointain lu sur fiches. Aucun budget ski comparable fourni. |
| Carte et accès | La [carte ski][carte] distribue des départs de remontées. Ici trois quartiers piétons sur 89,6 × 115,1 m. 500 variantes, détour maximal 1,41. Parking des platanes de 4 à 32 places en dix niveaux. [Épreuves](preuves/epreuves.json) avec 23 sorties de voitures, marge minimale de 3 cm. | 15,5 % de chemins cachés selon le planificateur. Les [200 passagers du ski][bus] constituent un autre scénario. Aucune commande de car dans le jardin. |
| UX et première minute | Même hiérarchie que la [fiche ski][fiche]. Sur profil neuf, la commande Caissiers de la Porte Magnolia débite 16 pièces, de 99 à 83, et augmente le débit affiché de 8,7 à 9,2 entrées/min. [Avant](preuves/achat.jpg) et [après](preuves/effet.jpg). | La scène isolée simplifie le temps de promenade et son interface. |
| Performances | [Lecteur de revue hors écran](preuves/revue.json), 80 visiteurs, sept lots de foule, 213,8 Mio réservés. Au 95e centile, 0,65 ms en vue proche et 0,77 ms en vue large sur deux séquences de 4 s. | Les 44 contrôles d'endurance Windows 1.3.0 documentés pour le ski ne donnent pas une mesure de fluidité appariée. Ces temps hors écran ne prouvent aucun débit d'affichage en fenêtre ou sur mobile. |
| Code | Le [banc ciblé](sources/TestCycle/TestCycle.cs) contrôle la réservation et la vente, risque également couvert par les suivis individuels du ski. [Floraison](sources/Source/Floraison.cs) transforme la progression du visiteur en battements d'ailes sur un maillage commun. | Ce banc couvre deux cycles. Il ne reproduit pas les 625 résultats archivés en 1.3.0. |
| Réutilisation et automatisation | Le paquet fournit circulation, interface, sauvegarde et économie. Par rapport aux relevés du ski, les [contrôles proposés](propositions/README.md) interviennent dès le concept et le premier lecteur. | Les règles de palette dépendent des catalogues actuels et la détection magenta exige un avis humain. |

[ski]: ../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/snowlift-130/accueil.png
[b1]: ../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/snowlift-130/bains-1.png
[b5]: ../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/snowlift-130/bains-5.png
[carte]: ../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/snowlift-130/carte.png
[fiche]: ../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/captures/snowlift-130/fiche.png
[bus]: ../../../IDLE_GAME_FACTORY/validation/snowlift/passagers-130.tsv

## Deux risques suivis dès le départ

1. **Vendre une seule visite, même si le jardin s'agrandit en chemin.** [Trace à 30 Hz](preuves/trace.json). Achat sur visite engagée, débit de 25 pièces, solde de 103 à 78. Reprise en mémoire au pas 2 729, comparaison sur 499 états. Une vente au tarif initial de 7. Le visiteur suivant profite de quatre places au lieu de trois, espacement de 4,5 s au lieu de 6, tarif de 9, durée de 20,2 s. Débit théorique de 8,6 à 11,4 par minute. À l'atelier, deux visiteurs sur dix attendent 60 pas, dix sur dix partent immédiatement. La reprise du groupe partiel conserve le délai. [Avant correction](preuves/avant-chantier.json), une fin de travaux neuf pas après la dernière installation déclenchait le départ anticipé au pas 2 630, y compris après reprise au pas 2 621. Le garde-fou du [moteur embarqué](sources/controle_lecteur.py) maintient désormais le départ au pas 2 681, même après reprise au pas 2 651, à mi-attente. Le plein garde son départ immédiat. [Proposition et risque de généralisation](propositions/cycles.md). Voir aussi [registre du kit](../../../IDLE_GAME_FACTORY/defauts.json) et le contrôle des cycles.
2. **Conserver le passage sous les arches et sur les rampes.** Aux accès contrôlés par le kit s'ajoute un [balayage dédié](sources/sentier.py) des promenades tous les 5 cm, rayon 22 cm à six hauteurs. Marge libre supplémentaire minimale de 8,97 cm. [Canopée](preuves/marche-canopee.json), écart maximal au sol de 24,5 mm pour 25 admis. [Roseraie](preuves/marche-roseraie.json), le champ d'écart au sol initialisé à zéro n'est pas mesuré. Les sondes ne modélisent pas les mouvements individuels des épaules.

## Mise au point

- Le premier outil de transport ne décrit pas la visite libre. Une [scène Unity séparée](sources/Minute/Roseraie.cs) a comparé sur une minute le circuit de 18 s, l'extension et le guide. [Ventes simulées](preuves/proof.json) de 10, 13 et 11. Le choix de l'extension améliore à la fois la capacité et la cadence. Le jeu complet comptabilise la vente en fin de visite.
- La première scène produisait des images magenta malgré des ventes correctes. Matériau Standard sérialisé avant construction du lecteur. Sur l'accueil, 4 662 échantillons magenta sur 6 144 avant, zéro après. Le précontrôle relève du travail de première minute et de la revue d'interface. [Registre et témoins](propositions/defauts.json).
- Couleur de sol incomplète et formes de décor employées comme clés de massifs. Le précontrôle du reproducteur refuse les deux entrées avant génération. Pour le parking, la décision figée conserve la justification initiale de 64 × 36 m. Le concept réserve désormais 38 m de profondeur pour les ornements atteignant 36,56 m.
- Le passage de la porte Magnolia frôlait le montant aux niveaux 3 et 4. Le montant s'aligne maintenant sur le guichet. Au niveau 5, l'ancienne sortie 1 coupait le massif. Le recul des plantes dégage le trajet. Marge de −22 cm puis +6,95 cm. Les débords du kiosque à glaces et de la clairière atteignaient respectivement 2,98 et 9,5 cm. Après réduction des volumes périphériques, aucun dépassement. [Rapport condensé](preuves/controle-3d.json) sur copies, 627 trajets et 2 175 segments. 115 200 configurations orientées, marge minimale entre enveloppes voisines de 16,07 cm. Le parking et les véhicules sont contrôlés séparément.
- Neuf admissions Blender après 315 vues et cinq zooms. Les 34 remarques mineures comprennent cinq recouvrements de bordure de roseraie de même matériau (deux paires, 79,34 cm² par niveau) et 29 observations visuelles. Les plus sensibles concernent les appuis et marques des toits, la lisibilité des sanitaires, les porte-à-faux du cornet et du pot, le feuillage de l'atelier et l'arceau du dôme. La clairière N2 affiche « Parasols jumeaux » par adaptation du libellé à l'export. Le concept conserve le libellé d'étude. Un seul objet statique par niveau limite la recherche des contacts internes. Les décisions et CSV complets restent dans les dossiers signés de Qualite3D.
- [Économie simulée](preuves/equilibre.json) avec 99 pièces initiales, premier achat à 2 s, 13 achats en trois minutes, quartiers à 8,6 puis 50,5 min. Parcours actif de 149 min, distrait de 158 min. L'attente maximale de 169 s et les 176 refus dans les épreuves de charge restent à surveiller. Le gain hors ligne est limité à 20 % pendant deux heures. Aucun paiement requis.

## Production et coût

Lots séparés pour implantation, modèles, test de cycle et animation. Deux lecteurs indépendants ont inspecté les vues Blender. Les commandes de production, la conclusion et Git restent centralisés. Le pilote de fabrication copie le script d'animation, tient compte de sa signature et de la boucle Sound, et garde les identifiants générés dans le jeu. Le cache de test distinct évite de partager le banc de compilation avec les autres expériences.

Un premier essai hors écran a raté le bouton Parc après la fermeture du répertoire. La [copie locale du banc](sources/controle_lecteur.py) attend désormais 450 ms pour le recalcul de l'interface. L'entrée ne présentait parfois aucun service en deux minutes simulées sur parc complet. L'observation s'étend à dix minutes, avec suivi des positions de foule et suspension de l'horloge pendant le cliché de service. Ces changements de mesure sont réservés au lecteur de revue. La correction des départs s'applique aussi à la version jouable. Les deux bancs .NET ont aussi été exécutés dans des répertoires imbriqués. Le projet de test inclut explicitement sa source afin d'exclure les attributs de compilation produits par le second banc. Les traces du moteur et de la copie embarquée concordent.

En mouvement, le [test d'import Unity](preuves/guichets.json) a trouvé 22 instants de contact entre les tenues et la porte Magnolia aux niveaux 1 et 5. Le point de service a reculé de 24 cm et le virage s'effectue à mi-distance entre les guichets. La correction est appliquée à l'assemblage du site avant tarification, ce qui décale la première visite de la roseraie d'un pas. Les cinq niveaux donnent 15 ventes et 15 sorties sans intersection sur 3 977 mesures. La normalisation des rotations arrondies dans Vue.json élimine 18 450 avertissements. Le contrôle utilise la graine 137 et ignore les 20 premiers centimètres au-dessus du sol. [Méthode](propositions/poses.md).

### Rejeu de la livraison

[Accueil du lecteur final](preuves/debut.jpg) → [fiche](preuves/roses.jpg) → [achat](preuves/travaux.jpg) → [reprise en travaux](preuves/attente.jpg) → [niveau 2](preuves/apres.jpg) → [relance](preuves/reprise.jpg) → [confirmation](preuves/confirmation.jpg).

Profil Windows jetable, 486 × 864, son coupé sur ce seul lecteur. Le premier lancement de contrôle avait une fenêtre couverte et a été fermé sans geste. Un nouvel essai protégé par contrôle de fenêtre a enregistré les mesures suivantes. Première fermeture en travaux après perte de premier plan. La fiche reste à 100 % pendant la sortie des derniers visiteurs. Aucune seconde dépense. Les captures n'exposent aucun fichier de sauvegarde.

| Étape | Pas de simulation | Pièces | Recettes cumulées | Roseraie |
|---|---:|---:|---:|---|
| Achat | — | 99 puis 74 | 0 | travaux |
| Fermeture pendant les travaux | 2 939 | 82 | 8 | niveau 1, fin demandée |
| Après reprise et fin des travaux | 3 530 | 97 | 23 | niveau 2, une vente |
| Relance suivante | 3 666 | 101 | 27 | niveau 2, une vente |

La revue en fenêtre a perdu le premier plan pendant les essais simultanés. Un panneau de retour est resté ouvert et quinze contrôles ont échoué sur une première version. La suite intégrale et la [première minute](preuves/minute.json) ont été rejouées en mode graphique hors écran sur la version corrigée. Trente contrôles consignés, 54 fiches, dix niveaux de parking, dépense, refus de vidéo et erreurs d'écriture simulées. Les [temps d'étape et empreintes](preuves/fabrication.json) excluent les essais précédents et la revue Blender. Sous Windows, RTX 5070 Ti Laptop, Direct3D 11. Le mode maximum prend 1 686 ms dont 1 140 ms d'attentes programmées. Les temps d'image de la version masquée sont écartés. Le relevé global a démarré à 12 h 19 et la livraison jouable a été produite à 13 h 18, heure du poste. La vérification du lecteur et la publication suivent.

### Limites visuelles

[Parking](preuves/parking.jpg), [virage](preuves/route.jpg), [panorama](preuves/panorama.jpg), [galerie](preuves/galerie.jpg), [dôme](preuves/dome.jpg), [convoi](preuves/ruches.jpg), [boutique](preuves/boutique.jpg), [retour](preuves/retour.jpg) et [réglages](preuves/options.jpg). Les embranchements latéraux se terminent en impasse et la lisière laisse une bande verte en haut au zoom maximal. Le guide « Touche » recouvre une partie du toit. Six vues rapprochées de la [rotonde](preuves/rotonde.jpg) n'ont révélé aucun scintillement évident, mais la végétation masque les deux jonctions par endroits. Le seul encart latéral est la prime du convoi. Les prix de la boutique sont grisés, la vidéo de test est signalée comme démo.

Les [cadrans](preuves/exploration.json) du lecteur final de revue sont compatibles avec 43/86 au [guichet](preuves/caisse.jpg) et 361/691 à [l'atelier](preuves/groupe.jpg). La proposition séparée conserve les valeurs de la version intermédiaire avant correction des guichets. La disparition exacte des cadrans et le trajet d'une même voiture pendant une extension n'ont pas été filmés. [Molette en fenêtre](preuves/molette.jpg). Sur la carte à (245, 230), +120 change le cadrage et −120 le rétablit. Dans Parc à (220, 715), −120 puis +120 font défiler puis remonter les fiches sans déplacer la vue ni dépenser les 107 pièces.

### Coût et consolidation

Le plan avant Blender et les sondes avant la revue visuelle évitent de découvrir certains défauts après l'import. Un refus anticipé sur une sortie bloquée pourrait économiser 35 vues par série rejetée. C'est une hypothèse de coût. Aucun tarif, décompte de tokens ni essai chronométré à charge identique ne permet de chiffrer une économie. Les contrôles de palette et de matériau se prêtent à l'automatisation. Les ajours, le mouvement et le contraste entre silhouettes demandent encore une observation. Aucune modification du framework, des plugins ou des skills partagés.
