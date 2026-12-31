"""Compositions de départ : une par milieu, prêtes pour n'importe quelle carte.

python compositions.py                 vérifie toutes les compositions
python compositions.py MILIEU [FICHIER] écrit une composition

Une composition se lit de loin d'abord : des forêts en grandes masses, leurs lisières et leurs clairières, quelques
repères rocheux, des cultures quand le milieu s'y prête. Les bosquets, les sujets isolés et les fleurs viennent ensuite.
Écriture courte des listes : « modèle:poids*taille », le poids et la taille valent 1 par défaut."""
import copy
import json
from pathlib import Path
import sys

KIT = Path(__file__).resolve().parent

# Quel milieu pour quelle palette de jeu. Le concept peut en choisir un autre avec ambiance.paysage.
PALETTES = dict(foret="tempere", ferme="campagne", fete="jardin", lagon="lagon", desert="desert", neige="neige")
LISTES = ("coeur", "lisiere", "tapis", "roches", "culture", "isoles", "raccord", "bois", "oree", "sousBois", "recettes")
ROLES = ("feuillage", "feuillage2", "feuillage3", "palme", "plumet", "tronc", "tronc_clair", "marque", "roche", "cassure", "mousse", "herbe", "couvre_sol", "fleur", "succulente", "bois_mort")


def liste(texte):
    sortie = []
    for mot in texte.split():
        nom, _, reste = mot.partition(":")
        poids, _, taille = (reste or "1").partition("*")
        q = dict(m=nom, poids=float(poids))
        if taille:
            q["taille"] = float(taille)
        sortie.append(q)
    return sortie


def etendre(q):
    return {k: liste(v) if k in LISTES and isinstance(v, str) else v for k, v in q.items()}


def recette(ident, rmin, rmax, **q):
    return etendre(dict(id=ident, rayonMin=rmin, rayonMax=rmax, **q))


# ---------------------------------------------------------------- recettes communes
def repere(modeles, blocs, arbres="", sol="", n=5, **q):
    """un grand rocher et ce qui l'entoure : on le reconnaît de loin et il sépare deux côtés de la carte"""
    return recette("repere", 6.5, 8.5, reperes=n, coeur=modeles, roches=blocs, rochesMin=3, rochesMax=6, lisiere=arbres, tapis=sol, semis=.06, allonge=1.25, espace=.8, **{**dict(presDe=7, loinDe=70, ecart=46), **q})


def chaos(blocs, sol, arbres="", **q):
    return recette("chaos", 4, 7.5, roches=blocs, rochesMin=5, rochesMax=9, coeur=arbres, tapis=sol, semis=.1, allonge=1.8, rare=True, **q)


def champ(ident, culture, rmin=10, rmax=15, rangs=1.32, allonge=1.5, **q):
    return recette(ident, rmin, rmax, culture=culture, rangs=rangs, allonge=allonge, rare=True, **q)


def bosquet(ident, coeur, lisiere, sol, rmin=3.5, rmax=6.5, **q):
    return recette(ident, rmin, rmax, coeur=coeur, lisiere=lisiere, tapis=sol, **{**dict(semis=.12, espace=.74, allonge=1.5), **q})


def nappe(ident, sol, rmin=3.5, rmax=7, semis=.2, allonge=1.9, **q):
    return recette(ident, rmin, rmax, tapis=sol, semis=semis, allonge=allonge, **q)


# ---------------------------------------------------------------- secteurs : les mêmes places pour toutes les cartes
# nom, x, z, portée, part de forêt, prairie, lande, angle
PLACES = (("entree", 0, -50, 26, .14, .60, .12, 0), ("ouest", -56, 22, 38, .52, .34, .12, 14), ("coeur", 3, 56, 24, .12, .55, .12, 0),
          ("est", 62, 28, 38, .40, .42, .14, -8), ("nord-ouest", -52, 98, 36, .74, .22, .10, 18), ("nord", 26, 138, 36, .55, .32, .22, -12),
          ("arriere", 0, 214, 72, .80, .24, .14, 6), ("vallee", -4, -150, 74, .60, .40, .12, -6))


def secteurs(defaut, **propres):
    sortie = []
    for ident, x, z, portee, foret, prairie, lande, angle in PLACES:
        q = dict(id=ident, nom=ident.replace("-", " ").capitalize(), x=x, z=z, portee=portee, foret=foret, prairie=prairie, lande=lande, angle=angle,
                 couverture=.95, isole=.42, tailleMin=.86, tailleMax=1.16, densiteRaccord=.55)
        sortie.append(etendre({**q, **defaut, **propres.get(ident.replace("-", "_"), {})}))
    return sortie


def composer(nom, graine, teintes, sol, recettes, lieux, reliefs, **q):
    return dict(schema=1, nom=nom, graine=graine, **{**dict(maille=12, masse=34, serre=.6, variation=.15, etendueSousBois=42), **q},
                palette=[dict(role=r, tons=[c] if isinstance(c, str) else list(c)) for r, c in teintes.items()], sol=sol,
                recettes=recettes, secteurs=lieux, nappes=[], reliefs=[dict(zip(("x", "z", "largeur", "profondeur", "hauteur", "angle"), r)) for r in reliefs], poses=[], vues=[], retouches=[])


COLLINES = ((-76, 96, 56, 84, 8, 12), (52, 166, 74, 46, 9, -10), (-14, 206, 96, 46, 9, 0), (94, 34, 52, 70, 6, 10), (-84, -40, 46, 60, 5, 0))


# ---------------------------------------------------------------- milieux
def tempere():
    """forêt mêlée : feuillus, épicéas en nappes, bouleaux en lisière, rochers moussus"""
    sol = "graminee-b:2.4 fleurs-a:1.6 fougere-a:1 tapis-b:.8"
    r = [repere("massif-c:1 massif-a:.8 massif-b:.7", "bloc-a:2 bloc-b:2 dalle-a:1 eboulis-a:1", "epicea-d:1 epicea-a:.6*.8 buisson-a:1", "fougere-a graminee-b"),
         chaos("bloc-a:2 bloc-b:2 bloc-c:2 eboulis-a:1 dalle-b:1", "graminee-b:2 fougere-a:1 buisson-b:.6"),
         bosquet("bouquet", "feuillu-a:2 feuillu-b:2 feuillu-e:1 feuillu-c:1", "feuillu-d:2 bouleau-c:1 buisson-a:2 fruitier-b:.7", sol),
         bosquet("boulaie", "bouleau-a:3 bouleau-b:2", "bouleau-c:2 buisson-c:1", sol, allonge=2),
         bosquet("sapiniere", "epicea-a:2 epicea-b:2 epicea-e:1", "epicea-d:2 epicea-c:1*.8", sol),
         nappe("pre-fleuri", "fleurs-a:4 graminee-b:2 tapis-b:.8 graminee-a:.6")]
    feuillus, resineux = "feuillu-a:2.4 feuillu-e:1.6 feuillu-b:2 feuillu-c:1.3", "epicea-a:2.4 epicea-b:2.4 epicea-e:1.2 epicea-c:1"
    lieux = secteurs(dict(bois=feuillus + " bouleau-a:.8 epicea-b:1 epicea-a:1", oree="feuillu-d:2 bouleau-c:1.4 bouleau-b:1 feuillu-c:.8*.8 epicea-d:1 fruitier-b:.5", sousBois="buisson-a:2 buisson-c:2 buisson-b:1 fougere-a:2 laurier-b:.6",
                          recettes="bouquet:2 boulaie:1.4 pre-fleuri:2.4 chaos:.8 sapiniere:.6", isoles="feuillu-d:1.4 bouleau-b:1 bloc-c:1 buisson-a:1.4 feuillu-c:1 bloc-b:.8", raccord="graminee-b:2.4 fleurs-a:1.4 fougere-a:1 buisson-b:.7"),
                     ouest=dict(bois=resineux + " feuillu-b:.6"), nord_ouest=dict(bois=resineux, oree="epicea-d:3 epicea-c:1*.8 bouleau-c:1 bouleau-b:.7"),
                     arriere=dict(bois=resineux + " feuillu-e:.8 feuillu-a:.8"), nord=dict(recettes="sapiniere:1.4 chaos:1.6 pre-fleuri:1.6 boulaie:1"))
    return composer("Forêt mêlée", 4117, dict(feuillage="#5FA24A", feuillage2="#3F8450", feuillage3="#A5BE58", palme="#6FA84C", plumet="#F2C4CF", tronc="#8A6248", tronc_clair="#EFE9DC", marque="#4E4640",
                    roche="#A8A79F", cassure="#CDCBC0", mousse="#7FA653", herbe="#C6C46A", couvre_sol="#8C76C4", fleur="#F4CE4B", succulente="#7E9C6A", bois_mort="#A58A70"),
                    dict(prairie="#A6CB62", lande="#C9CF83", nappe="#5DB4CB", nappe2="#3E90AE", rive="#D9D3AE", sousBois=.34, lisiere=2.2), r, lieux, COLLINES)


def campagne():
    """bocage : champs en rangs, haies, vergers en fleurs, petits bois de chênes"""
    c = tempere()
    r = [repere("massif-c", "bloc-a:2 bloc-c:2 bloc-b:1", "feuillu-d:1 buisson-a:1", "fleurs-a graminee-b", n=3),
         champ("labour", "rang-a:2 rang-b:2 rang-c:1"), champ("moisson", "graminee-a:2*.9 graminee-b:2*1.2", rangs=.95, troncon=1.0, rmin=8, rmax=12),
         bosquet("verger", "fruitier-a:3 fruitier-b:2 feuillu-d:1", "fruitier-b:2 buisson-c:1", "fleurs-a:3 graminee-b:2", espace=1.05),
         bosquet("haie", "feuillu-c:2*.85 feuillu-d:2 feuillu-b:1*.8", "buisson-a:2 buisson-c:2 laurier-a:1", "graminee-b:2 fleurs-a:2", rmin=3, rmax=6, allonge=3.4),
         nappe("pre-fleuri", "fleurs-a:4 graminee-b:2 graminee-a:1")]
    lieux = secteurs(dict(foret=.2, bois="feuillu-a:3 feuillu-e:2 feuillu-b:2 feuillu-c:1.4 bouleau-a:.7", oree="feuillu-d:2 fruitier-b:1 bouleau-c:1 feuillu-c:1*.8", sousBois="buisson-a:2 buisson-c:2 laurier-a:1 fougere-a:1",
                          recettes="labour:1.6 moisson:1.2 verger:1.6 haie:2 pre-fleuri:1.6", isoles="feuillu-e:1 feuillu-d:1.4 fruitier-a:1 buisson-a:1.4 bloc-c:.5", raccord="graminee-b:2 fleurs-a:2 buisson-c:.8", couverture=.9),
                     entree=dict(foret=.1), coeur=dict(foret=.08, recettes="verger:2 haie:2 pre-fleuri:2 labour:.8"), nord_ouest=dict(foret=.55), arriere=dict(foret=.62), vallee=dict(foret=.36), nord=dict(foret=.34))
    c.update(nom="Bocage", graine=5231, recettes=r, secteurs=lieux)
    c["palette"] = [dict(q, tons={"couvre_sol": ["#E3B84A"], "feuillage": ["#6FA845"], "feuillage3": ["#9DBE5A"], "plumet": ["#F6CBD6"], "herbe": ["#E2C766"]}.get(q["role"], q["tons"])) for q in c["palette"]]
    c["sol"].update(prairie="#B4D069", lande="#DDD38A")
    return c


def jardin():
    """parc de fête : grands arbres d'ornement, massifs fleuris, bosquets en fleurs"""
    c = tempere()
    r = [repere("massif-c", "bloc-c:2 bloc-b:1", "fruitier-b:1 laurier-a:2", "fleurs-a tapis-b", n=3),
         chaos("bloc-c:2 bloc-b:2 eboulis-a:1", "fleurs-a:2 tapis-b:1 buisson-b:.6"),
         bosquet("cerisaie", "fruitier-a:3 fruitier-b:2", "laurier-a:2 buisson-c:1 fruitier-b:1", "fleurs-a:3 tapis-b:2", espace=.9),
         bosquet("bouquet", "feuillu-a:2 feuillu-e:2 feuillu-b:2", "feuillu-d:2 laurier-a:1 fruitier-b:1", "fleurs-a:2 graminee-b:2"),
         nappe("parterre", "tapis-a:3 tapis-c:2 fleurs-a:3 laurier-b:1", semis=.24)]
    lieux = secteurs(dict(bois="feuillu-a:2.4 feuillu-e:2 feuillu-b:2 feuillu-c:1.6 fruitier-a:1 bouleau-a:.8", oree="fruitier-a:1.4 fruitier-b:2 feuillu-d:2 bouleau-c:1", sousBois="laurier-a:2 laurier-b:1 buisson-c:2 buisson-a:1",
                          recettes="cerisaie:2 bouquet:1.6 parterre:2.4 chaos:.6", isoles="fruitier-a:1.4 feuillu-d:1.4 laurier-a:1.4 bloc-c:.6", raccord="graminee-b:1.6 fleurs-a:2 tapis-b:1.2 laurier-b:.6"))
    c.update(nom="Parc fleuri", graine=6043, recettes=r, secteurs=lieux)
    c["palette"] = [dict(q, tons={"plumet": ["#F3A9C4"], "fleur": ["#F6B73E"], "couvre_sol": ["#B07BD6"], "feuillage": ["#63AD55"]}.get(q["role"], q["tons"])) for q in c["palette"]]
    return c


def montagne():
    """versant alpin : pessière serrée, mélèzes clairs, éboulis et falaises"""
    sol = "graminee-b:2.4 fougere-a:1.4 fleurs-a:1.2 buisson-b:.8"
    r = [repere("massif-a:2 massif-b:2", "dent-b:1 bloc-a:2 dalle-a:1 eboulis-a:2", "epicea-d:2 epicea-c:1*.8", "graminee-b buisson-b", n=8, ecart=36),
         chaos("dent-a:1 dent-b:1 bloc-a:2 bloc-b:2 eboulis-a:2 dalle-b:1", "graminee-a:2 buisson-b:1", "epicea-d:1"),
         bosquet("sapiniere", "epicea-a:2 epicea-b:2.4 epicea-e:1.4 epicea-c:1", "epicea-d:3 epicea-c:1*.75", sol, allonge=1.8),
         bosquet("boulaie", "bouleau-a:3 bouleau-b:2", "bouleau-c:2 epicea-d:1", sol, allonge=2), nappe("alpage", "graminee-b:3 fleurs-a:3 graminee-a:1")]
    resineux = "epicea-a:2.4 epicea-b:2.6 epicea-e:1.6 epicea-c:1.2"
    lieux = secteurs(dict(bois=resineux, oree="epicea-d:3 epicea-c:1*.8 bouleau-c:1 bouleau-b:.8", sousBois="buisson-b:2 fougere-a:2 bloc-c:.6 buisson-a:1", recettes="sapiniere:2 boulaie:1 alpage:2.4 chaos:1.4",
                          isoles="epicea-d:2 epicea-a:1 bloc-c:1.4 bloc-b:1 bouleau-b:.7", raccord="graminee-b:2.4 fleurs-a:1.2 buisson-b:1", tailleMin=.84, tailleMax=1.24),
                     est=dict(bois=resineux + " bouleau-a:2 bouleau-b:1.4"), nord=dict(foret=.42, recettes="chaos:3 sapiniere:1.6 alpage:2"))
    return composer("Versant alpin", 918, dict(feuillage="#4C8A5A", feuillage2="#7FAE52", feuillage3="#B4C35E", palme="#7FA64A", plumet="#E3A25A", tronc="#8A6248", tronc_clair="#EFEDE4", marque="#4E4640",
                    roche="#A3A5A6", cassure="#CFD0CC", mousse="#86A75A", herbe="#C9BE72", couvre_sol="#8C76B4", fleur="#F0C445", succulente="#7E9C6A", bois_mort="#A58A70"),
                    dict(prairie="#A9C86B", lande="#C2BE8B", nappe="#6FB6C4", nappe2="#4E93AE", rive="#D8D3BF", sousBois=.34, lisiere=2.2), r, lieux,
                    ((-70, 60, 54, 116, 11, 6), (-20, 160, 90, 50, 13, -8), (84, 16, 56, 78, 7, 10), (50, 168, 66, 50, 10, 20)))


def neige():
    """domaine enneigé : sapins chargés en masses, dômes et blocs coiffés de neige. Le rôle « mousse » porte la neige."""
    r = [repere("massif-c:3 massif-a:1 massif-b:1", "bloc-c:3 bloc-b:2 bloc-a:1", "sapin-neige-d:2 sapin-neige-c:1*.8", "", n=7, ecart=38),
         chaos("bloc-c:3 bloc-b:2 bloc-a:2 dent-b:1 dalle-b:1", "bloc-c:1*.4 bloc-c:1*.3", "sapin-neige-d:1"),
         bosquet("sapiniere", "sapin-neige-a:2.4 sapin-neige-b:2 sapin-neige-c:1.4", "sapin-neige-d:3 sapin-neige-c:1*.75", "bloc-c:1*.35 bloc-c:1*.25", semis=.03, allonge=1.8),
         nappe("congere", "bloc-c:2*.35 bloc-c:2*.25 bloc-c:1*.5", semis=.035)]
    sapins = "sapin-neige-a:2.6 sapin-neige-b:2.4 sapin-neige-c:1.8"
    lieux = secteurs(dict(bois=sapins, oree="sapin-neige-d:3 sapin-neige-c:1.4*.8 sapin-neige-a:1*.7", sousBois="bloc-c:1*.4 bloc-c:1*.3 bloc-b:.5*.6", recettes="sapiniere:2.4 congere:1.6 chaos:1.2",
                          isoles="sapin-neige-d:2 sapin-neige-a:1 bloc-c:1.4 bloc-b:1 bloc-c:1*.6", raccord="bloc-c:1*.28 bloc-c:1*.2 bloc-c:.6*.4", prairie=0, lande=0, densiteRaccord=.12, tailleMin=.84, tailleMax=1.24))
    return composer("Domaine enneigé", 2207, dict(feuillage="#2F7466", feuillage2="#3C8573", feuillage3="#7FA79A", palme="#4C8F7C", plumet="#E9F0F6", tronc="#7A5A48", tronc_clair="#DAD9D6", marque="#54504C",
                    roche="#7F8C9F", cassure="#A9B5C4", mousse=("#B9CBE0", "#DCE7F2", "#F4F8FC", "#FFFFFF"), herbe="#C9D6E0", couvre_sol="#C7D6E8", fleur="#E8EEF5", succulente="#7FA79A", bois_mort="#8E7A6A"),
                    dict(prairie="", lande="", nappe="#A9D3E6", nappe2="#86BDD8", rive="#EAF1F7", sousBois=.16, lisiere=2.0), r, lieux, COLLINES, serre=.62)


def mediterranee():
    """plateau de Provence : champs de lavande en rangs, oliveraies, pinède de parasols, cyprès dressés, calcaire clair"""
    garrigue = "graminee-a:1.6 graminee-b:2 tapis-b:1.4 fleurs-a:1.2 buisson-b:.7"
    r = [repere("massif-a:2 massif-b:1.4 massif-c:.7", "dalle-a:2 dalle-b:1 bloc-a:2 eboulis-a:1", "pin-c:1 cypres-d:1.4 buisson-a:1", "graminee-a tapis-b", n=5),
         chaos("dalle-a:2 dalle-b:2 bloc-b:2 eboulis-a:2 bloc-a:1", garrigue, "pin-c:1 cypres-d:1"),
         champ("lavande", "rang-a:2 rang-b:2 rang-c:1", 9, 17),
         bosquet("oliveraie", "olivier-a:2.4 olivier-b:2 olivier-c:1.4", "olivier-d:2 olivier-b:1*.8 buisson-b:1", garrigue, 4.5, 8, espace=.98, allonge=1.6),
         bosquet("cypres", "cypres-a:3 cypres-b:2", "cypres-c:1.6 cypres-d:2", garrigue, 2.6, 4.6, espace=1.3, allonge=3),
         bosquet("pinede", "pin-parasol-a:2 pin-parasol-b:1.6 pin-parasol-d:1.6 pin-a:1", "pin-parasol-c:2 pin-c:1.4 pin-b:1 laurier-a:1", garrigue),
         nappe("lavandes-libres", "tapis-a:3 tapis-c:2 tapis-b:2 graminee-b:2", semis=.26), nappe("garrigue", garrigue + " laurier-b:.6", semis=.18)]
    pins = "pin-parasol-a:2*.88 pin-parasol-b:1.4*.9 pin-parasol-d:2*.9 pin-a:2 pin-b:1.6"
    lieux = secteurs(dict(bois=pins + " feuillu-c:1 cypres-a:.8", oree="pin-parasol-c:2 pin-c:2 pin-b:1 olivier-d:1.4 cypres-c:1 cypres-d:1 olivier-b:.8", sousBois="buisson-a:2 buisson-b:2 laurier-a:1.6 graminee-a:1 agave-a:.4",
                          recettes="oliveraie:2 cypres:1.4 pinede:1 garrigue:2 lavandes-libres:1.6 lavande:.6 chaos:.9", isoles="olivier-a:1.4 cypres-a:1.4 cypres-c:1 pin-c:1 bloc-b:1 laurier-a:1 bloc-c:.6",
                          raccord="graminee-b:2 graminee-a:1 tapis-b:1.6 fleurs-a:1 buisson-b:.8", couverture=.88),
                     entree=dict(foret=.12, recettes="oliveraie:1.6 cypres:1.6 lavandes-libres:2 garrigue:1.4 lavande:.9"),
                     ouest=dict(foret=.22, recettes="lavande:4 cypres:1.4 oliveraie:1 lavandes-libres:1 garrigue:.8", couverture=1, angle=12),
                     coeur=dict(foret=.10), est=dict(foret=.26, bois="feuillu-c:2 pin-a:1.6 pin-b:1.4 pin-parasol-d:1.4 olivier-c:1", recettes="oliveraie:4 cypres:1.4 garrigue:1.2 lavande:1 chaos:.8", couverture=.96),
                     nord=dict(foret=.46, recettes="chaos:1.8 garrigue:2 pinede:1.4 lavande:1.2 cypres:1"), nord_ouest=dict(foret=.66), arriere=dict(foret=.74), vallee=dict(foret=.50, recettes="lavande:1.6 oliveraie:2 garrigue:1.6 cypres:1"))
    return composer("Plateau de Provence", 7411, dict(feuillage="#74A04C", feuillage2="#477A50", feuillage3="#A3B78A", palme="#7FA64A", plumet="#D9A7DE", tronc="#95684B", tronc_clair="#E9E0CC", marque="#5E4A3C",
                    roche="#D3C6A6", cassure="#F0E6CB", mousse="#9DB062", herbe="#E0CB7C", couvre_sol="#8D66CC", fleur="#F4CB45", succulente="#8AAE8C", bois_mort="#BBA084"),
                    dict(prairie="#BCC96F", lande="#DECB8C", nappe="#7FB9BE", nappe2="#5A98A6", rive="#E6DAB8", sousBois=.30, lisiere=2.2), r, lieux, COLLINES)


def lagon():
    """rivage tropical : palmeraies denses, fougères, pins de bord de mer, roches claires"""
    sol = "fougere-a:2.4 graminee-b:2 fleurs-a:1 tapis-b:.6"
    r = [repere("massif-c:1.4 massif-b:1 massif-a:1", "bloc-a:2 bloc-c:2 dalle-a:1", "palmier-d:1.4 buisson-c:1 laurier-a:1", "fougere-a graminee-b", n=5),
         chaos("bloc-c:2 bloc-a:1 dalle-b:2 eboulis-a:2", sol, "palmier-d:1"),
         bosquet("palmeraie", "palmier-a:2.4 palmier-b:2 palmier-c:1.4", "palmier-d:2 laurier-a:1 buisson-c:1", sol, espace=.62),
         bosquet("pinede", "pin-parasol-a:2 pin-parasol-b:2 pin-parasol-d:1", "pin-parasol-c:2 tamaris-b:1 laurier-a:1", sol),
         bosquet("tamaris", "tamaris-a:2 tamaris-b:2", "tamaris-c:2 laurier-b:1", sol, 2.8, 5), nappe("dune", "graminee-a:3 graminee-b:2 fleurs-a:1.4 agave-a:.5")]
    lieux = secteurs(dict(bois="palmier-a:2.4 palmier-b:2.2 palmier-c:1.4 palmier-d:1 feuillu-a:1.4 feuillu-c:1.2", oree="palmier-d:2 tamaris-c:1 pin-parasol-c:1.4 feuillu-d:1.4 palmier-a:1*.7", sousBois="fougere-a:3 buisson-c:2 laurier-a:1.6 buisson-a:1",
                          recettes="palmeraie:3 pinede:1 tamaris:1.4 dune:2 chaos:.9", isoles="palmier-a:1.6 palmier-d:1.4 laurier-a:1 bloc-c:1 tamaris-c:.8", raccord="graminee-b:2 graminee-a:1 fougere-a:1.4 fleurs-a:1"),
                     nord=dict(bois="pin-parasol-a:2 pin-parasol-d:2 palmier-a:1.4 pin-a:1 feuillu-c:1"), arriere=dict(bois="feuillu-a:2 feuillu-e:2 feuillu-c:1.6 palmier-a:2 palmier-b:1.6"))
    return composer("Rivage tropical", 3390, dict(feuillage="#4FAE62", feuillage2="#2F9160", feuillage3="#9CC27A", palme="#56B45A", plumet="#F0A9B8", tronc="#A9785A", tronc_clair="#EFE6D8", marque="#7B5A48",
                    roche="#C9C0AE", cassure="#EAE3D2", mousse="#7DB95E", herbe="#D8D07C", couvre_sol="#E889A4", fleur="#FFC94F", succulente="#6FB7A4", bois_mort="#B59A7E"),
                    dict(prairie="#A9D46A", lande="#EAD99B", nappe="#4FC7D8", nappe2="#2FA3C4", rive="#F2E3B4", sousBois=.32, lisiere=2.2), r, lieux, COLLINES)


def desert():
    """canyon : grands reliefs ocre, oasis de palmiers, cactus et agaves en groupes"""
    sol = "graminee-a:2 graminee-b:1.6 agave-a:1 cactus-b:.8"
    r = [repere("massif-a:2.4 massif-b:2", "dent-a:1 bloc-a:2 dalle-a:2 eboulis-a:1", "cactus-a:1 agave-a:1", "graminee-a agave-a", n=11, ecart=32),
         chaos("dalle-a:2 dalle-b:2 bloc-a:2 bloc-b:1 eboulis-a:2 dent-b:1", sol, "cactus-a:1"),
         bosquet("oasis", "palmier-a:2.4 palmier-c:2 palmier-b:1.6", "palmier-d:2 tamaris-b:1 laurier-a:1", "graminee-b:3 fougere-a:1 fleurs-a:1", espace=.66),
         bosquet("epineux", "tamaris-a:2 pin-parasol-b:1.4 pin-b:1.4", "tamaris-c:1.4 pin-c:1 buisson-b:1", sol),
         nappe("cactees", "cactus-a:2 cactus-b:2 agave-a:2 agave-b:1 graminee-a:2", semis=.16), nappe("steppe", "graminee-a:4 graminee-b:3 fleurs-a:1 agave-a:.6", semis=.2)]
    lieux = secteurs(dict(foret=.14, bois="pin-parasol-b:2 tamaris-a:2 pin-b:1.6 pin-parasol-d:1.4 palmier-c:1", oree="tamaris-c:2 pin-c:1.4 palmier-d:1.4 cactus-a:1", sousBois="buisson-b:2 agave-a:1.4 graminee-a:2 cactus-b:1",
                          recettes="cactees:2.4 steppe:2.4 chaos:1.8 oasis:1.2 epineux:1.4", isoles="cactus-a:2 agave-b:1 bloc-a:1.4 bloc-b:1 palmier-a:.8 dent-b:.8", raccord="graminee-a:2 graminee-b:1.6 agave-a:.8 cactus-b:.6", couverture=1, isole=.5, prairie=.12, lande=.40),
                     nord_ouest=dict(foret=.26), arriere=dict(foret=.24), vallee=dict(foret=.22), coeur=dict(foret=.06))
    return composer("Canyon ocre", 8125, dict(feuillage="#8FA85A", feuillage2="#6E9358", feuillage3="#B4B982", palme="#6FA652", plumet="#EFA98A", tronc="#A2745A", tronc_clair="#EFE0C6", marque="#7A5442",
                    roche="#D08E5E", cassure="#EDBE8C", mousse="#E3AE74", herbe="#E6CC82", couvre_sol="#D07FA0", fleur="#FF8F6B", succulente="#6FA585", bois_mort="#BE9A78"),
                    dict(prairie="#D9BE74", lande="#F1D49A", nappe="#4FC2B8", nappe2="#339E9E", rive="#F4DEAE", sousBois=.18, lisiere=2.2), r, lieux, COLLINES, masse=26)


MILIEUX = dict(tempere=tempere, campagne=campagne, jardin=jardin, montagne=montagne, neige=neige, mediterranee=mediterranee, lagon=lagon, desert=desert)


def composition(milieu):
    if milieu not in MILIEUX:
        raise ValueError(f"Milieu inconnu · {milieu} · choisir parmi {', '.join(MILIEUX)}")
    return copy.deepcopy(MILIEUX[milieu]())


# ---------------------------------------------------------------- ce qu'une composition doit tenir
def defauts(conf):
    """Repérer avant Unity ce qui donnerait un décor vide, répété ou tamponné. Le jeu compilé mesure ensuite le résultat."""
    biblio = {m["id"]: m for m in json.loads((KIT / "bibliotheque.json").read_text(encoding="utf-8"))["modeles"]}
    d = []
    arbres = lambda q: {p["m"] for p in q if biblio.get(p["m"], {}).get("strate") == "arbre"}
    grands = [s for s in conf.get("secteurs", []) if s.get("foret", 0) >= .3]
    if len(grands) < 2 and conf.get("nom") != "Canyon ocre":
        d.append("moins de deux secteurs boisés : la carte n'a aucune vraie forêt")
    for s in conf.get("secteurs", []):
        if s.get("foret", 0) > 0 and len(arbres(s.get("bois", []))) < 3:
            d.append(f"secteur {s['id']} · une forêt demande au moins trois modèles d'arbres différents")
        if s.get("foret", 0) > 0 and len(s.get("oree", [])) < 2:
            d.append(f"secteur {s['id']} · forêt sans lisière")
        if s.get("couverture", .6) < .5 and s.get("foret", 0) < .3:
            d.append(f"secteur {s['id']} · presque rien n'y pousse")
    reperes = sum(r.get("reperes", 0) for r in conf.get("recettes", []))
    if reperes < 3:
        d.append(f"{reperes} repère(s) lointain(s), trois attendus : une recette avec « reperes »")
    comptes = {}
    for p in conf.get("poses", []):
        if p.get("m"):
            comptes[p["m"]] = comptes.get(p["m"], 0) + 1
    d += [f"{m} posé {n} fois à la main : c'est un tampon, en faire une recette" for m, n in comptes.items() if n > 3]
    memes = {}
    for r in conf.get("recettes", []):
        contenu = json.dumps({k: v for k, v in r.items() if k != "id"}, sort_keys=True)
        if contenu in memes:
            d.append(f"recettes {memes[contenu]} et {r['id']} · même contenu sous deux noms")
        memes.setdefault(contenu, r["id"])
        if r.get("rangs") and len(r.get("culture", [])) < 2:
            d.append(f"champ {r['id']} · un seul modèle de rang se répète")
    return d


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    if len(sys.argv) > 1:
        texte = json.dumps(composition(sys.argv[1]), ensure_ascii=False, indent=1) + "\n"
        Path(sys.argv[2]).write_text(texte, encoding="utf-8") if len(sys.argv) > 2 else print(texte)
    else:
        from installer import verifier_recette
        fautes = 0
        for nom in MILIEUX:
            conf = composition(nom)
            verifier_recette(conf)
            d = defauts(conf)
            fautes += len(d)
            print(f"{nom} · {conf['nom']} · " + ("prêt" if not d else " · ".join(d)))
        sys.exit(1 if fautes else 0)
