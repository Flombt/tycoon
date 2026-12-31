"""Démarre deux fois le lecteur livré sur un nouveau profil de test Windows."""
from pathlib import Path
import json
import subprocess
import time

GAME = Path(__file__).resolve().parents[4] / 'Futurs_jeux/water-park'
PLAYER = GAME / 'Builds/Windows/Tycoon.exe'
OUT = GAME / f'reprise-{time.time_ns()}'


def passage(numero):
    folder = OUT / 'profil'
    log = OUT / f'jeu-{numero}.log'
    process = subprocess.Popen([str(PLAYER), '-noaudio', '-screen-fullscreen','0',
        '-screen-width','486','-screen-height','864','-park-save',str(folder),'-logFile',str(log)], cwd=GAME)
    print("Première partie, acheter les caissiers puis fermer le jeu." if numero == 1
          else "Vérifier la reprise puis fermer le jeu.", flush=True)
    process.wait()
    if process.returncode:
        raise RuntimeError(process.returncode)
    if any(error in log.read_text(encoding='utf8', errors='replace') for error in ('Exception:', 'Assertion failed')):
        raise RuntimeError('Consulter le journal du lecteur')
    latest = max((folder/'partie').glob('*.sav'),key=lambda p:p.stat().st_mtime_ns)
    raw = latest.read_bytes()
    state = json.loads(raw[raw.index(b'{'):])
    result = {k:state[k] for k in ('tick','coins','served','nextVisitor')}
    if state['facilities'][0]['speed'] < 2:
        raise ValueError('Caissiers non améliorés')
    result['caissiers'] = state['facilities'][0]['speed']
    print(numero, result, flush=True)
    return result


if __name__ == '__main__':
    OUT.mkdir()
    print(OUT, flush=True)
    first, second = passage(1), passage(2)
    if second['tick'] <= first['tick'] or second['nextVisitor'] < first['nextVisitor'] or second['served'] < first['served']:
        raise ValueError('Continuité non démontrée')
    (OUT/'continuité.json').write_text(json.dumps([first,second]),encoding='utf8')
