"""Exceptions bornées du contrôle 3D de ce jeu, une raison par famille de jonction, relue pour l'Usine à Nuages.
    <python> Fabrique/jonctions.py <dossier des mesures>
Écrit Parametres3D/<bâtiment>.json à partir des mesures. Une jonction dont la famille n'est pas décrite ici n'est PAS excusée :
elle s'affiche et reste signalée par le contrôle. Les boîtes sont celles mesurées, élargies de 5 mm.
Un siège n'est praticable que si `sieges.py` a vérifié que seul son occupant le touche."""
import json, re, sys
from pathlib import Path

ICI = Path(__file__).parent; fam = lambda o: re.sub(r"\.\d+$", "", o); fam2 = lambda o: re.sub(r"\d+$", "", fam(o))
POSE = "posé sur le sol praticable, son pied est noyé de quelques millimètres à la profondeur de la dalle"
J = {
 ("Auvent", "Structure"): "la toile de l'auvent est fixée aux poteaux du comptoir",
 ("Auvent", "Toiture"): "l'auvent se raccorde sous la rive du toit",
 ("Bancs", "Sol"): "les pieds des bancs sont scellés dans la dalle des gradins",
 ("Bar du solarium", "Sol"): "le bar est monté sur le plancher de la terrasse",
 ("Bar du solarium", "Structure"): "le bar est adossé au garde-corps et englobe son montant",
 ("Bar du solarium", "Voiles"): "le mât d'angle des voiles traverse le plateau du bar",
 ("Bidons", "Conduites"): "la conduite de teinture sort du bidon qu'elle vide",
 ("Bidons", "Sol"): "les bidons de teinture sont " + POSE,
 ("Cabines", "Sol"): "les parois des cabines descendent dans le sol fini",
 ("Cabines", "Toiture"): "le toit repose sur le haut des cloisons",
 ("Cabines", "enseigne"): "l'enseigne est vissée sur le bandeau des cabines",
 ("Chaudière", "Cheminées"): "le conduit de fumée entre dans la chaudière",
 ("Chaudière", "Passerelle"): "la passerelle prend appui sur la chaudière centrale",
 ("Chaudière", "Sol"): "le socle de la chaudière est ancré dans la dalle",
 ("Chaudière", "enseigne"): "l'enseigne est rivetée sur la tôle de la chaudière",
 ("Cheminées", "Mobile panache"): "le panache sort de la cheminée : le nuage naît dans le conduit",
 ("Cheminées", "Sol"): "le pied de la cheminée est ancré dans la dalle",
 ("Chevalet", "Mobile ailes"): "l'axe des ailes tourne dans le palier du chevalet",
 ("Comptoir", "Sol"): "le meuble du comptoir est ancré dans le sol fini",
 ("Comptoir", "Structure"): "le plateau du comptoir s'encastre dans les poteaux",
 ("Conduites", "Cuve"): "la conduite alimente la cuve",
 ("Conduites", "Halle"): "la conduite est bridée sur le poteau de la halle",
 ("Conduites", "Sol"): "la conduite plonge sous la dalle, dans son caniveau",
 ("Conduites", "Source"): "la conduite puise dans la source",
 ("Conduites", "Structure"): "le collecteur de vapeur se branche sur le piquage de chaque soufflet",
 ("Conduites", "Tour"): "la conduite de vapeur entre dans la tour",
 ("Consoles", "Rail"): "la console porte le rail",
 ("Consoles", "Tour"): "la console est scellée dans la tour",
 ("Cuisine", "Sol"): "les murs de la cuisine descendent dans le sol fini",
 ("Cuisine", "Toiture"): "la toiture repose sur les murs de la cuisine",
 ("Cuisine", "enseigne"): "l'enseigne est fixée en tête du mur de la cuisine",
 ("Cuve", "Mobile bain"): "le nuage trempe dans son bain de teinture",
 ("Cuve", "Mobile cabestan"): "l'arbre du cabestan tourne au centre de la cuve",
 ("Cuve", "Sol"): "la cuve est encastrée dans la dalle",
 ("Cuve", "Structure"): "le poste du visiteur est fixé au bord de la cuve",
 ("Fronton d’entrée", "Portail"): "le fronton repose sur le portail",
 ("Fronton d’entrée", "Toiture"): "la toile du guichet est tendue sous la poutre du fronton",
 ("Halle", "Sol"): "les poteaux de la halle sont scellés dans la dalle",
 ("Halle", "enseigne"): "l'enseigne est boulonnée sur la poutre de la halle",
 ("Lumières", "Rail"): "chaque lampe est serrée sur le rail",
 ("Margelle", "Tour"): "la mer de nuages vient lécher le pied de la tour",
 ("Marmite", "Mobile panache"): "le panache s'échappe de la marmite",
 ("Marmite", "Source"): "le trépied de la marmite est planté dans les rochers de la source",
 ("Toiture", "Toiture"): "les tirants de l'enseigne sont vissés sous la rive du toit",
 ("Marmite", "Structure"): "le tuyau de soutirage entre dans le flanc de la marmite",
 ("Mobile ailes", "Tour"): "l'arbre des ailes tourne dans la tour",
 ("Mobile couronne", "Sommet"): "le nuage soufflé entoure la flèche du sommet",
 ("Mâts", "Rail"): "les bras des mâts portent le rail",
 ("Passerelle", "Sol"): "les poteaux de la passerelle sont scellés dans la dalle",
 ("Passerelle", "enseigne"): "l'enseigne est fixée sur la poutre de la passerelle",
 ("Pergola", "Sol"): "les poteaux de la pergola sont scellés dans la dalle",
 ("Portail", "Sol"): "les piliers du portail sont scellés dans la dalle",
 ("Portail", "Toiture"): "la toiture du guichet s'appuie sur le pilier du portail",
 ("Portail", "drapeau"): "la hampe est bridée contre le pilier du portail",
 ("Portail", "enseigne"): "l'enseigne est suspendue au portail",
 ("Réserve", "Structure"): "la guirlande est accrochée au réservoir",
 ("Scène", "Sol"): "le bord de la dalle bute contre le socle de la scène",
 ("Scène", "Toiture"): "les poteaux du toit traversent le plancher de scène",
 ("Sol", "Source"): "le bord de la source se raccorde au quai",
 ("Sol", "Structure"): "poteaux, murs et postes sont scellés dans le sol fini",
 ("Sol", "Séchoir"): "les poteaux du séchoir sont scellés dans la dalle",
 ("Sol", "Toiture"): "les poteaux de la toiture sont scellés dans la dalle",
 ("Sol", "Tour"): "la tour est tangente à la plateforme du cabestan",
 ("Sol", "Tour de jeu"): "les poteaux de la tour de jeu sont scellés dans le tapis",
 ("Sol", "Triporteur"): "les roues du triporteur sont " + POSE.replace("posé", "posées").replace("son pied est noyé", "elles sont noyées"),
 ("Sol", "Voiles"): "les mâts des voiles sont scellés dans le plancher",
 ("Sol", "buisson"): "le buisson déborde sur le bord du plancher",
 ("Sol", "guichet"): "le guichet est ancré dans la dalle",
 ("Sol", "jardiniere"): "la jardinière est " + POSE.replace("posé ", "posée "),
 ("Sol", "lampadaire"): "le pied du lampadaire est " + POSE,
 ("Sol", "parasol"): "le pied du parasol est " + POSE,
 ("Sol", "sapin"): "le collet du sapin affleure l'angle de la dalle",
 ("Sol", "table_ronde"): "la table et ses chaises sont " + POSE.replace("posé ", "posées ").replace("son pied est noyé", "leurs pieds sont noyés"),
 ("Sol", "transat"): "le transat est " + POSE,
 ("Sol", "Équipement"): "le meuble lavabo est ancré dans la dalle",
 ("Sommet", "Tour"): "la couverture coiffe la tour",
 ("Structure", "Toiture"): "la toiture repose sur les poteaux",
 ("Structure", "Tour"): "la guirlande est accrochée à la tour",
 ("Structure", "Voiles"): "les voiles partagent leur mât d'angle avec le garde-corps",
 ("Structure", "enseigne"): "l'enseigne est fixée sur ses deux poteaux",
 ("Structure", "guichet"): "le comptoir du guichet s'encastre de 3 cm dans le mur",
 ("Toiture", "Totem"): "le totem est planté dans la toiture",
 ("Toiture", "enseigne"): "l'enseigne est fixée à la rive du toit",
 ("Toiture", "fenetre"): "la fenêtre est montée dans la façade du comble",
 ("buisson", "jardiniere"): "le buisson pousse dans la jardinière",
}
SIEGES = {"table_ronde": "le visiteur s'assoit sur sa chaise ; sieges.py vérifie que personne d'autre ne la touche",
          "transat": "le visiteur s'allonge sur son transat ; sieges.py vérifie que personne d'autre ne le touche",
          "Bancs": "le visiteur s'assoit sur son banc ; sieges.py vérifie qu'aucun trajet ne coupe un autre banc"}
# surfaces ouvertes (dalles de calepinage, lettres, ampoules, toiles) : admises seulement là où ouvertures.py n'a trouvé aucun dos visible


def preuve(quoi, nom, sha):
    """une preuve ne vaut que pour la version exacte du modèle qu'elle a mesurée"""
    f = ICI / "Preuves3D" / f"{quoi}-{nom}.json"; q = json.loads(f.read_text()) if f.exists() else {}
    return q["niveaux"] if q.get("sha256") == sha else None


def ecrire(mesures):
    reste = set(); D = ICI / "Parametres3D"; D.mkdir(exist_ok=True)
    for d in sorted(q for q in mesures.iterdir() if (q / "mesures.json").exists()):
        out = {}; sha = json.loads((d / "entree.json").read_text())["sha256"]; sieges = preuve("sieges", d.name, sha); ouvert = preuve("ouvertures", d.name, sha)
        for n in "12345":
            f = d / f"collisions-{n}.json"
            if not f.exists(): continue
            F = json.loads(f.read_text())["frames"]; X = []; joints = {}; g = json.loads((d / f"geometrie-{n}.json").read_text())
            for fr in F:
                for c in fr["contacts"]:
                    if c["kind"] != "traversée": continue
                    k = tuple(sorted(c["objects"])); b = joints.get(k); lo, hi = c["box"]
                    joints[k] = [[min(a, e) for a, e in zip(lo, b[0])], [max(a, e) for a, e in zip(hi, b[1])]] if b else [lo, hi]
            for k, (lo, hi) in sorted(joints.items()):
                r = J.get(tuple(sorted(map(fam2, k)))) or J.get(tuple(sorted(map(fam, k))))
                if r: X.append(dict(kind="joint", objects=list(k), box=[[round(a - .005, 4) for a in lo], [round(a + .005, 4) for a in hi]], reason=r))
                else: reste.add((d.name, n, *k))
            for o, (lo, hi) in sorted(F[0]["bounds"].items()):
                if fam(o) == "Sol": X.append(dict(kind="walkable", object=o, max_top=round(hi[2] + .0001, 4), reason="sol fini du bâtiment : les visiteurs marchent dessus, il est à moins d'une marche du terrain"))
                elif fam(o) in SIEGES:
                    if sieges is None or sieges[n]: reste.add((d.name, n, o, "siège non vérifié ou touché par un autre")); continue
                    X.append(dict(kind="walkable", object=o, max_top=round(hi[2] + .0001, 4), reason=SIEGES[fam(o)]))
            ou = ouvert[n] if ouvert else dict(materiaux={}, visibles=[])
            for v in ou["visibles"]: reste.add((d.name, n, "dos visible", *map(str, v)))
            out[n] = dict(exceptions=X, open_materials={o: m for o, m in ou["materiaux"].items() if not any(v[0] == o for v in ou["visibles"])})
        (D / (d.name + ".json")).write_text(json.dumps(dict(levels=out), ensure_ascii=False, indent=1), encoding="utf-8")
    for q in sorted(reste): print("NON EXCUSÉ", *q)


if __name__ == "__main__": ecrire(Path(sys.argv[1]))
