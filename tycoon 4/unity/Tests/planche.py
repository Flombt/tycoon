"""planche.py sortie.png dossier_web dossier_unity nom [nom...] : web en haut, Unity en bas."""
import os, sys, base64
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from chrome import Chrome
def sheet(c, out, rows, height):
    urls = [['data:image/png;base64,' + base64.b64encode(open(f, 'rb').read()).decode() if os.path.exists(f) else '' for f in r] for r in rows]
    r = c.run('''(async(R,H)=>{const L=await Promise.all(R.map(r=>Promise.all(r.map(u=>new Promise(k=>{const i=new Image();i.onload=()=>k(i);i.onerror=()=>k(null);i.src=u})))));const c=document.createElement('canvas'),W=L.map(r=>r.reduce((a,i)=>a+(i?i.width*H/i.height+6:0),0));c.width=Math.max(...W);c.height=R.length*(H+6);const x=c.getContext('2d');x.fillStyle='#f0f';x.fillRect(0,0,c.width,c.height);L.forEach((r,y)=>{let a=0;for(const i of r)if(i){const w=i.width*H/i.height;x.drawImage(i,a,y*(H+6),w,H);a+=w+6}});return c.toDataURL().split(',')[1]})(%s,%d)''' % (repr(urls), height))
    open(out, 'wb').write(base64.b64decode(r))
if __name__ == '__main__':
    out, web, uni, *names = sys.argv[1:]; H = int(os.environ.get('H', 900)); c = Chrome(port=8626)
    try: sheet(c, out, [[os.path.join(d, n + '.png') for n in names] for d in (web, uni)], H)
    finally: c.close()
