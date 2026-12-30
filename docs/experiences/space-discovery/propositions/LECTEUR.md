# Complément après revue du lecteur

## Quai recouvert par le bandeau

Le test FirstView mesure deux repères de l’emprise initiale. À 486 × 864 et 46° d’inclinaison, le premier passe sous les 11 % de réserve sur le parking à bras de 24,7 m au sud. La caméra tenait compte de la largeur et d’une profondeur forfaitaire de 10 m. Le [témoin géométrique](quai.py) reproduit les hauteurs normalisées de 8 % et 12,1 %, puis de 20,6 % et 23,9 % avec la caméra locale de 37,5 m à 15 m du centre du parking. Le contrôle intégral dans Unity est passé après déplacement de la caméra et inclusion du débord sud. Rejouer depuis la racine.

```powershell
python -B docs/experiences/space-discovery/propositions/quai.py Futurs_jeux/space-discovery/Fabrique/Site.json
```

Pour tycoon-accueil et qa-exploration, intégrer une projection des places extrêmes et des points hauts du premier bâtiment avant compilation. Calculer le cadrage par rapport au format et aux marges. La largeur et la distance du témoin sont spécifiques à ce site. La maquette ne tient pas compte des panneaux flottants.

## Répertoire et premier achat

Le test de première minute ouvre le répertoire depuis le kiosque, revient, puis recherche immédiatement le bouton Parc. Pendant les 120 ms de fermeture, la barre du bas est masquée. Le lecteur signale une commande introuvable. Proposer dans ParkReview.Run, avant FirstMinute et après DirectoryFromMap, l’attente suivante. Conserver intégralement les assertions de présence, de clic, d’achat et de prix.

```csharp
float limit = Time.realtimeSinceStartup + 1f;
while (Find("facilities") == null && Time.realtimeSinceStartup < limit)
    yield return null;
```

Témoin de tycoon-premiere-minute et interface-son, option `-park-first-minute-only` du lecteur de revue avec profil temporaire. Sur le même moteur et le même site, échec avant, puis niveau de personnel 1 → 2 et 90 → 78 après. Le contrôle conditionnel évite un délai forcé quand les animations sont réduites. La borne d’une seconde doit continuer de révéler une commande réellement absente.

## Lisière en apesanteur

Le décor placé avec une zone négative et le remplissage procédural de ParkWorld.Decorate lisent tous les deux les arbres du thème. Sur une dalle spatiale, des arbres se retrouvaient sans support au-dessus des étoiles. L’adaptateur redirige uniquement ces instances sauvages vers les rochers déjà exportés. La capture avant achat et le panorama après ouverture confirment la correction. Proposer à tycoon-exploration et qa-vision de contrôler les deux provenances sur une vignette avec puis sans sol. Laisser le thème choisir l’objet distant et vérifier son export. Un rocher serait inadapté à un autre monde.

## Rattachement des mesures initiales

- Dans tycoon-cycles, rattacher le test de chantier à « Départs collectifs tardifs » et à qa-cycles.
- Dans tycoon-deplacements, confier l’ordre des sièges à flux-visiteurs et simulation-economie. Le [rejeu](rejouer_car.py) échoue sur un retour incomplet ou non déterministe. Une dégradation du temps seule reste à surveiller. Proposer une comparaison à site constant avec un seuil propre au thème.
- Pour la balise, prolonger « Voiture ou piéton à travers un poteau » avec qa-collisions et qa-integration-unity. Refaire le contrôle après import et pendant la rotation.
- Pour les adaptateurs privés, inclure leurs empreintes dans les dépendances des étapes concernées. Le cache de compilation du kit ne voit pas ces changements. Le jeu refuse la reprise si ses sources diffèrent. Essayer un changement uniquement dans le script de caméra. Invalider les lecteurs et les revues en conservant les preuves Blender si les maillages sont inchangés. Attention aux sources partagées entre plusieurs étapes.
