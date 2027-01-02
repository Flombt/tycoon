// gestes de l'équipe, mesurés sur la scène sans écran pendant cinq minutes de jeu
const S=O.SITE,HZ=O.HZ;
class Faux{constructor(){this.list=[];this.halos=0}mesh(k){const st=this,q={box:k.box?k.box():null,kit:k,push(m){st.list.push([q.key,m,q])}};return q}forget(){}glow(){this.halos++}portrait(){return ''}}
const st=new Faux(),W=new O.World(st);const mesh=W.lib.mesh.bind(W.lib);W.lib.mesh=k=>{const q=mesh(k);if(q)q.key=k;return q};
const g=O.Session.complete(S);W.bind(g);W.grow=W.grow.map(()=>1);
const col=(m,i)=>{const v=[m[i],m[4+i],m[8+i]],n=Math.hypot(...v);return v.map(x=>x/n)},dt=(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2];
// orientation du bras dans le repère du corps : axe du bras (y local) 
const rel=(b,a)=>[0,1,2].map(i=>dt(col(b,i),col(a,1)));const ang=(u,v)=>Math.acos(Math.max(-1,Math.min(1,dt(u,v))));
function mesure(calm){W.calm=calm;let pairs=0,same=0,rest={},move={},prev={};const poses={};
 for(let T=0;T<300*HZ;T+=3){st.list.length=0;W.crew(T);const P=[];let c=null;for(const[k,m]of st.list){if(k==='body'){c={m:m.slice(),a:[],l:[]};P.push(c)}else if(k==='arm')c.a.push(rel(c.m,m));else if(k==='leg')c.l.push(rel(c.m,m))}
  P.forEach((p,n)=>{const q=prev[n];p.v=q?Math.hypot(p.m[3]-q.m[3],p.m[11]-q.m[11]):1;p.idle=p.v<1e-4;if(q&&p.idle){rest[n]=(rest[n]||0)+1;move[n]=(move[n]||0)+Math.max(ang(p.a[0],q.a[0]),ang(p.a[1],q.a[1]))+Math.abs(ang(col(p.m,2),col(q.m,2)))}prev[n]=p});
  for(let i=0;i<P.length;i++)for(let j=0;j<i;j++)if(P[i].idle&&P[j].idle&&Math.hypot(P[i].m[3]-P[j].m[3],P[i].m[11]-P[j].m[11])<9){pairs++;if(ang(P[i].a[0],P[j].a[0])<.2&&ang(P[i].a[1],P[j].a[1])<.2)same++}}
 const r = Object.keys(rest).map(n => move[n] / rest[n] * 10); return { seen: r.length, pairs, same: same / Math.max(1, pairs), least: Math.min(...r), most: Math.max(...r) }; }
const live = mesure(false), calm = mesure(true); let bad = 0;
const test = (name, ok) => { if (!ok) bad++; print((ok ? '  ✓ ' : '  ✗ ') + name); };
test(`l'équipe est dessinée (${live.seen} personnes, ${live.pairs} arrêts voisins)`, live.seen > 9 && live.pairs > 100);
test(`deux voisins à l'arrêt n'ont pas la même pose (${(live.same * 100).toFixed(1)} % du temps)`, live.same < .05);
test(`personne n'est figé (au moins ${live.least.toFixed(2)} rad/s à l'arrêt)`, live.least > .5);
test(`« Réduire les animations » calme les gestes (${live.most.toFixed(2)} → ${calm.most.toFixed(2)} rad/s au plus)`, calm.most < live.most * .4);
print(bad ? `${bad} échec(s)` : 'Gestes validés'); if (bad) throw Error('gestes');
