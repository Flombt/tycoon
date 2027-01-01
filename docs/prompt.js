const donneesPrompt = {
    "universExemple": "(décris ici l’univers du jeu, par exemple un club de badminton, une équipe de basket, un centre de foot ou une station spatiale)",
    "paragraphes": [
        "Crée un jeu idle/tycoon original en 2,5D, jouable sous Windows. Mon idée est « {univers} ».",
        "Pars de https://github.com/Flombt/tycoon. Lis MEMOIRE.md et les consignes Codex ou\nClaude Code à la racine. Suis le skill de la fabrique, son index des défauts et ses\nréférences visuelles. Choisis pour moi les détails que je délègue. Crée le projet dans\nFuturs_jeux/ et poursuis dans ce chat jusqu’à la version jouable.",
        "Mémoire https://github.com/Flombt/tycoon/blob/main/MEMOIRE.md\nCodex https://github.com/Flombt/tycoon/blob/main/AGENTS.md\nClaude Code https://github.com/Flombt/tycoon/blob/main/CLAUDE.md",
        "Depuis IDLE_GAME_FACTORY, lance python -B -m usine demarrer avec ma demande d’origine.\nDès la création, ouvre Fabrique/REPOSITORY.md et utilise usine ressources <jeu> --gabarit <phase>.\nTraite les unités de chaque catalogue avec des preuves réelles et des exclusions justifiées.\nNe livre pas tant que la couverture reste incomplète.\nLis Fabrique/REPOSITORY-priorites.md, complète les constats pendant la production, puis\nutilise usine capitaliser <jeu> pour la revue indépendante et le retour commun après livraison.\nSauf mode ou durée explicitement demandés, applique le mode Qualité (120 à 150 minutes,\nsoit 2 h à 2 h 30). En mode Qualité, consacre 69 à 90 minutes aux modèles 3D et au\npaysage. Dans tous les modes, garde 12\nminutes indicatives pour les contrôles ciblés. Le temps supplémentaire sert à créer,\npas à répéter des simulations valides. Produis le plan et les vues cibles avec usine\nprevisualiser. Compose les quartiers, le relief et le paysage dès ce stade. Consulte le\ncatalogue de mécaniques. Avant les modèles définitifs, joue une première minute avec le\ncycle propre au thème. Vérifie la capacité réelle, le premier gain, le premier achat et\nson effet visible. Calibre le premier investissement sur le débit observé dans ce scénario.",
        "Dès la première image, donne envie de rester. Ouvre sur un lieu reconnaissable, prêt et vide :\nbâtiments soignés, vrai paysage de forêts, de clairières et de repères lointains, office en dur,\nparking rangé dont le premier niveau est déjà fini. La première voiture entre en moins de cinq\nsecondes et dépose ses passagers. Prévois deux sources de revenus en plus du guichet.\nRends le bénéfice du premier achat visible en jeu.\nFais découvrir le prochain projet réel et sa condition de déblocage depuis l’office.\nVérifie que le parc monte vers le haut à droite à l’ouverture, après recentrage et au\ndézoom, y compris dans un mini-test. Ouvre des quartiers latéraux avec des repères\nlointains et laisse la carte libre au lancement.",
        "Travaille par couches : implantation, silhouettes, architecture, détails métier, matériaux,\nvégétation, accessoires et vie du parc. Donne une identité visuelle à chaque quartier.\nCrée une attraction vedette et une première installation propres à mon thème ; développe\nleurs cinq niveaux avec des différences de volume, de capacité et d'action visibles.\nSoigne aussi l'office, le parking, les services secondaires et les transitions paysagères.\nCompare les vues de départ, de progression et du parc maximal à la caméra de jeu ;\ncorrige les zones encore génériques, vides ou répétitives avant la revue finale.\nGarde les sources 3D éditables. Utilise les mêmes repères pour le modèle, les sièges et\nles trajets. Donne une silhouette aux visiteurs et montre-les en train d’utiliser\nl’installation. Garde les cadrans circulaires de Snowlift. Fais partir un groupe à plein\nou 2 secondes après la dernière montée pour un manège collectif.",
        "Consulte https://github.com/Flombt/tycoon/blob/main/Integrations/README.md et active les\nbriques utiles au brief. MPFB2 prépare un personnage articulé, ND aide à construire une\npièce modifiable et Ucupaint prépare les textures pour Unity. Utilise Stateless quand\nune nouvelle attraction gagne à expliciter ses phases. Utilise MoviePy si je demande\naussi un montage.",
        "Adapte la visite et l’événement au lieu. Prévois un parcours gratuit complet, une\ninterface courte et une sauvegarde qui reprend correctement. Fais un ou deux essais sur\nles risques principaux, avec une partie neuve courte et des états intermédiaire et maximal\npréparés. Réutilise les preuves intactes et les modules communs validés. Garde la validation\néconomique finale complète et les seuils de circulation critiques. Ne relance une simulation\nlongue que sur un risque identifié. Vérifie les modèles importés à la caméra du jeu. Utilise les\nréférences Snowlift, Via Ferrata et La Belle Étoile pour juger la lisibilité et la\nfinition. Corrige les défauts observés et vérifie le premier achat avec usine comparer\n<jeu> (ajoute --jouer si la preuve est absente ou périmée).",
        "Livre le jeu dans une fenêtre Windows verticale de 486 × 864 ou adaptée à l’écran.\nIndique le chemin de Jouer.cmd, les contrôles réellement effectués et les limites qui\naffectent la partie."
    ],
    "mecaniques": [
        {
            "id": "marina",
            "motif": "\\b(?:marinas?|yachts?|ports? de plaisance)\\b",
            "texte": "Location nautique · attribue un yacht et une place, embarque, encaisse au retour et prépare le prochain départ. Fais choisir entre capacité du quai et cadence de remise en service."
        },
        {
            "id": "ferroviaire",
            "motif": "\\b(?:ferroviaires?|chemins? de fer|trams?|tramways?|funiculaires?|metros?|railways?|railroads?|(?<!\\ben )trains?(?! fantomes?\\b))\\b",
            "texte": "Réseau ferroviaire · montre la réservation des sections et des quais dans les deux sens. Le premier investissement agit sur la voie ou le temps d’arrêt."
        },
        {
            "id": "aeroport",
            "motif": "\\b(?:aeroports?|aerodromes?|trafic aerien|airports?)\\b",
            "texte": "Exploitation aéroportuaire · organise l’arrivée, la piste, les portes et la rotation au sol. Le premier investissement augmente le nombre de portes ou accélère leur libération."
        }
    ],
    "pistes": [
        {
            "motif": "\\bbadminton\\b",
            "texte": "Pour le badminton, envisage la gestion des courts, des créneaux et des tournois."
        },
        {
            "motif": "\\b(?:basket(?:[ -]?ball)?|nba)\\b",
            "texte": "Pour le basket, envisage des terrains de quartier, des entraînements et une petite arène."
        },
        {
            "motif": "\\b(?:foot(?:ball)?|soccer)\\b",
            "texte": "Pour le foot, envisage un centre d’entraînement, des terrains et un stade qui évolue."
        },
        {
            "motif": "(?:^espace[.!?]?$|\\b(?:dans|sur|de) l['’]espace\\b|\\b(?:spatia(?:l|le|les|ux)|orbita(?:l|le|les|ux)|galaxie|lune|planetes?)\\b)",
            "texte": "Pour l’espace, envisage des modules orbitaux, des navettes et des équipages à accueillir."
        },
        {
            "motif": "\\b(?:ports?|marinas?|yachts?|bateaux?|peche|bassins?|parcs? aquatiques?)\\b",
            "texte": "Pour l’eau ou les bateaux, applique les contrôles pertinents du guide suivant.\nhttps://github.com/Flombt/tycoon/tree/main/IDLE_GAME_FACTORY/validation/maritime"
        },
        {
            "motif": "\\b(?:ferroviaires?|chemins? de fer|trams?|tramways?|funiculaires?|metros?|railways?|railroads?|(?<!\\ben )trains?(?! fantomes?\\b))\\b",
            "texte": "Pour un réseau ferroviaire, rends les gares accessibles depuis la carte et le répertoire. Teste le croisement, les aiguillages et le retour au terminus dans le lecteur.\nhttps://github.com/Flombt/tycoon/blob/main/IDLE_GAME_FACTORY/validation/premiere-partie/RESEAUX-DE-TRANSPORT.md"
        }
    ]
};

function creerPrompt(texte) {
    const idee = texte.trim().replace(/\s+/gu, " ");
    const sujet = idee || donneesPrompt.universExemple;
    const [entree, ...suite] = donneesPrompt.paragraphes;
    const blocs = [entree.replace("{univers}", () => sujet)];
    const mots = idee.toLowerCase().normalize("NFD").replace(/[\u0300-\u036f]/gu, "");
    const mecanique = donneesPrompt.mecaniques.filter(item => new RegExp(item.motif, "u").test(mots));
    if (mecanique.length === 1) {
        const {id, texte} = mecanique[0];
        blocs.push(texte + "\nDepuis IDLE_GAME_FACTORY, lance python -B -m usine premiere-minute --mecanique " + id +
            " puis reprends la liste des repères, la boucle et les contrôles pertinents du catalogue.\n" +
            "https://github.com/Flombt/tycoon/tree/main/IDLE_GAME_FACTORY/mecaniques");
    }
    const pistes = donneesPrompt.pistes
        .filter(piste => new RegExp(piste.motif, "u").test(mots))
        .map(piste => piste.texte);
    if (pistes.length) {
        blocs.push(["Si utile pour mon idée, tiens compte de ces pistes.", ...pistes].join("\n"));
    }
    return [...blocs, ...suite].join("\n\n");
}
