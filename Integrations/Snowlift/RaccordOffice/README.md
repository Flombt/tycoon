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
