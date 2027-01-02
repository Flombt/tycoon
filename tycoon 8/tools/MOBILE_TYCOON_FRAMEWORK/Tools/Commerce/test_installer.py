"""Vérification hors ligne des fichiers de configuration sur des projets fictifs."""
import json
from pathlib import Path
import tempfile
import unittest

from installer import equip, REGISTRY, VERSIONS


class Preparation(unittest.TestCase):
    def setUp(self):
        cache = tempfile.TemporaryDirectory()
        self.addCleanup(cache.cleanup)
        self.root = Path(cache.name)
        self.manifest = self.root / "Packages/manifest.json"
        self.manifest.parent.mkdir()
        (self.root / "Assets").mkdir()
        self.manifest.write_text('{"dependencies":{"exemple.local":"1.0.0"}}', encoding="utf-8")
        self.script = self.root / "Assets/TycoonPlay/PlayCommerce.cs"
        self.public = self.script.parent / "Resources/TycoonPlay.json"
        self.ads = self.root / "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset"
        prefix = "ca-app-pub-" + "0" * 16
        self.config = dict(appId=prefix + "~" + "1" * 10, rewardedUnit=prefix + "/" + "2" * 10,
                           verificationUrl="https://validation.example.invalid/jeu")

    def snapshot(self):
        return {p.relative_to(self.root): p.read_bytes() for p in self.root.rglob("*") if p.is_file()}

    def reject(self, config):
        before = self.snapshot()
        with self.assertRaises(ValueError):
            equip(self.root, config)
        self.assertEqual(self.snapshot(), before)

    def test_inactif(self):
        before = self.manifest.read_bytes()
        self.assertFalse(equip(self.root))
        self.assertEqual(before, self.manifest.read_bytes())
        self.assertTrue(self.script.read_text(encoding="utf-8").startswith("#if TYCOON_PLAY"))
        self.assertFalse(self.public.exists() or self.ads.exists())

    def test_reprise_et_idempotence(self):
        self.assertTrue(equip(self.root, self.config))
        before = self.snapshot()
        self.assertTrue(equip(self.root))
        self.assertEqual(before, self.snapshot())
        self.assertEqual(json.loads(self.public.read_text(encoding="utf-8")), self.config)
        info = json.loads(self.manifest.read_text(encoding="utf-8"))
        self.assertEqual(dict(VERSIONS, **{"exemple.local": "1.0.0"}), info["dependencies"])
        self.assertEqual([REGISTRY], [r["url"] for r in info["scopedRegistries"]])
        self.assertIn(self.config["appId"], self.ads.read_text(encoding="utf-8"))
        self.assertTrue(self.script.read_text(encoding="utf-8").startswith("#define TYCOON_PLAY\n"))

    def test_publicites_seules(self):
        self.assertTrue(equip(self.root, dict(self.config, verificationUrl="")))
        self.assertEqual(json.loads(self.public.read_text(encoding="utf-8"))["verificationUrl"], "")

    def test_configuration_publique_seulement(self):
        for endpoint in ("http://example.invalid", "https://nom@example.invalid", "https://example.invalid?prive=1",
                         "https://example.invalid#x", "https://example.invalid:99999", "https://example.invalid/a b"):
            with self.subTest(endpoint=endpoint):
                self.reject(dict(self.config, verificationUrl=endpoint))
        self.reject(dict(self.config, donneesPrivees="inconnues"))
        self.reject(dict(self.config, appId=""))
        self.reject(dict(self.config, rewardedUnit=self.config["rewardedUnit"].replace("0", "9")))
        self.reject(dict(self.config, appId=123))
        self.reject([])

    def test_version_existante(self):
        self.manifest.write_text('{"dependencies":{"com.unity.purchasing":"4.0.0"}}', encoding="utf-8")
        self.reject(self.config)

    def test_conflit_de_registres(self):
        info = {"scopedRegistries":[dict(name="Autre", url="https://exemple.invalid", scopes=["com.google"])]}
        self.manifest.write_text(json.dumps(info), encoding="utf-8")
        self.reject(self.config)

    def test_reglages_preexistants(self):
        self.ads.parent.mkdir(parents=True)
        self.ads.write_text("  adMobAndroidAppId: autre\n", encoding="utf-8")
        self.reject(self.config)
        self.ads.write_text("  adMobAndroidAppId:\n  autreOption: 1\n", encoding="utf-8")
        self.assertTrue(equip(self.root, self.config))
        self.assertIn("  autreOption: 1", self.ads.read_text(encoding="utf-8"))


if __name__ == "__main__":
    unittest.main()
