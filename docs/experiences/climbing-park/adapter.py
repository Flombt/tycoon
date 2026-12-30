"""Adaptation de la copie embarquée, exécuter avant la première compilation."""
from pathlib import Path
import sys
import json

src=Path(__file__).resolve().parent
repo=src.parents[2]
sys.path.insert(0,str(repo/"IDLE_GAME_FACTORY"))
from usine import unity
jeu=repo/"Futurs_jeux/climbing-park"
fab=jeu/"Fabrique"

def adapter(fichier,cible,ajout):
    texte=fichier.read_text(encoding="utf-8-sig")
    if ajout in texte:
        return
    if texte.count(cible)!=1:
        raise ValueError(f"Version incompatible : {fichier.name}")
    # Les empreintes natives ne suivent que le paquet source commun.
    from usine.chaine import Production
    p=Production(jeu)
    # Les ajouts limités à PARK_REVIEW ne sont pas compilés dans le lecteur final.
    etapes=("compilation",) if fichier.name=="ParkReview.cs" else ("compilation","revue","livraison")
    for nom in etapes:
        if nom in p.etat["etapes"]:
            p.noter(nom,"à refaire",titre="Adaptation du paquet du jeu")
    fichier.write_text(texte.replace(cible,ajout),encoding="utf8")

def preparer():
    concept=json.loads((fab/"concept.json").read_text(encoding="utf8"))
    if concept["id"]!="climbing-park" or concept!=json.loads((src/"concept.json").read_text(encoding="utf8")):
        raise ValueError("Autre concept")
    unity.preparer(concept,jeu)
    paquet=jeu/unity.PAQUET
    ancre='string pose = p?.pose ?? "debout";'
    adapter(paquet/"Core/ParkSession.Visitors.cs",ancre,ancre+"""
                    if (p?.mode == "grimpe")
                    {
                        // La tangente devient latérale au relais. Rester face aux prises.
                        pose = ((int)(d / .42f) & 1) == 0 ? "grimpe_a" : "grimpe_b";
                        return new Stance(l.At(d), Compass(p.cap), pose, false);
                    }""")
    revue=paquet/"Park/ParkReview.cs"
    # CloseSheet attend 120 ms avant de révéler le socle de navigation.
    ancre='yield return TapReview("facilities");'
    adapter(revue,ancre,"""float limite = Time.realtimeSinceStartup + 3f;
            while (Find("facilities") == null && Time.realtimeSinceStartup < limite) yield return null;
            yield return TapReview("facilities");""")
    ancre="var choice = FirstAffordable(park);"
    adapter(revue,ancre,ancre+"""
            bool voies = Array.IndexOf(Environment.GetCommandLineArgs(), "-test-fissure") >= 0;
            if (voies)
            {
                choice = park.Quote(Upgrade.Level, 2);
                if (park.Site.facilities[2].id != "fissure" || !choice.Value.Available)
                {
                    Fault("Fissure indisponible sur profil neuf");
                    yield break;
                }
            }""")
    ancre='yield return Shot("3-premier-effet");'
    adapter(revue,ancre,ancre+"""
            if (voies)
            {
                game.Deselect();
                game.SwitchProfile();
                game.SwitchProfile();
                park = game.Session;
                if (park.Unlimited || !park.Raised(2) || park.Coins != mesure.apresEffet)
                    Fault("Reprise de la Fissure incorrecte");
                else Checked("Fissure et solde conservés entre profils");
                var enCours = new HashSet<int>();
                var sorties = new HashSet<int>();
                int max = 0, passages = 0;
                var appuis = new Dictionary<int, int>();
                bool photo = false;
                for (int t = 0; t < 180 * ParkSession.Hz; t++)
                {
                    park.Step();
                    game.World.Crowd.Capture(park);
                    int mask = 0, count = 0;
                    foreach (var v in park.Visitors)
                    {
                        if (v.goal != 1 && v.goal != 2) continue;
                        if (v.phase == Phase.Leave && enCours.Remove(v.id)) sorties.Add(v.id);
                        if (v.phase != Phase.Ride) continue;
                        if (v.goal == 2 && enCours.Add(v.id)) passages++;
                        var corps = park.Where(v);
                        if (corps.Facing.z < .99f) Fault("Dos au mur");
                        appuis.TryGetValue(v.id, out int poses);
                        appuis[v.id] = poses | (corps.Pose == "grimpe_a" ? 1 : corps.Pose == "grimpe_b" ? 2 : 0);
                        int bit = 1 << (v.goal * 4 + v.slot);
                        if (v.slot < 0 || v.slot > 1 || (mask & bit) != 0) Fault("Voie partagée");
                        mask |= bit;
                        count++;
                    }
                    max = Math.Max(count, max);
                    if (count >= 3 && !photo)
                    {
                        var mur = park.Site.facilities[2];
                        game.View.Aim(new Vector3(mur.x, 2f, mur.z), 15f, true);
                        yield return Settle();
                        yield return Shot("4-grimpe");
                        photo = true;
                    }
                    if (t % 60 == 0) yield return null;
                }
                Value("Simultanés sur quatre voies", max);
                Value("Départs Fissure", passages);
                Value("Visiteurs sortis de la Fissure", sorties.Count);
                if (!appuis.ContainsValue(3) || max < 3 || sorties.Count == 0) Fault("Cycle incomplet");
                else Checked("Appuis alternés, voies exclusives, sortie observée");
            }""")

if __name__=="__main__":
    preparer()
