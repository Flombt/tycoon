# Écran de chargement à partir des graphismes du jeu

Appliquer cette recette à chaque nouveau tycoon après l’assemblage de sa scène, puis la reprendre au changement d’illustration ou de présentation au lancement. Le titre et la palette suivent le jeu. Le visuel vient du lecteur Unity ou de sa caméra de rendu sur une copie de la scène. Les modèles, la lumière, les matières et la topographie restent ceux du jeu. Adopter le même procédé pour une scène plus avancée ou pour un bâtiment d’un autre palier.

## Prompt de cadrage réutilisable

> Compose un écran de chargement vertical 9:16 pour **[titre exact]** à partir d’une capture du jeu dans Unity. Garde **[angle de la caméra]**, **[lieu reconnaissable]** et **[installation au niveau ou au palier choisi]**. Fais lire le lieu au premier regard et l’installation au second. Garde la scène nette au centre, réserve du ciel ou un décor calme au titre et pose « Chargement… » sur une zone sombre dégagée. Utilise la palette du jeu et deux fondus doux. Retire le HUD et les textes de debug. Vérifie le titre, le lieu et l’état de chargement en petit portrait. Indique la scène, le cadrage et la version capturés.

Ce prompt guide la capture et la composition. Réaliser les images avec le projet lui-même et ajouter la typographie, les fondus et les repères en composition déterministe.

## Fabriquer

1. **Préparer la scène.** Sur une copie de test, fixer le quartier, la caméra, le zoom, l’éclairage et l’état réel de l’installation. Vérifier séparément le niveau numérique et son palier visuel si le modèle change seulement à certains seuils.
2. **Capturer.** Dans Unity, sortir une image de la caméra de jeu sans HUD, menu, curseur ni textes de recette. Écrire la capture sur disque et conserver le nom de la scène, l’état de progression, la résolution et le cadrage dans la fiche du jeu. Consulter cette image à taille réelle avant de la composer. Pour reprendre exactement une image approuvée avec un seul objet modifié, produire les deux vues au même cadrage et fondre exclusivement la zone de cet objet, ombre comprise.
3. **Composer.** Partir d’un PNG portrait 9:16, avec un recadrage proportionnel. Le titre se lit sur un fondu clair, la scène occupe le centre, et « Chargement… » s’appuie sur un fondu sombre. Centrer le titre et l’état dans la zone qui survit au recadrage. Une barre de progression liée à la scène peut être réservée à l’intégration Unity quand cette progression est réellement mesurée. Pour une image fixe, un trait uni constitue un repère décoratif.
4. **Intégrer.** Configurer le fond de démarrage portrait de Unity sur l’illustration exportée, avec une couleur de fond qui prolonge sa palette. Organiser une variante ou un ajustement du cadrage pour un format qui couperait le titre ou la zone de chargement. L’icône du lanceur reste un fichier et un réglage distincts.
5. **Regarder le démarrage.** Faire un démarrage à froid au 486 × 864 et un essai à une taille voisine (360 × 640 ou 390 × 844), sur le lecteur livré. Vérifier premier affichage, contraste du texte, marges du titre et du chargement, transition vers la carte, puis refaire le même contrôle sur la plateforme mobile si un essai sur appareil est prévu. Conserver une image du lecteur et distinguer l’aperçu de composition d’un lancement mesuré.

### Composeur de référence

Le composeur utilise Python et Pillow. Fournir une police utilisable pour le projet, dont une variante forte pour le titre si besoin. Ses couleurs par défaut reprennent la palette de Ski Tycoon et peuvent être adaptées avec `--haut`, `--bas`, `--encre` et `--accent`. `--cadre X1 Y1 X2 Y2` permet de viser une zone de la capture avant l’ajustement proportionnel.

```powershell
python -B IDLE_GAME_FACTORY/validation/premiere-partie/composer_chargement.py capture.png chargement.png --titre "NOM DU JEU" --police texte.ttf --police-titre titre.ttf
```

Le résultat mesure 540 × 960 pixels. Pour l’écran suivant, reprendre le cadrage, les couleurs et les polices depuis les sources de ce jeu. Un fichier approuvé peut également être repris directement, avec son graphisme exact.

### Exemple Snowlift

La vue approuvée emploie la station des Mélèzes et le troisième modèle visuel du télésiège, activé au niveau 50. Une vue Unity au même angle a fourni le nouveau télésiège, tandis que le reste de la maquette a gardé le décor et les repères initialement approuvés. [Intégration Guide V7](../../../Integrations/Snowlift/GuideV7/README.md)
