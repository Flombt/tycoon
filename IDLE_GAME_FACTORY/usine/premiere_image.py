"""Comparer la première carte réelle à Snowlift. La densité guide la relecture visuelle."""
from html import escape
from pathlib import Path
from urllib.parse import quote

from .commun import Refus, ecrire
from .premier_jeu import CAPTURES

REFERENCE = CAPTURES / "snowlift-130/accueil.png"
BANDES = ("Haut", "Centre", "Bas")


def examiner(fichier, mini=False):
    """Repérer les étendues presque unies entre les barres de commandes, sans noter l'art."""
    try:
        from PIL import Image, ImageChops
        boite = Image.Resampling.BOX
    except (ImportError, AttributeError) as exc:
        raise Refus("Lecture des captures", ["Installer avec python -m pip install 'Pillow>=10.1'."]) from exc
    try:
        with Image.open(fichier) as image:
            w, h = image.size
            if w < 240 or h < 400 or w >= h:
                raise Refus("Format de la carte", [f"{w} × {h} · image verticale du lecteur attendue."])
            scene = image.convert("RGB").crop((0, round(.13*h), w, round((.70 if mini else .88)*h)))
    except (OSError, ValueError) as exc:
        raise Refus("Capture illisible", [str(fichier)]) from exc
    # Comparer deux voisins horizontalement et verticalement sur la même grille.
    image = scene.resize((280, 480), boite)
    dx = ImageChops.difference(image, ImageChops.offset(image, 1, 0))
    dy = ImageChops.difference(image, ImageChops.offset(image, 0, 1))
    r, g, b = ImageChops.lighter(dx, dy).split()
    contours = ImageChops.lighter(ImageChops.lighter(r, g), b)
    zones = []
    for rang, nom in enumerate(BANDES):
        faibles = []
        for j in range(4):
            for i in range(7):
                x, y = 40*i, 160*rang+40*j
                hist = contours.crop((x+1, y+1, x+40, y+40)).histogram()
                if sum(hist[20:]) < 22:
                    faibles.append("ABCDEFG"[i] + str(4*rang+j+1))
        zones.append({"bande": nom, "cases_peu_contrastees": faibles})
    if sum(len(z["cases_peu_contrastees"]) for z in zones) >= 81:
        raise Refus("Première carte presque uniforme", ["Vérifier le rendu et le chargement du monde avant la capture."])
    return {"taille": [w, h], "zones": zones}


def comparer(fichier, mini=False, reference=REFERENCE):
    """Conserver les originaux. Les cases orangées sont des invitations à regarder de plus près."""
    fichier, reference = Path(fichier).resolve(), Path(reference).resolve()
    resultat = {"schema": 1, "mini": mini, "capture": fichier.name,
                "reference": examiner(reference), "jeu": examiner(fichier, mini)}
    dossier = fichier.parent
    ecrire(dossier / "premiere-image.json", resultat)

    def vue(nom, chemin, mesure, bas):
        url = quote(chemin.name) if chemin.parent == dossier else chemin.as_uri()
        if chemin.parent == dossier.parent:
            url = "../" + quote(chemin.name)
        cases = {c for z in mesure["zones"] for c in z["cases_peu_contrastees"]}
        grille = "".join(f'<i class="{"vide" if col+str(j) in cases else ""}"></i>'
                         for j in range(1, 13) for col in "ABCDEFG")
        w, h = mesure["taille"]
        return (f'<section><h2>{escape(nom)} · {w} × {h}</h2><div><img src="{escape(url)}" alt="{escape(nom)}">'
                f'<aside style="bottom:{bas}%">{grille}</aside></div></section>')

    page = """<!doctype html><html lang="fr"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
<title>Relecture de la première carte</title><style>
body{margin:2em auto;padding:0 16px;max-width:925px;background:#102d38;color:#fcf4da;font:16px/1.5 system-ui}
main{display:flex;gap:3%;justify-content:center}section{width:47%;max-width:42vh}img{width:100%;display:block}
h2{font-size:clamp(12px,1.9vw,17px)}div{position:relative}aside{display:none;position:absolute;inset:13% 0 12%;
grid-template-columns:repeat(7,1fr);grid-template-rows:repeat(12,1fr)}input:checked~main aside{display:grid}
i{border:.5px solid #fff4}.vide{background:#ff980544;outline:1px solid #f07900}label{cursor:pointer}
</style><h1>Première carte</h1><p>Depuis l’entrée, vérifier que l’axe du parc monte vers le haut à droite.
Comparer le relief, les silhouettes, la circulation et les accès.
Le quadrillage signale les surfaces peu contrastées. Une route ou un bassin peuvent légitimement rester dégagés.</p>
<input id="c" type="checkbox"> <label for="c">Afficher les zones à examiner</label><main>"""
    page += vue("Snowlift Valley", reference, resultat["reference"], 12)
    page += vue("Ouverture", fichier, resultat["jeu"], 30 if mini else 12)
    (dossier / "premiere-image.html").write_text(page + "</main></html>", encoding="utf-8")
    return resultat


def controle():
    try:
        examiner(REFERENCE)
    except Refus as exc:
        return exc.defauts
    return []


if __name__ == "__main__":
    import argparse
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("capture", type=Path)
    parser.add_argument("--mini", action="store_true")
    args = parser.parse_args()
    comparer(args.capture, args.mini)
    print(args.capture.parent / "premiere-image.html")
