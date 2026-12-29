"""Reprise des paiements : tests complémentaires de service.py, hors ligne.

    python test_retours.py                          serveur du dépôt
    python test_retours.py --serveur DOSSIER        dossier contenant service.py
    python test_retours.py --serveur DOSSIER -v     options habituelles de unittest

Comptes, jetons et reçus sont fictifs. Toute connexion réseau fait échouer le test.
"""
import argparse
import importlib.util
import io
import json
import os
import socket
import sqlite3
import subprocess
import sys
import tempfile
import threading
import unittest
from concurrent.futures import ThreadPoolExecutor
from contextlib import closing
from pathlib import Path
from unittest import mock

RELATIF = Path("MOBILE_TYCOON_FRAMEWORK", "Tools", "Commerce", "serveur")
JEU, AUTRE_JEU = "org.example.neige", "org.example.plage"
ALICE, BOB = "a" * 64, "b" * 64
service = None


def charger(dossier):
    fichier = Path(dossier, "service.py").resolve()
    if not fichier.is_file():
        raise SystemExit("service.py introuvable. Indiquer son dossier avec --serveur.")
    spec = importlib.util.spec_from_file_location("service_teste", fichier)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    module.dossier = str(fichier.parent)
    return module


def serveur_du_depot():
    for parent in Path(__file__).resolve().parents:
        if (parent / RELATIF / "service.py").is_file():
            return parent / RELATIF
    return RELATIF


def sans_reseau(*_, **__):
    raise AssertionError("Connexion réseau interdite pendant les tests")


def setUpModule():
    global service
    if service is None:
        service = charger(os.environ.get("COMMERCE_SERVEUR") or serveur_du_depot())
    for nom in ("connect", "connect_ex"):
        garde = mock.patch.object(socket.socket, nom, sans_reseau)
        garde.start()
        unittest.addModuleCleanup(garde.stop)


class Magasin:
    """Remplace le fournisseur : un reçu par jeu et par jeton."""
    def __init__(self):
        self.recus, self.appels, self.panne, self.pause = {}, [], False, None

    def vendre(self, jeton, compte=ALICE, lot="gems_25", jeu=JEU, essai=False):
        recu = dict(purchaseStateContext=dict(purchaseState="PURCHASED"),
                    obfuscatedExternalAccountId=service.digest(compte),
                    productLineItem=[dict(productId=lot, productOfferDetails=dict(
                        quantity=1, refundableQuantity=1, consumptionState="CONSUMPTION_STATE_YET_TO_BE_CONSUMED"))])
        if essai:
            recu["testPurchaseContext"] = {}
        self.recus[jeu, jeton] = recu
        return recu

    def detail(self, jeton, jeu=JEU):
        return self.recus[jeu, jeton]["productLineItem"][0]["productOfferDetails"]

    def consommer(self, jeton):
        self.detail(jeton)["consumptionState"] = "CONSUMPTION_STATE_CONSUMED"

    def rembourser(self, jeton):
        self.detail(jeton)["refundableQuantity"] = 0

    def __call__(self, jeu, jeton):
        self.appels.append((jeu, jeton))
        if self.pause:
            self.pause.wait(10)
        if self.panne:
            raise TimeoutError("panne fictive")
        if (jeu, jeton) not in self.recus:
            raise service.Invalid()
        return self.recus[jeu, jeton]


def appeler(app, route, jeton="jeton-1", compte=ALICE, lot="gems_25"):
    corps = json.dumps(dict(product=lot, token=jeton)).encode()
    env = {"PATH_INFO": route, "REQUEST_METHOD": "POST", "CONTENT_TYPE": "application/json",
           "CONTENT_LENGTH": str(len(corps)), "HTTP_AUTHORIZATION": "Bearer " + compte, "wsgi.input": io.BytesIO(corps)}
    statut = []
    reponse = b"".join(app(env, lambda code, _: statut.append(code)))
    return int(statut[0].split()[0]), json.loads(reponse)


class Base(unittest.TestCase):
    def setUp(self):
        dossier = tempfile.TemporaryDirectory()
        self.addCleanup(dossier.cleanup)
        self.dossier = dossier.name
        self.registre = os.path.join(dossier.name, "registre.sqlite")
        self.magasin = Magasin()

    def demarrer(self, jeu=JEU, essai=False, registre=None):
        """Chaque appel équivaut à un nouveau démarrage : seul le registre est conservé."""
        return service.create(jeu, registre or self.registre, sandbox=essai, fetch=self.magasin)

    def lignes(self, registre=None):
        with closing(sqlite3.connect(registre or self.registre)) as db:
            return db.execute("SELECT grant_id,game,sandbox,product,fulfilled FROM grants ORDER BY grant_id").fetchall()

    def attendre(self, reponse, statut, livre=None):
        self.assertEqual(reponse[0], statut, reponse)
        if statut == 200:
            self.assertIs(reponse[1]["delivered"], livre)
        else:
            self.assertEqual(reponse[1], {}, "une erreur ne doit rien révéler")


class Redemarrage(Base):
    def test_entre_validation_et_livraison(self):
        self.magasin.vendre("jeton-1")
        premiere = appeler(self.demarrer(), "/verify")
        self.attendre(premiere, 200, False)
        app = self.demarrer()
        self.assertEqual(appeler(app, "/verify"), premiere)
        self.attendre(appeler(app, "/complete"), 200, True)
        self.attendre(appeler(self.demarrer(), "/verify"), 200, True)
        self.assertEqual(len(self.lignes()), 1)

    def test_arret_brutal_du_processus(self):
        self.magasin.vendre("jeton-1")
        self.assertEqual(processus(self.registre, "jeton-1", brutal=True).wait(30), 9)
        self.assertEqual([ligne[4] for ligne in self.lignes()], [None])
        app = self.demarrer()
        self.attendre(appeler(app, "/verify"), 200, False)
        self.attendre(appeler(app, "/complete"), 200, True)
        self.assertEqual(len(self.lignes()), 1)

    def test_reponse_de_livraison_perdue(self):
        self.magasin.vendre("jeton-1")
        app = self.demarrer()
        appeler(app, "/verify")
        premiere = appeler(app, "/complete")
        date = self.lignes()[0][4]
        with mock.patch.object(service.time, "time", return_value=date + 3600):
            self.assertEqual(appeler(self.demarrer(), "/complete"), premiere)
        self.assertEqual(self.lignes()[0][4], date, "la date de livraison ne change plus")

    def test_livraison_sans_validation(self):
        self.magasin.vendre("jeton-1")
        self.attendre(appeler(self.demarrer(), "/complete"), 400)
        self.assertEqual(self.lignes(), [])

    def test_fournisseur_en_panne_au_redemarrage(self):
        self.magasin.vendre("jeton-1")
        appeler(self.demarrer(), "/verify")
        self.magasin.panne = True
        app = self.demarrer()
        self.attendre(appeler(app, "/verify"), 503)
        self.attendre(appeler(app, "/verify", "jeton-2"), 503)
        self.assertEqual([ligne[4] for ligne in self.lignes()], [None])
        self.magasin.panne = False
        self.attendre(appeler(app, "/verify"), 200, False)

    def test_registre_occupe(self):
        self.magasin.vendre("jeton-1")
        app, ouvrir = self.demarrer(), sqlite3.connect
        with closing(ouvrir(self.registre, isolation_level=None)) as autre:
            autre.execute("BEGIN IMMEDIATE")
            with mock.patch.object(service.sqlite3, "connect", lambda chemin, timeout=5: ouvrir(chemin, timeout=.05)):
                self.attendre(appeler(app, "/verify"), 503)
            autre.execute("ROLLBACK")
        self.assertEqual(self.lignes(), [])
        self.attendre(appeler(app, "/verify"), 200, False)


class RecusRefuses(Base):
    def test_deja_consomme(self):
        self.magasin.vendre("jeton-1")
        self.magasin.consommer("jeton-1")
        self.attendre(appeler(self.demarrer(), "/verify"), 400)
        self.attendre(appeler(self.demarrer(), "/complete"), 400)
        self.assertEqual(self.lignes(), [])

    def test_deja_rembourse(self):
        self.magasin.vendre("jeton-1")
        self.magasin.rembourser("jeton-1")
        self.magasin.vendre("jeton-2")["purchaseStateContext"]["purchaseState"] = "CANCELLED"
        for jeton in ("jeton-1", "jeton-2"):
            with self.subTest(jeton):
                self.attendre(appeler(self.demarrer(), "/verify", jeton), 400)
        self.assertEqual(self.lignes(), [])

    def test_rembourse_entre_validation_et_livraison(self):
        self.magasin.vendre("jeton-1")
        appeler(self.demarrer(), "/verify")
        self.magasin.rembourser("jeton-1")
        app = self.demarrer()
        self.attendre(appeler(app, "/verify"), 400)
        self.assertEqual([ligne[4] for ligne in self.lignes()], [None])

    def test_consomme_apres_livraison(self):
        self.magasin.vendre("jeton-1")
        app = self.demarrer()
        appeler(app, "/verify")
        appeler(app, "/complete")
        avant = self.lignes()
        self.magasin.consommer("jeton-1")
        self.attendre(appeler(self.demarrer(), "/verify"), 400)
        self.assertEqual(self.lignes(), avant)

    def test_recu_incomplet(self):
        def sans(cle):
            recu = self.magasin.vendre("jeton-1")
            recu[cle] = None
            return recu
        cas = dict(vide={}, absent=None, liste=[], texte="PURCHASED", etat=sans("purchaseStateContext"),
                   compte=sans("obfuscatedExternalAccountId"), articles=sans("productLineItem"),
                   detail=dict(self.magasin.vendre("jeton-1"), productLineItem=[dict(productId="gems_25")]))
        for nom, recu in cas.items():
            with self.subTest(nom):
                self.magasin.recus[JEU, "jeton-1"] = recu
                statut, corps = appeler(self.demarrer(), "/verify")
                self.assertIn(statut, (400, 503))
                self.assertEqual(corps, {})
                self.assertEqual(self.lignes(), [])


class Simultane(Base):
    def ensemble(self, nombre, action):
        with ThreadPoolExecutor(nombre) as groupe:
            return list(groupe.map(action, range(nombre)))

    def test_meme_commande_sur_deux_services(self):
        self.magasin.vendre("jeton-1")
        apps = self.demarrer(), self.demarrer()
        # Toutes les vérifications aboutissent avant la première écriture.
        self.magasin.pause = threading.Barrier(12)
        reponses = self.ensemble(12, lambda i: appeler(apps[i % 2], "/verify"))
        self.magasin.pause = None
        for reponse in reponses:
            self.attendre(reponse, 200, False)
        self.assertEqual(len({r[1]["grant"] for r in reponses}), 1)
        self.assertEqual(len(self.lignes()), 1)
        for reponse in self.ensemble(12, lambda i: appeler(apps[i % 2], "/complete")):
            self.attendre(reponse, 200, True)
        self.assertEqual(len(self.lignes()), 1)

    def test_validation_pendant_la_livraison(self):
        self.magasin.vendre("jeton-1")
        app = self.demarrer()
        appeler(app, "/verify")
        reponses = self.ensemble(16, lambda i: appeler(app, "/complete" if i % 2 else "/verify"))
        self.assertEqual({r[0] for r in reponses}, {200})
        self.assertTrue(all(r[1]["delivered"] for r in reponses[1::2]))
        self.attendre(appeler(app, "/verify"), 200, True)
        self.assertEqual(len(self.lignes()), 1)

    def test_commandes_differentes(self):
        app = self.demarrer()
        for i in range(16):
            self.magasin.vendre(f"jeton-{i}")
        for reponse in self.ensemble(16, lambda i: appeler(app, "/verify", f"jeton-{i}")):
            self.attendre(reponse, 200, False)
        self.assertEqual(len(self.lignes()), 16)

    def test_deux_comptes_pour_un_jeton(self):
        self.magasin.vendre("jeton-1", compte=ALICE)
        app = self.demarrer()
        reponses = self.ensemble(12, lambda i: appeler(app, "/verify", compte=(ALICE, BOB)[i % 2]))
        self.assertEqual([r[0] for r in reponses], [200, 400] * 6)
        self.attendre(appeler(app, "/complete", compte=BOB), 400)
        self.assertEqual([ligne[4] for ligne in self.lignes()], [None])

    def test_plusieurs_processus_au_redemarrage(self):
        self.demarrer()
        enfants = [processus(self.registre, "jeton-1") for _ in range(4)]
        self.assertEqual([enfant.wait(30) for enfant in enfants], [0] * 4)
        self.assertEqual(len(self.lignes()), 1)

    # Défaut connu : PRAGMA journal_mode=WAL échoue sans attendre sur un registre neuf.
    # Retirer ce marqueur une fois service.py corrigé.
    @unittest.expectedFailure
    def test_registre_neuf_occupe_au_premier_demarrage(self):
        with closing(sqlite3.connect(self.registre, isolation_level=None, check_same_thread=False)) as autre:
            autre.execute("BEGIN IMMEDIATE")
            fin = threading.Timer(.3, autre.execute, ["ROLLBACK"])
            fin.start()
            self.addCleanup(fin.join)
            try:
                self.demarrer()
            finally:
                fin.join()


class Cloisonnement(Base):
    def test_entre_jeux(self):
        for jeu in (JEU, AUTRE_JEU):
            self.magasin.vendre("jeton-1", jeu=jeu)
        appeler(self.demarrer(), "/verify")
        autre = self.demarrer(AUTRE_JEU)
        self.attendre(appeler(autre, "/verify"), 400)
        self.attendre(appeler(autre, "/complete"), 400)
        self.assertEqual([(ligne[1], ligne[4]) for ligne in self.lignes()], [(JEU, None)])
        self.assertEqual(self.magasin.appels, [(JEU, "jeton-1"), (AUTRE_JEU, "jeton-1")])

    def test_registres_separes(self):
        self.magasin.vendre("jeton-1")
        appeler(self.demarrer(), "/verify")
        second = os.path.join(self.dossier, "second.sqlite")
        autre = self.demarrer(AUTRE_JEU, registre=second)
        self.attendre(appeler(autre, "/verify"), 400)
        self.attendre(appeler(autre, "/complete"), 400)
        self.assertEqual(self.lignes(second), [])

    def test_recu_d_un_autre_environnement(self):
        self.magasin.vendre("reel")
        self.magasin.vendre("essai", essai=True)
        self.attendre(appeler(self.demarrer(essai=True), "/verify", "reel"), 400)
        self.attendre(appeler(self.demarrer(), "/verify", "essai"), 400)
        self.assertEqual(self.lignes(), [])
        self.attendre(appeler(self.demarrer(essai=True), "/verify", "essai"), 200, False)
        self.attendre(appeler(self.demarrer(), "/verify", "reel"), 200, False)
        self.assertEqual(sorted(ligne[2] for ligne in self.lignes()), [0, 1])

    def test_redemarrage_dans_le_mauvais_environnement(self):
        recu = self.magasin.vendre("jeton-1", essai=True)
        appeler(self.demarrer(essai=True), "/verify")
        app = self.demarrer()
        self.attendre(appeler(app, "/complete"), 400)
        del recu["testPurchaseContext"]
        self.attendre(appeler(app, "/verify"), 400)
        self.assertEqual([ligne[4] for ligne in self.lignes()], [None])

    def test_registre_sans_jeton_ni_compte_en_clair(self):
        self.magasin.vendre("jeton-tres-reconnaissable")
        app = self.demarrer()
        appeler(app, "/verify", "jeton-tres-reconnaissable")
        appeler(app, "/complete", "jeton-tres-reconnaissable")
        contenu = b"".join(f.read_bytes() for f in Path(self.dossier).iterdir())
        self.assertIn(service.digest("jeton-tres-reconnaissable").encode(), contenu)
        for secret in (b"jeton-tres-reconnaissable", ALICE.encode()):
            self.assertNotIn(secret, contenu)


def processus(registre, jeton, brutal=False):
    """Un vrai service séparé. Avec brutal, il meurt juste après la réponse de /verify."""
    return subprocess.Popen([sys.executable, "-B", os.path.abspath(__file__), "--serveur", service.dossier,
                             "--enfant", registre, jeton, "9" if brutal else "0"])


def enfant(registre, jeton, code):
    setUpModule()
    magasin = Magasin()
    magasin.vendre(jeton)
    statut, _ = appeler(service.create(JEU, registre, fetch=magasin), "/verify", jeton)
    os._exit(int(code) if statut == 200 else 1)


def main():
    global service
    a = argparse.ArgumentParser(description="Reprise des paiements, hors ligne", add_help=False)
    a.add_argument("--serveur", default=os.environ.get("COMMERCE_SERVEUR") or serveur_du_depot())
    a.add_argument("--enfant", nargs=3, help=argparse.SUPPRESS)
    options, reste = a.parse_known_args()
    if "-h" in reste or "--help" in reste:
        print(__doc__)
    else:
        service = charger(options.serveur)
    if options.enfant:
        enfant(*options.enfant)
    unittest.main(argv=[sys.argv[0], *reste])


if __name__ == "__main__":
    main()
