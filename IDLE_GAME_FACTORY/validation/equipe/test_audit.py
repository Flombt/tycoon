from html.parser import HTMLParser
import json
from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from usine import audit, chaine
from usine.commun import ecrire, Refus


class Page(HTMLParser):
    """Relit uniquement le document livré, sans moteur de navigateur ni réseau."""
    def __init__(self, fichier):
        super().__init__()
        self.balises = []
        self.texte = []
        self.feed(fichier.read_text(encoding="utf-8"))
        self.close()

    def handle_starttag(self, balise, attributs):
        self.balises.append((balise, dict(attributs)))

    def handle_data(self, contenu):
        if self.lasttag not in ("style", "script"):
            self.texte.append(contenu)

    def attributs(self, nom):
        return [a for balise, a in self.balises if balise == nom]


class Audit(unittest.TestCase):
    def setUp(self):
        cache = tempfile.TemporaryDirectory()
        self.addCleanup(cache.cleanup)
        self.d = Path(cache.name)
        ecrire(self.d / "Fabrique/concept.json", {"titre": "Démo"})
        self.p = chaine.Production(self.d)

    def test_journal_et_reprise_apres_coupure(self):
        self.p.noter("concept", "en cours")
        self.p.noter("concept", "à corriger", titre="Deux entrées", secondes=1.5)
        self.p.noter("concept", "en cours")
        self.p.noter("concept", "faite", mesures={"ne_pas_repeter": True}, secondes=2.3)
        f = self.p.f / "historique.jsonl"
        with f.open("a", encoding="utf-8") as flux:
            flux.write('{"etap')
        self.p.noter("carte", "en cours")
        self.p.noter("carte", "faite", secondes=1.1)
        texte = audit.generer(self.p).read_text(encoding="utf-8")
        self.assertIn("Ligne 5", texte)
        self.assertIn("Deux entrées", texte)
        self.assertIn("concept | 2 | 1 | 3.8 s | faite", texte)
        self.assertIn("carte | 1 | 0 | 1.1 s | faite", texte)
        self.assertNotIn("ne_pas_repeter", f.read_text(encoding="utf-8"))
        self.assertEqual(texte.count("non évalué"), 20)
        page = Page(self.p.f / "AUDIT.html")
        self.assertIn("3.8 s", page.texte)
        self.assertIn("Deux entrées", "".join(page.texte))
        self.assertIn("Ligne 5", "".join(page.texte))
        self.assertNotIn("ne_pas_repeter", "".join(page.texte))

    def test_html_vide_et_ancien_schema_sans_operations(self):
        for notes in [None, dict(schema=1, couverture={"carte": dict(avant="absent", apres="partiel",
                                                                   limites="Revoir le sol")}, observations=[])]:
            with self.subTest(notes=notes):
                if notes is not None:
                    ecrire(self.p.f / "audit.json", notes)
                md = audit.generer(self.p)
                self.assertEqual(md, self.p.f / "AUDIT.md")
                page = Page(md.with_suffix(".html"))
                self.assertEqual([d["id"] for d in page.attributs("details")],
                                 ["domaine-" + k for k in audit.DOMAINES])
                texte = "".join(page.texte)
                self.assertIn("Aucun constat enregistré.", texte)
                self.assertIn("première opération documentée", texte)
                self.assertNotIn("0 / 0", texte)
                if notes is not None:
                    self.assertIn("Revoir le sol", texte)
                else:
                    self.assertEqual(texte.count("non évalué"), 20)

    def test_html_autonome_liens_stables_et_texte_echappe(self):
        a = audit.base()
        special = '''Écran | "gauche" & l'autre </script><img src=x onerror="test">'''
        self.p.concept["titre"] = special
        self.p.noter("concept", "à corriger", titre=special)
        a["couverture"]["camera"].update(
            avant="partiel", apres="partiel", limites=special,
            operations=[dict(nom=special, avant="absent", apres="complet", preuve=special),
                        dict(nom="Deuxième", avant="partiel", apres="partiel", preuve="Essai")])
        ids = ("T-01", special, "~" + special.encode().hex())
        for cle, statut in zip(ids, audit.STATUTS):
            o = dict.fromkeys(audit.RUBRIQUES, special)
            a["observations"].append(dict(o, id=cle, domaine="camera", statut=statut))
        notes = self.p.f / "audit.json"
        ecrire(notes, a)
        md = audit.generer(self.p)
        chemin = md.with_suffix(".html")
        contenu = chemin.read_text(encoding="utf-8")
        self.assertIn("Avant<br><b>0</b> / 2", contenu)
        self.assertIn("Après<br><b>1</b> / 2", contenu)
        self.assertIn("<b>0 → 1</b> sur 2", contenu)
        self.assertNotIn(str(self.d), contenu)
        self.assertNotIn(special, contenu)
        page = Page(chemin)
        self.assertEqual(page.attributs("script"), [{}])
        self.assertFalse(page.attributs("img") or page.attributs("link"))
        self.assertGreaterEqual("".join(page.texte).count(special), 7 * len(ids) + 6)
        ancres = [d["id"] for _, d in page.balises if "id" in d]
        self.assertEqual(len(set(ancres)), len(ancres))
        liens = [d["href"] for d in page.attributs("a")]
        self.assertIn("#constat-T-01", liens)
        self.assertTrue(all(l.startswith("#") and l[1:] in ancres for l in liens))
        fiches = [d for d in page.attributs("details") if d["class"] == "fiche"]
        self.assertEqual([d["data-statut"] for d in fiches], list(audit.STATUTS))
        for d in fiches:
            self.assertIn("open", d)  # sans JavaScript, tout est consultable et imprimable
            self.assertEqual(d["data-domaine"], "camera")
            self.assertIn("#" + d["id"], liens)
        self.assertIn("hidden", page.attributs("form")[0])
        self.assertEqual(json.loads(notes.read_text(encoding="utf-8")), a)
        a["observations"].reverse()
        ecrire(notes, a)
        audit.generer(self.p)
        self.assertEqual([d["id"] for d in Page(chemin).attributs("details") if d["class"] == "fiche"],
                         [d["id"] for d in reversed(fiches)])

    def test_aucun_rapport_remplace_si_les_notes_sont_invalides(self):
        md = audit.generer(self.p)
        avant = {f: f.read_bytes() for f in (md, md.with_suffix(".html"))}
        ecrire(self.p.f / "audit.json", dict(schema=1, couverture={}, observations=[{}]))
        with self.assertRaises(Refus):
            audit.generer(self.p)
        self.assertEqual({f: f.read_bytes() for f in avant}, avant)

    def test_journal_coupe_au_milieu_d_un_caractere(self):
        self.p.noter("concept", "en cours")
        with (self.p.f / "historique.jsonl").open("ab") as flux:
            flux.write(b'{"statut":"\xc3')
        self.p.noter("concept", "faite", secondes=1.5)
        etapes, incidents = audit.tentatives(self.p.f)
        self.assertEqual([q["statut"] for q in etapes], ["en cours", "faite"])
        self.assertEqual(len(incidents), 1)
        self.assertIn("Ligne 2", audit.generer(self.p).read_text(encoding="utf-8"))

    def test_comparer_les_operations_sans_changer_le_jugement_du_domaine(self):
        a = audit.base()
        v = a["couverture"]["camera"]
        v.update(avant="partiel", apres="partiel")
        op = dict(nom="Limites", avant="absent", apres="complet", preuve="Essai | gauche\net droite")
        v["operations"].append(op)
        texte = audit.rapport(self.p, a)
        self.assertIn("Caméra, lumière et environnement | partiel | partiel", texte)
        self.assertIn("Limites | absent | complet | Essai / gauche et droite", texte)
        self.assertIn("avant travaux · 0/1. Après vérification · 1/1", texte)
        for operations in (None, {}, [op, dict(op, nom=" limites ")], [dict(op, preuve=" ")],
                           [dict(op, avant="presque")], [None]):
            with self.subTest(operations=operations), self.assertRaises(Refus):
                v["operations"] = operations
                audit.verifier(a)
        del v["operations"]  # les anciens journaux restent lisibles
        self.assertNotIn("Opérations documentées", audit.rapport(self.p, a))

    def test_sommaire_markdown_meme_cible_que_dans_le_rapport_local(self):
        a = audit.base()
        for identifiant, statut in (("T-01", "vérifié"), ("Écran 2", "ouvert")):
            o = dict.fromkeys(audit.RUBRIQUES, "Détail")
            a["observations"].append(dict(o, id=identifiant, contexte="Glisser [ici] </details>",
                                          domaine="interface", statut=statut))
        ecrire(self.p.f / "audit.json", a)
        prive = audit.generer(self.p, partage=True)
        ancres = [d["id"] for d in Page(prive.with_suffix(".html")).attributs("details")
                  if d["class"] == "fiche"]
        self.assertEqual(len(set(ancres)), 2)
        for chemin in (prive, self.p.f / "AUDIT-partage.md"):
            contenu = chemin.read_text(encoding="utf-8")
            self.assertIn("Interface et gestes · 2 · 1 à suivre", contenu)
            self.assertNotIn("<summary>Carte et quartiers", contenu)
            self.assertIn(r"Glisser \[ici\] &lt;/details&gt;", contenu)
            for cible in ancres:
                self.assertEqual(contenu.count(f'<a name="{cible}"></a>'), 1)
                self.assertIn(f"](#{cible})", contenu)
            self.assertEqual(contenu.count("[Retour aux constats par domaine](#index-constats)"), 2)
            self.assertIn("[Consulter les constats par domaine](#index-constats)", contenu)

    def test_partage_sans_journal_avec_sources_verifiees(self):
        self.p.noter("concept", "en cours")
        self.p.noter("concept", "à corriger", titre="Échec sur un poste privé", secondes=1.5)
        notes = self.p.f / "audit.json"
        a = audit.base()
        o = dict.fromkeys(audit.RUBRIQUES, "Conserver le détail utile")
        chemin = "IDLE_GAME_FACTORY/usine/audit.py"
        o.update(id="T1", domaine="livraison", statut="ouvert", sources=[chemin])
        a["observations"].append(o)
        ecrire(notes, a)
        prive = audit.generer(self.p)
        public = self.p.f / "AUDIT-partage.md"
        self.assertFalse(public.exists())
        self.assertEqual(audit.generer(self.p, partage=True), prive)
        avant = public.read_text(encoding="utf-8")
        self.assertIn("Échec sur un poste privé", prive.read_text(encoding="utf-8"))
        self.assertNotIn("Échec sur un poste privé", avant)
        self.assertNotIn("Temps cumulé", avant)
        self.assertIn("Conserver le détail utile", avant)
        self.assertIn("(../../../" + chemin + ")", avant)
        self.assertIn(chemin, "".join(Page(prive.with_suffix(".html")).texte))
        for sources in ([chemin, chemin], ["../externe.py"], ["Futurs_jeux/test/Fabrique/concept.json"],
                        ["IDLE_GAME_FACTORY/usine/manquant.py"], ["https://example.invalid/"], [1], chemin):
            with self.subTest(sources=sources), self.assertRaises(Refus):
                o["sources"] = sources
                ecrire(notes, a)
                audit.generer(self.p, partage=True)
        o["sources"] = [chemin]
        o["preuve"] = "D:" + "/Users/" + "exemple/privé.txt"
        ecrire(notes, a)
        with self.assertRaises(Refus):
            audit.generer(self.p, partage=True)
        self.assertEqual(avant, public.read_text(encoding="utf-8"))
        audit.generer(self.p)  # La version locale reste disponible.

    def test_chiffres_independants_de_tout_texte_prive(self):
        a = audit.base()
        etats = ("non évalué", "partiel", "complet", "complet", "absent")
        for i, statut in enumerate(audit.STATUTS):
            o = dict.fromkeys(audit.RUBRIQUES, "Détail")
            a["observations"].append(dict(o, id=f"A{i}", domaine="carte", statut=statut))
        a["couverture"]["carte"]["operations"] = [
            dict(nom=f"Plan {i}", preuve="Test", avant="complet" if i == 0 else "partiel", apres=s)
            for i, s in enumerate(etats)]
        attendu = audit.chiffres(a)
        self.assertIn("| **Total** | 5 | 1 | 2 | 1 | 1 | 1 | 1 | 2 |", attendu)
        marqueur = "nom-interne@exemple.invalid"
        self.p.concept["titre"] = marqueur
        self.p.noter("concept", "à corriger", titre=marqueur, secondes=0.1)
        for v in a["couverture"].values():
            v["limites"] = marqueur
            for op in v["operations"]:
                op["nom"] += marqueur
                op["preuve"] = marqueur
        for o in a["observations"]:
            o.update(dict.fromkeys(audit.RUBRIQUES, marqueur))
            o["id"] += marqueur
            o["sources"] = [marqueur]
            o["autre"] = marqueur
        ecrire(self.p.f / "audit.json", a)
        prive = audit.generer(self.p)
        self.assertIn(marqueur, prive.read_text("utf8"))
        self.assertEqual((self.p.f / "AUDIT-chiffres.md").read_text("utf8"), attendu)

    def test_partage_signale_le_champ_sans_reproduire_le_contact(self):
        a = audit.base()
        o = dict.fromkeys(audit.RUBRIQUES, "Mesure 4/5")
        o.update(id="T1", domaine="camera", statut="ouvert")
        a["observations"].append(o)
        domaine = a["couverture"]["camera"]
        op = dict(nom="Cadrer", preuve="Mesure après import", avant="partiel", apres="complet")
        domaine["operations"] = [op]
        notes = self.p.f / "audit.json"
        ecrire(notes, a)
        audit.generer(self.p, partage=True)
        cible = self.p.f / "AUDIT-partage.md"
        avant = cible.read_bytes()
        for objet, champ, valeur in (
                (self.p.concept, "titre", "Voir essai@example.invalid"),
                (domaine, "limites", "Exemple%40example.invalid"),
                (op, "nom", "Cliquer [ici](page.md)"),
                (op, "preuve", "/home/exemple/rapport"),
                (o, "id", "écran＠example.invalid"),
                (o, "cause", "nom&#64;example.invalid"),
                (o, "futurs", r"\\partage\exemple"),
                (o, "preuve", "Voir Futurs_jeux/mon-parc/plan"),
                (o, "depannage", "file:///tmp/rapport"),
                (o, "contexte", "chemin sur D:" + "/travail/exemple"),
                (o, "sources", ["nom@example.invalid"])):
            with self.subTest(champ=champ):
                initial = objet.get(champ)
                objet[champ] = valeur
                ecrire(notes, a)
                with self.assertRaises(Refus) as e:
                    audit.generer(self.p, partage=True)
                rubrique = {"titre": "Titre", "sources": "source"}.get(champ, champ)
                self.assertIn(rubrique, str(e.exception))
                self.assertNotIn("exemple", str(e.exception))
                self.assertNotIn("example.invalid", str(e.exception))
                self.assertEqual(cible.read_bytes(), avant)
                if initial is None:
                    del objet[champ]
                else:
                    objet[champ] = initial
        del self.p.concept["titre"]
        o["preuve"] = "Longueur de file: 4 clients. Matrice a[i][j]."
        o["contexte"] = "Repère <marque>\n# suite"
        ecrire(notes, a)
        audit.generer(self.p, partage=True)
        texte = cible.read_text("utf8")
        self.assertNotIn(self.p.d.name, texte)
        self.assertIn(o["preuve"], texte)
        self.assertIn("Repère &lt;marque&gt; # suite", texte)
        self.assertNotIn("<marque>", texte)

    def test_rapport_complet_sans_ecraser_les_notes(self):
        a = audit.base()
        o = dict.fromkeys(audit.RUBRIQUES, "à documenter")
        o.update(id="T1", domaine="camera", statut="ouvert")
        a["observations"].append(o)
        notes = self.p.f / "audit.json"
        ecrire(notes, a)
        self.assertIn("vérifier · T1", audit.generer(self.p).read_text(encoding="utf-8"))
        self.assertEqual(json.loads(notes.read_text(encoding="utf-8")), a)
        a["observations"].append(o.copy())
        with self.assertRaises(Refus):
            audit.verifier(a)
        a["observations"].pop()
        o.pop("preuve")
        with self.assertRaises(Refus):
            audit.verifier(a)


if __name__ == "__main__":
    unittest.main()
