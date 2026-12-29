# Équilibrage du portefeuille 1.3.0

**Recommandation : garder tous les prix.** Deux règles autour des prix méritent une correction : le taux de change qui s'emballe, et le supplément en attente qui peut être écrasé.

Montants en pièces, pour une station à 80 pièces par minute (+800 pour l'échange de 10 minutes, comme sur les captures). « Min. par joyau » compte en minutes de recettes normales. Tout se recalcule avec `python equilibre.py`.

## Pourquoi garder les prix

- **Le ×3 et l'échange valent la même chose.** À la fin de chaque tranche de 12 minutes, de 36 à 120 minutes d'absence, le ×3 rapporte 0,48 minute par joyau de plus que la vidéo. L'échange de 60 minutes rapporte aussi 0,48.
- **Aucun choix ne pénalise le joueur.** Sur 30 jours avec cadeau, le joueur gratuit gagne 549 120 pièces avec des ×3, ou 548 160 avec vidéo et échange, mais il garde alors 25 joyaux de plus. L'écart est de 0,17 %.
- **Le cadeau quotidien fait vivre le ×3.** Avec lui, le joueur gratuit utilise trois ×3 en 30 jours, le premier au jour 8. Sans lui, jamais : les 10 joyaux de bienvenue restent sous le prix minimal de 15.
- **Les joyaux ne cassent pas la progression.** Le cadeau ajoute 1,06 % de pièces au joueur gratuit sur 30 jours et 0,79 % au joueur actif. Le lot de 300 ajoute 2,10 % au joueur gratuit, 1,57 % au joueur actif.

## Base et supplément

La base est versée dès le retour, quel que soit le bouton choisi. Le ×2 ajoute une fois la base, le ×3 l'ajoute deux fois. Pour 60 minutes d'absence : 960 déjà reçues, puis +960 avec la vidéo ou +1 920 avec 25 joyaux.

## Choix qui en domine un autre

| Cas | Constat | Avis |
|---|---|---|
| Vidéo ×2 contre ×1 | Toujours meilleure, sans dépenser de joyau | Voulu |
| ×3 sans vidéo disponible, contre échange | Toujours meilleur : 0,72 à 0,96 contre 0,48 au mieux | Acceptable, un seul ×3 par retour |
| Vidéo + échange de 60 min, contre ×3 | Jamais moins bon à long terme, égal aux multiples de 12 min | Acceptable, il faut réunir 125 joyaux |
| Échanges de 70 + 25, contre quatre fois 25 | 40 minutes dans les deux cas, 5 joyaux économisés | Sans gravité |
| 480 min d'absence contre 120 min | Même base, même supplément, même prix | Normal, plafond de 2 heures |

## Seuils et arrondis

- À 29 min 59 s, aucun bonus. À 30 min, +480 en vidéo ou +960 pour 15 joyaux. Ce saut évite une fenêtre à chaque courte pause : à garder.
- Le prix monte de 5 joyaux juste après chaque tranche de 12 minutes. Le pire cas est 36 min 01 s : 20 joyaux, 25 % de rendement en moins qu'une seconde avant. L'écart reste sous 5 joyaux : à garder pour la lisibilité.
- La base est tronquée de moins d'un centime. Le ×2, le ×3 et les échanges sont exacts. Contrôle fait sur 4 115 durées et 6 taux.

## Deux corrections conseillées

**1. Lisser le taux des échanges.** `StandardMinute` suit les deux dernières minutes de recettes. Or le car offert contre une vidéo amène 50 visiteurs d'un coup. Avec 50 forfaits à 20 pièces dans ces deux minutes, l'échange de 60 minutes passe de 4 800 à 34 800 pièces, soit ×7,25. C'est un maximum théorique, mais l'effet existe : la capture `Retour` (5 760 pièces) correspond à 240 pièces par minute, contre 80 dans la boutique. Correctif : garder une référence, la rapprocher d'un cinquième du taux toutes les deux minutes, puis coter au plus petit des deux. Le même cas donne alors 10 800 pièces. Le plancher actuel reste.

**2. Protéger le supplément en attente.** `RememberReturn` remplace toujours l'ancien supplément. Si l'application se ferme sur la fenêtre après 2 heures d'absence, puis se rouvre 30 minutes plus tard, l'offre ×2 passe de +1 920 à +480. La base, elle, est bien conservée. Correctif : dans `RememberReturn`, ajouter `if (credit <= baseCash) return;` avant l'incrément du ticket.

## Joueurs simulés

Aucun n'achète de joyaux, sauf dans le tableau des lots.

| Joueur | Sessions |
|---|---|
| Gratuit | 4 par jour, 36 minutes au total, absences toutes supérieures à 2 heures |
| Occasionnel | une session de 6 minutes, un jour sur deux |
| Actif | 7 par jour, 84 minutes au total, absences de 29, 30, 60, 90, 120 et 480 minutes, puis la nuit |

## Limites

- Le rendement hors ligne (20 %) et son plafond (2 heures) ne sont pas dans les fichiers fournis. Ils viennent de la version 1.2.0 et du kit, et collent aux captures. L'égalité à 0,48 en dépend : à 10 % elle tombe à 0,24, à 50 % elle monte à 1,20. Si la 1.3.0 change ce rendement, relancer avec `--rendement`.
- La fenêtre de deux minutes vient aussi de la 1.2.0.
- La recette par minute est constante. Les primes de l'hélicoptère, les cars et les améliorations ne sont pas simulés, donc les totaux ne prédisent pas une vraie partie.
- Ces calculs ne disent rien du nombre de joueurs qui achèteront.

## Tableaux produits par le script

### Gains au retour

| Absence | Base déjà créditée | Supplément ×2 | Supplément ×3 | Prix ×3 | Min. par joyau, sans vidéo | Min. par joyau, au-delà du ×2 |
|---|---:|---:|---:|---:|---:|---:|
| 29 min | 464 | aucun | aucun | aucun |  |  |
| 30 min | 480 | +480 | +960 | 15 | 0,80 | 0,40 |
| 60 min | 960 | +960 | +1 920 | 25 | 0,96 | 0,48 |
| 90 min | 1 440 | +1 440 | +2 880 | 40 | 0,90 | 0,45 |
| 120 min | 1 920 | +1 920 | +3 840 | 50 | 0,96 | 0,48 |
| 480 min | 1 920 | +1 920 | +3 840 | 50 | 0,96 | 0,48 |

### Effet des seuils

| Absence | Base | Prix ×3 | Min. par joyau, au-delà du ×2 |
|---|---:|---:|---:|
| 29 min 59 s | 479,73 | aucun |  |
| 30 min 00 s | 480 | 15 | 0,400 |
| 36 min 00 s | 576 | 15 | 0,480 |
| 36 min 01 s | 576,26 | 20 | 0,360 |
| 48 min 00 s | 768 | 20 | 0,480 |
| 48 min 01 s | 768,26 | 25 | 0,384 |
| 60 min 00 s | 960 | 25 | 0,480 |
| 60 min 01 s | 960,26 | 30 | 0,400 |
| 90 min 00 s | 1 440 | 40 | 0,450 |
| 108 min 00 s | 1 728 | 45 | 0,480 |
| 108 min 01 s | 1 728,26 | 50 | 0,432 |
| 120 min 00 s | 1 920 | 50 | 0,480 |
| 480 min 00 s | 1 920 | 50 | 0,480 |

### Valeur des échanges

| Échange | Joyaux | Pièces | Min. par joyau | Écart avec le premier |
|---|---:|---:|---:|---:|
| 10 min | 25 | 800 | 0,400 | 0,0 % |
| 30 min | 70 | 2 400 | 0,429 | 7,1 % |
| 60 min | 125 | 4 800 | 0,480 | 20,0 % |

### Lots de joyaux

| Lot | Prix | Centimes par joyau | Minutes échangeables | Joyaux restants |
|---|---:|---:|---:|---:|
| 25 | 0,49 € | 1,960 | 10 | 0 |
| 100 | 1,89 € | 1,890 | 40 | 5 |
| 300 | 5,29 € | 1,763 | 140 | 0 |

### Fréquence du ×3 (×3 utilisés / retours d'au moins 30 minutes)

| Joueur | Cadeau | Choix | 1 j | 7 j | 30 j | Jour du premier ×3 |
|---|---:|---:|---:|---:|---:|---:|
| Gratuit | oui | ×3 dès que possible | 0 / 3 | 0 / 27 | 3 / 119 | 8 |
| Gratuit | oui | ×3 longue absence | 0 / 3 | 0 / 27 | 3 / 119 | 8 |
| Gratuit | non | ×3 dès que possible | 0 / 3 | 0 / 27 | 0 / 119 | jamais |
| Occasionnel | oui | ×3 dès que possible | 0 / 0 | 0 / 3 | 1 / 14 | 17 |
| Occasionnel | oui | ×3 longue absence | 0 / 0 | 0 / 3 | 1 / 14 | 17 |
| Occasionnel | non | ×3 dès que possible | 0 / 0 | 0 / 3 | 0 / 14 | jamais |
| Actif | oui | ×3 dès que possible | 1 / 5 | 3 / 41 | 10 / 179 | 1 |
| Actif | oui | ×3 longue absence | 0 / 5 | 0 / 41 | 3 / 179 | 8 |
| Actif | non | ×3 dès que possible | 0 / 5 | 0 / 41 | 0 / 179 | jamais |

### Recettes de fond, identiques pour tous les choix

| Joueur | Jours | Gagné en jeu | Base déjà créditée | Supplément si vidéo à chaque retour | Joyaux reçus avec cadeau | Joyaux reçus sans cadeau |
|---|---:|---:|---:|---:|---:|---:|
| Gratuit | 1 | 2 880 | 5 760 | 5 760 | 15 | 10 |
| Gratuit | 7 | 20 160 | 51 840 | 51 840 | 45 | 10 |
| Gratuit | 30 | 86 400 | 228 480 | 228 480 | 160 | 10 |
| Occasionnel | 1 | 480 | 0 | 0 | 15 | 10 |
| Occasionnel | 7 | 1 920 | 5 760 | 5 760 | 30 | 10 |
| Occasionnel | 30 | 7 200 | 26 880 | 26 880 | 85 | 10 |
| Actif | 1 | 6 720 | 7 184 | 6 720 | 15 | 10 |
| Actif | 7 | 47 040 | 61 808 | 58 560 | 45 | 10 |
| Actif | 30 | 201 600 | 271 200 | 257 280 | 160 | 10 |

### Pièces gagnées selon le choix du joueur

| Joueur | Cadeau | Choix | Total 1 j | Total 7 j | Total 30 j | dont suppl. ×3, 30 j | dont échanges, 30 j | Joyaux restants |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Gratuit | oui | Vidéo ×2 | 14 400 | 123 840 | 543 360 | 0 | 0 | 160 |
| Gratuit | oui | ×3 dès que possible | 14 400 | 123 840 | 549 120 | 11 520 | 0 | 10 |
| Gratuit | oui | ×3 longue absence | 14 400 | 123 840 | 549 120 | 11 520 | 0 | 10 |
| Gratuit | oui | ×3 sans vidéo | 8 640 | 72 000 | 326 400 | 11 520 | 0 | 10 |
| Gratuit | oui | Vidéo + échange | 14 400 | 123 840 | 548 160 | 0 | 4 800 | 35 |
| Gratuit | non | Vidéo ×2 | 14 400 | 123 840 | 543 360 | 0 | 0 | 10 |
| Gratuit | non | ×3 sans vidéo | 8 640 | 72 000 | 314 880 | 0 | 0 | 10 |
| Occasionnel | oui | Vidéo ×2 | 480 | 13 440 | 60 960 | 0 | 0 | 85 |
| Occasionnel | oui | ×3 dès que possible | 480 | 13 440 | 62 880 | 3 840 | 0 | 35 |
| Occasionnel | oui | ×3 longue absence | 480 | 13 440 | 62 880 | 3 840 | 0 | 35 |
| Occasionnel | oui | ×3 sans vidéo | 480 | 7 680 | 37 920 | 3 840 | 0 | 35 |
| Occasionnel | oui | Vidéo + échange | 480 | 13 440 | 60 960 | 0 | 0 | 85 |
| Occasionnel | non | Vidéo ×2 | 480 | 13 440 | 60 960 | 0 | 0 | 10 |
| Occasionnel | non | ×3 sans vidéo | 480 | 7 680 | 34 080 | 0 | 0 | 10 |
| Actif | oui | Vidéo ×2 | 20 624 | 167 408 | 730 080 | 0 | 0 | 160 |
| Actif | oui | ×3 dès que possible | 21 104 | 168 848 | 734 880 | 9 600 | 0 | 10 |
| Actif | oui | ×3 longue absence | 20 624 | 167 408 | 735 840 | 11 520 | 0 | 10 |
| Actif | oui | ×3 sans vidéo | 14 864 | 111 728 | 482 400 | 9 600 | 0 | 10 |
| Actif | oui | Vidéo + échange | 20 624 | 167 408 | 734 880 | 0 | 4 800 | 35 |
| Actif | non | Vidéo ×2 | 20 624 | 167 408 | 730 080 | 0 | 0 | 10 |
| Actif | non | ×3 sans vidéo | 13 904 | 108 848 | 472 800 | 0 | 0 | 10 |

### Effet d'un lot acheté le premier jour, sur 30 jours (choix : ×3 longue absence)

| Joueur | Lot | ×3 en plus | Pièces en plus | Part du total | Joyaux restants |
|---|---:|---:|---:|---:|---:|
| Gratuit | 25 | 0 | +0 | +0,00 % | 35 |
| Gratuit | 100 | 2 | +3 840 | +0,70 % | 10 |
| Gratuit | 300 | 6 | +11 520 | +2,10 % | 10 |
| Occasionnel | 25 | 1 | +1 920 | +3,05 % | 10 |
| Occasionnel | 100 | 2 | +3 840 | +6,11 % | 35 |
| Occasionnel | 300 | 6 | +11 520 | +18,32 % | 35 |
| Actif | 25 | 0 | +0 | +0,00 % | 35 |
| Actif | 100 | 2 | +3 840 | +0,52 % | 10 |
| Actif | 300 | 6 | +11 520 | +1,57 % | 10 |

### Pointe de recettes avant l'échange de 60 minutes

| Forfaits en plus sur 2 min | Taux par minute | Échange actuel | Rapport | Échange avec taux lissé | Base pour 2 h d'absence |
|---|---:|---:|---:|---:|---:|
| 0 | 80 | 4 800 | ×1,00 | 4 800 | 1 920 |
| 10 | 180 | 10 800 | ×2,25 | 6 000 | 4 320 |
| 16 | 240 | 14 400 | ×3,00 | 6 720 | 5 760 |
| 24 | 320 | 19 200 | ×4,00 | 7 680 | 7 680 |
| 50 | 580 | 34 800 | ×7,25 | 10 800 | 13 920 |

### Supplément remplacé par une seconde absence

| Suite | ×2 en attente | ×2 après remplacement | Perdu en ×2 | Perdu en ×3 |
|---|---:|---:|---:|---:|
| 120 min puis 30 min | +1 920 | +480 | 1 440 | 2 880 |
| 120 min puis 60 min | +1 920 | +960 | 960 | 1 920 |
| 480 min puis 30 min | +1 920 | +480 | 1 440 | 2 880 |
| 60 min puis 30 min | +960 | +480 | 480 | 960 |
