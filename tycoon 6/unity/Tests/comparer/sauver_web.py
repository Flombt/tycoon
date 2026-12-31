# « Sauvegarder » dans la vraie page web : visé à chaque image pendant que la fiche monte, se redessine et se ferme, puis chaque réponse possible.
# TRONE_WEB=<dossier> python3 sauver_web.py : le même essai, aux mêmes instants, sur une autre copie du jeu.
import sys,time
from chrome import Jeu
ko=0
def dire(oui,quoi,detail=''):
    global ko
    if not oui:ko+=1
    print(('ok    ' if oui else 'ÉCHEC ')+quoi+(' : '+detail if detail else ''),flush=True)
OUTILS="""(()=>{const w=ms=>new Promise(r=>setTimeout(r,ms)),im=()=>new Promise(r=>requestAnimationFrame(()=>r())),h=()=>TF.jeu.hud,B='[data-act="sauver"]';
window.LENT=0;(function boucle(){requestAnimationFrame(boucle);if(LENT){const t=performance.now();while(performance.now()-t<LENT);}})();
const lieu=()=>{const f=document.querySelector('.fiche'),b=f.querySelector(B);if(!b||getComputedStyle(f).visibility==='hidden')return null;const q=b.getBoundingClientRect();return[q.left+q.width/2,q.top+q.height/2]};
const nom=t=>{const b=t&&t.closest('[data-achat],[data-page],[data-act]');return b?(b.dataset.achat||b.dataset.page||b.dataset.act):t?(t.id||t.className||t.nodeName):'rien'};
const jeter=(type,p)=>{const t=document.elementFromPoint(p[0],p[1]);if(!t)return'dehors';t.dispatchEvent(new PointerEvent(type,{bubbles:true,cancelable:true,clientX:p[0],clientY:p[1],pointerId:1,isPrimary:true,button:0}));return nom(t)};
let sous=null;const bas=p=>{sous=document.elementFromPoint(p[0],p[1]);return jeter('pointerdown',p)},haut=p=>{const t=document.elementFromPoint(p[0],p[1]),n=jeter('pointerup',p);if(t&&sous){const a=sous.closest('button'),c=t.closest('button');if(t===sous||a&&a===c)t.dispatchEvent(new MouseEvent('click',{bubbles:true,clientX:p[0],clientY:p[1],detail:1}))}return n};
HTMLCanvasElement.prototype.setPointerCapture=function(){};
const annonce=()=>{const l=document.querySelectorAll('.annonce');return l.length?l[l.length-1].textContent:null};
const effet=ouverte=>{const j=TF.jeu,a=annonce(),p=h().page&&h().page.nom;if(a==='Partie sauvegardée')return'répond';if(a)return'autre message : '+a;if(j.s.showcase)return'Tout au maximum';if(j.confirme)return'Réinitialiser';if(!j.s.state.hintSeen)return'Revoir l’aide';if(!p)return ouverte?'ferme la fiche sans rien dire':'rien, fiche fermée';return p==='reglages'?'rien':'ouvre '+p};
const remettre=async()=>{LENT=0;const j=TF.jeu;if(j.s.showcase){j.agir('max');await w(320)}j.confirme=false;j.s.state.hintSeen=true;j.s.state.wallet.quiet=true;if(h().page)h().fermer();await w(330);document.querySelectorAll('.annonce').forEach(x=>x.remove())};
const monter=()=>{const c=h().e.corps,b=c.querySelector(B),q=b.offsetTop+b.offsetHeight-c.offsetTop;if(q>c.scrollTop+c.clientHeight)c.scrollTop=q-c.clientHeight+8};
window.E={w,im,lieu,monter,bas,haut,annonce,effet,remettre,repos:async()=>{await remettre();h().ouvrir('reglages');monter();await w(420);return lieu()},
essai:async(moment,visee,k,lent,repos)=>{await remettre();const ferme=moment==='ferme',c=h().e.corps;let p=repos;h().ouvrir('reglages');monter();if(moment!=='monte'){await w(420)}LENT=lent;if(moment!=='monte')await im();if(ferme)h().fermer();
const l=[],t0=performance.now();for(let i=0;i<=k;i++){await im();const q=lieu();if(q)l.push(q);else if(ferme)l.length=0}if(visee!=='repos'){if(!l.length)return null;p=l[Math.max(0,l.length-(visee==='vu'?1:4))]}if(p[1]>innerHeight-2||p[1]<2)return null;const t=Math.round(performance.now()-t0),a=bas(p);await im();if(moment==='redessine'){for(let i=0;i<k%6;i++)await im();c.innerHTML=c.innerHTML;c._h=null;h().dessiner()}await im();const b=haut(p);await im();await im();LENT=0;return[effet(!ferme),t,a,b]}}})();1"""
with Jeu() as c:
    c.js(OUTILS);c.js("(()=>{const j=TF.jeu,s=new TF.Session(TF.site,JSON.parse(JSON.stringify(TF.Session.complete(TF.site).state)));s.state.hintSeen=true;s.state.coins=1e7;j.prefs.offres=false;j.lier(s)})();1")
    repos=c.js("E.repos()");total=[0,0];print('     au repos, le bouton est à',[round(x) for x in repos])
    for lent in (0,100,250):
        images,fois=(18,1) if not lent else (5,4) if lent==100 else (4,4)
        for moment,m in (('monte','la fiche monte'),('redessine','la fiche se redessine'),('ferme','la fiche se ferme')):
            for visee,v in (('vu','visé là où il est montré'),('essai','visé trois images plus tôt'),('repos','visé là où il va se poser')) if moment=='monte' else (('vu','visé là où il est montré'),):
                n=bons=0;r=[]
                for k in range(images):
                    for _ in range(fois):
                        q=c.js(f"E.essai('{moment}','{visee}',{k},{lent},{repos})")
                        if not q:continue
                        n+=1
                        if q[0]=='répond':bons+=1
                        else:r.append(f'{q[1]} ms {q[0]} [bas {q[2]}, haut {q[3]}]')
                total[0]+=bons;total[1]+=n;dire(bons==n and n>0,f"{m}, {v}, {'images rapides' if not lent else str(1000//lent)+' images par seconde'}",f"{bons}/{n}"+(' · '+' ; '.join(r[:8]) if r else ''))
    print(f'     « Sauvegarder » à tous les instants : {total[0]}/{total[1]}',flush=True)
    # --- ce que « Sauvegarder » répond, deux appuis de suite à chaque fois : le second ne doit pas être muet
    c.js("E.remettre()");c.js("TF.jeu.lier(new TF.Session(TF.site));window.P2=async()=>{const r=[];for(let i=0;i<2;i++){await E.remettre2();TF.jeu.hud.ouvrir('reglages');E.monter();await E.w(420);const p=E.lieu();E.bas(p);await E.im();E.haut(p);await E.im();r.push(E.annonce())}return r};E.remettre2=async()=>{if(TF.jeu.hud.page)TF.jeu.hud.fermer();await E.w(330);document.querySelectorAll('.annonce').forEach(x=>x.remove())};1")
    def cas(quoi,avant,apres,attendu):
        c.js(avant+';1');r=c.js('P2()');c.js(apres+';1');dire(all(x and attendu in x for x in r),'réponse, '+quoi,' puis '.join(str(x) for x in r))
    cas('partie normale','0','0','Partie sauvegardée')
    cas('« Tout au maximum »',"TF.jeu.agir('max')","TF.jeu.agir('max')",'jamais sauvegardée')
    cas('écriture refusée',"window.SI=Storage.prototype.setItem;Storage.prototype.setItem=function(){throw new Error('plein')}","Storage.prototype.setItem=SI",'Sauvegarde impossible')
    cas('lecture refusée',"window.GI=Storage.prototype.getItem;Storage.prototype.getItem=function(){throw new Error('refus')}","Storage.prototype.getItem=GI",'Sauvegarde impossible')
    cas('écriture revenue','0','0','Partie sauvegardée')
    cas('nom du propriétaire effacé',"localStorage.removeItem('trone/proprietaire')",'0','Partie sauvegardée')
    cas('navigateur sans sauvegarde',"TF.jeu.sansDisque=true","TF.jeu.sansDisque=false",'Sauvegarde indisponible')
    cas('partie ouverte dans un autre onglet',"localStorage.setItem('trone/proprietaire','autre')",'0','dans un autre onglet')
print(f'{ko} échec(s)');sys.exit(ko>0)
