const donneesPrompt = {
    "universExemple": "(décris ici l’univers du jeu, par exemple un club de badminton, une équipe de basket, un centre de foot ou une station spatiale)",
    "paragraphes": [
        "Crée un mini-jeu idle/tycoon original en 2,5D. Mon idée est « {univers} ».",
        "Utilise https://github.com/Flombt/tycoon comme base. Récupère le dépôt dans un\ndossier de travail dédié si nécessaire. Commence par lire la mémoire et les\nconsignes de l’outil que tu utilises.",
        "- Mémoire https://github.com/Flombt/tycoon/blob/main/MEMOIRE.md\n- Codex https://github.com/Flombt/tycoon/blob/main/AGENTS.md\n- Claude Code https://github.com/Flombt/tycoon/blob/main/CLAUDE.md\n- Skill https://github.com/Flombt/tycoon/blob/main/IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/SKILL.md\n- Bugs déjà corrigés https://github.com/Flombt/tycoon/blob/main/BUGS-ET-CORRECTIONS/README.md\n- Essais https://github.com/Flombt/tycoon/blob/main/IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/essais.md",
        "Prépare les outils nécessaires et crée le projet dans Futurs_jeux/ avec la\nfabrique du dépôt. Choisis pour moi les détails que je n’ai pas précisés.\nUtilise les agents et les contrôles du dépôt quand ils s’appliquent.",
        "Utilise les outils de premier jeu depuis IDLE_GAME_FACTORY. Prépare le brief\navec usine demarrer s’il reste à générer. Produis le plan et les vues cibles avec\nusine previsualiser avant de modeler. Termine par usine comparer <jeu> --jouer.",
        "Dès la première image, donne envie de rester. Montre un lieu reconnaissable\nen activité, ses visiteurs, un accès aménagé et deux sources de revenus en\nplus du guichet. Rends le bénéfice du premier achat visible avant et après\nl’action. Fais découvrir le prochain projet réel dans l’office et ce qui\npermet de le débloquer. Garde la carte libre de toute fenêtre imposée.\n\nComme dans Snowlift, le parc monte vers le haut à droite à l’écran, même\npour un entraînement ou un mini-test. Vérifie le sens dans le jeu au départ,\naprès recentrage et au dézoom. Refuse une vue qui monte vers la gauche.",
        "Avant les modèles finaux, construis une première minute jouable. Fais observer\nun cycle propre au thème, son premier gain et l’effet d’un premier achat.\nConsulte le catalogue des mécaniques du dépôt et adapte les repères au lieu.\nLe témoin et le jeu livré ont chacun leur preuve. Vérifie le rendu final\nà la caméra du jeu selon les références Snowlift, Via Ferrata et La Belle Étoile.\n\nAdapte les modèles, le décor, les visiteurs et les événements à mon univers.\nPrévois une interface concise, un parcours gratuit complet et une sauvegarde\nqui reprend correctement.",
        "Dessine une arrivée reconnaissable et extensible avec un accès adapté au site.\nDéploie des quartiers décalés et des décors lointains à découvrir au zoom.\nPour les guichets et les manèges, reprends les cadrans circulaires de Snowlift.\nPour les manèges collectifs, départ à plein ou 2 s après la dernière montée.\n\nTeste dans Unity ce qui risque le plus de casser. Choisis un ou deux scénarios\ncritiques et vérifie aussi le rendu à la taille de jeu. Corrige les défauts\ntrouvés et reteste les cas touchés.",
        "Poursuis jusqu’au jeu Windows jouable. Donne-moi le chemin de Jouer.cmd, les\ntests réellement effectués et toute limite qui affecte la livraison."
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
