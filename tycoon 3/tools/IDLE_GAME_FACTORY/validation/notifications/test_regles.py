import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest


ROOT = Path(__file__).resolve().parents[3]
POLICY = ROOT / (
    "MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Core/Notifications/"
    "TycoonReminders.androidlib/src/main/java/com/flo/tycoon/notifications/ReminderPolicy.java"
)


def outils_java():
    home = os.environ.get("JAVA_HOME")
    locations = [str(Path(home) / "bin"), None] if home else [None]
    for location in locations:
        javac = shutil.which("javac", path=location)
        java = shutil.which("java", path=location)
        if javac and java:
            return javac, java
    return None


class ReglesRappels(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        jdk = outils_java()
        if not jdk:
            message = "JDK absent, contrôle Java des rappels indisponible."
            if any(os.environ.get(key, "").lower() in {"1", "true", "yes"} for key in ("CI", "GITHUB_ACTIONS")):
                raise RuntimeError(message)
            raise unittest.SkipTest(message)
        javac, cls.java = jdk
        classes = tempfile.TemporaryDirectory()
        cls.addClassCleanup(classes.cleanup)
        cls.classes = classes.name
        witness = Path(__file__).with_name("ReminderPolicyTest.java")
        compiled = subprocess.run(
            [javac, "--release", "8", "-encoding", "UTF-8", "-d", cls.classes, str(POLICY), str(witness)],
            capture_output=True, encoding="utf-8", errors="replace", timeout=45,
        )
        if compiled.returncode:
            raise RuntimeError(compiled.stderr or compiled.stdout)

    def rejouer(self, scenario):
        result = subprocess.run(
            [self.java, "-cp", self.classes, "com.flo.tycoon.notifications.ReminderPolicyTest", scenario],
            capture_output=True, encoding="utf-8", errors="replace", timeout=15,
        )
        self.assertEqual(0, result.returncode, result.stderr or result.stdout)

    def test_plafond_et_doublons(self):
        self.rejouer("quota")

    def test_minuit_local(self):
        self.rejouer("jour")

    def test_fenetre_fuseau_et_permission(self):
        self.rejouer("fenetre")

    def test_jeton_expiration_et_desactivation(self):
        self.rejouer("route")
