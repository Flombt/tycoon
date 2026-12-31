---
name: tycoon-piste
description: Vérifier une piste à voie unique lors d'une accélération achetée pendant une course. Proposition à intégrer aux contrôles de cycles.
---

# Départs échelonnés

À appliquer dès qu’une attraction conserve plusieurs véhicules en mouvement sur un même chemin. Confier le contrôle des départs à qa-cycles et les gabarits à qa-collisions. Vérifier la nature du trajet, les limites du châssis et les vitesses avant de choisir une distance.

1. Partir de la fiche du modèle et du Site réellement généré. Mesurer l’enveloppe du véhicule, pilote compris. Définir une garde locale.
2. Préparer deux places occupables sur une voie. Faire partir le premier véhicule puis changer la cadence juste après son départ. Comparer les temps d’entrée, les abscisses et la distance spatiale sur les segments simultanés. Refaire le test à vitesse constante, pour chaque niveau et chaque couple de crans accessibles.
3. Vérifier deux ventes, leur ordre et la reprise à mi-course. Comparer un achat réel dans la fiche avec le banc sur le même moteur.
4. Si deux véhicules partagent une trajectoire ouverte de longueur L à vitesse uniforme, plafonner la vitesse du suivant jusqu’à la sortie du premier. Pour une garde g le temps minimal du suivant vaut temps restant du précédent × L / (L − g). Exiger 0 < g < L. Refaire les mesures spatiales car une distance curviligne suffisante peut couper un virage.

Pour un circuit fermé, un croisement, des vitesses évolutives ou des trajectoires différentes, étudier la réservation par tronçon et le volume balayé. Ne jamais déduire d’une seule mesure centre à centre l’absence de contact sur ces autres tracés. Garder les contrôles de circulation des marcheurs et les tests complets du kit.

Voir le [registre](README.md) et le [témoin C#](../contre_la_montre/Chrono.cs).
