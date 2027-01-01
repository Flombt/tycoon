---
name: tycoon-evenements
description: Concevoir et intégrer par défaut un événement de décor cohérent avec le thème de chaque tycoon ou idle. Utiliser pour un véhicule, une animation, une arrivée spéciale, une offre latérale, une zone de livraison, un élément Blender ou un nouveau thème.
---

# Événements du décor

Avant de choisir un objet, décrire dans le dossier de fabrication qui arrive, pourquoi la visite rapporte quelque chose, où le joueur la remarque et comment elle repart. L'événement doit rester compréhensible sans texte explicatif à l'écran.

| Univers | Exemple | Ancrage |
| --- | --- | --- |
| Station de ski | Hélicoptère d'une liaison alpine | Hélistation au bord du parking, rotor dégagé |
| Escalade | Véhicule d'un club avec cordes et matériel | Zone de déchargement du club |
| Parc aquatique | Chariot de bouées d'un groupe de nageurs | Desserte du bassin |
| Fête foraine | Roulotte de la parade | Allée de spectacle |
| Ferme pédagogique | Marchand de la récolte | Quai de la coopérative |

1. Choisir deux idées compatibles avec l'activité, comparer leur lisibilité depuis la caméra de départ et leur emprise, puis réaliser la meilleure. Le choix reste propre au jeu. Un hélicoptère de ski ne devient jamais la valeur par défaut. Ne pas transformer une urgence ou un secours en récompense payante.
2. Documenter `evenement` dans le [concept](../idle-game-factory/references/concept.md). Le [catalogue](../../../atelier/escales.py) fournit les exemples. Si le thème est nouveau, créer une silhouette et une raison interne, choisir ou créer un pictogramme adapté, puis enregistrer le constructeur dans `communs.ESCALES` depuis `Fabrique/modeles`. Un thème sans proposition utile doit être complété avant export. Pour un élément fixe, aérien ou nautique, adapter explicitement l'ancrage et le mouvement au lieu.
3. Garder les sources Blender éditables. Tester la taille réelle, la palette, les niveaux de détail et le contact avec le sol. Dégager l'approche, les arbres, les ombres, les piétons et les véhicules réguliers. Séparer la voie du car et le stationnement de l'événement. Prévoir une entrée et un départ physiques, un arrêt lisible et un mode de mouvement réduit. Vérifier l’axe réel du nez du modèle importé (ne pas supposer +Z). Après récompense, refus ou expiration, monter/dégager l’objet puis tourner sur place avant de reprendre la translation ; le produit scalaire entre le nez projeté et le déplacement horizontal doit dépasser 0,94. Si le sens change en mouvement, suspendre la translation jusqu’à l’alignement. Conserver le trajet sûr, les délais de récompense et la variante à mouvements réduits.
4. Dès la première zone, l'objet à l'arrêt et sa petite icône ouvrent la même offre. Le contexte reste dans le décor. Afficher uniquement le nom, le gain et les actions. Survoler les scènes de jour et en mouvement. Vérifier la fermeture, le refus, la réussite, l'expiration et l'absence de doublon après rechargement.
5. Capturer la scène générale et le détail en jeu sur deux univers distincts. Refuser un véhicule sans lien, une simple recoloration, un trajet à travers le mobilier ou une scène qui nécessite une phrase pour être comprise.

## Visite en car

Si le parc accueille aussi un car, vérifier les 30 identifiants du quai au retour et compter les passagers encore en visite, même après la dernière vente. Recharger à 19 et 43 secondes en conservant les places, les envies et la suite des tirages. Les repas et pauses améliorent le confort sans rallonger le programme du groupe. Vérifier en parallèle les prolongations des visiteurs individuels avec les mêmes tirages. Contrôler le départ puis la disponibilité du car uniquement après achat et ouverture de l’arrêt et son absence à pleine charge.

## Contrat de construction

La fonction enregistrée dans `communs.ESCALES` se lance sans argument. Le véhicule regarde vers +Y. Rester entre −1,01 et +1,01 m sur X et −2,84 et +2,84 m sur Y. La base touche le sol à ±2 cm, le sommet reste sous 3,40 m, le premier niveau de détail sous 16 000 triangles. Les limites exactes d'export sont dans [batir.py](../../../atelier/batir.py).

Pour un nouveau symbole, ajouter simultanément son nom à `ICONES` dans [escales.py](../../../atelier/escales.py) et son dessin dans [TradeArt.cs](../../../../MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Park/Commerce/TradeArt.cs). Pour un jardin botanique, `flower` représente une fleur. Contrôler le dessin à 20 et 34 unités. Exécuter le contrôle de l'usine puis l'export Blender du jeu. Un fichier JSON valide ne prouve ni la présence du modèle ni son dégagement.

## Coexistence avec un car à quai

Sur la revue intégrale, lire les trois captures `1-visite-et-car.png`, `1-visite-proche.png` et `1-visite-large.png`. Le lecteur contrôle l’arrêt dans le cadre d’accueil, puis à deux zooms sur les trois formats portrait. Il teste la cible du véhicule de visite et s’assure que le centre du car n’ouvre pas l’offre.

Deux rectangles alignés sur l’écran peuvent se chevaucher par leurs coins vides. Projeter les demi-arêtes des volumes et vérifier leurs axes de séparation. À quai, exiger un écart strictement positif. En approche et au départ, relever séparément les images où les deux volumes sont dans le champ et les recouvrements partiels. Une intersection dans le monde ou un centre couvert reste bloquant. La marge de `visite_ecart_px` est une borne inférieure sur les volumes, pas une mesure du vide entre textures.

Le car affrété et la navette du parking suivent deux trajets distincts. Lorsqu’une navette est prévue, vérifier aussi `1-visite-navette.png`. Sur une partie jetable, la revue garde la visite à quai durant un cycle de desserte. Lire `visite_navette_*` pour le nombre de pas, les positions observées dans le champ, les recouvrements et la marge minimale. La navette au quai doit rester libre et le véhicule de l’offre doit être sélectionnable.

## Carte de récompense facultative

Une seule carte latérale premium à droite (74 × 74 unités de référence) : illustration 3D générée par IA, détaillée et propre au thème, silhouette lisible, palette cohérente, contraste, montant ou quantité de récompense, mention vidéo/publicité et compte à rebours. Fiche compacte blanche/ivoire (76 % de largeur, plafond 292), image locale transparente et un seul bouton avec le gain exact et la nature vidéo. Croix discrète, cible 44 unités ; toucher en haut ou en bas hors fiche la ferme et déclenche le refus, sans clic transmis à la carte. Pas de bouton Passer ni de dessin vectoriel enfantin dans la livraison. Le repli vectoriel reste uniquement pour le prototypage et les archives. Générer pour chaque jeu ses propres images d’événement et de car dans Resources/TycoonCommerce/Offers du paquet copié (`<eventIcon>.png` et `bus.png`) ; valider sur le vrai lecteur, pas seulement sur une maquette. Exemple visuel [Snowlift](../../../../Integrations/Snowlift/OffresPremium/reference-offres.jpg). Garder la carte compacte, hors des zones de contrôle, sans clignotement agressif ni achat forcé. Disponibilité de 300 secondes de visibilité en jeu ; délai global de 300 secondes actives en carte après collecte, refus ou expiration (persisté dans le portefeuille). Le car récompensé dépose 30 visiteurs et n’est jamais proposé avant achat et ouverture de l’arrêt de bus ; vérifier de nouveau au clic et à la récompense. Alterner les événements disponibles sans doublon ; aucune offre vidéo si fournisseur indisponible. Vérifier les deux cartes en portrait, texte agrandi, carte encombrée, expiration, reprise et refus.
