# Le jeu web joué dans un Chrome sans fenêtre : appuis perdus, écouteurs en double, cadrage des fiches, ancienne sauvegarde.
#   python3 unity/Tests/comparer/appuis_web.py            le jeu d'ici
#   TRONE_WEB=<autre copie> python3 …/appuis_web.py       une autre copie, pour comparer
#   … --ecrire <fichier> | --relire <fichier>             garde une partie jouée, ou en rouvre une
import json,sys,time
from chrome import Jeu
ko=0
def dire(ok,quoi,detail=''):
    global ko;ko+=not ok;print(('ok    ' if ok else 'ÉCHEC ')+quoi+(' : '+str(detail) if detail!='' else ''),flush=True)
PAGES=[None,('atelier',0),('atelier',1),('usine',None),('quai',None),('carnet',None),('gains',None),('saison',None),('reglages',None)]
AIDE='''window.B='[data-achat],[data-page],[data-act]';window.K=b=>b.dataset.achat?'achat='+b.dataset.achat:b.dataset.page?'page='+b.dataset.page:'act='+b.dataset.act;window.T=[];
window.vus=()=>{const h=TF.jeu.hud,f=!!h.page,l=[];for(const b of document.querySelectorAll(B)){if(f!==h.e.fiche.contains(b))continue;const r=b.getBoundingClientRect(),c=h.e.corps.getBoundingClientRect();if(!r.width||getComputedStyle(b).visibility==='hidden')continue;l.push(K(b))}return [...new Set(l)]};
window.lieu=k=>{const b=[...document.querySelectorAll(B)].find(n=>K(n)===k);if(!b)return null;const c=TF.jeu.hud.e.corps;if(c.contains(b)){const r=b.getBoundingClientRect(),q=c.getBoundingClientRect();if(r.top<q.top+4||r.bottom>q.bottom-4)c.scrollTop+=r.top-q.top-q.height/2}const r=b.getBoundingClientRect(),x=r.left+r.width/2,y=r.top+r.height/2,e=document.elementFromPoint(x,y);return e&&b.contains(e)?[x,y]:null};
window.espions=()=>{const j=TF.jeu,h=j.hud;window.V={o:h.ouvrir,a:j.agir,b:j.acheter};h.ouvrir=(p,n)=>{T.push('page='+p+(n===undefined?'':':'+n))};j.agir=v=>{T.push('act='+v);return true};j.acheter=v=>{T.push('achat='+v);return true}};
window.libre=()=>{const j=TF.jeu,h=j.hud;h.ouvrir=V.o;j.agir=V.a;j.acheter=V.b};1'''
def souris(c,t,x,y):c.call('Input.dispatchMouseEvent',type=t,x=x,y=y,button='left' if t!='mouseMoved' else 'none',clickCount=0 if t=='mouseMoved' else 1)
def fiche(c,p):
    c.js("TF.jeu.hud.fermer();1");time.sleep(.3)
    if p:c.js(f"TF.jeu.hud.ouvrir('{p[0]}'{'' if p[1] is None else ','+str(p[1])});1");time.sleep(.32)
def appuis(c,quoi,entre,pas=1):
    n=bons=0;rates=[];k=0
    for p in PAGES:
        fiche(c,p)
        for cle in c.js('vus()'):
            k+=1
            if k%pas:continue
            q=c.js(f'lieu({json.dumps(cle)})');time.sleep(.03);q=c.js(f'lieu({json.dumps(cle)})')
            if not q:continue
            time.sleep(.36);c.js('T.length=0;espions();1');souris(c,'mouseMoved',*q);souris(c,'mousePressed',*q);entre(c);souris(c,'mouseReleased',*q);time.sleep(.03);t=c.js('libre(),T');n+=1
            if t==[cle]:bons+=1
            else:rates.append(f"{p[0] if p else 'carte'} {cle} → {'+'.join(t) or 'rien'}")
    dire(bons==n and n>0,quoi,f"{bons}/{n}"+(' · '+' ; '.join(rates[:5]) if rates else ''))
def option(n):return sys.argv[sys.argv.index(n)+1] if n in sys.argv else None
with Jeu(486,864,1) as c:
    if option('--ecrire'):
        c.js("(()=>{const j=TF.jeu,s=j.s;for(let k=0;k<30*900;k++){s.step();if(k%300===0)for(let i=0;i<13;i++)for(const q of ['level','speed'])s.buy(s.quote(q,i))}j.sauver()})()")
        d=c.js("({l:Object.fromEntries(Object.entries(localStorage)),t:TF.jeu.s.tick,o:TF.jeu.s.openCount,n:TF.jeu.s.state.served})");json.dump(d,open(option('--ecrire'),'w'));print('partie gardée',d['t'],d['o'],d['n']);sys.exit()
    if option('--relire'):
        d=json.load(open(option('--relire')));c.js("addEventListener('pagehide',e=>e.stopImmediatePropagation(),true);TF.jeu.sauver=()=>true;localStorage.clear();for(const [k,v] of Object.entries("+json.dumps(d['l'])+"))localStorage.setItem(k,v);1");c.call('Page.reload');time.sleep(4)
        r=c.js("({t:TF.jeu.s.tick,o:TF.jeu.s.openCount,n:TF.jeu.s.state.served})");time.sleep(3);t=c.js("TF.jeu.s.tick");dire(r['t']>=d['t'] and r['o']==d['o'] and r['n']>=d['n'] and t>r['t'],"une partie d'avant s'ouvre et continue",f"pas {d['t']} puis {r['t']} puis {t}, {r['o']} ateliers, {r['n']} livrées");sys.exit(ko>0)
    c.js(AIDE);c.js("TF.jeu.s.state.hintSeen=true;TF.jeu.prefs.offres=false;1")
    # --- écouteurs, sons et particules
    e=lambda:c.js("(()=>{const j=TF.jeu,v=j.son.jouer;let n=0;j.son.jouer=()=>{n++};const p=j.monde.poussieres.length;j.s.raise('goal',{goal:j.s.site.goals[0]});j.son.jouer=v;return [j.s.listeners.length,n]})()")
    a=e();c.js("TF.jeu.agir('max');1");b=e();c.js("TF.jeu.agir('max');1");r=e();c.js("TF.jeu.agir('max');TF.jeu.agir('max');1");r2=e()
    c.js("(()=>{const j=TF.jeu,s=new TF.Session(TF.site,JSON.parse(JSON.stringify(TF.Session.complete(TF.site).state)));j.lier(s);j.agir('saison')})()");d=e();c.js("TF.jeu.agir('saison');TF.jeu.monde.lier(TF.jeu.s);1");f=e()
    c.js("(async()=>{const g=TF.jeu.monde.scene.gl||TF.jeu.monde.canvas.getContext('webgl2'),x=g.getExtension('WEBGL_lose_context');x.loseContext();await new Promise(r=>setTimeout(r,200));x.restoreContext();await new Promise(r=>setTimeout(r,800))})()");g=e()
    dire(a==b==r==r2==d==f==g,'sons et particules entendus une seule fois',f"[écouteurs, sons par objectif] départ {a}, maximum {b}, retour {r}, encore {r2}, saison {d}, image rétablie {g}")
    # --- appuis
    c.js("(()=>{const j=TF.jeu,s=new TF.Session(TF.site,JSON.parse(JSON.stringify(TF.Session.complete(TF.site).state)));s.state.facilities[1].level=0;s.state.items=[];s.state.hintSeen=true;j.lier(s);j.sauver=()=>true})()")
    appuis(c,'fiche immobile',lambda c:time.sleep(.06))
    appuis(c,"boutons recréés pendant l'appui",lambda c:c.js("(()=>{const h=TF.jeu.hud;for(const n of [h.e.corps,document.querySelector('.bas')])if(n)n.innerHTML=n.innerHTML;h.e.corps._h=null})()"))
    appuis(c,'fiche qui bouge sous le doigt',lambda c:c.js("(()=>{const b=TF.jeu.hud.e.corps,o=b.scrollTop;b.scrollTop=o+50;if(b.scrollTop===o)b.scrollTop=o-50;return new Promise(r=>requestAnimationFrame(()=>r(1)))})()"))
    n=bons=0;rates=[]
    for p in PAGES[1:]:
        for ms in (40,90,150,220):
            fiche(c,None);time.sleep(.36);q=c.js(f"(async()=>{{T.length=0;TF.jeu.hud.ouvrir('{p[0]}'{'' if p[1] is None else ','+str(p[1])});await new Promise(r=>setTimeout(r,{ms}));const l=vus().filter(k=>lieu(k));if(!l.length)return null;const k=l[{ms}%l.length],a=lieu(k);espions();const h=TF.jeu.hud,e=document.elementFromPoint(a[0],a[1]),o={{bubbles:true,clientX:a[0],clientY:a[1],pointerId:1,isPrimary:true,button:0}};e.dispatchEvent(new PointerEvent('pointerdown',o));await new Promise(r=>setTimeout(r,70));const f=document.elementFromPoint(a[0],a[1]);f.dispatchEvent(new PointerEvent('pointerup',o));if(e===f||(e.closest(B)&&e.closest(B)===f.closest(B)))f.dispatchEvent(new MouseEvent('click',{{bubbles:true,clientX:a[0],clientY:a[1],detail:1}}));await new Promise(r=>setTimeout(r,40));libre();return [k,[...T]]}})()")
            if not q:continue
            n+=1
            if q[1]==[q[0]]:bons+=1
            else:rates.append(f"{p[0]} {ms} ms {q[0]} → {'+'.join(q[1]) or 'rien'}")
    dire(bons==n and n>0,'appui pendant que la fiche monte',f"{bons}/{n}"+(' · '+' ; '.join(rates[:5]) if rates else ''))
    n=bons=0;rates=[]
    for ms in (30,60,100,150,220):
        fiche(c,None);time.sleep(.4);q=c.js("lieu('page=usine')");c.js("(()=>{T.length=0;const j=TF.jeu;window.V={b:j.acheter,a:j.agir};j.acheter=v=>{T.push('achat='+v);return true};j.agir=v=>{T.push('act='+v);return true}})()")
        for k in range(2):
            souris(c,'mouseMoved',*q);souris(c,'mousePressed',*q);time.sleep(.02);souris(c,'mouseReleased',*q)
            if not k:time.sleep(ms/1000)
        time.sleep(.05);t=c.js("(()=>{TF.jeu.acheter=V.b;TF.jeu.agir=V.a;return [T,TF.jeu.hud.page&&TF.jeu.hud.page.nom]})()");n+=1
        if t==[[],'usine']:bons+=1
        else:rates.append(f"{ms} ms → {t}")
    dire(bons==n,'deux appuis rapides au même endroit',f"{bons}/{n}"+(' · '+' ; '.join(rates) if rates else ''))
    # --- le bouton Sauvegarder, du doigt au message, puis relu sur le disque
    n=bons=0
    for k in range(20):
        c.js("delete TF.jeu.sauver;TF.jeu.lier(new TF.Session(TF.site));document.querySelectorAll('.annonce').forEach(x=>x.remove());1") if k==0 else c.js("document.querySelectorAll('.annonce').forEach(x=>x.remove());1")
        fiche(c,('reglages',None));time.sleep(.3);q=c.js("lieu('act=sauver')");time.sleep(.02);q=c.js("lieu('act=sauver')");souris(c,'mousePressed',*q);souris(c,'mouseReleased',*q);time.sleep(.05);n+=1
        bons+=bool(c.js("!!document.querySelector('.annonce')&&document.querySelector('.annonce').textContent.includes('sauvegardée')"))
    dire(bons==n,'« Sauvegarder », du bouton au message',f'{bons}/{n}')
    # --- cadrage et cadrans dans la vraie page
    if c.js("!!TF.cadrage"):
        for w,h in ((486,864),(390,844),(360,640)):
            c.call('Emulation.setDeviceMetricsOverride',width=w,height=h,deviceScaleFactor=1,mobile=False);time.sleep(.5);fiche(c,None)
            r=c.js("(async()=>{const j=TF.jeu,m=j.monde,l=[];let g=99;j.lier(TF.Session.complete(TF.site));for(let k=-1;k<13;k++){j.hud.ouvrir(k<0?'quai':'atelier',k<0?undefined:k);await new Promise(r=>setTimeout(r,330));Object.assign(m.cam,{x:m.cam.tx,z:m.cam.tz,ppm:m.cam.tp});const fr=k<0?{x:0,z:0}:j.s.frames[k],b=k<0?TF.cadrage.quai(j.s.dock().bays):TF.cadrage.atelier(TF.site.facilities[k],fr,j.s.state.facilities[k].level,false),e=m.ecran(fr.x,0,fr.z),p=m.cam.ppm,bas=document.querySelector('.bourse').getBoundingClientRect().bottom,q=Math.min(e.y-b.y1*p-bas,j.hud.e.fiche.getBoundingClientRect().top-(e.y-b.y0*p),e.x+b.x0*p,m.w-e.x-b.x1*p);g=Math.min(g,q);if(q<0)l.push((k<0?'quai':TF.site.facilities[k].id)+' '+q.toFixed(0))}return [g,l]})()")
            dire(not r[1],f'chaque fiche montre tout son sujet, {w} × {h}',f"marge {r[0]:.1f} px {' '.join(r[1])}")
print(f'{ko} échec(s)');sys.exit(ko>0)
