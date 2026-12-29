# Équipe

Les rôles décrivent des responsabilités. Un seul agent peut les tenir tous, c'est le cas normal. Ils complètent [l'équipe du framework](../../../../../MOBILE_TYCOON_FRAMEWORK/.agents/skills/mobile-tycoon/references/equipe.md).

| Rôle | Fichiers qu'il est seul à modifier | Rend |
| --- | --- | --- |
| Coordinateur | `Fabrique/etat.json` par les commandes de l'usine, skill, `defauts.json` | décisions, livraison |
| Concepteur | `Fabrique/concept.json` | concept accepté |
| Modeleur | `Fabrique/modeles/*.py`, un fichier par agent | modèle accepté et planche |
| Simulation et économie | `Core/`, `banc/`, `usine/economie.py` | épreuves à zéro défaut |
| Interface et son | `Park/`, `usine/audio.py` | revue à zéro défaut |
| Regard extérieur | aucun | défauts vus sur les captures, avant toute explication |

- Un fichier n'a qu'un propriétaire à la fois. Le coordinateur donne la liste au départ.
- `production.verrou` empêche deux productions du même jeu en même temps. Une seule instance d'Unity par projet.
- Donner à un agent son rôle, ses fichiers, la commande de contrôle et le résultat attendu, rien d'autre.
- Le regard extérieur ne voit que les captures. Il est utile une fois, avant la livraison.
