# Marges des textes dans les boutons de la page web : trois tailles d'écran, texte normal et agrandi, Gains ×2 actif ou non.
#   python3 marges_web.py            TRONE_WEB=<dossier> pour mesurer une autre copie du jeu
import json
from chrome import Jeu
COTE,ICONE,HAUT=4,3,1.5      # le moins permis, en pixels : texte et bord, texte et icône, encre et bord haut ou bas
MESURE="""(ou=>{const o=[],vu=n=>{for(;n&&n.id!=='hud';n=n.parentElement){const c=getComputedStyle(n);if(c.display==='none'||c.visibility==='hidden')return false}return true};
for(const b of document.querySelectorAll('#hud button,#hud .acheter,#hud .chip,#hud .pilule,#hud .but,#hud .bulle,#hud .suivi,#hud .ouvrir,#hud .onglet,#hud .mesures div')){if(!vu(b))continue;const q=b.getBoundingClientRect(),c=getComputedStyle(b),bas=parseFloat(c.borderBottomWidth)||0;if(!q.width)continue;const nom=(b.textContent.trim()||b.className).slice(0,34)+' ['+b.className+']',tk=b.classList.contains('ticket')?6:0;
const textes=[],w=document.createTreeWalker(b,4);let n;while(n=w.nextNode()){if(!n.textContent.trim()||n.parentElement.closest('svg'))continue;const r=document.createRange();r.selectNodeContents(n);const f=parseFloat(getComputedStyle(n.parentElement).fontSize);for(const l of r.getClientRects())if(l.width>1){const m=(l.top+l.bottom)/2;textes.push({x0:l.left,x1:l.right,y0:m-f*.45,y1:m+f*.45,t:n})}}
if(b.classList.contains('but'))for(const e of b.querySelectorAll('span'))if(e.scrollHeight>e.clientHeight+1&&e.className!=='jauge')o.push(['coupé',e.clientHeight-e.scrollHeight,nom,ou]);
const ic=[...b.querySelectorAll('svg')].map(e=>e.getBoundingClientRect()).filter(e=>e.width);const nu=!c.backgroundColor||c.backgroundColor==='rgba(0, 0, 0, 0)';
for(const t of textes){const d=Math.min(t.x0-q.left,q.right-t.x1)-tk,v=Math.min(t.y0-q.top,q.bottom-bas-t.y1);if(!nu){o.push(['cote',d,nom,ou]);o.push(['haut',v,nom,ou])}else if(d<-.5)o.push(['cote',d,nom,ou]);
for(const i of ic){const h=Math.max(i.left-t.x1,t.x0-i.right),u=Math.max(i.top-t.y1,t.y0-i.bottom);o.push(['icone',u>0?Math.max(h,u+2):h,nom,ou])}
for(const s of textes)if(s!==t&&s.t!==t.t){const h=Math.max(s.x0-t.x1,t.x0-s.x1),u=Math.max(s.y0-t.y1,t.y0-s.y1);if(Math.max(h,u)<0)o.push(['texte',Math.max(h,u),nom,ou])}}}
return JSON.stringify(o)})"""
pire={};ko={};n=0
for w,h in((486,864),(390,844),(360,640)):
    with Jeu(w,h,2) as c:
        c.js("""(()=>{const j=TF.jeu;j.image=()=>{};localStorage.clear();j.sauver=()=>false;const s=new TF.Session(TF.site,null,{});j.lier(s);for(let i=0;i<3000;i++)s.step();
        globalThis.cas=(riche,boost,offre)=>{const j=TF.jeu,s=j.s,w=s.state.wallet;s.state.coins=riche?987654321:12;w.gems=riche?12345:10;s.state.boostThrough=boost?s.tick+1799*30:0;w.offer=offre||'';w.offerCash=offre==='prime'?123456:0;w.shownAt=w.clock;s.state.hintSeen=!!offre};return 1})()""")
        for grand in(0,1):
            c.js(f"TF.jeu.prefs.grand={'true' if grand else 'false'};TF.jeu.appliquer();1")
            for boost in(0,1):
                for etat in(0,1,2):      # au départ, à mi-chemin, tout en haut
                    c.js("(e=>{const j=TF.jeu;if(j.hud.page)j.hud.fermer();const s=j.s;if(e){s.state.zones=3;s.state.parking=e>1?10:5;s.state.facilities.forEach((f,i)=>{f.level=e>1?5:1+i%4;f.speed=e>1?5:1+i%5;f.fare=e>1?5:1+(i*2)%5});}else{s.state.zones=1;s.state.parking=1;s.state.facilities.forEach((f,i)=>{f.level=j.s.site.facilities[i].openLevel;f.speed=f.fare=1})}return 1})("+str(etat)+")")
                    for riche in(0,1):
                        for offre in('','prime','group'):
                            c.js(f"TF.jeu.confirme=false;if(TF.jeu.hud.page)TF.jeu.hud.fermer();cas({riche},{boost},'{offre}');TF.jeu.hud.dessiner();TF.jeu.hud.chaqueImage();1");ou=f"{w} {'grand' if grand else 'normal'} {'×2' if boost else '—'} état {etat} {'riche' if riche else 'pauvre'} carte {offre}"
                            for g in json.loads(c.js(MESURE+'('+json.dumps(ou)+')')):
                                n+=1;k=g[0];pire[k]=min(pire.get(k,(99,)),(g[1],g[2],g[3]));seuil={'cote':COTE,'icone':ICONE,'haut':HAUT,'texte':-.5,'coupé':0}[k]
                                if g[1]<seuil:ko.setdefault((k,g[2]),[]).append((round(g[1],1),g[3]))
                        for page in("'usine'","'quai'","'carnet'","'gains'","'reglages'","'atelier',0","'atelier',1","'atelier',8","'atelier',12","'saison'","'retour'","'demande'"):
                            c.js(f"cas({riche},{boost},'');1")
                            if page=="'retour'":c.js("(w=>{w.baseCash=12345678;w.absenceSeconds=28800})(TF.jeu.s.state.wallet);1")
                            c.js("TF.jeu.hud.ouvrir('reglages');TF.jeu.confirme=true;TF.jeu.hud.dessiner();1" if page=="'demande'" else f"TF.jeu.hud.ouvrir({page});1")
                            ou=f"{w} {'grand' if grand else 'normal'} {'×2' if boost else '—'} état {etat} {'riche' if riche else 'pauvre'} {page}"
                            for g in json.loads(c.js(MESURE+'('+json.dumps(ou)+')')):
                                n+=1;k=g[0];pire[k]=min(pire.get(k,(99,)),(g[1],g[2],g[3]));seuil={'cote':COTE,'icone':ICONE,'haut':HAUT,'texte':-.5,'coupé':0}[k]
                                if g[1]<seuil:ko.setdefault((k,g[2]),[]).append((round(g[1],1),g[3]))
                            c.js("TF.jeu.s.state.wallet.baseCash=0;TF.jeu.s.state.wallet.absenceSeconds=0;1")
print(n,'mesures');[print('  au plus près,',k,':',round(v[0],1),'px ·',v[1],'·',v[2]) for k,v in sorted(pire.items())]
for (k,b),l in sorted(ko.items(),key=lambda e:min(e[1]))[:40]:print('ÉCHEC',k,b,':',len(l),'fois, pire',min(l))
print(len(ko),'texte(s) trop près')
