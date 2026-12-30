const donneesPrompt = {
    "universExemple": "(décris ici l’univers du jeu, par exemple un club de badminton, une équipe de basket, un centre de foot ou une station spatiale)",
    "paragraphes": [
        "Crée un mini-jeu idle/tycoon original en 2,5D. Mon idée est « {univers} ».",
        "Utilise https://github.com/Flombt/tycoon comme base. Récupère le dépôt dans un\ndossier de travail dédié si nécessaire. Commence par lire la mémoire et les\nconsignes de l’outil que tu utilises.",
        "- Mémoire https://github.com/Flombt/tycoon/blob/main/MEMOIRE.md\n- Codex https://github.com/Flombt/tycoon/blob/main/AGENTS.md\n- Claude Code https://github.com/Flombt/tycoon/blob/main/CLAUDE.md\n- Skill https://github.com/Flombt/tycoon/blob/main/IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/SKILL.md\n- Bugs déjà corrigés https://github.com/Flombt/tycoon/blob/main/BUGS-ET-CORRECTIONS/README.md\n- Essais https://github.com/Flombt/tycoon/blob/main/IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/essais.md",
        "Prépare les outils nécessaires et crée le projet dans Futurs_jeux/ avec la\nfabrique du dépôt. Choisis pour moi les détails que je n’ai pas précisés.\nUtilise les agents et les contrôles du dépôt quand ils s’appliquent.",
        "Fais une première minute jouable avec un objectif clair, des gains, un premier\nachat et des améliorations. Adapte les modèles, le décor, les visiteurs et les\névénements à mon univers. Prévois une interface concise, un parcours gratuit\ncomplet et une sauvegarde qui reprend correctement.",
        "Dessine une entrée reconnaissable et un parking extensible avec un accès adapté\nau thème et au terrain. Déploie des quartiers décalés et des décors lointains\nà découvrir au zoom. Reprends les cadrans circulaires de Snowlift au guichet et\nsur les manèges. Départ collectif à plein ou 2 s après la dernière montée.\n\nTeste dans Unity ce qui risque le plus de casser. Choisis un ou deux scénarios\ncritiques et vérifie aussi le rendu à la taille de jeu. Corrige les défauts\ntrouvés et reteste les cas touchés.",
        "Poursuis jusqu’au jeu Windows jouable. Donne-moi le chemin de Jouer.cmd, les\ntests réellement effectués et toute limite qui affecte la livraison."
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
    const pistes = donneesPrompt.pistes
        .filter(piste => new RegExp(piste.motif, "u").test(mots))
        .map(piste => piste.texte);
    if (pistes.length) {
        blocs.push(["Si utile pour mon idée, tiens compte de ces pistes.", ...pistes].join("\n"));
    }
    return [...blocs, ...suite].join("\n\n");
}
