"""Témoin indépendant de Blender, à lancer sur le dossier Fabrique/fiches."""
from pathlib import Path
import json
import math
import sys


def mesurer(place):
    def distance(a,b):
        if not a or not b:
            raise ValueError("Repère absent")
        return math.dist(a[-3:], b[:3])
    return [distance(place['access'],place['ride']),distance(place['ride'],place['leave'])]


def verifier(racine):
    # Même sommet transcrit via deux arrondis différents.
    p=dict(access=[.01,0,0],ride=[0,0,0,0,1,0],leave=[0,1,0])
    assert mesurer(p)==[.01,0.]
    p["access"][-3:]=p["ride"][:3]
    assert mesurer(p)==[0.,0.]
    total=0
    for fichier in sorted(racine.glob("*.json")):
        ecarts=[]
        for niveau in json.loads(fichier.read_text(encoding="utf-8-sig")).get("niveaux",{}).values():
            for place in niveau.get("places",[]):
                if isinstance(place,dict) and place.get("mode")=="grimpe":
                    ecarts.extend(mesurer(place))
        if ecarts:
            print(fichier.stem, len(ecarts), sum(e>1.e-6 for e in ecarts),round(max(ecarts),5))
            total+=len(ecarts)
            if max(ecarts)>.010001:
                raise ValueError(fichier.name+" : écart au-delà du centimètre")
    if total==0:
        raise ValueError("Aucune voie de grimpe à tester")


if __name__=="__main__":
    verifier(Path(sys.argv[1]))
