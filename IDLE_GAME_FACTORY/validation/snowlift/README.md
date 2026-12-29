# Quelles vérifications peut-on réutiliser ?

[Guide visuel de Snowlift](../../.agents/skills/idle-game-factory/references/snowlift.md) · [Plan des essais ciblés](../../.agents/skills/idle-game-factory/references/essais.md) · [Boutique et reprises](../commerce/README.md)

## Périmètre des planches

Les 10 vues de la galerie historique, les 17 images du dossier de validation 1.2.0 et les 18 images du dossier de validation 1.3.0 ont un équivalent dans le dépôt. Parmi les 17 premières preuves de validation, 15 sont intégrées aux fiches en JPEG et deux complètent le guide en PNG. Les captures des parcs, les exemples de mouvement et les états de confirmation complètent ces trois séries. Les brouillons, les captures intermédiaires de production et les références externes privées ne sont pas redistribués.

## Lire les résultats sans relancer le jeu

L’[inventaire Unity](cas-unity.tsv) rassemble les **649 noms de scénarios distincts** retrouvés dans les deux rapports Windows. Ouvrir le fichier sur GitHub ou en colonnes séparées par une tabulation. Filtrer « Domaine » puis chercher la mécanique touchée. Un scénario peut concerner plusieurs systèmes. Le classement retient son domaine principal.

| Source des résultats | Logique | En jeu | Endurance | Total documenté |
| --- | ---: | ---: | ---: | ---: |
| Snowlift Valley 1.2.0 | 477 | 85 | 68 | 630 |
| Snowlift Valley 1.3.0, plusieurs compilations | 493 | 88 | 44 | 625 |

Les deux séries ont 606 noms en commun. Les 19 nouveaux contrôles portent sur le commerce. Les 24 cas restants de `RestaurantEnduranceTests` ont un résultat en 1.2.0 et **aucun résultat 1.3.0** dans la campagne retenue. Aucune réussite n’a été déduite d’un autre test. Les colonnes indiquent la série réussie, « Absent » pour une entrée inexistante dans le premier relevé et « Non vérifié » pour une entrée sans preuve dans le second. Le détail des scripts de test du jeu de ski reste dans le projet d’origine.

## Ce qui a été comparé aux sources

Les [empreintes de référence](versions.json) portent sur les scripts C# sous `Assets` dans les deux copies livrées. Le calcul trie les chemins relatifs, conserve la casse et normalise les fins de ligne et la marque d’encodage UTF-8. Il ne contient aucun code privé.

| Comparaison 1.2.0 → 1.3.0 | Résultat |
| --- | ---: |
| Scripts au départ / à l’arrivée | 335 / 345 |
| Scripts inchangés, restant dans le projet de base | 319 |
| Scripts ajoutés ou modifiés par le correctif | 19 |
| Scripts intégrés à partir des modules du dépôt | 7 |
| Scripts retirés | 0 |

Le correctif inclut aussi un fichier de configuration Unity. Il a été réappliqué aux 20 entrées de référence et le contenu obtenu a été comparé aux fichiers livrés. Les sept scripts complémentaires, la feuille de style, le shader et les données de l’hélistation ont également été comparés. Ces vérifications couvrent les changements C# entre ces deux versions. Les scènes, musiques, maillages et archives de travail du jeu d’origine ne sont pas un projet complet téléchargeable ici. Les noms de tests servent d’index pour écrire des contrôles équivalents dans un autre jeu.

## Choisir une preuve selon le risque

| Si le changement touche… | Premier contrôle | Référence |
| --- | --- | --- |
| Dépose et stationnement | Remplir le quai, observer le dernier arrivant et une voiture qui sort. | [Arrivées et flux](../../.agents/skills/idle-game-factory/references/parking.md) |
| Files, sièges et accès | Réserver la dernière place, interrompre puis reprendre une visite. Vérifier les accessoires au point le plus étroit. | [Déplacements](../../.agents/skills/idle-game-factory/references/deplacements.md) |
| Carte ou capacité | Acheter une extension en présence de visiteurs. Retrouver les mêmes personnes dans des emplacements valides. | [Terrain](../../.agents/skills/idle-game-factory/references/terrain.md) |
| Économie ou saison | Payer avec le solde exactement suffisant puis rejouer le même appel. Mesurer ce qui reste après réouverture. | [Cas du commerce](../commerce/corrections/README.md) |
| Profil ou stockage | Refuser une écriture sur une partie jetable. Vérifier le solde, le profil et l’achat avant toute nouvelle écriture. | [Reprise des paiements](../commerce/verification.md) |
| Interface, geste ou son | Ouvrir le panneau le plus dense à 360 × 640, texte agrandi. Faire glisser depuis le bouton d’achat et vérifier que le solde ne change pas. | [Guide visuel](../../.agents/skills/idle-game-factory/references/snowlift.md) |
| Visite thématique | Contrôler objet, gain annoncé, annulation et retour à la carte. Ouvrir ensuite un thème différent. | [Parc aquatique](parc-aquatique.md) et [fête foraine](fete-lampions.md), 29 contrôles par parc |

## Le cas du car

Le [journal des 200 passagers](passagers-130.tsv) associe au même identifiant le forfait, la location éventuelle et le retour. Les secondes sont relatives au début du contrôle. Une case de location vide indique un visiteur qui n’en a pas eu besoin. La [chronologie de la caméra](suivi-130.tsv) contient 21 suivis successifs. Le tick reste celui de la simulation.

Sur cette exécution de la 1.3.0 en station maximale, les 200 forfaits, les 100 locations et les 200 retours ont tous été comptés une seule fois par bénéficiaire. Les huit premiers départs ont reçu 25, 25, 25, 25, 24, 26, 25 et 25 visiteurs. Ne pas imposer cette répartition à un autre parc. Elle dépend des services ouverts, de l’équipement et des places. La [série complémentaire de 1.2.0](simulations-120.tsv) distingue les cars successifs, les profils d’affluence et les travaux.

## Contrôle rapide d’une copie distribuée

Depuis la racine du dépôt, avec Python 3.10 ou plus récent, lancer la commande suivante. Aucun jeu, accès réseau ou compte Unity n’est nécessaire.

```powershell
python -B IDLE_GAME_FACTORY/usine/references.py
```

Le contrôle lit les liens locaux en respectant la casse, les en-têtes simples des skills, les 67 fiches d’origine, les [empreintes des captures et des tableaux](empreintes.json), les identifiants du car et les libellés indésirables connus du parc. Il compare le contenu du manifeste à la liste des fichiers du correctif. Un échec indique le fichier à examiner et renvoie le code 1.

Si le projet original 1.3.0 est disponible, ajouter `--station "CHEMIN_DU_PROJET_1.3.0"` pour comparer l’empreinte des 345 scripts, les fichiers du correctif et les modules intégrés à cette copie, en lecture seule. La version de départ 1.2.0 est requise uniquement pour reconstruire cette mise à jour. Elle n’est pas nécessaire pour créer un autre parc.

Pour vérifier le contrôleur lui-même après une modification du kit, exécuter `python -B IDLE_GAME_FACTORY/validation/snowlift/test_references.py` dans une copie distribuée. Les essais modifient seulement une copie temporaire des références. Ils vérifient notamment qu’un texte refusé, une capture endommagée, un skill mal formé et un passager compté deux fois sont bien détectés.

Avant une nouvelle compilation de revue, la fabrique vérifie aussi les libellés de la copie du paquet installée dans le jeu, même lorsque ce paquet est figé. Ce contrôle repère les formulations connues dans les chaînes C# du parc. Il ne voit pas tout texte construit à l’exécution ou traduit par une ressource externe.

Le contrôle documentaire ne rejoue pas les campagnes, ne vérifie pas les liens Internet et ne juge pas la beauté d’une image. Pour modifier un jeu, effectuer le contrôle ciblé correspondant. Pour conserver une base identique chez plusieurs personnes, conserver le même identifiant de commit et son archive. Dans un projet en cours, comparer les différences et sauvegarder le travail avant une mise à jour.
