const modelePrompt = `Crée un mini-jeu idle/tycoon original en 2,5D. Mon idée est « {univers} ».

Utilise https://github.com/Flombt/tycoon comme base. Récupère le dépôt dans un
dossier de travail dédié si nécessaire. Commence par lire la mémoire et les
consignes de l’outil que tu utilises.

- Mémoire https://github.com/Flombt/tycoon/blob/main/MEMOIRE.md
- Codex https://github.com/Flombt/tycoon/blob/main/AGENTS.md
- Claude Code https://github.com/Flombt/tycoon/blob/main/CLAUDE.md
- Skill https://github.com/Flombt/tycoon/blob/main/IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/SKILL.md
- Bugs déjà corrigés https://github.com/Flombt/tycoon/blob/main/BUGS-ET-CORRECTIONS/README.md
- Essais https://github.com/Flombt/tycoon/blob/main/IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/essais.md

Prépare les outils nécessaires et crée le projet dans Futurs_jeux/ avec la
fabrique du dépôt. Choisis pour moi les détails que je n’ai pas précisés.
Utilise les agents et les contrôles du dépôt quand ils s’appliquent.

Fais une première minute jouable avec un objectif clair, des gains, un premier
achat et des améliorations. Adapte les modèles, le décor, les visiteurs et les
événements à mon univers. Prévois une interface concise, un parcours gratuit
complet et une sauvegarde qui reprend correctement.

Teste dans Unity ce qui risque le plus de casser. Choisis un ou deux scénarios
critiques et vérifie aussi le rendu à la taille de jeu. Corrige les défauts
trouvés et reteste les cas touchés.

Poursuis jusqu’au jeu Windows jouable. Donne-moi le chemin de Jouer.cmd, les
tests réellement effectués et toute limite qui affecte la livraison.`;
const universExemple = "(décris ici l’univers du jeu, par exemple un club de badminton, une équipe de basket, un centre de foot ou une station spatiale)";

const pistesParTheme = [
    {
        mots: /\bbadminton\b/,
        texte: "Pour le badminton, envisage la gestion des courts, des créneaux et des tournois."
    },
    {
        mots: /\b(?:basket(?:[ -]?ball)?|nba)\b/,
        texte: "Pour le basket, envisage des terrains de quartier, des entraînements et une petite arène."
    },
    {
        mots: /\b(?:foot(?:ball)?|soccer)\b/,
        texte: "Pour le foot, envisage un centre d’entraînement, des terrains et un stade qui évolue."
    },
    {
        mots: /(?:^espace[.!?]?$|\b(?:dans|sur|de) l['’]espace\b|\b(?:spatia(?:l|le|les|ux)|orbita(?:l|le|les|ux)|galaxie|lune|planetes?)\b)/,
        texte: "Pour l’espace, envisage des modules orbitaux, des navettes et des équipages à accueillir."
    },
    {
        mots: /\b(?:ports?|marinas?|yachts?|bateaux?|peche|bassins?|parcs? aquatiques?)\b/,
        texte: "Pour l’eau ou les bateaux, applique les contrôles pertinents du guide suivant.\nhttps://github.com/Flombt/tycoon/tree/main/IDLE_GAME_FACTORY/validation/maritime"
    }
];

function creerPrompt(texte) {
    const idee = texte.trim().replace(/\s+/gu, " ");
    const sujet = idee || universExemple;
    const prompt = modelePrompt.replace("{univers}", () => sujet);
    if (!idee) return prompt;

    const mots = idee.toLowerCase().normalize("NFD").replace(/\p{Diacritic}/gu, "");
    const pistes = pistesParTheme.filter(piste => piste.mots.test(mots)).map(piste => piste.texte);
    if (!pistes.length) return prompt;

    const contexte = ["Si utile pour mon idée, tiens compte de ces pistes.", ...pistes].join("\n");
    return prompt.replace("\n\nUtilise ", () => "\n\n" + contexte + "\n\nUtilise ");
}
