# Moments figés du jeu web, les mêmes que « -capture <dossier> -poses » dans le jeu Unity.
#   python3 poses.py <dossier> [largeur hauteur densité]
import sys,os;ICI=os.path.dirname(os.path.abspath(__file__));sys.path.insert(0,ICI);from chrome import *
out=sys.argv[1];w=int(sys.argv[2]) if len(sys.argv)>2 else 486;h=int(sys.argv[3]) if len(sys.argv)>3 else 864;dpr=float(sys.argv[4]) if len(sys.argv)>4 else 2;os.makedirs(out,exist_ok=True)
with Jeu(w,h,dpr) as c:
    print(c.js("typeof TF.jeu+' '+devicePixelRatio+' '+innerWidth+'x'+innerHeight+' '+TF.jeu.s.state.tick"))
    c.js("""(()=>{const j=TF.jeu;j.image=()=>{};localStorage.clear();j.sauver=()=>false;j.lier(new TF.Session(TF.site,null,{}));
    globalThis.passer=s=>{for(let i=0;i<s*30;i++)j.s.step();j.monde.capture();j.monde.capture();};
    globalThis.pose=()=>new Promise(r=>{let n=0;const f=()=>{for(let i=0;i<10;i++)j.monde.image(.05,1);j.hud.dessiner();j.hud.chaqueImage();if(++n<18)requestAnimationFrame(f);else r(j.s.state.tick+' '+Math.round(j.s.coins));};requestAnimationFrame(f);});return 1})()""")
    TX='''(()=>{const o=[];const w=document.createTreeWalker(document.querySelector('#hud'),4);let n;while(n=w.nextNode()){const t=n.textContent.trim();if(!t)continue;const e=n.parentElement;const cs=getComputedStyle(e);if(cs.visibility=='hidden')continue;const r=document.createRange();r.selectNodeContents(n);const b=r.getBoundingClientRect();if(!b.width)continue;o.push([t,b.x.toFixed(2),b.y.toFixed(2),b.width.toFixed(2),b.height.toFixed(2),cs.fontSize].join('\\t'))}return o.join('\\n')})()'''
    def P(n):print(n,c.js('pose()'));c.photo(f'{out}/{n}.png');open(f'{out}/{n}.txt','w').write(c.js(TX))
    c.js('passer(60)');P('p01-depart')
    for n,g in [('p02-atelier',"'atelier',TF.jeu.s.source"),('p03-usine',"'usine'"),('p04-quai',"'quai'"),('p05-carnet',"'carnet'"),('p06-gains',"'gains'"),('p07-reglages',"'reglages'")]:c.js(f'TF.jeu.hud.ouvrir({g});1');P(n)
    c.js("""(()=>{const j=TF.jeu;j.hud.fermer();j.monde.recentrer();j.s.state.coins=1e9;for(let t=0;t<40;t++){for(let z=1;z<3;z++)j.s.buy(j.s.quote('zone',z));for(let i=0;i<j.s.site.facilities.length;i++)for(const k of ['level','speed','fare'])if(t<25||k!=='level')j.s.buy(j.s.quote(k,i));if(t%4===0)j.s.buy(j.s.quote('parking',0));passer(10);}j.s.state.hintSeen=true;return 1})()""");P('p08-milieu')
    c.js("TF.jeu.monde.viser(0,41,TF.jeu.monde.H*.42,TF.jeu.monde.base);1");P('p09-milieu-zone-2')
    c.js("TF.jeu.agir('max');TF.jeu.hud.dessiner();passer(60);1");P('p10-maximum');c.js("TF.jeu.monde.recentrer();1");P('p11-maximum-centre')
    c.js("TF.jeu.monde.viser(20,54,TF.jeu.monde.H*.45,TF.jeu.monde.base*1.6);1");P('p12-maximum-pres');c.js("TF.jeu.monde.viser(-.6,9.5,TF.jeu.monde.H/2,TF.jeu.monde.base*2.4);1");P('p13-tres-pres')
