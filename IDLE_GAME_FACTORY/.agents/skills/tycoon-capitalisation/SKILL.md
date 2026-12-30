---
name: tycoon-capitalisation
description: À chaque bug de tycoon découvert ou idée réutilisable, transformer la leçon en comportement par défaut, skill opérationnel et contrôle court. Attribuer les problèmes importants à un agent spécialisé.
---

# Éviter la répétition d’un défaut

## Dès la découverte

1. Reproduire sur copie. Noter le contexte, le résultat observé et celui attendu. Distinguer une hypothèse, un défaut confirmé et une amélioration. Une idée utile ne devient pas un faux rapport de bug.
2. Chercher par symptôme et cause dans [le registre](../../../defauts.json), les skills et le [plan d’équipe](../idle-game-factory/references/equipe.md). Enrichir le cas et le spécialiste existants si le même mécanisme est déjà couvert.
3. Corriger la cause dans le jeu. Quand elle est partagée, corriger aussi le générateur, le paquet ou le gabarit commun et préserver les autres univers. Définir les conditions d’application et le comportement de repli.

Quand plusieurs productions indépendantes révèlent un même défaut, suivre [tycoon-experimentations](../tycoon-experimentations/SKILL.md) pour réunir les témoins et éprouver le correctif commun. Les propositions restent attachées à leur révision de jeu jusqu’à cette validation.

## Choisir une action durable

| Signal | Travail à faire |
| --- | --- |
| Geste répétable, amélioration utile à plusieurs jeux | Créer ou enrichir un skill avec déclencheur, action, exemple et critère de réussite. Automatiser les étapes déterministes dans l’outil concerné. Le référencer dans le parcours utilisé par défaut et vérifier son activation. |
| Plantage, blocage de progression, mauvaise transaction, perte de sauvegarde, collision ou défaut visuel majeur ou récurrent | Attribuer la prévention à un agent spécialisé. Si le risque n’a pas de responsable capable de le contrôler, créer le profil Claude et son miroir Codex, déclarer sa mission, ses limites et sa preuve dans le plan. Faire relire indépendamment le résultat. |
| Les deux | Combiner la procédure avec la vérification indépendante. Un contrôle exécutable doit pouvoir détecter à nouveau le symptôme. |
| Cas isolé ou non reproduit | Consigner le contexte et la prochaine observation utile. Conserver la mention « à vérifier » tant que la preuve manque. |

## Avant d’annoncer la correction

Pour chaque défaut, renseigner dans le registre `vu`, `origine`, `cause`, `prevention`, `controle`, `skill` et `agent`. Utiliser les identifiants réels des profils. Si un fichier unique porte le correctif, ajouter son chemin relatif dans `source` et lui associer son responsable du plan. Le contrôle automatique vérifie cette attribution. Par exemple, une barre droite au-dessus du manège relève de `tycoon-cycles` et de `qa-cycles`. Son contrôle compare un cadran au guichet et un cadran pendant un tour à la taille du jeu.

Exécuter le plus petit cas qui échouait puis son témoin valide. Pour un rendu, examiner la capture à la caméra du jeu. Faire relire les preuves par `qa-capitalisation` avant livraison. Depuis `IDLE_GAME_FACTORY`, vérifier `python -B -m usine equipe --mission capitalisation`, puis le contrôle ciblé concerné. Le test du registre vérifie les références. Il ne prouve pas le comportement dans le jeu.

Garder le kit réutilisable sans chemins privés, sauvegardes ni ressources propres au jeu. Respecter les autorisations de publication de la tâche en cours.
