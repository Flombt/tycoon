# Snowlift Valley — Guide V6 : chantiers et liberté du joueur

Lot Windows à intégrer dans une copie de la [référence Guide V5](../GuideV5/README.md), commit `7c5074347913528984fb99601b52c4170d2a2842`. Rapprocher les fichiers `Sources/` (chemins relatifs à Assets/Snowlift) de la version cible avant remplacement, préserver les travaux parallèles. `Tests/` contient les recettes dédiées à compiler séparément. `sources.json` fixe les empreintes des fichiers livrés (UTF-8 sans BOM, LF). Scènes, ressources d'origine, sauvegardes, DLL et distributions Windows restent locales. La compilation Windows réutilise le lecteur et la scène V5, en remplaçant seulement sa bibliothèque managée.

## Changements

- Action principale unique centrée à 65 % dans les dialogues de Léa ; aucun bouton Passer. Les fiches ne contiennent plus de bandeau vert, halo ou espace réservé au guide. Le premier achat volontaire admissible valide le jalon : aucun prix imposé, aucune sélection forcée du slalom ni achat automatique. Marche et suivi volontaire V5 conservés ; fin naturelle ou expiration.
- Office : 14 pictogrammes distincts, dont moniteurs ; catégories par paliers, conditions réelles, prix exacts même verrouillés, actions différenciées et jauge financière sur projets accessibles. En Essai, le vrai tarif reste affiché mais aucun débit n'est appliqué. Identités, conditions, tarifs d'amélioration et format de sauvegarde conservés.

| Projet | Prix de construction (pièces) |
| --- | ---: |
| Poste des pisteurs | 500 |
| Tapis roulant | 800 |
| Piste bleue | 1 500 |
| Corde | 2 200 |
| Téléski des Épicéas | 3 000 |
| Restaurant | 4 000 |
| Moniteurs de ski | 6 000 |
| Luge | 10 000 |
| Piste rouge | 25 000 |
| Snowpark | 55 000 |
| Les Sorbiers | 100 000 |
| Piste noire | 250 000 |
| Tire-fesse | 450 000 |
| Les Bains | 800 000 |

## Preuves

- Compilation managée : PASS. 29 GuideFlow + 15 GuideSim + 44 BlueSeparate = 88 PASS : autre amélioration valable, devis moteur/catalogue, 14 pictogrammes, solde exact, refus, migration et reprise des chantiers. Neuf tests EditMode adaptés aux nouveaux prix ; suite Unity complète non exécutée.
- GuideWalkReview : PASS en 486 × 864 (tick 2730, 94 s, deux descentes) et en 360 × 640 (tick 2458, 85 s, une descente). Boutons centrés à 65 %, absence du bandeau sur forfaits/piste/office, 36 liaisons et inverses, navigation et choix libres, achat explicite de 12 pièces une seule fois, fin persistée. Captures des recettes isolées cachées noires : uniquement leurs mesures moteur sont utilisées.
- Lecteur Windows visible 486 × 864 : BlueVisualReview PASS deux fois, les 14 tarifs, achat indépendant poste/Bleue/téléski en Essai (0 débit), géométries visibles 5/74 renderers. Les captures non noires montrent accueil, premiers projets, moniteurs, grand domaine et chantier. À 360 × 640, captures visibles de l'accueil, des forfaits et de la piste ; aucun texte vert ni espace réservé ni bouton Passer. La première recette visible a subi des entrées souris externes enregistrées (achat additionnel de 20 pièces) ; la recette isolée suivante a réussi. Relecture indépendante.
- Échantillon de carrière sans bonus : 148 pièces/minute sur dix minutes (1 480 gagnées en plus de 100 de départ, Bleue accessible). Échantillon de station maximale : 24 912,7 pièces/minute sur 90 s, équivalents de financement à ce débit de 10,0 / 18,1 / 32,1 minutes pour Noire / Tire-fesse / Bains. Pas une durée de carrière intégrale ; l'équilibrage intermédiaire reste à observer.

Android, 390 × 844, grand texte, campagne de carrière intégrale et reconstruction de scène Unity non vérifiés. Ne pas transposer les prix du ski aux autres thèmes. Appliquer la [recette commune](../../../IDLE_GAME_FACTORY/validation/premiere-partie/GUIDE-INTERACTIF.md) pour les futurs jeux.

