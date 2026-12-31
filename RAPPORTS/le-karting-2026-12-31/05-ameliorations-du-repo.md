# Améliorations du dépôt

Ce sont des propositions. **Rien n'a été modifié.** Les seuils chiffrés sont **[estimé]** : à essayer sur un jeu avant de les rendre bloquants. Les gains de temps sont aussi des estimations.

## Par priorité

| N° | Problème | Fichier à modifier | Contrôle qui rend la règle obligatoire | Gain attendu |
| --- | --- | --- | --- | --- |
| 1 | Le contrôle du paysage peut être sauté | `SKILL.md`, `usine/chaine.py` | `livraison` refuse sans rapport `commun.json` à jour | **Visuel**, très fort |
| 2 | Parking toujours plein, visites trop longues | `tycoon-parking`, `banc/Epreuves.cs` | Nouvelle épreuve « rotation » | **Gameplay**, très fort |
| 3 | Bus vides quand le parc est au plafond | `ParkSession.Traffic.cs`, `banc/Epreuves.cs` | Épreuve de navette avec un parc au plafond | **Gameplay**, fort |
| 4 | Le jugement visuel n'exige aucune réponse | `niveau-attendu.md`, `usine/preuves.py` | Fichier d'avis obligatoire, lié aux captures | **Visuel**, très fort |
| 5 | Spectateurs en boîtes et office générique | `ParkPanorama.cs`, `atelier/communs.py` | Les objets communs entrent dans la revue 3D | **Visuel**, fort, pour tous les jeux |
| 6 | Parc trop rempli au lancement | `ParkSession.Opening.cs`, `tycoon-accueil` | Fourchette contrôlée dans la revue | **Gameplay**, moyen |
| 7 | Places éparpillées au niveau 1 | `usine/parkings/catalogue.py`, `controle.py` | Contrôle des plans | **Visuel**, moyen |
| 8 | Modèles pauvres acceptés | `modeles.md` | Planche comparative et liste de détails | **Visuel**, fort |
| 9 | Texte mal placé sur Gains ×2 | `Hud.uss`, `ParkReview.cs` | Mesure de centrage | **Visuel**, faible mais visible partout |
| 10 | 36 échecs d'économie | `usine/economie.py`, `usine/chaine.py` | Arrêt après trois refus identiques | **Temps**, 10 à 15 minutes |
| 11 | Consignes contradictoires | `SKILL.md`, `CLAUDE.md`, `decisions.md` | Relecture par `coherence-depot` | **Temps**, moyen |

## Règles prêtes à copier

**1. Paysage**, dans `SKILL.md`, entre la carte et la revue 3D :

> Composer le paysage avant la revue 3D, puis le régler une seconde fois après l'avoir vu en jeu. Lancer `commun.json`. Refuser un vide de plus de 18 m, un motif répété plus de six fois sans variante et un panorama sans trois repères différents. La livraison exige deux captures du panorama : avant et après réglage.

**2. Rotation du parking**, dans `tycoon-parking` :

> Simuler 30 minutes sans achat. Le séjour médian d'une voiture dure de 2 à 4 minutes. Au moins une place est libre 30 % du temps. Le nombre d'activités voulues par un visiteur ne dépasse jamais le nombre d'activités ouvertes plus une.

**3. Bus**, dans `tycoon-parking` :

> Un bus s'arrête seulement s'il dépose ou reprend quelqu'un. Rejouer l'épreuve avec le parc au plafond de visiteurs. Zéro arrêt inutile accepté. Le plafond de visiteurs tient compte des places de parking et des sièges de bus du dernier niveau.

**4. Avis visuel**, dans `niveau-attendu.md` :

> Avant de livrer, ouvrir dix captures à taille réelle : accueil, panorama, ouest, est, parking 1, 5 et 10, office, tribune ou décor principal, vedette. Pour chacune, écrire le défaut le plus gênant et la décision prise. « Rien à signaler » demande une comparaison nommée avec une référence. Un avis plus ancien que la capture est refusé.

**5. Décor commun**, dans `modeles.md` :

> L'office, la tribune et le décor principal sont adaptés au thème comme une attraction. Tout humain visible utilise un personnage articulé et bouge. Aucun humain fait de boîtes.

**6. Ouverture**, dans `tycoon-accueil`, à la place de « parking habité » :

> Au lancement : 2 à 5 visiteurs, 40 à 60 % des places occupées, une activité en marche et une voiture qui arrive. Le joueur doit voir son parc se remplir.

**7. Niveau 1 du parking**, dans `parking.md` :

> Au niveau 1, les places forment un ou deux groupes. Une seule place isolée au plus. Regarder le niveau 1 avant de choisir un plan.

**8. Détail des modèles**, dans `modeles.md` :

> Chaque bâtiment montre, dès le niveau 1, un toit travaillé, une façade avec de la profondeur, trois objets de métier et un élément qui bouge. Comparer au même zoom avec une capture de Via Ferrata, et écrire ce qui manque.

**9. Bouton Gains ×2**, dans `tycoon-interface` :

> Le texte se centre dans la zone à droite de la découpe du ticket. Marge minimale : 4 unités. Écart de centrage maximal : 2 unités, sur les trois formats.

**10. Économie**, dans `tycoon-premiere-minute` :

> Fixer les places avant les modèles, à partir du nombre de visiteurs possible. Après trois refus du même type, arrêter les essais et lire `diagnostics`. Ne jamais balayer des réglages à la main.

**11. Contradictions**, dans `SKILL.md` :

> Le pilote corrige seul les formes pendant une création. L'accord de la personne est requis seulement pour un jeu déjà livré. Un jeu fini se pousse sur sa propre branche, sans les fichiers de compilation de revue. Le premier achat fait exception à la règle « plus cher qu'un visiteur ».

## À supprimer ou raccourcir

| Élément | Proposition |
| --- | --- |
| « Donner envie de poursuivre la visite », copié dans deux skills | Garder celui de `tycoon-premiere-minute`, mettre un lien dans l'autre |
| « Pour chaque nouveau jeu idle ou tycoon… », copié trois fois | Garder celui de `SKILL.md` |
| Skills relais de 50 mots dans `.claude/skills` | Les garder si Claude Code en a besoin, mais générés automatiquement |
| `SKILL.md` de la fabrique, 1 889 mots | Une liste de dix étapes, chacune avec sa preuve attendue. Le reste en lien |
| Sections longues de `tycoon-accueil` et `tycoon-cycles` sur les mesures de la revue | Les déplacer dans la documentation des contrôles |
| Plan d'équipe obligatoire | Un seul regard extérieur obligatoire, sur les images. Les autres au choix |
| `audit.json` créé vide | Le remplir automatiquement depuis `historique.jsonl`, ou le retirer |
| Dossier `captures/espace` | Le renommer `captures/la-belle-etoile` |

## Mes trois changements dans la fabrique

| Fichier | Changement | Pourquoi | À garder pour tous les jeux ? |
| --- | --- | --- | --- |
| `usine/assemblage.py` | Agrandir une activité ne peut plus réduire son débit | Le premier achat faisait perdre 56 pièces en trois minutes | **Oui, après un test.** Les coefficients 0,88 et 0,97 ont été réglés sur ce jeu. Les essayer sur deux autres |
| `usine/assemblage.py` | Vitesse minimale de 3 m/s pour les karts | Une piste longue mettait les karts au pas | **Oui, mais ailleurs.** À mettre dans une table de vitesses par véhicule |
| `usine/economie.py` | Une troisième offre ne devient plus payable en même temps que les deux premières | Le banc refusait les deux offres de départ | **Oui, probablement.** Elle renchérit les autres premiers prix. Ajouter un test |
| `Park/ParkCrowd.cs` | Les karts vides attendent sur la grille | Ils apparaissaient sous le pilote | **Oui, à généraliser.** Limité aux objets dont le nom commence par « kart ». Coût sur téléphone non mesuré |

Aucun de ces changements n'a de contrôle dédié ni de ligne dans `defauts.json`. Ne pas les fusionner dans `main` avant de les avoir ajoutés.

## Si je recommençais demain

1. Regarder les références en grand, surtout la vue de domaine du ski.
2. Faire tourner un parc de volumes simples : rotation du parking, bus, premier achat.
3. Fixer les places et l'économie sur ces volumes.
4. Composer le paysage tout de suite et le voir en jeu, avec des bâtiments provisoires.
5. Modeler l'accueil d'abord : piste, billetterie, office, tribune. Puis la vedette, puis le reste.
6. Montrer les images à un regard extérieur à mi-parcours, pas à la fin.
7. Faire la revue 3D une seule fois, quand toutes les tailles sont fixées.
8. Regarder une vraie partie de cinq minutes en mouvement avant de livrer.

| Poste | Cette fois | Demain **[estimé]** |
| --- | --- | --- |
| Lecture, concept et carte | 7 % | 10 % |
| Économie et circulation | 20 % | 15 % |
| Modèles | 12 % | 25 % |
| Paysage et décor commun | 6 % | 20 % |
| Contrôles 3D | 33 % | 12 % |
| Unity, jeu regardé en mouvement, livraison | 22 % | 18 % |

La colonne « Cette fois » vient des durées de [02-temps-passe.md](02-temps-passe.md), avec les 4 minutes d'économie retirées de la revue 3D.
