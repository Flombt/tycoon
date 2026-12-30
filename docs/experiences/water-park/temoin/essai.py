"""Run a private Windows witness from a copy of this folder, independently of the final game's files."""
import os
from pathlib import Path
import subprocess as sp
import sys
import time

root = Path(__file__).resolve().parent
project = root / 'minute'
player = project / 'Build' / 'Vagues.exe'
proof = root / ('preuve-' + str(time.time_ns()))
proof.mkdir()
if '--test' not in sys.argv:
    for folder in ('Assets', 'ProjectSettings', 'Packages'):
        (project / folder).mkdir(parents=True, exist_ok=True)
    (project / 'ProjectSettings/ProjectVersion.txt').write_text('m_EditorVersion: 6000.2.13f1\n')
    (project / 'Packages/manifest.json').write_text(
        '{"dependencies":{"com.unity.modules.imgui":"1.0.0","com.unity.modules.physics":"1.0.0",'
        '"com.unity.modules.imageconversion":"1.0.0","com.unity.modules.screencapture":"1.0.0"}}')
    (project / 'Assets/Vagues.cs').write_bytes((root / 'Vagues.cs').read_bytes())
    unity = os.environ.get('UNITY_EXE') or str(Path(os.environ['ProgramFiles']) /
            'Unity/Hub/Editor/6000.2.13f1/Editor/Unity.exe')
    sp.run([unity, '-batchmode', '-nographics', '-quit', '-projectPath', str(project),
            '-job-worker-count', '2', '-buildTarget', 'Win64', '-executeMethod', 'Vagues.Build',
            '-logFile', str(proof / 'editor.log')], cwd=root, check=True, timeout=360)
sp.run([str(player), '-screen-fullscreen', '0', '-screen-width', '486', '-screen-height', '864',
        '-silent-crashes', '-logFile', str(proof/'player.log'),
        '-proof', str(proof)], cwd=root, check=True, timeout=60)
print(proof)
print((proof / 'minute.csv').read_text())
