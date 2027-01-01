# Raccords du village : office et arrivée des pistes

Deux corrections locales sur les surfaces, sans changement de parcours, d'économie ou de sauvegarde :

- Le chemin latéral de l’aire A rejoint le détour de l’office par une surface continue. Les deux potelets et le passage piéton conservent leurs positions ; les bordures du sentier de neige s’estompent à proximité du parvis.
- Le ruban de service de la dameuse passe sous le dallage arrondi du front de gare. La calotte de la piste École/Bleue n’est pas modifiée.

Le script est appelé automatiquement après Interface30, dans la nouvelle copie. Il contrôle avant toute écriture les empreintes des fichiers et les seuls changements prévus. La scène existante reçoit le chemin corrigé au chargement ; la génération Unity utilise la même emprise. Le test OfficeWalkwayTests contrôle la largeur utile et le raccord.

```sh
python -B Integrations/Snowlift/RaccordOffice/appliquer.py PROJET --platform Windows --verify-installed
python -B Integrations/Snowlift/RaccordOffice/appliquer.py PROJET --platform Android --verify-installed
```

Validation : compilation Windows et Android, captures du lecteur avant/après sur la partie neuve. Contrôler également le même secteur avec la Bleue ouverte et avec les autres niveaux du parking.

## Reprise niveau 1 : départ et portique

Le quai supérieur des Mélèzes et la piste École utilisaient deux maillages superposés. Le correctif retire uniquement les deux anciens volumes de neige, conserve les chevrons et les équipements, et sculpte la calotte de l’École dans le même maillage que la piste, suivant le nombre de sièges. La Bleue ouverte se fond sous la surface commune au raccord ; sa rive intérieure est atténuée. La rive de l’École n’anticipe plus la Bleue verrouillée à l’arrivée. Les deux chapeaux du portique deviennent des finitions fines en bois, sans déplacer poteaux ou traverse.

La preuve prioritaire est le lecteur Windows sur **une partie neuve, niveau 1, 100 € et parking vide** : trois cadrages du départ/arrivée avec `-snowlift-local-log oui -snowlift-piste-proof oui -snowlift-capture DOSSIER`, puis contrôle au maximum avec la Bleue ouverte. Les deux configurations compilent ; `SchoolJunctionTests` est compilé mais n’a pas été exécuté dans le runner Unity. Aucun APK ni téléphone testé. L’installateur accepte aussi le checkpoint de la correction précédente et refuse un état inconnu.
