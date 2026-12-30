"""Contrôle du lecteur distribué, sans entrée dans le profil du joueur."""
from adapter import unity,jeu
from pathlib import Path
import tempfile
import json
import ctypes
from ctypes import wintypes as wt
import subprocess
import time
import zlib
import hashlib
from PIL import ImageGrab

u=ctypes.windll.user32
u.SetProcessDPIAware()
callback=ctypes.WINFUNCTYPE(wt.BOOL,wt.HWND,wt.LPARAM)
def fenetre(pid):
    result=[]
    @callback
    def lire(hwnd,arg):
        owner=wt.DWORD()
        u.GetWindowThreadProcessId(hwnd,ctypes.byref(owner))
        if owner.value==pid and u.IsWindowVisible(hwnd):
            rect=wt.RECT()
            u.GetClientRect(hwnd,ctypes.byref(rect))
            if rect.right>0 and rect.bottom>0:
                result.append((rect.right*rect.bottom,hwnd,rect.right,rect.bottom))
        return True
    u.EnumWindows(lire,0)
    return max(result) if result else None

def profil(tmp):
    revisions=[]
    for p in Path(tmp).glob("partie/parc-*.sav"):
        header,payload=p.read_bytes().split(b'\n',1)
        magic,version,rev,crc=header.split()
        assert magic==b"TYCOONPARK" and zlib.crc32(payload)==int(crc,16)
        revisions.append((int(rev),json.loads(payload)))
    n,etat=max(revisions)
    return dict(revision=n,**{k:etat[k] for k in ('site','tick','coins','earned','nextVisitor','zones','parkingLevel')})

def lancer(tmp,i):
    journal=out/f"joueur{i}.log"
    p=subprocess.Popen([str(exe),'-noaudio','-screen-fullscreen','0','-screen-width','486','-screen-height','864','-park-save',str(tmp),'-logFile',str(journal)])
    try:
        for j in range(90):
            if fenetre(p.pid) or p.poll() is not None:
                break
            time.sleep(.5)
        for j in range(120):
            if journal.exists() and "UnloadTime:" in journal.read_text(encoding="utf-8",errors="replace"):
                break
            time.sleep(.5)
        time.sleep(20 if i==1 else 11)
        _,hwnd,w,h=fenetre(p.pid)
        photo=ImageGrab.grab(window=hwnd)
        photo.save(out/f"fenetre{i}.png")
        assert (w,h)==(486,864),(w,h)
    finally:
        if p.poll() is None and (f:=fenetre(p.pid)):
            u.PostMessageW(wt.HWND(f[1]),0x10,0,0)
        code=p.wait(timeout=45)
    assert code==0 and 'Exception:' not in journal.read_text(encoding="utf-8",errors="replace")
    return dict(largeur=w,hauteur=h,code=code,**profil(tmp))

exe=jeu/"Builds/Windows/Tycoon.exe"
out=jeu/"Fabrique/lecture-windows"
out.mkdir(exist_ok=True)
with unity._tour_de_revue(), tempfile.TemporaryDirectory(dir=out) as tmp:
    a,b=lancer(tmp,1),lancer(tmp,2)
    print(a,b)
    assert b['site']==a['site'] and b['revision']>a['revision'] and b['tick']>a['tick']>0
    assert b['nextVisitor']>=a['nextVisitor'] and b['earned']>=a['earned']
    fichiers=[exe]+list((exe.parent/'Tycoon_Data/Managed').glob('*Tycoon*.dll'))
    preuve=dict(sha256={p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in fichiers},parties=[a,b])
    (out/"lecture.json").write_text(json.dumps(preuve,indent=2),encoding="utf8")
