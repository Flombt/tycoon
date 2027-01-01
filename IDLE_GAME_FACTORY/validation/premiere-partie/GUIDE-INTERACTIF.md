# Visite guidée interactive obligatoire

Pour tout nouveau tycoon : concevoir dès le concept une visite des cinq premières minutes avec un guide incarné dans la scène. Ce n'est pas une série de fenêtres. La personnalité, la tenue, le métier et les noms sont propres au thème. Le joueur peut refuser ou terminer la visite ; une ancienne carrière ne redémarre jamais une introduction.

## Contrat d'intégration

- Un personnage 3D articulé distinct du trafic et de l'économie (marche, appuis, attente, salut, regard). Son trajet sur un graphe piéton relie arrivée, premier service, première amélioration et prochain projet, en adaptant les arrêts au lieu. Aucun passage à travers bâtiments, véhicules, files ou zones interdites. Pas de téléportation en mouvement normal : terminer le tronçon en cours avant de changer de cible.
- Une invitation courte au premier écran. Après acceptation, la caméra suit le personnage ; pan, zoom, pincement, retour ou fiche rendent la main. Le toucher du personnage ou son repère projeté permet de reprendre. Le personnage attend aux points d'intérêt. Le dialogue compact ne cache pas le terrain ; les commandes restent accessibles.
- Les jalons viennent de vrais événements observés, jamais de gains inventés ni de clics interprétés comme achats. Ouvrir une vraie fiche seulement par une commande explicite ; chaque achat et chantier garde une identité, un prix et une transaction indépendante. Aucun débit au simple suivi, à l'ouverture du catalogue, ou au changement de jalon.
- Préserver les profils et les sauvegardes ; le délai est du temps joué. Un guide désactivé disparaît et n'écrit pas d'argent. Garder une présentation statique et un recentrage explicite quand les mouvements sont réduits ; respecter les options existantes propres au jeu.
- Réutiliser la logique et les preuves de [l'intégration Snowlift V5](../../../Integrations/Snowlift/GuideV5/README.md), puis adapter aux ancrages, caméra, représentation et API de chaque jeu. Ne pas copier les prix, le trajet de ski, ni imposer un shader absent du nouveau jeu. Le lot Snowlift n'est pas un paquet générique prêt à lancer.

## Recette bloquante à la livraison

Au lancement d'une banque jetable, photographier accueil, déplacement, arrêt, ouverture de fiche et fin ; observer la marche et mesurer déplacement ET phase de foulée (un personnage qui glisse échoue). Vérifier toutes les liaisons et directions, les obstacles, la projection du personnage et du repère, le toucher direct, l'interruption puis reprise du suivi. Mesurer le solde avant et après chaque simple navigation puis un achat explicite. Rejouer refus, expiration, profil différent, reprise et mouvements réduits. Vérifier 486 × 864, 390 × 844 et 360 × 640, et Android si demandé.

Consigner la preuve du parcours réel dans le journal de première partie et dans le bilan Repository Engine. Un document, une maquette, un portrait animé seul ou la présence de sources ne prouvent pas le comportement dans le lecteur. Si un moteur ne possède pas encore d'adaptateur, l'intégrer et vérifier avant livraison ; ne pas présenter la référence Snowlift comme un test d'un autre thème.
