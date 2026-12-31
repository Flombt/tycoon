"""Rejouer les quatre voies avec une sauvegarde temporaire."""
from adapter import jeu, unity
import json
import tempfile
from pathlib import Path

with unity._tour_de_revue():
    with tempfile.TemporaryDirectory(dir=jeu/"Fabrique") as tmp:
        tempfile.tempdir=tmp
        rapport=unity._jouer(jeu/"Builds/Revue/Tycoon.exe",jeu/"Fabrique/revue-grimpe",
                              180,("-park-first-minute-only","-test-fissure"))
        print(json.dumps(rapport,ensure_ascii=False,indent=2))
        if rapport["defauts"] or not rapport["termine"] or not rapport["achat"]["verifie"] or rapport["achat"]["lieu"]!="La Fissure":
            raise SystemExit(1)
