---
name: tycoon-outils-externes
description: Utiliser les intégrations Tycoon pour créer un personnage articulé, finir une pièce Blender ou un matériau, ou organiser le cycle d’une nouvelle attraction.
---

# Choisir une intégration selon le brief

Ouvre le [guide des intégrations](../../../../Integrations/README.md) et active les outils correspondant au travail du jeu. Cette étape fait partie de la production dès le premier prompt.

| Travail à réaliser | Action | Contrôle avant livraison |
| --- | --- | --- |
| Personnage dont le jeu montre une prise, un siège ou un appui particulier | Crée une source neuve avec la commande `personnage` de l’atelier MPFB2. Stylise les volumes et habille le personnage selon le thème. | Observe le contact des mains ou des pieds dans le geste demandé. Reprends les unités et le pivot à l’import et vérifie le budget de la foule. |
| Nacelle, structure ou équipement difficile à éditer | Ouvre la copie de travail dans le profil Blender de l’atelier et active ND. Garde des repères communs entre la pièce, les sièges et la simulation. | Vérifie la silhouette à la caméra, le pivot de la pièce et le trajet d’entrée et de sortie aux niveaux concernés. |
| Texture ou palette insuffisamment lisible | Utilise Ucupaint sur la copie Blender et prépare les cartes à transférer au matériau Unity. | Regarde la matière de loin et au zoom à l’éclairage du jeu. |
| Attraction avec un cycle d’embarquement, de trajet et de sortie | Branche le module Stateless si son cycle convient. Donne-lui la phase sauvegardée et les événements de la simulation. | Joue un départ, un refus et un débarquement. La vue suit les mêmes états que la simulation. |
| Bande-annonce ou assemblage de rushes demandé | Applique [tycoon-montage](../tycoon-montage/SKILL.md) et livre le plan de coupe avec son MP4. | Ouvre le MP4 et vérifie l’ordre des plans. |

Si un outil manque, utilise la recette du guide et les versions indiquées. Pour le jeu livré, garde le modèle source éditable, les scripts utiles et les résultats des contrôles réellement faits.
