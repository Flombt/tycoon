"""Rejouer les deux ordres d’embarquement sans modifier le parc.

Depuis la racine du kit fdbacaab, passer en argument le Site.json produit.
Le résultat dépend des prix, des temps de cycle et de la géométrie.
"""
import hashlib
import json
import subprocess
import sys
import tempfile
from pathlib import Path


def source():
    banc = Path("IDLE_GAME_FACTORY/banc")
    text = (banc / "Epreuves.cs").read_text(encoding="utf-8-sig")
    # Conserver le scénario d’origine, les deux reprises, le délai et les assertions.
    start = text.index("// Départ et fin")
    end = text.index("// Fichiers :", start)
    check = text[:text.index("// Chaque niveau")] + text[start:end]
    check = check.replace("false, true", "true")
    check = check.replace("sim.Changed += Sale;", """sim.Changed += Sale;
            sim.Changed += e => {
                if(e.Kind == ParkEventKind.Started && s.facilities[e.Index].id == "orbite")
                    Console.WriteLine($"{sim.Tick} {sim.Visitors.Count(v=>v.goal==e.Index && v.phase==Phase.Ride)}");
            };""")
    check = check.replace("string id = full", """
        Console.WriteLine($"fin {sim.Tick} {seen} {served} {sim.State.returned} {string.Join(",",sim.Visitors.Where(v=>v.car==ParkSession.Excursion).Select(v=>v.id))}");
        string id = full""")
    return check + "return new {defauts,mesures}; }}", banc


def main():
    site = Path(sys.argv[1])
    spec = json.loads(site.read_text(encoding="utf-8-sig"))
    print("Site SHA256", hashlib.sha256(site.read_bytes()).hexdigest())
    ride = next(f for f in spec["facilities"] if f["id"] == "orbite")
    check, banc = source()
    core = Path(sys.argv[2] if len(sys.argv)>2 else "MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Core").resolve()
    with tempfile.TemporaryDirectory(dir=site.parent) as temp:
        t = Path(temp).resolve()
        (t / "Epreuves.cs").write_text(check, encoding="utf-8")
        (t / "Banc.cs").write_bytes((banc / "Banc.cs").read_bytes())
        (t / "banc.csproj").write_bytes((banc / "banc.csproj").read_bytes())
        subprocess.run(["dotnet", "build", str(t / "banc.csproj"), "-c", "Release", "-v", "q",
                        f"-p:Sorties={t.as_posix()}/", f"-p:Core={core.as_posix()}/"], check=True)
        for tri in (False, True):
            for level in ride["levels"]:
                p = level["places"]
                k = len(p)
                assert [*range(k)] == sorted(q["lane"] for q in p)
                p.sort(key=lambda q: q["lane"])
                if tri:
                    p.sort(key=lambda q: min(q["lane"], k - 1 - q["lane"]), reverse=True)
            data = t / "Site.json"
            data.write_text(json.dumps(spec), encoding="utf-8")
            cmd = ["dotnet", str(t / "bin/banc.dll"), "eprouver", str(data)]
            a, b = [subprocess.check_output(cmd).decode("utf-8") for _ in range(2)]
            assert a == b, "Rejeu non déterministe"
            logs = a.splitlines()
            waves = [list(map(int, x.split())) for x in logs[:-2]]
            print("éloignées d’abord" if tri else "angulaire", "premier départ", waves[0],
                  "départs", len(waves), "min/max", min(q[1] for q in waves),
                  max(q[1] for q in waves), logs[-2], json.loads(logs[-1]))
            if tri:
                assert not json.loads(logs[-1])["defauts"], "Retour incomplet"


if __name__ == "__main__":
    main()