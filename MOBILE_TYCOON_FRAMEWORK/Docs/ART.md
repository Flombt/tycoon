# Adapter l’habillage

Consulter la [bible visuelle](../../BIBLE_VISUELLE/README.md) par thème et étape avant de concevoir ou de retoucher une vue. Ouvrir les images, retenir un principe adapté au lieu et citer le contrôle sur la capture du jeu. Après chaque livraison, examiner les nouveaux candidats avec le guide de maintenance.

Le témoin utilise des prefabs Unity éditables et des matériaux Built-in. Le jeu reste dans `TycoonSession`. Le profil [Theme.asset](../Assets/Tycoon/DemoArt/Theme.asset) lie le code aux visuels. Crée un autre `VisualTheme`, puis attribue-le au composant `TycoonGame` de la scène.

| Change indépendamment | Emplacement et contrat |
| --- | --- |
| Sol, environnement et décor | Assigne `environmentPrefab` pour remplacer le plateau, ou change ses matériaux. Le décor témoin est une instance de prefab distincte dans la scène. Désactive `drawPaths` si ton environnement dessine lui-même les allées. Laisse libres les points d’entrée, de file et de sortie. |
| Bâtiments et chantiers | `genericBuilding`, `constructionPrefab` et `buildings` indexés par ID. Avant l'achat, rien n'est dessiné ; `constructionPrefab` n'apparaît que pendant les travaux. Un modèle créé à l’origine du bâtiment ouvre sur −Z. `levels` permet un volume par niveau. `selection` règle la zone cliquable en coordonnées locales. |
| Modèles, textures, matériaux | Remplace les renderers du prefab. Partage les matériaux et n’utilise des variantes que pour les différences que le joueur peut lire. |
| Personnages et animation | Prefabs avec `VisitorVisual` à la racine, axe avant +Z et origine au sol. Renseigne les pivots de membres pour la marche témoin, ou un Animator avec `Speed` (0 à 1) et `State` (0 approche, 1 file, 2 service, 3 sortie). |
| Lumière, palette et vue | Couleur du ciel, lumière ambiante, direction du soleil, inclinaison et lacet dans le profil. Le cadrage orthographique part des limites du site. |
| Effets | `serviceEffect` reçoit le système de particules du prefab racine. Il est réutilisé après chaque vente et coupé en mouvements réduits. |
| Interface | Nouveau profil avec UXML et USS dédiés. Conserve les noms des éléments attendus par `TycoonHud` ou adapte sa liaison. Les zones sûres se règlent depuis `Screen.safeArea`. |

### Critères à garder en portrait

- Donne à chaque activité une silhouette et un espace lisibles. Garde le point d’interaction visible au-dessus de la fiche et éloigne les grands éléments de premier plan du trajet des visiteurs.
- Place la lumière de côté pour séparer façade, toit et ombre de contact. Vérifie les couleurs en niveaux de gris et indique aussi l’état par un signe, un volume ou un libellé.
- Préserve les appuis et les échelles. Une marche liée à la distance parcourue évite que la cadence dépende des images par seconde. Contrôle le geste en file, au début du service et à la sortie.
- Change la géométrie des bâtiments, le sol, les silhouettes, la composition et le rythme des mouvements pour donner une identité propre à un nouveau jeu.
- Contrôle une vue portrait compacte et un second ratio avant de retenir un cadrage. Lors d’un achat de capacité, vérifie un stade reconnaissable et la place effectivement utilisée.

Les proportions et les ombres du témoin servent à contrôler la boucle commune. Les modèles, textures et animations détaillées restent propres à la direction artistique du dérivé.
