"""Témoin indépendant de la première minute. Python 3, Windows, Unity 6000.2.13f1."""
import os
from pathlib import Path
import shutil
import subprocess

root = Path(__file__).resolve().parent
editor = Path(os.environ.get("UNITY_EDITOR", "C:/Program Files/Unity/Hub/Editor/6000.2.13f1/Editor/Unity.exe"))
game = root / "Sandbox"
for folder in ("Assets", "ProjectSettings", "Packages"):
    (game / folder).mkdir(parents=True, exist_ok=True)
(game / "ProjectSettings/ProjectVersion.txt").write_text("m_EditorVersion: 6000.2.13f1\n")
(game / "Packages/manifest.json").write_text('{"dependencies":{"com.unity.modules.jsonserialize":"1.0.0","com.unity.modules.imgui":"1.0.0","com.unity.modules.imageconversion":"1.0.0","com.unity.modules.physics":"1.0.0"}}')
shutil.copyfile(root / "KartSession.cs", game / "Assets/KartSession.cs")
report = game / "rapport.json"
subprocess.run([str(editor), "-batchmode", "-quit", "-projectPath", str(game),
                "-executeMethod", "KartSession.Check", "-logFile", str(game / "verification.log")],
               cwd=game, check=True, timeout=360)
print(report.read_text(encoding="utf-8"))
