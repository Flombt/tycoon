# Compléter la validation des passages par les poses du jeu

Le [cas de référence de la billetterie](../../../../IDLE_GAME_FACTORY/validation/unity/README.md) fournit déjà le test et les limites de mesure. Le lancer systématiquement après import sur les cinq niveaux si des visiteurs traversent un alignement de caisses. La marge des sondes Blender ne tient pas compte du pas du personnage, de sa tenue ou de sa rotation. Sur le jardin, 22 instants de contact malgré des trajets statiques libres. Reculer la zone de service, ménager un segment transversal avant le virage puis centrer le passage. Tester tous les postes et conserver les cas d'arrivée, de sortie, les ventes et les changements de niveau. Les dimensions et le recul de 24 cm sont propres à ce jeu.

## Arrondi des rotations

Pour le skill de fabrication et les profils `animation-visiteurs` et `qa-integration-unity`. Avec les rotations de repos de la fiche de personnages arrondies à quatre décimales, Unity signale des conversions de quaternions invalides. Ces erreurs peuvent contaminer à la fois la préparation de la foule et la comparaison de la tenue avec le guichet.

Proposition pour la sérialisation des poses. Par groupe de quatre composantes, calculer la norme euclidienne, vérifier sa proximité de 1 et diviser chaque composante par cette norme avant l'enregistrement. Préserver le signe commun et la précision de sortie. Rejeter une norme nulle, non finie ou très éloignée de 1. Ne jamais corriger silencieusement une rotation inconnue.

**Test sur copie.** Comparer les journaux d'un même projet Windows sur les cinq niveaux, avec la même graine de 137, pour les rotations arrondies puis normalisées. La comparaison locale passe de 18 450 avertissements à zéro, avec quinze ventes et quinze sorties à chaque fois. Rejouer aussi un cas avec une rotation invalide. Les décomptes dépendent du nombre de poses et du nombre de niveaux examinés. L'absence de message ne vérifie ni la pose artistique ni les contacts entre deux pas de simulation.
