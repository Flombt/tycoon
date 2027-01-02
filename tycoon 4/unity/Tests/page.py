"""Contrôles de la page web dans un vrai navigateur, avec de vrais clics et de vraies touches.
   page.py [dossier des images]     WEB=dossier page.py : les mêmes contrôles sur une autre version du jeu"""
import json, os, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from chrome import Chrome
out = sys.argv[1] if len(sys.argv) > 1 else None
if out: os.makedirs(out, exist_ok=True)
good = bad = 0
def check(name, ok, detail=''):
    global good, bad
    good += bool(ok); bad += not ok; print(('ok     ' if ok else 'ÉCHEC  ') + name + (' : ' + str(detail) if detail != '' else ''))
c = Chrome(port=int(os.environ.get('PORT', 8625)))
SPY = """(()=>{const add=EventTarget.prototype.addEventListener,name=t=>t===window?'window':t===document?'document':t.id?'#'+t.id:'';window.__ecoute={};
EventTarget.prototype.addEventListener=function(k,...a){const n=name(this);if(n){const q=n+' '+k;__ecoute[q]=(__ecoute[q]||0)+1;}return add.call(this,k,...a);};})()"""
c.call('Page.addScriptToEvaluateOnNewDocument', source=SPY)
START = "(()=>{const g=T.game;g.strike('Space');g.lift(g.deck.map.Space);return 1})()"
def fresh(w=486, h=864, state='', start=True):
    c.size(w, h); c.open('index.html', .2); c.run('localStorage.clear(),1'); c.open('index.html', .9)
    if start: c.run(START); time.sleep(.5)
    if state: c.run('(()=>{const g=T.game,s=g.session,st=s.state;%s;g.hud.refresh();return 1})()' % state)
def center(sel): return c.run("(()=>{const e=document.querySelector(%s);e.scrollIntoView({block:'center'});const r=e.getBoundingClientRect();return [r.left+r.width/2,r.top+r.height/2]})()" % json.dumps(sel))
def hold(sel, seconds):
    x, y = center(sel); c.mouse('move', x, y); c.mouse('down', x, y); time.sleep(seconds); c.mouse('up', x, y)
levels = lambda: c.run('T.game.session.state.stations.join(" ")')
# Tout ce qui dépasse, se recouvre ou se cache : rectangles réellement affichés.
BOXES = """(()=>{const g=T.game,seen=e=>e&&!e.hidden&&getComputedStyle(e).display!=='none'&&getComputedStyle(e).visibility!=='hidden'&&e.getBoundingClientRect().width>0,o={};
for(const id of ['next','drone','strip','tools','tabs'])for(const e of (id==='strip'?['word','frenzy']:[id]).map(i=>document.getElementById(i)))if(seen(e)){const r=e.getBoundingClientRect();o[e.id]=[r.left,r.top,r.right,r.bottom];}
for(const id of ['coins','gems']){const r=document.getElementById(id).getBoundingClientRect();o[id]=[r.left,r.top,r.right,r.bottom];}
const v=g.viewWorld;return {o,v:[v.x,v.y,v.x+v.w,v.y+v.h]}})()"""
def clashes():
    d = c.run(BOXES); o = d['o']; v = d['v']; out = []
    for a in ('next', 'drone'):
        if a not in o: continue
        r = o[a]
        if r[0] < v[0] - .5 or r[1] < v[1] - .5 or r[2] > v[2] + .5 or r[3] > v[3] + .5: out.append(a + ' déborde')
        for b, q in o.items():
            if b == a or b == 'next' and a == 'drone' and False: continue
            if min(r[2], q[2]) - max(r[0], q[0]) > 1 and min(r[3], q[3]) - max(r[1], q[1]) > 1: out.append(a + ' sur ' + b)
    return o, out
# Cadre de l'usine à l'écran : plateau et haut des machines
FRAME = """(()=>{const g=T.game,w=g.world,b=w.bounds(),p=[];for(const x of [b.x0,b.x1])for(const z of [b.z0,Math.max(b.z1,b.padZ)])for(const y of [0,z<-10?5.4:1])p.push(w.cam.project([x+w.focus*T.HALL_PITCH,y,z]));
const s=document.getElementById('sheet').getBoundingClientRect(),q=document.getElementById('coins').getBoundingClientRect();return {top:Math.min(...p.map(a=>a[1])),bottom:Math.max(...p.map(a=>a[1])),left:Math.min(...p.map(a=>a[0])),right:Math.max(...p.map(a=>a[0])),sheet:s.top,purse:q.bottom,w:g.viewWorld.w,world:g.viewWorld.h}})()"""
try:
    # première image d'une partie neuve
    c.size(486, 864); c.open('index.html', .2); c.run('localStorage.clear(),1'); c.call('Page.reload'); time.sleep(.3)
    a = c.run('({n:T.game.session.items.length,g:T.game.session.halls[0],t:T.game.session.state.total,go:!!T.game.started,a:T.game.session.state.active})')
    check('première image : usine prête et vide, rien de simulé en cachette', a['n'] == 0 and a['g'] < .3 and a['t'] == 0 and a['a'] < 1 and not a['go'], str(a))
    if out: c.shot(out + '/web-premiere-image.png')
    for i in range(50):
        b = c.run('({n:T.game.session.items.length,a:T.game.session.state.active,s:(T.game.session.items[0]||{}).s})')
        if b['n']: break
        time.sleep(.1)
    check('premier boîtier sur le tapis en moins de 5 s', b['n'] > 0 and b['a'] < 5, str(b))

    # maintenir « Installer » : une machine, puis plus rien
    fresh(state='st.coins=1e6'); c.run("T.game.hud.show('usine'),1"); time.sleep(.4); hold('.row.fresh .buy', .75); a = levels(); time.sleep(1.2); b = levels()
    check('maintenir « Installer » installe une seule machine', a.split()[1] == '1', a); check('rien ne s’achète après le relâchement', a == b, a + ' puis ' + b)
    row = '.row:not(.fresh):has(.cap)'; n = int(levels().split()[0])
    c.run("[...document.querySelectorAll('#sheet-body .row')].find(r=>r.querySelector('b').textContent==='Moulage').querySelector('.buy').id='essai-moulage',1"); hold('#essai-moulage', 1.2); a = int(levels().split()[0]); time.sleep(.6); b = int(levels().split()[0])
    check('maintenir « Améliorer » répète l’achat, puis s’arrête', a > n + 3 and a == b, f'niveau {n}, {a}, puis {b}')
    fresh(state='st.coins=1e9;st.stations=[1,1,0,0,0,0,0,0]'); c.run("T.game.hud.show('usine'),1"); time.sleep(.3); x, y = center('.row.fresh .buy'); c.mouse('move', x, y); c.mouse('down', x, y); time.sleep(.1); c.run("T.game.confirm('Essai','','Oui',()=>{}),1"); time.sleep(1); a = levels(); c.mouse('up', x, y); check('une fenêtre qui s’ouvre arrête l’achat maintenu', a == '1 1 0 0 0 0 0 0', a)

    # sons et gestes après des changements de partie : jamais deux fois
    COUNT = "(()=>{const g=T.game,A=g.audio;if(!A.__k){A.__k=A.key;A.__n=0;A.key=function(...a){A.__n++;return A.__k.apply(A,a)};g.__s=0;const f=g.strike;g.strike=function(...a){g.__s++;return f.apply(g,a)}}A.__n=g.__s=0;return 1})()"
    def one():
        c.run(COUNT); k0 = c.run('T.game.session.state.stats.keys'); c.key('down', 'KeyG', 'g'); time.sleep(.05); c.key('up', 'KeyG', 'g'); time.sleep(.05); return c.run('[T.game.__s,T.game.audio.__n,T.game.session.state.stats.keys-%d]' % k0)
    fresh(); before, l0 = one(), c.run('JSON.stringify(__ecoute)')
    c.run("(()=>{const g=T.game;for(let i=0;i<3;i++){g.switchMode('essai');g.switchMode('partie');g.switchMode('max');g.switchMode('partie')}g.reset();g.session.state.run=1e14;g.prestige();g.hud.close();g.hud.closeModal();return 1})()"); time.sleep(.3)
    after, l1 = one(), c.run('JSON.stringify(__ecoute)'); l0, l1 = json.loads(l0), json.loads(l1); more = {k: (l0.get(k, 0), v) for k, v in l1.items() if v != l0.get(k, 0)}
    check('une touche : une frappe et deux sons (enfoncée, relâchée), avant et après 14 changements de partie', before == after == [1, 2, 1], f'{before} puis {after}'); check('aucun écouteur ajouté deux fois', not more, more or f'{sum(l1.values())} écouteurs')
    x, y = c.run("(()=>{const g=T.game,k=g.deck.map.KeyF,q=g.deck.cam.project([k.x,.5,k.z]);return [q[0],q[1]]})()"); c.run(COUNT); c.mouse('move', x, y); c.mouse('down', x, y); time.sleep(.05); c.mouse('up', x, y); time.sleep(.05); a = c.run('[T.game.__s,T.game.audio.__n]'); check('un clic sur une touche : une frappe', a == [1, 2], a)
    c.run("T.game.hud.show('usine'),1"); time.sleep(.4); a = c.run("(()=>{const g=T.game;let n=0;const f=g.click;g.click=function(){n++;return f.call(g)};document.querySelector('#tabs [data-tab=kits]').click();g.click=f;return n})()"); check('un onglet : un seul clic', a == 1, a)

    # nouvelle génération : bonus gardé, texte complet
    fresh(state='st.run=4e14;st.plates=10;s.frenzy=9'); c.run("T.game.hud.show('gen'),document.querySelector('.gen .buy').click(),1"); t = c.run("document.querySelector('#modal p').textContent"); print('       « ' + t + ' »')
    q = c.run('({n:T.game.session.platesReady,b:T.PRESTIGE.bonus})'); total = round((10 + q['n']) * q['b'] * 100); check('la question dit le bonus total obtenu', f'{total:,}'.replace(',', '\u202f') + ' %' in t, f'{total} %'); check('et tout ce qui repart de zéro', all(w in t for w in ('machines', 'modèle', 'cadence', 'halls', 'pièces')))
    f0 = c.run('T.game.session.frenzy'); c.run("[...document.querySelectorAll('#modal button')].pop().click(),1"); f1 = c.run('T.game.session.frenzy'); check('la frénésie en cours continue dans la nouvelle usine', f0 - .5 < f1 <= f0, f'{f0:.1f} s puis {f1:.1f} s')
    c.run('T.game.save(),1'); c.open('index.html', .8); f2 = c.run('T.game.session.frenzy'); check('et après fermeture', f1 - 1.5 < f2 <= f1, f'{f2:.1f} s')

    # essai et vitrine
    fresh(state='st.coins=777;st.gems=55'); c.run("T.game.save(),T.game.switchMode('essai'),1"); c.run("(()=>{const d=Date.now;Date.now=()=>d()+600000;T.game.switchMode('partie');Date.now=d;return 1})()"); time.sleep(.2); check('l’argent gagné pendant l’essai est annoncé', c.run("document.querySelector('#modal').textContent").startswith('Pendant ton absence'), c.run("document.querySelector('#modal').textContent")[:60])
    c.run("T.game.hud.closeModal(),T.game.save(),T.game.switchMode('max'),T.game.hud.show('regl'),1"); shown = c.run("[...document.querySelectorAll('#sheet-body .set span')].map(e=>e.textContent).filter(t=>/Réinit/.test(t)).length"); c.run("T.game.reset(),1"); g = c.run('T.game.session.state.gems'); check('la vitrine ne peut pas effacer la vraie partie', not shown and g == 55, f'{g} joyaux')
    fresh(state='s.unlimited=true;st.coins=500'); a = c.run("(()=>{const g=T.game,s=g.session,c=s.state.coins,q=s.quote('station',1);g.hud.show('usine');const t=document.querySelector('.row.fresh .buy').textContent;s.buy(q);return [t,s.state.coins-c,s.state.stations[1]]})()"); check('gratuit : « Offert », aucune pièce débitée', a[0] == 'InstallerOffert' and a[1] == 0 and a[2] == 1, a)
    c.run("T.game.session.state.run=39.9999e12,T.game.session.unlimited=false,T.game.hud.show('gen'),1"); time.sleep(.3); a = c.run("[document.querySelector('.gen .bar i').style.width,document.querySelector('.need').textContent,T.game.session.platesReady]"); check('la jauge ne montre pas 100 % avant l’ouverture', float(a[0][:-1]) <= 99 or a[2] > 0, a)

    # étiquettes et cadrage à toutes les tailles
    for w, h in ((486, 864), (390, 844), (360, 640), (700, 400), (844, 390), (1280, 800)):
        wrong, missing = [], []
        fresh(w, h)
        for n in range(1, 9):
            c.run("(()=>{const g=T.game,s=g.session;s.state.stations=s.state.stations.map((_,i)=>i<%d?5:0);s.exit=s.exitTarget();s.droneLeft=30;g.world.drone=1;g.world.first=true;g.hud.refresh();return 1})()" % n); time.sleep(.25); o, bad_ones = clashes(); wrong += [f'{n} machines : {t}' for t in bad_ones]
            if n < 8 and 'next' not in o: missing.append(n)
        check(f'{w} × {h} : aucune étiquette sous un compteur, un bouton ou une autre', not wrong, '; '.join(wrong[:6])); check(f'{w} × {h} : la prochaine machine est toujours annoncée', not missing, 'manque avec ' + str(missing) + ' machines' if missing else '')
        if out: c.shot(f'{out}/web-{w}x{h}-tout.png')
        if w < 900 and h > 480:
            fresh(w, h); f = c.run(FRAME); check(f'{w} × {h} : tout le plateau tient à l’écran', f['left'] >= 0 and f['right'] <= f['w'] and f['top'] >= f['purse'] - 1 and f['bottom'] <= f['world'], {k: round(v) for k, v in f.items()})
            if out: c.shot(f'{out}/web-{w}x{h}-debut.png')
            c.run("T.game.hud.show('usine'),1"); time.sleep(1.3); f = c.run(FRAME); check(f'{w} × {h} : l’usine reste visible au-dessus de la fiche', f['top'] >= f['purse'] - 1 and f['bottom'] <= f['sheet'] + 1, {k: round(v) for k, v in f.items()})
            if out: c.shot(f'{out}/web-{w}x{h}-fiche.png')
            c.run("(()=>{const g=T.game;g.session.state.run=4.4e13;g.hud.show('gen');return 1})()"); time.sleep(.5); g = c.run("[document.querySelector('.gen button').getBoundingClientRect().bottom, document.querySelector('#tabs').getBoundingClientRect().top]"); check(f'{w} × {h} : le bouton de génération est visible sans défiler', g[0] <= g[1], g)
            if out: c.shot(f'{out}/web-{w}x{h}-generation.png')
    check('aucune erreur dans la page', not c.log, c.log[:2])
finally: c.close()
print(f'{good} contrôles réussis, {bad} échec(s)'); sys.exit(bool(bad))
