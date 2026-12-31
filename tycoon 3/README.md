# Usine à Nuages

## Jouer

Double-clic sur `unity/Jouer.command` (Mac, fenêtre portrait).

## Organisation

Ce jeu n'existe qu'en version Unity, sans `js/` ni `css/`. Les six autres tycoons ont leur version web d'origine et leur version Unity dans `unity/`.

| Dossier | Contenu |
|---|---|
| `unity/` | Le jeu, projet Unity 6000.2.13f1 indépendant. Voir son `START_HERE.md` |
| `tools/IDLE_GAME_FACTORY`, `tools/MOBILE_TYCOON_FRAMEWORK` | La fabrique et le framework du dépôt `Flombt/tycoon`, adaptés au Mac (version `3509947`, reprise le 31 décembre 2026) |
| `tools/KIT_PAYSAGE`, `KIT_BILLETTERIE`, `KIT_RESTAURATION` | Les modèles prêts à l'emploi du dépôt, pour de nouveaux jeux |
| `tools/BUGS-ET-CORRECTIONS`, `tools/MEMOIRE.md` | Les défauts connus et les décisions du dépôt |
| `tools/PORT_UNITY` | Le guide des autres tycoons (`GUIDE.md`), leur mise à jour (`MISE-A-JOUR.md`) et la file d'attente du Mac (`tour.py`) |

## Modifier

Changer `unity/Fabrique/concept.json`, puis, depuis `tools/IDLE_GAME_FACTORY` :

    python -m usine produire "../../unity"

Seules les étapes concernées sont refaites. Si un bâtiment change, son contrôle 3D doit être refait avant la compilation (`python -m usine.qa3d analyser`, relecture des images, puis `conclure`).
Il faut Python avec numpy (celui fourni avec Blender convient jusqu'à la compilation ; la revue et la livraison demandent aussi Pillow), Blender, le SDK .NET et Unity 6000.2.13f1.

## Écarts avec le dépôt, à garder lors d'une prochaine mise à jour

- `ParkPanorama.cs` : décor d'accueil « Cloud » (cheminées, cuve à nuages, dirigeable), choisi quand le thème contient « nuage ». Sans lui, le jeu reprend des falaises rouges.
- `usine/plateforme.py` et les appels qui passent par lui : chemins, verrous et lecteur du Mac. Le dépôt vise Windows. Trois fichiers d'essai (`test_preuves`, `test_reprise`, `test_scelles`) sont adaptés de la même façon.
- `usine/unity.py`, `mode_revue` : sur Mac, la revue s'ouvre dans une vraie fenêtre. Hors écran, elle reste en 640 × 480 et échoue.
- `atelier/ecarts.py`, appelé par `batir.py` : les trajets à pied contournent les murs, poteaux et meubles du bâtiment.
- `atelier/gabarits.py`, restaurant : parasol séparé de la table, débords du toit et de la pergola réduits, enseigne devant le store, tables posées sur le dallage.
- `atelier/noyau/kit.py` : bardage relevé de 5 mm (faces confondues). `atelier/noyau/vf.py` : lettres des enseignes sans trou, avec accents.
- `Core/ParkSession.Visitors.cs` : un groupe qui attend le départ, ou qui a fini son dernier tour, ne marche plus sur place.
- `Park/ParkWorld.cs`, `DeliveryRoute` : sur une route qui tourne, le véhicule de visite se rabat 2 m plus loin. Sinon il frôle l'arrière du car à l'arrivée et la revue refuse le jeu.
- `concept.json`, `duree_max` : durée maximale propre à une attraction (44 s pour la chaufferie, sinon elle est trop peu occupée en fin de partie).
- `banc/Epreuves.cs` : l'épreuve des cars au maximum dure 60 minutes au lieu de 45, car une visite complète prend 40 à 47 minutes. Les 50 retours restent exigés.

## Retouches faites aux bâtiments pendant le contrôle 3D

- **Tous** : lettres des enseignes refaites (trous et accents), festons, fanions et voiles avec une vraie épaisseur, pas des visiteurs près des sièges.
- **Bureau** : une place, un poteau et une jardinière décalés, sol réduit, chapiteaux abaissés.
- **Chaufferie** : conduite latérale et tuyau du chaudron reliés à la cuve, dalle ajoutée sous la chaudière du niveau 2.
- **Moulin** : bras prolongés au second rang et affinés, tour, ailes, réservoirs et enseigne recalés au niveau 5, petit parvis, accent de l'enseigne.
- **Cantine, limonade, bocaux** : plateau relevé d'un centimètre, objets du toit recalés, dalle élargie au niveau 3, jardinière décalée.
- **Lavabos** : dalle élargie, meuble, lampadaires et jardinière déplacés, toit du niveau 3 raccourci de 20 cm.
- **Aire d'essai** : poteaux de l'enseigne et trajets écartés.
- **Terrasse** : sapins réduits au niveau 4 et retirés au niveau 5, jardinières et pots décalés.
- **Tour d'envol** : marche d'embarquement, rail abaissé de 2,5 cm, lampes rapprochées du quai.
- **Théâtre d'orage** : bancs et allée espacés, dalle élargie sous les bancs, enseigne sortie de sous la toile.
- **Salon** : toit et toile raccourcis de 20 et 35 cm, enseigne avancée et tenue par des tirants, burger abaissé, sapin réduit puis retiré, tables et jardinières décalées, tables des niveaux 3 à 5 abaissées de 2 cm sur le dallage.
