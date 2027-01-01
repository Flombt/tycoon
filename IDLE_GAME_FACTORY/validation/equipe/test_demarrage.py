"""L'intention du premier choix reste valable après la tarification du jeu."""
from copy import deepcopy
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from usine.economie import premier_choix, verifier_choix


class Demarrage(unittest.TestCase):
    def setUp(self):
        self.concept = dict(installations=[
            dict(id="ticket", role="entrance", zone=0, ouvert=1, prix=5),
            dict(id="manege", role="activity", zone=0, ouvert=2),
            dict(id="kiosque", role="drink", zone=0),
            dict(id="sommet", role="activity", zone=1),
        ])
        self.prix = dict(depart=153, parking=[0, 3, 5, 65], zones=[0, 8], installations={
            i["id"]: dict(niveaux=[0, 5, 100, 145], vitesse=[55, 60], tarif=[8, 24])
            for i in self.concept["installations"]})

    def test_le_banc_verifie_les_offres_reelles(self):
        self.concept["premier_choix"] = dict(capacite="manege", guichet="places")
        temoin = {k: dict(places=1) for k in ("manege", "ticket")}
        offres = [dict(cible=k, type="Level", prix=110, debit=110,
                       installations={k:dict(places=2)}) for k in temoin]
        m = dict(duree_s=60, choix=offres, sansAchat=dict(installations=temoin))
        m["suite"] = deepcopy(dict(m, duree_s=180))
        self.assertFalse(verifier_choix(self.concept, m))
        m["suite"]["choix"][0]["installations"]["manege"]["places"] = 1
        self.assertEqual(len(verifier_choix(self.concept, m)), 1)
        m["choix"][1]["debit"] = 0
        self.assertEqual(len(verifier_choix(self.concept, m)), 2)

    def test_sans_consigne_aucun_changement(self):
        initial = deepcopy(self.prix)
        premier_choix(self.concept, self.prix)
        self.assertEqual(self.prix, initial)

    def test_guichet_supplementaire_et_prix_du_niveau_acquis(self):
        self.concept["installations"][0]["ouvert"] = 2
        self.concept["premier_choix"] = dict(capacite="manege", billets=2, guichet="places")
        premier_choix(self.concept, self.prix)
        t = self.prix["installations"]
        # 5 × 1,3 arrondi au pair vaut 6 pièces par billet au niveau 2.
        self.assertEqual(t["ticket"]["niveaux"], [0, 5, 112, 145])
        self.assertEqual(t["manege"]["niveaux"][2], 112)
        self.assertGreater(t["ticket"]["vitesse"][0], 112)

    def test_choix_exclusif_y_compris_si_deux_niveaux_acquis(self):
        for billets in (None, 1, 3, 10):
            with self.subTest(billets=billets):
                choix = {"capacite": "manege"}
                if billets is not None:
                    choix["billets"] = billets
                p = deepcopy(self.prix)
                c = dict(self.concept, premier_choix=choix)
                premier_choix(c, p)
                cout = 100 + (billets or 2) * 5
                t = p["installations"]
                self.assertEqual(p["depart"], 100)
                self.assertEqual(t["ticket"]["vitesse"][0], cout)
                self.assertEqual(t["manege"]["niveaux"], [0, 5, cout, max(145, cout + 5)])
                self.assertGreater(t["ticket"]["niveaux"][1], cout)
                self.assertGreater(t["manege"]["tarif"][0], cout)
                self.assertGreater(t["kiosque"]["niveaux"][0], cout)
                # Une dernière vente peut dépasser le prix : la place suivante coûte au moins une vente de plus.
                vente = max(i.get("prix") or 0 for i in c["installations"] if i["zone"] == 0 and i.get("ouvert"))
                self.assertEqual(p["parking"], [0, cout + max(1, vente), cout + max(1, vente) + 1, max(65, cout + max(1, vente) + 2)])
                self.assertGreater(p["zones"][1], cout)
                self.assertEqual(t["sommet"], self.prix["installations"]["sommet"])
                precedent = deepcopy(p)
                premier_choix(c, p)
                self.assertEqual(p, precedent)
