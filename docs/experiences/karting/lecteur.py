"""Depuis IDLE_GAME_FACTORY, vérifier le joueur livré sur la partie d'essai réservée."""
import ctypes as c
from ctypes import wintypes as w
import hashlib
import json
from pathlib import Path
import sys
import time
import zlib
from PIL import ImageGrab

sys.path.insert(0, str(Path.cwd()))
from usine.essai import ouvrir
from usine.unity import _tour_de_revue

root = Path('../Futurs_jeux/karting').resolve()
out = root / 'Fabrique/essai'
exe = root / 'Builds/Windows/Tycoon.exe'
u = c.windll.user32
u.SetProcessDPIAware()
callback = c.WINFUNCTYPE(w.BOOL, w.HWND, w.LPARAM)


def fenetre(p):
    wins = []

    @callback
    def visite(h, _):
        pid = w.DWORD()
        u.GetWindowThreadProcessId(h, c.byref(pid))
        if pid.value == p.pid and u.IsWindowVisible(h):
            rc = w.RECT()
            u.GetClientRect(h, c.byref(rc))
            if rc.right >= 300 and rc.bottom >= 500:
                wins.append((h, rc.right, rc.bottom))
        return True
    u.EnumWindows(visite, 0)
    return wins[0] if wins else None


def jouer(n, secondes):
    p = ouvrir(root, 0)
    try:
        until = time.monotonic() + 90
        while not fenetre(p):
            assert p.poll() is None and time.monotonic() < until, 'Fenêtre introuvable'
            time.sleep(.25)
        time.sleep(secondes)
        h, x, y = fenetre(p)
        # Une capture Pillow peut inclure une fenêtre qui recouvre le joueur.
        # La reprise se vérifie sur disque même en cas de perte du premier plan.
        u.GetForegroundWindow.restype = w.HWND
        u.WindowFromPoint.argtypes = [w.POINT]
        u.WindowFromPoint.restype = w.HWND
        def visible():
            if u.GetForegroundWindow()!=h or u.IsIconic(h):
                return False
            pt = w.POINT()
            u.ClientToScreen(h, c.byref(pt))
            return all(u.WindowFromPoint(w.POINT(pt.x+i,pt.y+j))==h
                       for i in range(1,x,16) for j in range(1,y,16))
        if visible():
            pt=w.POINT()
            u.ClientToScreen(h, c.byref(pt))
            img=ImageGrab.grab((pt.x,pt.y,pt.x+x,pt.y+y),all_screens=True)
            if visible():
                img.save(out / f'ecran-{n}.png')
    finally:
        win = fenetre(p)
        if win and p.poll() is None:
            u.PostMessageW(win[0], 0x10, 0, 0)
        assert p.wait(timeout=45) == 0
    log = (out/'joueur.log').read_text('utf8', errors='replace')
    assert not any(e in log for e in ('Exception:', 'NullReferenceException', 'Crash!!!'))
    assert (x, y) == (486, 864), (x, y)
    revisions = {}
    for path in (out/'partie').glob('parc-?.sav'):
        head, data = path.read_bytes().split(b'\n', 1)
        mark, version, revision, crc = head.split()
        assert mark == b'TYCOONPARK' and version == b'1' and zlib.crc32(data) == int(crc, 16)
        revisions[int(revision)] = json.loads(data)
    last = max(revisions)
    d = revisions[last]
    assert d['site'] == 'karting' and d['tick'] > 0
    return dict(revision=last, client=[x, y], secondes=secondes, crc_valides=len(revisions),
                tick=d['tick'], site=d['site'], pieces=d['coins'], servis=d['served'])


if __name__ == '__main__':
    assert not list((out/'partie').glob('*.sav')), "Conserver l'essai précédent avant un nouveau test"
    with _tour_de_revue():
        a = jouer(1, 38)
        print(a, flush=True)
        b = jouer(2, 18)
        print(b, flush=True)
    assert b['revision'] > a['revision'] and b['tick'] > a['tick'] and b['pieces'] >= a['pieces'] > 180 and b["servis"] >= a["servis"] > 0
    report = dict(sha256=hashlib.sha256(exe.read_bytes()).hexdigest(), premier=a, reprise=b)
    (out/'lecture.json').write_text(json.dumps(report, indent=2), 'utf8')
