"""Une retouche de modèle ne refait que ce qui en dépend, et rien de ce qui en dépend n'est oublié."""
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from atelier import themes
from usine import modeles

CODE = '''"""note"""
import communs
from gabarits import *
OS = 'ivoire'
def os_long(a): tube(a, OS)
def isole(): box()
@gabarit('geant', 'petit')
def geant(n): os_long(n)
@gabarit('bac')
def bac(n): isole()
def cactus(): isole()
communs.COMMUNS.update({'cactus': cactus})
'''


class ModelesPropres(unittest.TestCase):
    def lire(self, code):
        with tempfile.TemporaryDirectory() as d:
            q = Path(d) / "Fabrique/modeles"
            q.mkdir(parents=True)
            (q / "jeu.py").write_text(code, encoding="utf-8")
            return modeles.modeles_propres(Path(d))

    def change(self, avant, apres):
        (g0, c0, p0), (g1, c1, p1) = self.lire(CODE), self.lire(CODE.replace(avant, apres))
        return {k for k in g0 if g0[k] != g1[k]}, c0 != c1, p0 != p1

    def test_voisins_de_meme_forme(self):
        c = dict(installations=[dict(id="a", decor3d="kiosque"), dict(id="b", decor3d="cabines"), dict(id="c", decor3d="boutique"), dict(id="d", decor3d="kiosque", teinte=0)])
        self.assertEqual([themes.teinte(c, i) for i in c["installations"]], [0, 0, 1, 0])
        base = themes.couleurs(dict(palette="desert"))
        self.assertEqual(themes.nuancer(base, 0), base)
        self.assertEqual(len({themes.nuancer(base, r)["a"] for r in range(3)}), 3)

    def test_dependances(self):
        self.assertEqual(self.change("tube(a, OS)", "tube(a, OS, 2)"), ({"geant", "petit"}, False, False))
        self.assertEqual(self.change("'ivoire'", "'creme'"), ({"geant", "petit"}, False, False))
        self.assertEqual(self.change("def isole(): box()", "def isole(): box(1)"), ({"bac"}, True, False))
        self.assertEqual(self.change('"""note"""', '"""autre note"""'), (set(), False, False))

    def test_effet_general(self):
        _, commun, partout = self.lire(CODE + "POSES.update(fouille=dict())\n")
        self.assertIn("POSES.update", partout)
        self.assertNotIn("POSES", commun)

    def test_sans_modele(self):
        with tempfile.TemporaryDirectory() as d:
            self.assertEqual(modeles.modeles_propres(Path(d)), ({}, "", ""))


if __name__ == "__main__":
    unittest.main()
