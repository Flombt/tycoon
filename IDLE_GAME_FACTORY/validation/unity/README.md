# Rejouer un trajet de billetterie dans Unity

Les profils [QA intégration Unity](../../../.claude/agents/qa-integration-unity.md) et [Reproduction de gameplay](../../../.claude/agents/reproduction-jeu.md) interviennent quand un contrôle Blender, un signalement de joueur ou une modification laisse un risque dans le moteur. Ils choisissent un ou deux scénarios à partir du cas concerné et réutilisent les essais encore valables. Le premier confirme l’import et les contacts en jeu. Le second fournit un état d’essai, une séquence rejouable et une trace.

## Lancer le cas de la billetterie

Depuis `IDLE_GAME_FACTORY`, sur un projet de la fabrique dont les FBX et les données `Site.json` et `Vue.json` sont présents.

~~~powershell
python -B validation/unity/lancer.py ../Futurs_jeux/parc-aquatique --sortie ../Diagnostic-billetterie --niveaux 1 5
~~~

Le dossier de sortie doit être neuf. Le script utilise la version de Unity du projet, via la résolution habituelle de la fabrique ou la variable `UNITY_EDITOR`. Le rendu nécessite un périphérique graphique utilisable. Sous Windows, le contrôle se lance en arrière-plan avec Direct3D 11. Unity assemble la scène sur une copie temporaire, puis le test instancie le catalogue et le monde de jeu en Play Mode. Le scénario part d’une file créée en mémoire. La simulation attribue les guichets, actionne les ventes et fait marcher les visiteurs. L’empreinte des fichiers source sélectionnés est vérifiée après le test.

Pour une autre billetterie, passer `--installation` avec l’identifiant d’entrée du jeu. Sans `--niveaux`, le test utilise le premier niveau et le dernier disponibles. La graine par défaut est 137. Le scénario donne une place par visiteur de la file d’essai et désactive les arrivées supplémentaires pendant le trajet. Le code de sortie est 0 si le scénario est complet et sans contact mesuré, 1 si un écart d’import ou un contact est constaté, 2 si l’essai est incomplet.

## Lire les preuves

| Fichier | Contenu |
| --- | --- |
| `resultat.json` | Échelle, pivot, cotes comparées à la fiche, modèles proche et lointain, ventes, sorties, temps, trace et images par niveau |
| `contacts.csv` | Premier point d’intersection trouvé par visiteur et par tick mesuré. Les positions Unity sont en mètres, Y vers le haut |
| `n*-*.png` | Vue Unity du modèle importé et gros plans du premier contact dans chaque phase concernée, avec un repère rose |
| `provenance.json` | Empreintes des entrées et des scripts. Compte des messages de conversion de rotation consignés |
| `Unity.log` et `Console.log` | Informations d’exécution locales utiles pour un échec d’import, de pose ou de rendu |

Le contrôle vérifie les maillages assemblés dans `ParkWorld`, les LOD proche et lointain et la trace de deux exécutions identiques de `ParkSession`. Pour le contact, il prend la pose et la matrice produites par `ParkCrowd`. Il évalue côté CPU les triangles de la tenue avec le même calcul de pose que le shader, puis mesure leurs intersections avec le maillage proche de la billetterie jusqu’à la fin de chaque trajet. Le filtre ignore les premiers 20 cm au-dessus des pieds. Le rapport relève des intersections transversales par tick de simulation, soit 30 mesures par seconde. Une mesure positive indique que les surfaces se traversent. Un trajet terminé prouve que le visiteur a continué dans ce scénario. La profondeur, les inclusions complètes, le contact pile entre deux ticks ou au niveau de la semelle et les autres éléments du décor demandent chacun leur propre contrôle.

Le script est une vérification d’intégration de la scène en cours. Les contrôles séparés de livraison, de performances et de flux sous affluence s’appliquent à leurs risques propres. La fabrique mobilise les profils via `python -B -m usine equipe --mission qa-unity`. Pour un défaut de gameplay plus large, demander `--mission reproduction` et garder le point de départ, la révision, le tick du premier écart et les valeurs observées avant et après correction.

## Exécution de référence dans Lagon Tycoon

Avec Unity 6000.2.13f1, le pivot est à l’origine du terrain aux niveaux 1 et 5. Les modèles proches et lointains basculent correctement. Les écarts d’enveloppe par rapport aux cotes importées sont inférieurs à 5 mm. Les six visiteurs ont acheté leur entrée une seule fois et terminé leurs trajets. Les maillages animés se croisent avec la billetterie sur les six sorties, notamment avec deux montants au niveau 1 et entre les caisses au niveau 5.

Unity a signalé des quaternions non unitaires à la préparation des poses. Leur normalisation en mémoire sur une seconde copie a supprimé ces messages. Les ticks où les surfaces se croisent sont restés identiques. Garder les deux symptômes dans des vérifications séparées lors d’une correction.
