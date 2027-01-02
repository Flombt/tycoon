"""textes.py [dossier] : écart entre le texte dessiné de chaque bouton web et ce qui l'entoure (icône, bord, autre texte), aux trois tailles,
   texte normal et agrandi, bonus éteint, prêt et en cours. WEB=dossier : une autre version."""
import os, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from chrome import Chrome
GAPS = r"""(()=>{const out=[],seen=e=>{const r=e.getBoundingClientRect(),c=getComputedStyle(e);return r.width>1&&r.height>1&&c.visibility!=='hidden'&&c.display!=='none'};
for(const b of document.querySelectorAll('button,#coins')){if(!seen(b))continue;const B=b.getBoundingClientRect(),T=[],w=document.createTreeWalker(b,NodeFilter.SHOW_TEXT);
while(w.nextNode()){const n=w.currentNode;if(!n.data.trim()||!seen(n.parentElement))continue;const r=document.createRange();r.selectNodeContents(n);const f=parseFloat(getComputedStyle(n.parentElement).fontSize),q=[...r.getClientRects()];for(const k of q)T.push([k.left,(k.top+k.bottom)/2-f*.37,k.right,(k.top+k.bottom)/2+f*.37])}
const S=[...b.querySelectorAll('svg')].filter(seen).map(s=>{const r=s.getBoundingClientRect();return[r.left,r.top,r.right,r.bottom]}),gap=(a,o)=>Math.max(o[0]-a[2],a[0]-o[2],o[1]-a[3],a[1]-o[3]),name=b.textContent.trim().slice(0,40);
T.forEach((t,i)=>{out.push(['bord',Math.min(t[0]-B.left,B.right-t[2]),name],['haut ou bas',Math.min(t[1]-B.top,B.bottom-t[3]),name]);S.forEach(s=>out.push(['icône',gap(t,s),name]));T.slice(i+1).forEach(o=>out.push(['autre texte',gap(t,o),name]))})}for(const row of document.querySelectorAll('.row')){if(!seen(row))continue;const cap=row.querySelector('.cap'),buy=row.querySelector('.buy'),w=document.createTreeWalker(row,NodeFilter.SHOW_TEXT);   // la description reste entre l'icône et le bouton
while(w.nextNode()){const n=w.currentNode;if(!n.data.trim()||!n.parentElement.closest('.fact')||!seen(n.parentElement))continue;const r=document.createRange();r.selectNodeContents(n);for(const k of r.getClientRects()){if(cap&&seen(cap))out.push(['description',k.left-cap.getBoundingClientRect().right,n.data]);if(buy&&seen(buy))out.push(['description',buy.getBoundingClientRect().left-k.right,n.data])}}}
return out})()"""
WANT = {'description': 3, 'bord': 4, 'haut ou bas': 3, 'icône': 3, 'autre texte': 1.5}; least, bad, n = {}, [], 0; shots = sys.argv[1] if len(sys.argv) > 1 else None
c = Chrome(486, 864, 2, port=8662)
try:
    for w, h in ((486, 864), (390, 844), (360, 640)):
        c.size(w, h); c.open('index.html', .3); c.run('localStorage.clear(),1'); c.call('Page.reload'); time.sleep(.6); c.run("T.game.begin(),1")
        for large in (0, 1):
            c.run("T.prefs.large=%s,T.prefs.calm=true,T.game.savePrefs(),1" % ('true' if large else 'false'))
            for state in (0, 1, 2):
                if state == 2: c.run("(()=>{const g=T.game;g.switchMode('max');const s=g.session,t=s.state;s.unlimited=false;t.coins=987.6e15;t.gems=98765;t.stations=[390,383,376,369,362,355,348,341];t.cadence=12;t.model=4;t.halls=2;t.run=9e17;g.hud.shown=t.coins;return 1})()")
                c.run("(()=>{const g=T.game,s=g.session;s.state.charge=%d;s.frenzy=%d;s.droneLeft=28;g.world.drone=1;g.hud.close();return 1})()" % (100 if state == 1 else 20, 600 if state == 2 else 0)); time.sleep(.4)
                if state == 2:          # les boutons des halls et du recentrage ne passent pas sous les compteurs
                    c.run("(()=>{const g=T.game;g.session.state.halls=3;g.world.auto=false;g.hud.refresh();return 1})()"); time.sleep(.3)
                    gap = c.run("(()=>{const t=document.getElementById('tools').getBoundingClientRect(),p=document.getElementById('purse').getBoundingClientRect();return Math.max(p.left-t.right,t.top-p.bottom)})()"); n += 1; where = f'{w}, {"agrandi" if large else "normal"}, trois halls'
                    if 'compteurs' not in least or gap < least['compteurs'][0]: least['compteurs'] = (gap, where, 'halls')
                    if gap < 4: bad.append(('compteurs', round(gap, 1), where, 'halls'))
                    if shots: os.makedirs(shots, exist_ok=True); c.shot(f'{shots}/textes-web-{w}-{"grand-" if large else ""}halls.png')
                    c.run("T.game.session.state.halls=2,T.game.world.auto=true,1")
                for tab in ('', 'usine', 'kits', 'buts', 'gen', 'regl'):
                    if tab: c.run("T.game.hud.show('%s'),1" % tab); time.sleep(.35)
                    where = f'{w}, {"agrandi" if large else "normal"}, état {state}, {tab or "usine seule"}'
                    for kind, gap, name in c.run(GAPS):
                        n += 1
                        if kind not in least or gap < least[kind][0]: least[kind] = (gap, where, name)
                        if gap < WANT[kind]: bad.append((kind, round(gap, 1), where, name))
                    if shots and tab in ('', 'usine'): os.makedirs(shots, exist_ok=True); c.shot(f'{shots}/textes-web-{w}-{"grand-" if large else ""}{state}-{tab or "seule"}.png')
                if state == 2: c.run("T.game.switchMode('partie'),T.game.hud.closeModal(),1")
finally: c.close()
for k, (g, where, name) in least.items(): print(f'plus petit écart, {k} : {g:.1f} points ({where}, « {name} »)')
for b in bad[:14]: print('      ', *b)
print(f'{n} écarts mesurés, {len(bad)} trop petits'); sys.exit(bool(bad))
