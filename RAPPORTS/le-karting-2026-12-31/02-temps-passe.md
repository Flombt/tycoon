# Temps passé

Sources : `historique.jsonl` pour les étapes automatiques, transcription de la session pour le reste. Sauf mention contraire, les chiffres sont **[mesuré]**.

## Temps réel par phase

Total : **112 minutes**, de 00:09 à 02:01. Les phases se suivent, on peut donc additionner la première colonne.

| Phase | Temps réel | Commandes en cours | Réflexion, écriture et attente | Cause principale du temps |
| --- | --- | --- | --- | --- |
| Lecture du dépôt | 6 min | 3 | 3 | Beaucoup de fiches affichées d'un coup |
| Concept, carte, vues cibles | 2 min | 1 | 1 | Étape bien guidée |
| Modèles propres au karting | 14 min | 5 | 9 | Écriture des pistes en Python |
| Premières mesures 3D | 9 min | 7 | 2 | Contacts entre karts, supports du pont |
| **Économie** | **18 min** | 16 | 2 | Réglages essayés en boucle |
| Paysage, décors communs, karts garés | 6 min | 3 | 3 | Mené pendant que les rendus tournaient |
| **Revue 3D et corrections** | **32 min** | 16 | 16 | Revues périmées, puis refaites |
| Unity, partie de contrôle, casque | 20 min | 5 | 15 | Attente de la partie de contrôle, faite deux fois |
| Livraison et derniers essais | 5 min | 3 | 2 | Contrôle complet de la fabrique : 102 s |
| **Total** | **112 min** | **59** | **53** | |

- L'économie a aussi pris environ 4 minutes pendant la phase de revue 3D. Son vrai total est d'environ **22 minutes**.
- La colonne « réflexion, écriture et attente » ne se découpe pas mieux. Des rendus tournaient souvent en arrière-plan. La part exacte de réflexion : **[je ne sais pas]**.

## Étapes automatiques

Certaines étapes tournent en parallèle. La somme des durées n'est donc pas un temps réel. Temps réellement couvert par ces étapes : **36 minutes**.

| Étape | Passages | Échecs | Durée cumulée | Cause principale |
| --- | --- | --- | --- | --- |
| concept | 44 | 0 | 6 s | — |
| carte | 43 | 0 | 248 s | Recalculée à chaque réglage |
| modeles | 48 | 0 | 651 s | Relancée à chaque réglage |
| sons | 42 | 0 | 246 s | Recalculés à chaque réglage |
| **economie** | **46** | **36** | **855 s** | Seuils contradictoires, voir plus bas |
| epreuves | 7 | 0 | 115 s | — |
| compilation | 2 | 0 | 80 s | — |
| revue | 2 | 1 | 427 s | Texte trop large sur un bouton |
| livraison | 1 | 0 | 16 s | — |

La revue 3D n'est pas dans ce journal. Elle a laissé **65 versions de dossiers pour 13 bâtiments**, dossiers interrompus compris.

## Les 36 échecs de l'économie

Ton chiffre est exact : **46 passages, 36 « à corriger », 10 réussis**.

| Motif du refus | Échecs |
| --- | --- |
| Une attraction trop vide en fin de partie | 13 |
| Premier achat après 20 s | 10 |
| Les deux à la fois | 11 |
| Les deux offres de départ indisponibles | 2 |

**Pourquoi autant d'échecs**

1. Les deux seuils tirent en sens contraire. Moins de visiteurs accélère le premier achat pour certains profils, mais vide les grandes attractions. **[estimé]**
2. Le premier achat ne prend que quelques valeurs. Il passait souvent de moins de 20 s à 21 ou 24 s d'un coup. Un refus à une seconde près a coûté de nombreux essais.
3. J'ai essayé des réglages en boucle, au lieu de comprendre d'abord la règle. C'est ma faute, pas celle du dépôt.
4. Le premier agrandissement faisait perdre 56 pièces en trois minutes. C'était un vrai défaut, et ces essais-là étaient utiles.
5. Le podium, les simulateurs et le pit-stop avaient trop de places dès le concept.

**Comment l'éviter**

| Action | Effet attendu |
| --- | --- |
| Calculer la capacité utile avant les modèles : places × fréquentation minimale, comparée aux visiteurs possibles | Évite les 24 refus où une attraction était trop vide |
| Donner au banc une recherche automatique sur `avance` et `cadence` | Remplace environ 20 essais à la main **[estimé]** |
| Ne pas recalculer la carte et les sons quand seuls les prix ou les arrivées changent | Environ 11 s gagnées par essai |
| Après trois échecs du même type, arrêter et lire le diagnostic | Coupe les boucles |

## Ce temps a-t-il été pris sur le visuel ?

**Oui, en partie.** La durée totale n'était pas limitée. J'aurais pu continuer.

- Composer le paysage a pris **moins de 2 minutes**, entre 00:59:19 et 01:00:57. L'économie en a pris environ 22.
- `Paysage.json` date de 01:00. Je l'ai vu en jeu à 01:41 et je n'y ai plus touché.
- Entre-temps, j'ai refait deux fois le casque géant. J'ai corrigé un détail visible et laissé le décor entier.
- La vraie cause est l'attention, pas les minutes. L'économie affiche un refus. Un paysage vide n'en affiche aucun.
