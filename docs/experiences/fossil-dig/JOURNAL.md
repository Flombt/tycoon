# Journal de production · Le Val des Fossiles

Expérience du 30 décembre 2026, branche `experiences/tycoon-fossil-dig`. Le jeu sert à éprouver l'usine : chaque difficulté est notée ici avec sa cause, sa correction et son état. « Validé » veut dire vérifié par un test ou une mesure citée.

## Lacunes rencontrées

| N° | Problème | Cause | Effet | Fréquence | Solution | État |
| --- | --- | --- | --- | --- | --- | --- |
| L01 | `previsualiser` s'arrête sur « unknown color specifier » | Les couleurs de `ambiance.monde` sont lues avec ou sans dièse par Blender et Unity, mais Pillow exige le dièse | Aucune vue cible pour un thème qui retouche ses couleurs | À chaque retouche écrite comme dans `themes.py` | `usine/maquettes.py` accepte les deux écritures | Corrigé, prévisualisation relancée avec succès |
| L02 | Aucun moyen de donner un horizon propre au thème | Le semis ne connaît que de petites familles et la forêt d'Unity contourne tout décor sur 2 m fixes | Un canyon ou une montagne se ferait traverser par les arbres | Tous les jeux | Famille facultative `ambiance.decor.repere`, modèles `mesa`, `butte` et `falaise`, rayon transmis au moteur | Validé, `test_reperes.py` |
| L03 | Une retouche d'un seul bâtiment refait tous les modèles | L'empreinte couvrait tout le dossier `Fabrique/modeles` | 125 s au lieu d'une vingtaine par essai | À chaque retouche d'un modèle sur mesure | `modeles_propres` suit les fonctions réellement appelées | Validé, `test_modeles_propres.py` |
| L04 | La revue 3D d'un bâtiment dépasse dix minutes et bloque toute la production | Un seul bâtiment à la fois sous verrou, une image par défaut, balayage de tous les triangles pour chaque pas | Plus de deux heures pour douze bâtiments | Tous les jeux | Trajets élagués avec le même résultat exact, quatre bâtiments à la fois, images groupées | Validé : mesure de l'accueil de 108 s à moins de 15 s, revue complète des douze en 10 min |
| L05 | La revue 3D refuse tout bâtiment, même celui de référence | Les planchers comptent comme obstacles et chaque assemblage doit être déclaré à la main, avec sa boîte | Aucun jeu n'a passé l'admission sans exception | Tous les jeux | `usine.qa3d declarer` déclare ce que la mesure prouve et refuse le reste ; aucun seuil n'est relâché | Validé, `test_declarer.py` : 769 refus au départ, aucun à la fin |
| L06 | Faces superposées, échelles non appliquées, pieds enterrés, plantes hors parcelle | Défauts produits par les composants de l'atelier eux-mêmes | Scintillement possible et refus à la revue | Tous les bâtiments de l'usine | `atelier/finition.py`, appliquée avant les contrôles | Validé, `test_finition.py` |
| L07 | Pas de composant pour un chemin surélevé | Chaque attraction sur passerelle réécrivait plancher, garde-corps et poteaux | Temps de modélisation, trajets mal calés | Chaque attraction à pied | `coursive()` dans `atelier/gabarits.py` | Validé sur le Géant du Val |
| L08 | Pas de composant pour une voie ferrée | Le seul exemple de rails vivait dans un fichier d'exemple | Une mine habillée d'un circuit de karting : pelouse, palmiers et phare | Chaque attraction sur rails | `rails()`, `chevalets()` et `cotes()` dans `atelier/gabarits.py` | Validé, `controle_finition.py` et mine à cinq niveaux |
| L09 | Les auvents disparaissent de profil | Toile faite de deux feuilles sans tranche | Enseigne et poteaux qui semblent flotter | Tous les kiosques et comptoirs | Une seule nappe fermée | Validé, `controle_finition.py` |
| L10 | Deux points de vente du même parc sont identiques | Même gabarit, mêmes couleurs, et une tasse sur un stand de limonade | Le joueur ne les distingue pas | Dès qu'un parc a deux kiosques | `teinte` automatique, enseigne géante `verre`, consigne sur `totem` dans `references/concept.md` | Validé, `test_modeles_propres.py` |
| L11 | Un palmier pousse à travers les voiles d'ombrage | Arbre posé au bord de la parcelle sans regarder le plancher | Défaut visible depuis la caméra du jeu | Zones de détente des niveaux 4 et 5 | L'arbre n'est planté que s'il reste une bande libre | Corrigé, relu en images |
| L12 | Un événement original reçoit une icône d'avion | L'icône de vol était acceptée pour tout événement inconnu | `usine controle` refusait un exemple valable et aurait accepté un contresens | Chaque événement hors catalogue | L'icône exige un texte qui parle de vol | Validé, `usine controle` |
| L13 | Les outils de l'atelier ne se trouvent qu'en lisant le code | Aucune liste des gabarits, briques, couleurs et objets de décor | Lecture de plusieurs milliers de lignes avant le premier modèle | Chaque modèle sur mesure | `python -m usine atelier [mots]` | Validé |
| L14 | Le plan dessiné ignorait le vrai rayon des grands décors | Rayon fixe dans `carte.py` | Vue cible trompeuse | Dès qu'un décor dépasse 2 m | Rayon lu dans la fiche du modèle | Validé, `test_reperes.py` |
| L15 | Aucune voie documentée pour publier un jeu de `Futurs_jeux` | `.gitignore` et `garde_git.py` les refusent, avec raison | Hésitation, risque de contourner la garde | Chaque expérience | Le concept et les modèles sources vont dans `exemples/`, le journal et l'audit dans `validation/experiences/` | Appliqué ici |
| L16 | Le skill demande « ni rapport » et « publier uniquement sur demande » | Écrit pour une production simple | Contradiction avec une mission d'expérimentation qui exige journal et publication | Chaque mission de ce type | L'exception est écrite dans le skill, avec l'endroit où ranger journal, audit et sources | Corrigé |
| L17 | `usine skills` signale des skills propres à Snowlift | Le contrôle ne distingue pas les skills d'un jeu et ceux de l'usine | Avertissements hors sujet | Chaque contrôle | `usine/skills.py` écarte les skills réservés à un jeu | Corrigé |
| L18 | L'équilibrage relance toutes les simulations | Une seule empreinte pour l'économie entière, sous verrou | Environ 140 s après chaque retouche de modèle | Chaque retouche | L'empreinte de l'équilibrage ne retient des modèles que leurs places et trajets | Validé, `test_reprise.py` |
| L19 | La police des enseignes vient du dossier d'Unity | `vf.texte` lit un chemin absolu | Un poste sans cette version d'Unity change l'aspect des enseignes | Poste différent | La police est cherchée dans toutes les installations d'Unity, avec un message clair si elle manque | Corrigé |
| L20 | Une retouche de l'atelier ou d'un seul voisin périme la revue 3D de tous les bâtiments | Le fichier Blender était réécrit à chaque construction, et la revue retenait la fiche complète de chaque voisin | Dix minutes d'images et une relecture complète pour une enseigne déplacée | Chaque correction tardive | Une forme identique garde ses fichiers ; d'un voisin, la revue ne retient que son enveloppe | Corrigé, à confirmer sur la correction suivante |
| L21 | Le cactus ajouté au catalogue était compté comme un mur | La liste des plantes existait en quatre copies | Six faux défauts, dont une boîte trop grande de 1,7 m | À chaque nouvelle plante | Une seule liste, `themes.PLANTES` | Validé, mesure repassée à zéro |
| L22 | Rien ne disait si une retouche de l'atelier casse un modèle d'exemple | Les exemples n'étaient jamais reconstruits | Un modèle d'exemple pouvait échouer dans le jeu suivant | Chaque évolution de l'atelier | `controle_exemples.py` reconstruit chaque modèle d'exemple aux cinq niveaux | Validé, sept gabarits |
| L23 | Un arbre change d'espèce quand le bâtiment s'améliore | L'espèce dépendait du niveau | Un palmier devenait un cactus | Thèmes à plusieurs arbres | L'espèce dépend de la place | Corrigé, relu en images |
| L24 | La déclaration automatique pouvait accepter un obstacle bas frôlé par un trajet ou une plante dans un mur | Règles trop larges écrites pendant ce projet, trouvées par la relecture `qa-capitalisation` | Un palmier touchait le toit de la boutique au niveau 4 | Tout bâtiment planté serré | Au-dessus de 25 cm, un trajet doit passer sur la pièce ; une plante ne s'assemble jamais au bâti ; `finition.degager` la déplace | Validé, `test_declarer.py` et `controle_finition.py` |
| L25 | Une boîte à laquelle il manque une face passait pour une toile | Les flancs d'équerre étaient tolérés | Un trou visible restait ouvert et sans signalement | Toute boîte sans couvercle | Une toile n'a aucune face d'équerre avec son sens moyen | Validé, `controle_finition.py` |
| L26 | Des preuves 3D restaient valables après un durcissement des règles | La version des règles n'était pas conservée | Un bâtiment accepté avec l'ancienne règle aurait été livré | Chaque évolution du contrôle | La déclaration garde l'empreinte de ses règles, la production refuse une version ancienne | Validé à la reprise de ce jeu |
| L27 | Les tests de l'atelier n'étaient pas lancés par `usine controle` | Ils demandent Blender et se sautaient en silence ailleurs | Une régression de modèle passait inaperçue | Chaque évolution de l'atelier | `usine controle` les lance et signale l'absence de Blender | Corrigé |
| L28 | Un quatrième point de vente pouvait reprendre la silhouette et les couleurs du premier | Trois teintes tournent, l'enseigne restait une consigne | Kiosques confondus | Jeux à quatre commerces ou plus | Le concept est refusé si forme, teinte et enseigne sont identiques | Corrigé |
| L29 | Les images étaient calculées même quand un défaut déjà mesuré refusait le bâtiment | La mesure et les images s'enchaînaient sans condition | Trois séries d'images perdues dans ce projet, environ dix minutes chacune | Chaque correction | `analyser` s'arrête avant les images si un défaut grave est mesuré, `--images` les force | Validé sur ce jeu |
| L30 | Le dessous d'un chapeau festonné se fermait par une face gauchie | Une seule face pour un bord qui n'est pas plan | Scintillement possible sur les festons de l'accueil et du théâtre | Toute toile à festons | `finition.fermer` ferme en éventail | Validé, `controle_finition.py` |

## Méthodes efficaces

- Construire cinq modèles sur mesure dans un seul fichier, puis les juger sur une planche de cinq niveaux et un gros plan du niveau 5. Deux passages ont suffi.
- Dériver le trajet des visiteurs et le plancher de la même ligne : ils ne peuvent pas se désaligner.
- Raconter la progression par le contenu (le squelette gagne une partie du corps à chaque niveau) au lieu d'agrandir le même objet.

- Regarder les planches de cinq niveaux et six vues avant de remplir la revue : la mesure ne voit ni un contresens de thème, ni deux bâtiments identiques, ni une toile invisible de profil.
- Corriger dans le composant commun, puis reconstruire : les 769 refus venaient d'une dizaine de causes.
- Mesurer avant de rendre les images. Une mesure prend 10 à 20 s par bâtiment, une revue en images environ deux minutes.

## Hypothèses invalidées

- « Un circuit générique avec le bon titre suffit pour une mine. » La planche montrait une pelouse et un phare.
- « Les refus de la revue sont des défauts de mes modèles. » La plupart venaient de l'atelier et touchaient aussi les anciens jeux.
- « Une toile fine n'a pas besoin de tranche. » La caméra du jeu peut tourner, le profil se voit.

## Pistes abandonnées

- Faire fouiller les visiteurs à genoux : la pose demanderait une hauteur de bassin propre dans le moteur. Un bac surélevé donne la même lecture, avec la pose « travail » déjà animée.
- Contourner l'admission 3D : l'exception accordée à un autre jeu ne s'étend pas.
