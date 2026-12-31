"""Images de référence du jeu web, sur les mêmes écrans que le scénario « -capture » du jeu Unity.
   captures.py dossier [largeur hauteur [densité]]"""
import os, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from chrome import Chrome
out = sys.argv[1]; w, h, d = (int(sys.argv[2]), int(sys.argv[3]), float(sys.argv[4]) if len(sys.argv) > 4 else 2) if len(sys.argv) > 3 else (486, 864, 2)
os.makedirs(out, exist_ok=True); c = Chrome(w, h, d)
def shot(name, wait=0.6): time.sleep(wait); c.shot(os.path.join(out, name + '.png'))
try:
    c.open(); shot('1-accueil', 1.2)
    c.run("(()=>{const g=T.game;g.strike('Space');setTimeout(()=>g.lift(g.deck.map.Space),90);return 1})()"); shot('2-partie', 1.2)
    for t in ('usine', 'kits', 'buts', 'gen', 'regl'): c.run("T.game.hud.show('%s'),1" % t); shot('3-' + t)
    c.run("T.game.hud.close(),T.game.confirm('Effacer cette partie ?','Machines, kits, joyaux et objectifs seront perdus. Les réglages restent.','Effacer',()=>{}),1"); shot('4-question')
    c.run("T.game.hud.closeModal(),T.game.switchMode('max'),1"); shot('5-max', 2)
    for t in ('usine', 'kits', 'gen'): c.run("T.game.hud.show('%s'),1" % t); shot('6-max-' + t)
    print('erreurs :', c.log)
finally: c.close()
