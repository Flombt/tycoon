# Ce que le verger a changé dans l’usine

> **Mise à jour du 1ᵉʳ janvier 2027** · Le [bilan de la deuxième passe](PROGRES.md) porte la couverture de 41 à **52 opérations sur 58**. Consulter le [rapport illustré](https://github.com/Flombt/tycoon/blob/6e59c885309e1c9bc385b173f1bd693f7c44c6a9/docs/experiences/miel-en-vol/RAPPORT.pdf), le [rapport interactif archivé](https://github.com/Flombt/tycoon/blob/6e59c885309e1c9bc385b173f1bd693f7c44c6a9/docs/experiences/miel-en-vol/RAPPORT.html), les [58 nouveaux constats](SUIVI.md#index-constats) et les [révisions associées](JOURNAL-SUITE.md#revisions). La [grille de référence](grille.json) est réutilisable dès le projet suivant.

## Première production · état conservé

Au premier essai de **Montgolfières du Miel**, le joueur voyait une gaufre vendue à 13,87 secondes. Le banc de tarification prévoyait la même vente à 77,23 secondes. À une minute, les deux simulations ne racontaient donc pas la même partie. Le démarrage dépendait du décor Unity. Il passe désormais par la même fonction dans le moteur, le banc et le lecteur. La [première vente de chacun des trois services](AUDIT.md#constat-83) est comparée au pas de simulation près.

Ce cas résume la priorité du chantier. Un contrôle utile doit pouvoir échouer lorsque ce que voit le joueur contredit ce qu’annonce l’outil.

- [Audit détaillé des dix domaines](AUDIT.md) avec les constats numérotés, leur cause, leur impact, le dépannage, la prévention, le public concerné et les fichiers à examiner.
- [Résultats et procédures de vérification](PREUVES.md) avec cinq parcs, les cas d’échec provoqués, la compatibilité des anciens jeux et les limites des mesures.
- [Journal des décisions](JOURNAL.md) avec le diagnostic de départ, les choix manuels, les apports d’autres révisions et le travail qui reste.

## Ce qui reste dans le dépôt

Les **134 constats** recouvrent des décisions, des erreurs et des tâches manuelles trop coûteuses. La revue a vérifié 132 constats. Plusieurs observations ont une seule cause. Le [registre de prévention](../../../IDLE_GAME_FACTORY/defauts.json) reçoit **76 nouvelles fiches** et **6 fiches antérieures enrichies**, en plus des travaux des autres équipes. Les nouvelles fiches se répartissent entre **14 responsabilités** et **13 guides**. Elles renvoient à 46 fichiers sources distincts. Quinze précisent aussi un repère de code. Parmi ces 76 fiches, 53 concernent l’usine et ses contrôles, 19 le paquet Unity, une le kit paysage et trois la recette du verger. Les [134 constats](AUDIT.md#index-constats) renvoient à 84 fichiers du dépôt, témoins et scripts de vérification compris.

Les apports sont séparés dans les fiches de [simulation](../../../IDLE_GAME_FACTORY/validation/equipe/taches/miel-simulation.json), [lecteur Unity](../../../IDLE_GAME_FACTORY/validation/equipe/taches/miel-unity.json), [fabrication](../../../IDLE_GAME_FACTORY/validation/equipe/taches/miel-usine.json), [exemple](../../../IDLE_GAME_FACTORY/validation/equipe/taches/miel-catalogue.json), [prévention](../../../IDLE_GAME_FACTORY/validation/equipe/taches/miel-prevention.json), [contrôles des roues et des groupes](../../../IDLE_GAME_FACTORY/validation/equipe/taches/miel-temoins.json), [lecture des rapports](../../../IDLE_GAME_FACTORY/validation/equipe/taches/miel-lecture.json) et [vérification du ZIP](../../../IDLE_GAME_FACTORY/validation/equipe/taches/miel-archive.json). Chaque fiche donne les contrôles effectués et la liste des fichiers à relire.

Deux questions restent ouvertes dans l’audit. Le [constat 33](AUDIT.md#constat-33) porte sur la reconnaissance de deux produits en petit format. Le [constat 106](AUDIT.md#constat-106) porte sur l’intérêt d’ouvrir des boucles de promenade. Les essais sur téléphone restent à réaliser pour le volet mobile.

## Bilan de la couverture

La grille compte **58 opérations** sélectionnées pendant cette production. Une opération est complète lorsque l’action annoncée est reproductible et vérifiée dans le périmètre indiqué. Une opération est absente lorsqu’aucune procédure du dépôt ne permet de la mener dans ce périmètre. Une partie reste manuelle lorsqu’une décision artistique ou une interprétation est nécessaire. Le relevé initial décrit la situation à la première rencontre du besoin. Le relevé final tient compte du travail réalisé en parallèle sur la branche principale.

| Couverture | Au départ | Après vérification |
| --- | ---: | ---: |
| Complète | 4 | 41 |
| Partielle | 33 | 16 |
| Absente | 21 | 1 |

Les opérations ont des coûts très différents. Ces nombres ne donnent ni un taux de finition du jeu ni une estimation des heures économisées. Les dix domaines restent partiellement couverts dans leur ensemble. La mesure sur un téléphone physique demeure absente.

| Domaine | Opérations complètes avant → après | Ce qui se fait désormais | Ce qui reste à décider ou à vérifier |
| --- | ---: | --- | --- |
| Direction artistique | 0 → 2 sur 4 | Palette commune et sons reproductibles | Accents de couleur, identité des petits produits, composition du décor |
| Carte | 2 → 6 sur 7 | Secteurs, recettes, parvis et distinction entre allées prévues, ouvertes et choisies | Intérêt de chaque quartier et utilité des détours |
| Implantation et circulation | 0 → 4 sur 6 | Rotations, accès, appuis des roues et essais des files en charge | Cas d’occlusion et croisements brefs |
| Modélisation | 0 → 5 sur 6 | Mesures sans rendu, réimport comparé, réparation ciblée des exports, modules et variantes | Géométrie originale et revue esthétique |
| Caméra et lumière | 0 → 1 sur 3 | Captures systématiques aux limites de carte | Cadrage en mouvement et lisibilité des volumes hauts |
| Interface | 0 → 2 sur 4 | Enchaînement des fiches et défilement mesuré sans achat | Lisibilité en main et interactions tactiles |
| Économie | 1 → 5 sur 6 | Choix à budget égal, comparaison sans achat, gratuité réelle et persistance des bonus | Intérêt des arbitrages et choix de durée |
| Animations | 0 → 3 sur 4 | Élévation collective, charge réelle et contrôle des rotations à l’import | Lecture des véhicules simultanés et mouvements hors des familles testées |
| Performances | 1 → 3 sur 4 | Coût des pièces mobiles et détection des mesures manquantes | Fluidité, mémoire et chauffe sur appareil |
| Validation et export | 0 → 10 sur 14 | Scellement, reprise, contrôle des sources, rapport et revue hors écran | Anciens moteurs, relecture des notes et distribution mobile |

## Cinq changements à examiner en premier

1. **Une simulation comparable au lecteur.** [Ouverture commune](../../../MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Core/ParkSpec.cs), [sept profils](../../../IDLE_GAME_FACTORY/banc/Banc.cs) et [comparaison des ventes](../../../IDLE_GAME_FACTORY/usine/preuves.py). L’écart d’un seul pas invalide la comparaison.
2. **Des tests qui cherchent la fin de l’action.** [Épreuves de groupe](../../../IDLE_GAME_FACTORY/banc/Epreuves.cs). Un billet vendu ne prouve pas le retour au car. Une place libre ne prouve pas que le dernier voyageur a fini son trajet. Les épreuves vérifient les identifiants, les transitions et la reprise.
3. **Des modèles moins coûteux à reprendre.** [Export par groupe](../../../IDLE_GAME_FACTORY/usine/modeles.py), [mesures 3D](../../../IDLE_GAME_FACTORY/validation/qa3d/README.md) et [comparaison après réimport](../../../IDLE_GAME_FACTORY/validation/qa3d/comparer_imports.py). Une substitution à taille et date constantes a déclenché la réexportation du seul groupe affecté.
4. **Une validation qui refuse les faux succès.** Les tests retirent une seule mesure, introduisent un modèle de substitution ou recopient une capture. La présence d’un fichier n’établit plus à elle seule que la séquence a bien eu lieu.
5. **Un retour d’expérience exploitable.** [Audit réutilisable](../../../IDLE_GAME_FACTORY/usine/audit.py), [registre des défauts](../../../IDLE_GAME_FACTORY/defauts.json) et [procédure de prévention](../../../IDLE_GAME_FACTORY/.agents/skills/tycoon-capitalisation/SKILL.md). Chaque nouvelle fiche nomme le fichier concerné et un responsable. La présence d’un mot dans le fichier ne garantit pas la pertinence du correctif. Un lecteur indépendant garde ce rôle.

## Où le travail a coûté le plus de temps

Dans la dernière copie de travail, la première revue Windows a consommé **529 secondes** avant de s’arrêter à cause de trois pertes de premier plan. Les six passages suivants, avec rendu hors écran, ont duré de **191,4 à 195,3 secondes** chacun et se sont terminés. La dernière modification concernait les preuves de groupe. Sur les neuf étapes de fabrication, seules la revue et la livraison ont dû être rejouées. Le [journal](JOURNAL.md) précise les limites de cette comparaison.

## Deux preuves visuelles

Les captures viennent du lecteur de revue. Les deux vues du niveau 1 utilisent le même plan de stationnement. La première version ajoutait une dalle sur les plantations du modèle. La version corrigée laisse le parvis du modèle visible et conserve le mobilier extérieur.

| Avant, niveau 1 | Après, niveau 1 | Niveau 2, contrôle voisin |
| --- | --- | --- |
| ![La dalle recouvre le terrain planté](preuves/sol-avant.png) | ![L’herbe est visible au pied des arbres](preuves/sol-apres.png) | ![Les accès restent alignés après agrandissement](preuves/sol-niveau-2.png) |

Les deux captures suivantes isolent le déplacement de la liste des réglages. Le terrain à l’arrière-plan ne bouge pas. Le contrôle automatique mesure aussi l’aller-retour, les soldes et les événements d’achat. Les deux essais sont sur un profil temporaire.

| Avant le cran de molette | Après le cran de molette |
| --- | --- |
| ![Le nom du parc est visible](preuves/fiche-avant.png) | ![La ligne des offres entre dans la vue](preuves/fiche-apres.png) |

## Reproduire sur un autre projet

Depuis `IDLE_GAME_FACTORY`, sur un emplacement neuf et après vérification du poste, les commandes suivantes recréent un témoin de travail. La commande `exemple` ne remplace pas un projet existant.

```powershell
python -B -m usine poste
python -B -m usine exemple miel-en-vol --id essai-verger
python -B -m usine produire essai-verger --jusque epreuves
python -B -m usine audit essai-verger
```

La commande d’audit initialise une grille à remplir. Les conclusions d’un autre jeu ne sont jamais reprises comme preuves. Après saisie dans `Fabrique/audit.json`, la commande `python -B -m usine audit essai-verger --partage` prépare un document à relire sans recopier le journal privé.

Les seuls éléments créatifs nécessaires au témoin sont le [concept](../../../IDLE_GAME_FACTORY/exemples/miel-en-vol.json), les [modèles originaux](../../../IDLE_GAME_FACTORY/exemples/modeles/abeilles.py) et la [composition du paysage](../../../IDLE_GAME_FACTORY/exemples/paysages/miel-en-vol.json), en plus des ressources partagées. Les contrôles 3D et la revue restent à faire sur chaque nouvelle production. Les sauvegardes, les projets Unity générés et les lecteurs Windows restent hors du dépôt.
