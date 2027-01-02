# Snow Life Tycoon · Dossier d’identité

**Statut de la proposition** — Trois pistes à valider en revue artistique. La piste C est recommandée. Les dossiers d’export sont autonomes afin de pouvoir choisir l’une ou l’autre.

- [Les trois propositions](Propositions.png)
- [Recherche et décisions](RECHERCHE.md)
- [Charte Snow Life Tycoon](CHARTE.md)
- [Revue interactive aux sept tailles](Validation/Revue.html)
- [Tailles et masques](Validation/Tailles-et-masques.png) · [Écrans d’accueil simulés](Validation/Ecrans-accueil.png) · [Pictogrammes](Validation/Pictogrammes.png) · [Mesures](Validation/Mesures.txt)
- [Sources](Sources/) · [Exports](Exports/) · [Pictogrammes éditables](Pictogrammes/)

## Les trois pistes

| Piste | Composition | Atout | Arbitrage |
| --- | --- | --- | --- |
| A · Signal | Télésiège frontal. Un câble incliné, un arceau, deux dossiers et une assise terracotta. Traits éditables en SVG. | Le signe le plus sobre. Sa structure reste lisible sur deux couleurs et se décline facilement en signalétique. | La frontalité évoque davantage un panneau d’orientation. À 16 px, les deux dossiers deviennent secondaires. |
| B · Fauteuil | Télésiège ouvert dessiné à partir de maillages et de courbes Blender, en vue orthographique de trois quarts. | Le lien le plus direct avec la station 3D. La pince, la barre claire et les trois places identifient l’installation. | Les trois dossiers, le reflet et le côté de l’assise fusionnent en partie à 16 px. Le rendu peut évoquer un jouet. |
| C · Crête | Télésiège en trois quarts, construit en aplats SVG. Câble et barre neige, deux dossiers glacier, assise orange et tranche sombre sur cobalt. | La diagonale, la suspente et la barre ouverte survivent à la réduction. Le cobalt reprend la famille du bleu des fiches de gestion. | À 16–32 px, surtout en monochrome, le volume compact peut évoquer une cabine. B identifie plus directement le fauteuil ouvert. |

Un premier essai de A dessinait une boucle fermée. L’ouverture et les dossiers séparés rendent l’objet plus proche d’un fauteuil. Sur C, l’assise a été amincie et les dossiers éclaircis. Sur B, le profil de l’arceau et du garde-corps a été redressé. Les calques adaptatifs ont été redimensionnés d’après le rayon occupé par le sujet, câble compris.

## Préparer un export après choix

1. **Google Play** — Importer `Android/Google-Play-512.png` dans la fiche magasin. Contrôler le masque dans la prévisualisation Play Console.
2. **Lanceur Android** — Le dossier `Android/res` contient les cinq densités, le logo historique, le fond opaque et les ressources `foreground` et `monochrome`. Dans une copie d’intégration, raccorder `@mipmap/snowlife_launcher` au manifeste. Les définitions adaptatives sont séparées pour API 26 et API 33. Pour Unity, prévoir d’importer ou de copier les ressources dans le module Android utilisé par le projet avant le test lanceur. Vérifier un masque rond, un carré arrondi et le mode thématique sur un appareil ou un émulateur pris en charge.
3. **iOS, catalogue Xcode** — Les jeux `AppIcon.appiconset` contiennent les variantes universelles équilibrées en 1024 px. Le fichier par défaut est un PNG RGB opaque. Le sujet sombre transparent suit le comportement du fond système du catalogue. Le PNG teinté encode les niveaux de gris.
4. **iOS, Icon Composer** — Les calques de sujet sont prêts à importer en SVG ou en PNG. Régler les fonds avec `fonds.json`, et afficher le sujet approprié dans les modes Default, Dark et Mono. Prévisualiser Default, Dark, Clear Light, Clear Dark, Tinted Light et Tinted Dark dans Icon Composer, puis produire le fichier `.icon` sur macOS. Les calques et le catalogue sont deux voies d’intégration. Les raccorder selon la version de Xcode et le format choisi.

La revue simule les masques et les fonds de téléphone. Les effets système Clear et Tinted, l’import Xcode et le lanceur Android restent à contrôler sur leurs outils et systèmes respectifs. Aucun assemblage natif n’a été effectué sur ce poste Windows.

## Reproduire le dossier

Sources éditables dans Blender 5.3 ou tout éditeur SVG. `dessins.py` est le registre des tracés SVG émis par l’exporteur. Pour pérenniser une retouche SVG, synchroniser le tracé correspondant dans ce registre. La piste B conserve ses volumes, chanfreins, courbes, matériaux, éclairages et caméra éditables.

```powershell
blender --background --factory-startup --python Sources/fauteuil.py -- ./rendu
npm install --prefix ./outils @resvg/resvg-js
python -B Sources/exporter.py --resvg ./outils/node_modules/@resvg/resvg-js --fauteuil ./rendu/fauteuil.png
python -B Sources/verifier.py --resvg ./outils/node_modules/@resvg/resvg-js
```

Le vérificateur utilise Pillow et la police Segoe UI de Windows pour les planches. Les répertoires `rendu` et `outils` conviennent à une copie de travail de production. Les pics de couleur sRGB, les ressources mises en magasin et les aperçus servent des usages distincts. L’audit et les choix de charte restent réutilisables quelle que soit la piste retenue.
