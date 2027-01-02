"""Contrats courts de production : réutilisation exacte, diagnostics et proximité."""
import copy
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from usine import carte, chaine, economie
from usine.commun import Refus, ecrire, lire
from usine.qa3d import dossier, __main__ as outil


class Acceleration(unittest.TestCase):
    def test_entrees_commerciales(self):
        c = dict(id="parc", ambiance={"palette":"lagon"}, zones=[{}],
                 installations=[dict(id="roue", prix=10, attrait=2, emprise=[3,4], paliers=[dict(file=5)])])
        with tempfile.TemporaryDirectory() as tmp:
            p = chaine.Production.__new__(chaine.Production)
            p.d = Path(tmp); p.f = p.d / "Fabrique"; p.f.mkdir()
            p.etat = dict(etapes={"concept":dict(cle="un"),"carte":dict(cle="carte")})
            p.concept = copy.deepcopy(c)
            def cles():
                return {e:p.cle(e) for e in ("carte","modeles","sons","economie")}
            with patch.object(chaine.modeles, "attendus", return_value={"roue":"modele"}):
                avant = cles()
                p.etat["etapes"]["concept"]["cle"] = "deux"
                p.concept["installations"][0]["prix"] = 20
                p.concept["arrivees"] = {"intervalle":[3,20]}
                apres = cles()
                for e in ("carte","modeles","sons"):
                    self.assertEqual(avant[e], apres[e])
                self.assertNotEqual(avant["economie"], apres["economie"])
                p.concept["installations"][0]["emprise"] = [5,4]
                self.assertNotEqual(apres["carte"], p.cle("carte"))
                p.concept["ambiance"]["palette"] = "neige"
                self.assertNotEqual(apres["sons"], p.cle("sons"))

    def test_refus_inchange(self):
        p = chaine.Production.__new__(chaine.Production)
        p.etat = {"etapes":{"economie":{"statut":"à corriger","cle":"a",
                   "titre":"Économie non validée après 3 essai(s)", "defauts":["débit"]}}}
        with patch.object(chaine.Production,"faite",return_value=False),              patch.object(chaine.Production,"cle",return_value="a"),              patch.object(chaine.Production,"_economie") as simuler,              patch.object(chaine.Production,"noter") as noter:
            with self.assertRaisesRegex(Refus,"Économie inchangée"):
                p.executer("economie")
            simuler.assert_not_called()
            noter.assert_not_called()

    def test_stagnation(self):
        def t(n, regle="debit"):
            return {"diagnostics":[dict(regle=regle,profil="actif",installation="roue",seuil=1,ecart=n)]}
        self.assertTrue(economie.stagnation([t(1),t(2),t(2)]))
        self.assertFalse(economie.stagnation([t(3),t(2),t(1)]))
        self.assertFalse(economie.stagnation([t(1),t(2),t(3,"file")]))

    def test_voisins_par_rayons(self):
        def fiche(etendue):
            return {"footprint":[2,2],"niveaux":{"1":{"volume":[[-1,-1,-1],[1,1,1]]},
                     "5":{"volume":[[-1,-1,-1],[etendue,1,1]]}}}
        terrains = {"a":{"x":0,"z":0}, "b":{"x":2,"z":0}, "c":{"x":20,"z":0}}
        autres = {"b":fiche(1),"c":fiche(1)}
        self.assertEqual(set(dossier.voisins_possibles("a",fiche(1),autres,terrains,.1)),{"b"})
        autres["c"] = fiche(25)
        self.assertEqual(set(dossier.voisins_possibles("a",fiche(1),autres,terrains,.1)),{"b","c"})
        # Un débord diagonal peut atteindre un voisin après rotation.
        q=fiche(3); q["niveaux"]["5"]["volume"]=[[-3,0,-3],[3,1,3]]
        self.assertGreater(dossier.rayon_enveloppe(q),4)
        q["niveaux"]["5"]["mobiles"]=[dict(pivot=[10,0,0],volume=[[-1,0,0],[1,1,1]])]
        self.assertGreaterEqual(dossier.rayon_enveloppe(q),21)
        autres["c"]["niveaux"]["5"]["volume"][1][0]=float("nan")
        with self.assertRaises(ValueError):
            dossier.voisins_possibles("a",fiche(1),autres,terrains,.1)

    def test_reutilisation_3d(self):
        with tempfile.TemporaryDirectory() as tmp:
            jeu = Path(tmp); cfg={"name":"roue","stamp":"a"}; out=dossier.chemin(jeu,cfg)
            bilan={"verdict":"VALIDÉ"}
            ecrire(out/"chef.json",bilan)
            with patch.object(outil,"perimees",return_value=[]),                  patch.object(outil,"examiner",return_value=(bilan,{}, "v")) as examiner:
                self.assertTrue(outil.verdict_reutilisable(jeu,cfg,out))
                with patch.object(outil,"parametrer",return_value=cfg),                      patch.object(outil.subprocess,"run") as blender:
                    self.assertEqual(outil.preparer(jeu,"roue"),{})
                    blender.assert_not_called()
                ecrire(out/"chef.json",{"verdict":"À CORRIGER"})
                self.assertFalse(outil.verdict_reutilisable(jeu,cfg,out))
                examiner.side_effect=ValueError("preuve modifiée")
                self.assertFalse(outil.verdict_reutilisable(jeu,cfg,out))
            with patch.object(outil,"perimees",return_value=["roue"]):
                self.assertFalse(outil.verdict_reutilisable(jeu,cfg,out))

    def test_sonde_minute_refuse_avant_profils(self):
        with tempfile.TemporaryDirectory() as tmp:
            f=Path(tmp)
            c=dict(installations=[],zones=[{}],premier_choix={"capacite":"roue"})
            appels=[]
            def banc(action,site,*args):
                appels.append((action,args))
                if action=="occuper": return dict(_marche=.3,_file=.1)
                if action=="tarifer": return dict(journal=[])
                if action=="minute": return {"defauts":["premier achat inaccessible"]}
                self.fail("Simulation longue lancée après un refus court")
            with patch.object(economie,"banc",side_effect=banc), \
                 patch.object(economie,"assembler",return_value={}), \
                 patch.object(economie,"premier_choix"), \
                 patch.object(economie,"verifier_choix",return_value=[]):
                with self.assertRaisesRegex(Refus,"Première minute à corriger"):
                    economie.equilibrer(c,{},f)
            self.assertEqual([x[0] for x in appels],["occuper","tarifer","minute"])
            self.assertEqual(appels[0][1],(120,180))
            self.assertTrue((f/"diagnostic-minute.json").is_file())
            self.assertFalse((f/"equilibre.json").exists())

    def test_circulation_approfondie_ne_remplace_pas_preuve(self):
        from validation.equipe.test_preuves import CIBLE, CIRCULATION, PARKING
        with tempfile.TemporaryDirectory() as tmp:
            f=Path(tmp)
            ecrire(f / "Site.json", PARKING)
            refus = CIRCULATION | dict(defauts=["arrêt de navette vide"])
            incomplet = CIRCULATION | dict(releves=CIRCULATION["releves"][:-1])
            rapports = (CIBLE, CIRCULATION, refus, incomplet, CIRCULATION)
            with patch.object(economie,"banc",side_effect=copy.deepcopy(rapports)) as banc:
                economie.circuler(f)
                self.assertTrue((f/"circulation.json").is_file())
                avant = (f/"circulation.json").read_bytes()
                economie.circuler(f,complet=True)
                self.assertTrue((f/"circulation-complete.json").is_file())
                self.assertEqual((f/"circulation.json").read_bytes(), avant)
                banc.assert_called_with("circuler",f/"Site.json","complet")
                # Une nouvelle empreinte moteur au sein d'une production
                # élargit automatiquement les cas, avec preuve canonique.
                with patch.object(economie,"empreinte",return_value="changement"):
                    with self.assertRaisesRegex(Refus, "navette vide"):
                        economie.circuler(f)
                    banc.assert_called_with("circuler",f/"Site.json","complet")
                    with self.assertRaisesRegex(Refus, "30 relevés"):
                        economie.circuler(f)
                    banc.assert_called_with("circuler",f/"Site.json","complet")
                    economie.circuler(f)
                    banc.assert_called_with("circuler",f/"Site.json","complet")

    def test_refus_au_28e_cas_impose_une_reprise_complete(self):
        from validation.equipe.test_preuves import CIBLE, CIRCULATION, PARKING
        refus = copy.deepcopy(CIRCULATION)
        refus["releves"][27]["visiteurs_restants"] = 1
        with tempfile.TemporaryDirectory() as tmp, patch.object(
                economie, "banc", side_effect=[CIBLE, refus, CIBLE, CIRCULATION, CIBLE, CIBLE]) as banc:
            f = Path(tmp)
            ecrire(f / "Site.json", PARKING)
            court, long = f / "circulation.json", f / "circulation-complete.json"
            self.assertEqual(economie.circuler(f)["cas_circulation"], 7)
            avant = court.read_bytes()
            with self.assertRaisesRegex(Refus, "fermeture"):
                economie.circuler(f, complet=True)
            self.assertEqual(court.read_bytes(), avant)
            self.assertEqual(lire(long)["a_reprendre"], "complet")
            with patch.object(economie, "ecrire") as enregistrer:
                self.assertTrue(economie.reprise_circulation(f))
                enregistrer.assert_not_called()
                self.assertEqual(banc.call_count, 2)
            with self.assertRaisesRegex(Refus, "Mode de circulation"):
                economie.circuler(f)  # sept résultats corrects ne suffisent plus
            banc.assert_called_with("circuler", f / "Site.json", "complet")
            self.assertTrue(economie.reprise_circulation(f))
            self.assertEqual(economie.circuler(f)["cas_circulation"], 30)
            banc.assert_called_with("circuler", f / "Site.json", "complet")
            for rapport in (lire(court), lire(long)):
                self.assertEqual(economie.bilan_circulation(rapport, PARKING, complet=True)["cas_circulation"], 30)
                self.assertEqual(set(rapport["entrees"]), {"site", "moteur", "banc"})
            self.assertFalse(economie.reprise_circulation(f))
            self.assertEqual(economie.circuler(f)["cas_circulation"], 7)
            banc.assert_called_with("circuler", f / "Site.json")
            ecrire(f / "Site.json", PARKING | dict(maxVisitors=151))
            self.assertEqual(economie.circuler(f)["cas_circulation"], 7)
            banc.assert_called_with("circuler", f / "Site.json")
            self.assertEqual(lire(long)["cas"], 30)
            self.assertNotEqual(lire(long)["entrees"]["site"], lire(court)["entrees"]["site"])

    def test_interruption_du_banc_et_correction_du_site(self):
        from validation.equipe.test_preuves import CIBLE, CIRCULATION, PARKING
        erreurs = (Refus("Banc arrêté", ["Lecture impossible"]), RuntimeError("interruption"))
        with tempfile.TemporaryDirectory() as tmp, patch.object(
                economie, "banc", side_effect=[CIBLE, *erreurs, CIRCULATION]) as banc:
            f = Path(tmp)
            ecrire(f / "Site.json", PARKING)
            economie.circuler(f)
            avant = (f / "circulation.json").read_bytes()
            annexe = f / "circulation-complete.json"
            for erreur in erreurs:
                with self.assertRaises(type(erreur)):
                    economie.circuler(f, complet=True)
                self.assertTrue(economie.reprise_circulation(f))
                self.assertEqual((f / "circulation.json").read_bytes(), avant)
                self.assertEqual(lire(annexe)["a_reprendre"], "complet")
                if isinstance(erreur, Refus):
                    self.assertEqual(lire(annexe)["defauts"], erreur.defauts)
            entrees = lire(annexe)["entrees"]
            ecrire(f / "Site.json", PARKING | dict(maxVisitors=151))
            self.assertTrue(economie.reprise_circulation(f))
            economie.circuler(f)
            banc.assert_called_with("circuler", f / "Site.json", "complet")
            self.assertNotEqual(entrees["site"], lire(annexe)["entrees"]["site"])
            self.assertFalse(economie.reprise_circulation(f))

    def test_ancienne_annexe_refusee_ou_illisible_et_paquet_fige(self):
        from validation.equipe.test_preuves import CIBLE, CIRCULATION, PARKING
        with tempfile.TemporaryDirectory() as tmp, patch.object(economie, "banc", return_value=CIRCULATION) as banc:
            f = Path(tmp)
            ecrire(f / "Site.json", PARKING)
            ecrire(f / "circulation.json", CIBLE)
            annexe = f / "circulation-complete.json"
            annexe.write_text("{", encoding="utf-8")
            ecrire(f / "etat.json", dict(paquet_fige=True))
            self.assertFalse(economie.reprise_circulation(f))
            self.assertEqual(economie.circuler(f), {})
            banc.assert_not_called()
            ecrire(f / "etat.json", dict(paquet_fige=False))
            for ancien in (None, CIRCULATION | dict(defauts=["refus sans empreinte"]), CIBLE,
                           CIRCULATION | dict(entrees={}),
                           CIRCULATION | dict(entrees=dict(site="autre", moteur="avant", banc="avant"),
                                             releves=CIRCULATION["releves"][:-1]),
                           CIRCULATION | dict(releves=CIRCULATION["releves"][:-1])):
                if ancien is not None:
                    ecrire(annexe, ancien)
                self.assertTrue(economie.reprise_circulation(f))
                self.assertEqual(economie.circuler(f)["cas_circulation"], 30)
                banc.assert_called_with("circuler", f / "Site.json", "complet")
                self.assertFalse(economie.reprise_circulation(f))

    def test_changement_des_entrees_pendant_le_banc(self):
        from validation.equipe.test_preuves import CIRCULATION, PARKING
        with tempfile.TemporaryDirectory() as tmp:
            f = Path(tmp)
            site = f / "Site.json"
            ecrire(site, PARKING)

            def modifier(*args):
                ecrire(site, PARKING | dict(maxVisitors=151))
                return CIRCULATION

            with patch.object(economie, "banc", side_effect=modifier):
                with self.assertRaisesRegex(Refus, "modifié pendant"):
                    economie.circuler(f, complet=True)
            self.assertTrue(economie.reprise_circulation(f))
            with patch.object(economie, "banc", return_value=CIRCULATION) as banc:
                self.assertEqual(economie.circuler(f)["cas_circulation"], 30)
                banc.assert_called_once_with("circuler", site, "complet")
            self.assertFalse(economie.reprise_circulation(f))


if __name__ == "__main__":
    unittest.main()
