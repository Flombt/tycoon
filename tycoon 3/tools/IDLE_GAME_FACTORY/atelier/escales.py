"""One original event per theme. The generator and Blender read the same brief."""
import re
from unicodedata import normalize

ICONES = ("star", "climb", "float", "fair", "cash", "flight", "flower", "harvest")

CATALOGUE = {
    "parc aquatique": dict(modele="bouees", icone="float", titre="Livraison de bouées",
                           raison="Le club de natation loue le bassin pour sa sortie."),
    "fete foraine": dict(modele="parade", icone="fair", titre="Grande parade",
                         raison="La troupe réserve la piste pour son prochain spectacle."),
    "ferme pedagogique": dict(modele="recolte", icone="harvest", titre="Jour de marché",
                              raison="La coopérative achète la récolte du jour."),
    "escalade": dict(modele="cordee", icone="climb", titre="Sortie du club",
                     raison="Le club réserve les voies et loue le matériel de sa cordée.")
}

def choix(c):
    theme = normalize("NFD", str(c.get("theme", "")).lower()).encode("ascii","ignore").decode()
    if "escalade" in theme or "via ferrata" in theme:
        theme = "escalade"
    return c.get("evenement", CATALOGUE.get(theme))

def defauts(c):
    item = choix(c)
    if not isinstance(item, dict):
        return ["Décrire un événement et son modèle dans le thème de ce jeu."]
    problems = []
    for key, low, high in (("titre", 3, 21), ("raison", 12, 80), ("modele", 2, 48)):
        if not isinstance(item.get(key), str) or not low <= len(item[key].strip()) <= high:
            problems.append(f"Événement · {key} doit faire entre {low} et {high} caractères.")
    if item.get("icone") not in ICONES:
        problems.append("Événement · pictogramme à préciser.")
    other = {v["modele"] for v in CATALOGUE.values()}
    default = choix({"theme":c.get("theme","")})
    if default and isinstance(item.get("icone"),str) and item.get("icone") in {"flight", "float", "fair", "harvest", "climb", "flower"} and item.get("icone") != default["icone"]:
        problems.append("Événement · pictogramme étranger au thème.")
    vol = re.search(r"\b(vols?|avions?|h[ée]lico\w*|ballons?|montgolfi[èe]res?|fus[ée]es?|vaisseaux?|navettes?|drones?)\b", f"{item.get('titre')} {item.get('raison')} {item.get('modele')}".casefold())      # mots entiers : « volcan » ne vole pas
    if not default and item.get("icone") == "flight" and (not vol or item.get("modele") in other):
        problems.append("Événement · prévoir un moyen de transport cohérent.")
    if isinstance(item.get("modele"),str) and item.get("modele") in other and (not default or default["modele"] != item["modele"]):
        problems.append("Événement · ce véhicule appartient à un autre univers. Choisir ou créer un modèle adapté.")
    return problems
