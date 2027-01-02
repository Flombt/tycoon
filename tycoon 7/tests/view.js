// Ce que montre l'écran, sans navigateur : cadrage des fiches, place des cadrans, décor, première vue.
//   sh tests/run.sh view
(function (T) {
  'use strict';
  const S = T.SITE, X = T.Session, R = T.Reseau; let ok = 0, rates = 0;
  const vrai = (v, m) => { if (v) ok++; else { rates++; print('RATÉ  ' + m); } };
  class Muet { constructor() { this.maillages = new Map(); this.halos = []; } maillage(nom, f) { const m = { nom, forme: f, rayon: f.rayon() }; this.maillages.set(nom, m); return m; } texte() { } commencer() { this.halos = []; } finir() { } poser() { } }
  T.Modeles.signes = () => null;
  const TAILLES = [[486, 864], [390, 844], [360, 640], [1280, 800]], ville = () => new T.Ville(new Muet());
  const regler = (cam, w, h, q) => { cam.taille(w, h); cam.quartiers = q; cam.rentrer(); cam.x = cam.vx; cam.z = cam.vz; cam.zoom = cam.vzoom; cam.haut = cam.vhaut = 0; cam.calculer(); };
  const bornes = (v, cam, garde) => { let b = [1e9, 1e9, -1e9, -1e9]; for (const d of v.biens) if (garde(d)) { const f = d.f, c = Math.cos(f[3]), s = Math.sin(f[3]), p = d.m.forme.v; for (let i = 0; i < p.length; i += 16) { const x = p[i] * f[4], y = p[i + 1] * f[5], z = p[i + 2] * f[6], e = cam.ecran(f[0] + x * c + z * s, f[1] + y, f[2] + z * c - x * s); b = [Math.min(b[0], e[0]), Math.min(b[1], e[1]), Math.max(b[2], e[0]), Math.max(b[3], e[1])]; } } return b; };

  // 1. toucher un lieu le montre en entier, du faîte aux portes, entre les compteurs et la fiche
  {
    let pire = 1e9, qui = '';
    S.lieux.forEach((l, i) => { for (let n = 1; n <= l.niveaux.length; n++) for (const fin of [0, 1]) {
      if (fin && n === l.niveaux.length) continue; const s = X.complete(null), q = s.e.lieux[i], v = ville(), cam = new T.Camera(); q.niveau = n; q.fin = fin ? s.e.tic + 300 : 0; q.debut = s.e.tic; if (l.niveaux[0].places) s.e.unites[i] = s.e.unites[i].slice(0, l.niveaux[n - 1].places); v.adapter(s);
      for (const [w, h] of TAILLES) for (const part of [Math.min(.7, 330 / h), Math.min(.7, 450 / h)]) { regler(cam, w, h, 4); cam.viser(v.cadre(s, i)); cam.vhaut = h * part; cam.cadrer(); cam.x = cam.vx; cam.z = cam.vz; cam.zoom = cam.vzoom; cam.haut = cam.vhaut; cam.calculer(); const b = bornes(v, cam, d => d.lieu === i), m = Math.min(b[0], w - b[2], b[1] - 58, h - cam.vhaut - 26 - b[3]); if (m < pire) { pire = m; qui = `${l.id} ${n}${fin ? ' en travaux' : ''} à ${w}×${h}, fiche ${Math.round(part * 100)} %, bords ${b.map(Math.round)}`; } }
    } });
    vrai(pire >= 0, `un lieu dépasse de ${-pire.toFixed(0)} px : ${qui}`); print('  fiche : au pire ' + pire.toFixed(0) + ' px de marge (' + qui + ')');
  }
  // 2. ce qui est ouvert au départ tient à l'écran, et les personnages restent lisibles
  for (const [w, h] of TAILLES) {
    const s = new X(null, 7), v = ville(), cam = new T.Camera(); v.adapter(s); regler(cam, w, h, 1); const b = bornes(v, cam, d => { const q = s.e.lieux[d.lieu]; return d.lieu >= 0 && q && q.niveau > 0 && !d.m.nom.startsWith('poteau'); }), k = R.lot(1), p = [[k.entree, 36], [k.sortie, 36], [k.entree, 22]].map(c => cam.ecran(c[0], 0, c[1]));
    const g = Math.min(b[0], ...p.map(q => q[0])), d = Math.max(b[2], ...p.map(q => q[0])), y0 = b[1], y1 = Math.max(b[3], ...p.map(q => q[1]));
    vrai(g >= 0 && d <= w && y0 >= 58 && y1 <= h - 78, `départ à ${w}×${h} : ${[g, y0, d, y1].map(Math.round)}`); vrai(cam.zoom >= (w === 360 ? 8.3 : 9), `personnages trop petits à ${w}×${h} : ${cam.zoom.toFixed(1)} px par mètre`); print(`  départ à ${w}×${h} : ${cam.zoom.toFixed(1)} px par mètre, de ${Math.round(y0)} à ${Math.round(y1)}`);
  }
  // 3. aucun cadran sous un bouton, sous un compteur ni sur un autre cadran, à toutes les distances
  if (T.Calque) {
    const rien = () => { }, g = new Proxy({}, { get: () => rien, set: () => true }), cal = new T.Calque({ getContext: () => g }); let vus = 0, rates3 = 0, perdus = 0;
    const s = X.complete(null, 11); for (let i = 0; i < 1800; i++) s.pas();
    for (const [w, h] of TAILLES) for (const [cx, cz, z] of [[0, 3.5, 1], [0, 0, .62], [40, -16, .62], [-52, -18, .62], [14, -66, .62], [0, -20, .34], [-42, 0, 1.3], [42, -70, .8]]) {
      const cam = new T.Camera(); regler(cam, w, h, 4); cam.aller(cx, cz, z); cam.x = cam.vx; cam.z = cam.vz; cam.zoom = cam.vzoom; cam.calculer(); cam.boites = [[w - 230, 12, w - 14, 58], [14, h - 78, w - 14, h - 14], [14, h - 148, 200, h - 90], [w - 64, h - 140, w - 14, h - 90]];
      for (let k = 0; k < 40; k++) { for (let i = 0; i < 9; i++) s.pas(); cal.dessiner(s, cam, .5, { densite: 1, reperes: [{ x: 0, y: 5, z: 0 }, { x: 1, y: 5, z: 0 }], reduit: true, t: 0 }); perdus += cal.perdus; const L = cam.places; vus += L.length; for (let a = 0; a < L.length; a++) { const p = L[a]; if (p[0] < p[2] || p[0] > w - p[2] || p[1] < p[2] || p[1] > h - p[2] || cam.boites.some(b => p[0] + p[2] > b[0] + .1 && p[0] - p[2] < b[2] - .1 && p[1] + p[2] > b[1] + .1 && p[1] - p[2] < b[3] - .1)) rates3++; for (let b = a + 1; b < L.length; b++) if (Math.hypot(p[0] - L[b][0], p[1] - L[b][1]) < p[2] + L[b][2] - .1) rates3++; } }
    }
    vrai(vus > 1000 && !rates3, `cadrans : ${rates3} recouvrements sur ${vus}`); print(`  cadrans : ${vus} posés, ${rates3} recouvrement, ${perdus} sans place`);
  }
  // 4. un arbre garde son espèce, sa place et sa taille quand un lieu s'agrandit ; aucun dans une rue, un passage ou un bâtiment
  {
    const s = new X(null, 7); s.e.quartiers = 4; const v = ville(), arbres = () => new Map(v.decor.filter(d => /^arbre/.test(d.m.nom)).map(d => [d.x.toFixed(2) + ',' + d.z.toFixed(2), d.m.nom + ' ' + d.f[4].toFixed(3) + ' ' + d.f[3].toFixed(3)])); let changes = 0, tours = 0, dedans = 0, route = 0;
    v.adapter(s); let avant = arbres();
    for (let n = 1; n <= 5; n++) S.lieux.forEach((l, i) => { if (n > l.niveaux.length) return; s.e.lieux[i].niveau = n; s.e.lieux[i].a = s.e.lieux[i].b = n; if (l.niveaux[0].places) while (s.e.unites[i].length < l.niveaux[n - 1].places) s.e.unites[i].push({ e: 'libre', client: 0, depuis: 0 }); if (n < 6) s.e.parking = Math.min(10, n * 2); v.adapter(s); const apres = arbres(); for (const [k, a] of apres) if (avant.has(k) && avant.get(k) !== a) changes++; avant = apres; tours++;
      for (const d of v.decor) if (/^arbre|^banc|^bac|^lampadaire|^statue/.test(d.m.nom)) { for (const r of v.rues) { const e = r.h ? Math.abs(d.z - r.k) : Math.abs(d.x - r.k), a = r.h ? d.x : d.z; if (e < 3.4 && a > r.a && a < r.b) route++; } for (const b of R.bandes) if (b.passage && b.q < s.e.quartiers && d.x > Math.min(b.x0, b.x1) - .4 && d.x < Math.max(b.x0, b.x1) + .4 && d.z > Math.min(b.z0, b.z1) - .4 && d.z < Math.max(b.z0, b.z1) + .4) route++; } });
    vrai(!changes, `${changes} arbres changent d’espèce ou de taille`); vrai(!route, `${route} objets sur une chaussée ou un passage`); print(`  décor : ${tours} agrandissements, ${avant.size} arbres, ${changes} changé, ${route} sur la chaussée`); void dedans;
  }
  // 5. aucun modèle ne montre deux couleurs dans le même plan : la carte hésiterait entre les deux et l'image scintillerait
  {
    // Triangles rangés par plan ; pour deux triangles du même plan et de couleurs différentes, la partie commune est découpée,
    // et n'est comptée que si aucun autre triangle ne la cache à la caméra (lacet du web et de la version Unity).
    const DIR=[-1,1].map(s=>{const p=46*Math.PI/180,y=s*11.5*Math.PI/180;return[Math.sin(y)*Math.cos(p),Math.sin(p),Math.cos(y)*Math.cos(p)];});
      const faces = f => {const V=f.v,G=new Map(),TT=[];for(let i=0;i<f.i.length;i+=3){const p=[0,1,2].map(k=>{const j=f.i[i+k]*16;return[V[j],V[j+1],V[j+2]];}),u=[0,1,2].map(k=>p[1][k]-p[0][k]),w=[0,1,2].map(k=>p[2][k]-p[0][k]);let N=[u[1]*w[2]-u[2]*w[1],u[2]*w[0]-u[0]*w[2],u[0]*w[1]-u[1]*w[0]];const L=Math.hypot(...N);if(L<1e-6)continue;TT.push([p[0],u,w]);N=N.map(x=>x/L);const j=f.i[i]*16;if(N[0]*V[j+3]+N[1]*V[j+4]+N[2]*V[j+5]<0)N=N.map(x=>-x);if(!DIR.some(d=>d[0]*N[0]+d[1]*N[1]+d[2]*N[2]>.02))continue;const cle=N.map(x=>Math.round(x*50)).join();if(!G.has(cle))G.set(cle,[]);G.get(cle).push({p,N,d:N[0]*p[0][0]+N[1]*p[0][1]+N[2]*p[0][2],c:V.slice(j+6,j+10).map(x=>x.toFixed(2)).join()});}
    const clip=(P,a,b)=>{const o=[];for(let i=0;i<P.length;i++){const p=P[i],q=P[(i+1)%P.length],d=r=>(b[0]-a[0])*(r[1]-a[1])-(b[1]-a[1])*(r[0]-a[0]),dp=d(p),dq=d(q);if(dp>=0)o.push(p);if(dp*dq<0){const t=dp/(dp-dq);o.push([p[0]+(q[0]-p[0])*t,p[1]+(q[1]-p[1])*t]);}}return o;},aire=P=>{let s=0;for(let i=0;i<P.length;i++){const p=P[i],q=P[(i+1)%P.length];s+=p[0]*q[1]-q[0]*p[1];}return s/2;};
    const cache=(o,d)=>{for(const[a,u,w]of TT){const h=[d[1]*w[2]-d[2]*w[1],d[2]*w[0]-d[0]*w[2],d[0]*w[1]-d[1]*w[0]],e=u[0]*h[0]+u[1]*h[1]+u[2]*h[2];if(Math.abs(e)<1e-9)continue;const s=[o[0]-a[0],o[1]-a[1],o[2]-a[2]],x=(s[0]*h[0]+s[1]*h[1]+s[2]*h[2])/e;if(x<0||x>1)continue;const q=[s[1]*u[2]-s[2]*u[1],s[2]*u[0]-s[0]*u[2],s[0]*u[1]-s[1]*u[0]],y=(d[0]*q[0]+d[1]*q[1]+d[2]*q[2])/e;if(y<0||x+y>1)continue;if((w[0]*q[0]+w[1]*q[1]+w[2]*q[2])/e>.004)return true;}return false;};
    const S=new Map();for(const L of G.values()){L.sort((a,b)=>a.d-b.d);for(let a=0;a<L.length;a++)for(let b=a+1;b<L.length&&L[b].d-L[a].d<.004;b++){const A=L[a],B=L[b];if(A.c===B.c)continue;const N=A.N,e=Math.abs(N[1])>.7?[1,0,0]:[0,1,0],U=[e[1]*N[2]-e[2]*N[1],e[2]*N[0]-e[0]*N[2],e[0]*N[1]-e[1]*N[0]],l=Math.hypot(...U),u=U.map(x=>x/l),w=[N[1]*u[2]-N[2]*u[1],N[2]*u[0]-N[0]*u[2],N[0]*u[1]-N[1]*u[0]],pr=t=>{const q=t.p.map(p=>[p[0]*u[0]+p[1]*u[1]+p[2]*u[2],p[0]*w[0]+p[1]*w[1]+p[2]*w[2]]);if(aire(q)<0)q.reverse();return q;},Q=pr(B);let R=pr(A);for(let k=0;k<3&&R.length;k++)R=clip(R,Q[k],Q[(k+1)%3]);const s=R.length>2?Math.abs(aire(R)):0;if(s<.0008)continue;
    // vu : au moins un point du recouvrement n'est caché par rien
    const mi=R.reduce((m,p)=>[m[0]+p[0]/R.length,m[1]+p[1]/R.length],[0,0]);const vu=[mi,...R.map(p=>[p[0]*.8+mi[0]*.2,p[1]*.8+mi[1]*.2])].some(p=>{const o=[0,1,2].map(k=>u[k]*p[0]+w[k]*p[1]+N[k]*(B.d+.002));return DIR.some(d=>d[0]*N[0]+d[1]*N[1]+d[2]*N[2]>.02&&!cache(o,d));});if(!vu)continue;const cle=A.c+' / '+B.c+' n='+N.map(x=>x.toFixed(1))+' d='+A.d.toFixed(2),o=S.get(cle)||{s:0,p:A.p[0].map(x=>+x.toFixed(2))};o.s+=s;S.set(cle,o);}}
    return[...S].map(([k,o])=>(o.s*1e4).toFixed(0)+' cm2 '+k+' vers '+o.p);};
    const vus = new Map(), v = ville(); for (let a = 1; a <= 5; a++) for (let n = 1; n <= 5; n++) for (const fin of [0, 1]) { const s = X.complete(null); S.lieux.forEach((l, i) => { const q = s.e.lieux[i], k = Math.min(n, l.niveaux.length); q.niveau = k; q.a = q.b = a; if (l.niveaux[0].places) s.e.unites[i] = s.e.unites[i].slice(0, l.niveaux[k - 1].places); if (fin && k < l.niveaux.length) { q.fin = s.e.tic + 300; q.debut = s.e.tic; } }); v.terrain = v.cleBiens = null; v.adapter(s); }
    for (const [nom, m] of v.r.maillages) if (nom !== 'sol') vus.set(nom, faces(m.forme)); const mauvais = [...vus].filter(e => e[1].length);
    vrai(vus.size > 150 && !mauvais.length, `faces confondues : ${mauvais.slice(0, 5).map(e => e[0] + ' ' + e[1][0]).join(' ; ')}`); print(`  modèles : ${vus.size} regardés, ${mauvais.length} avec des faces confondues`);
  }
  // 6. aucune enseigne ni aucun panneau caché par un arbre, un toit ou un lampadaire : au moins la moitié de chacun reste visible
  {
    let vus = 0; const caches = [];
    for (const niv of [1, 3, 5]) {
      const v = ville(), s = X.complete(null), TT = [], SI = []; S.lieux.forEach((l, i) => { const k = Math.min(niv, l.niveaux.length), q = s.e.lieux[i]; q.niveau = k; q.a = q.b = niv; if (l.niveaux[0].places) s.e.unites[i] = s.e.unites[i].slice(0, l.niveaux[k - 1].places); }); v.adapter(s);
      for (const d of [...v.biens, ...v.decor]) {
        const f = d.f, co = Math.cos(f[3]), si = Math.sin(f[3]), V = d.m.forme.v, I = d.m.forme.i, P = j => { const x = V[j * 16] * f[4], y = V[j * 16 + 1] * f[5], z = V[j * 16 + 2] * f[6]; return [f[0] + x * co + z * si, f[1] + y, f[2] - x * si + z * co]; }; let signe = null;
        for (let i = 0; i < I.length; i += 3) { const a = P(I[i]), b = P(I[i + 1]), c = P(I[i + 2]); TT.push([a, [0, 1, 2].map(k => b[k] - a[k]), [0, 1, 2].map(k => c[k] - a[k]), Math.min(a[0], b[0], c[0]), Math.max(a[0], b[0], c[0]), Math.max(a[2], b[2], c[2])]); if (V[I[i] * 16 + 9] === T.M.SIGNE) { if (!signe) SI.push(signe = { nom: d.m.nom + ' ' + d.x.toFixed(0) + ',' + d.z.toFixed(0), t: [] }); signe.t.push([a, b, c]); } }
      }
      for (const lacet of [-11.5, 11.5]) {
        const p = 46 * Math.PI / 180, y = lacet * Math.PI / 180, D = [Math.sin(y) * Math.cos(p), Math.sin(p), Math.cos(y) * Math.cos(p)];
        const cache = o => { for (const [a, u, w, x0, x1, z1] of TT) { if (z1 < o[2] - .1 || (D[0] > 0 ? x1 < o[0] - .1 || x0 > o[0] + 9 : x0 > o[0] + .1 || x1 < o[0] - 9)) continue; const h = [D[1] * w[2] - D[2] * w[1], D[2] * w[0] - D[0] * w[2], D[0] * w[1] - D[1] * w[0]], e = u[0] * h[0] + u[1] * h[1] + u[2] * h[2]; if (Math.abs(e) < 1e-9) continue; const q = [o[0] - a[0], o[1] - a[1], o[2] - a[2]], g = (q[0] * h[0] + q[1] * h[1] + q[2] * h[2]) / e; if (g < 0 || g > 1) continue; const r = [q[1] * u[2] - q[2] * u[1], q[2] * u[0] - q[0] * u[2], q[0] * u[1] - q[1] * u[0]], t = (D[0] * r[0] + D[1] * r[1] + D[2] * r[2]) / e; if (t >= 0 && g + t <= 1 && (w[0] * r[0] + w[1] * r[1] + w[2] * r[2]) / e > .02) return true; } return false; };
        for (const q of SI) { let n = 0, k = 0; for (const [a, b, c] of q.t) for (const [i, j] of [[.33, .33], [.6, .2], [.2, .6], [.2, .2], [.1, .8], [.8, .1]]) { n++; if (cache([0, 1, 2].map(m => a[m] * (1 - i - j) + b[m] * i + c[m] * j))) k++; } vus++; if (k > n / 2) caches.push(`${q.nom} niveau ${niv} lacet ${lacet} : ${k}/${n}`); }
      }
    }
    vrai(vus > 100 && !caches.length, `panneaux cachés : ${caches.slice(0, 6).join(' ; ')}`); print(`  panneaux : ${vus} regardés, ${caches.length} caché`);
  }
  // 7. visiteurs et conseillers ne traversent ni arbre, ni lampadaire, ni banc, ni panneau (dix minutes de jeu, à trois niveaux)
  {
    let vus = 0, n = 0; const qui = new Set();
    for (const niv of [1, 3, 5]) {
      const s = niv === 1 ? new X(null, 7) : X.complete(null), v = ville(), O = new Map(); if (niv > 1) S.lieux.forEach((l, i) => { const k = Math.min(niv, l.niveaux.length), q = s.e.lieux[i]; q.niveau = k; q.a = q.b = niv; if (l.niveaux[0].places) s.e.unites[i] = s.e.unites[i].slice(0, l.niveaux[k - 1].places); }); v.adapter(s);
      for (const d of [...v.decor, ...v.biens.filter(d => d.m.nom.startsWith('poteau'))]) {
        const V = d.m.forme.v; let b = [1e9, 1e9, -1e9, -1e9]; for (let i = 0; i < V.length; i += 16) { const y = V[i + 1] * d.f[5] + d.f[1], x = V[i] * d.f[4], z = V[i + 2] * d.f[6]; if (y > .15 && y < 1.5) b = [Math.min(b[0], x), Math.min(b[1], z), Math.max(b[2], x), Math.max(b[3], z)]; }
        if (b[0] < b[2] && b[2] - b[0] < 5 && b[3] - b[1] < 5) for (let i = -1; i < 2; i++) for (let j = -1; j < 2; j++) { const c = (Math.floor(d.f[0] / 4) + i) * 1000 + Math.floor(d.f[2] / 4) + j; O.set(c, [...(O.get(c) || []), [d.m.nom + ' ' + d.f[0].toFixed(1) + ',' + d.f[2].toFixed(1), d.f[0], d.f[2], Math.cos(d.f[3]), Math.sin(d.f[3]), b]]); }
      }
      s.e.graine = 5; for (let i = 0; i < 18000; i++) {
        if (i === 3000) s.inviter(); s.pas(); if (i % 4) continue;
        for (const L of [s.e.clients, s.e.agents]) for (const c of L) if (c.x !== undefined && c.pts) { vus++; for (const [nom, x, z, co, si, b] of O.get(Math.floor(c.x / 4) * 1000 + Math.floor(c.z / 4)) || []) { const dx = c.x - x, dz = c.z - z; const lx = dx * co - dz * si, lz = dx * si + dz * co; if (lx > b[0] - .3 && lx < b[2] + .3 && lz > b[1] - .3 && lz < b[3] + .3) { n++; qui.add(nom); } } }
      }
    }
    vrai(vus > 50000 && !n, `${n} passages à travers : ${[...qui].join(' ; ')}`); print(`  passants : ${vus} positions, ${n} dans un arbre, un banc ou un panneau`);
  }
  // 8. le cadran d'un bureau ne cache ni la tête de l'employé, ni l'enseigne
  {
    const rien = () => { }, g = new Proxy({}, { get: () => rien, set: () => true }), cal = new T.Calque({ getContext: () => g }); let vus = 0, tetes = 0, noms = 0, vides = 0, N = [];
    cal.cadran = (x, y, r, p, ico) => { if (ico !== 'porte') N.push([x, y, r]); };
    for (const s of [new X(null, 5), X.complete(null, 11)]) for (const [w, h] of TAILLES) for (const z of [.8, 1, 1.5]) {
      const cam = new T.Camera(); regler(cam, w, h, s.e.quartiers); cam.aller(0, 3.5, z); cam.x = cam.vx; cam.z = cam.vz; cam.zoom = cam.vzoom; cam.calculer(); cam.boites = [];
      for (let k = 0; k < 60; k++) {
        for (let i = 0; i < 20; i++) s.pas(); N = []; const C = s.e.clients; s.e.clients = C.filter(c => c.ph === 'bureau'); cal.dessiner(s, cam, .5, { densite: 1, reperes: [], reduit: true, t: 0 });
        const P = s.e.clients; s.e.clients = C; if (P.length && !N.length) vides++;
        for (const [x, y, r] of N) { vus++; for (const c of P) { const t = cam.ecran(c.x, 1.85, 2.1); if (Math.hypot(t[0] - x, t[1] - y) < r + cam.zoom * .2) tetes++; } const e = cam.ecran(0, 3.42, 1.22); if (Math.abs(x - e[0]) < 5.4 * cam.zoom && y - r < e[1] - Math.abs(x - e[0]) * .18 - 1 && y + r > e[1] - 1.3 * cam.zoom) noms++; }
      }
    }
    vrai(vus > 300 && !tetes && !noms && vides < vus * .1, `bureaux : ${tetes} têtes et ${noms} enseignes sous un cadran, ${vides} images sans cadran, sur ${vus}`); print(`  bureaux : ${vus} cadrans, ${tetes} sur un employé, ${noms} sur l’enseigne, ${vides} images sans cadran`);
  }
  // 9. personne de figé, jamais deux voisins dans la même posture ; « Mouvements réduits » les calme ; une portière s'ouvre et se ferme
  {
    const un = reduit => {
      const s = X.complete(null, 11), v = ville(), cam = new T.Camera(); let P = [], portes = 0, avant = null, debout = 0, figes = 0, pareils = 0, images = 0, ouvert = 0; v.reduit = reduit; regler(cam, 486, 864, 4); cam.aller(0, 3.5, 1); cam.x = cam.vx; cam.z = cam.vz; cam.zoom = cam.vzoom; cam.calculer();
      v.r.poser = (m, f) => { if (/^personne/.test(m.nom)) P.push([f[0], f[2], f[3], f[9], f[10], f[11], f[1]]); else if (m.nom === 'portiere') portes++; };
      for (let k = 0; k < 40; k++) {
        for (let i = 0; i < 60; i++) s.pas(); for (let i = 0; i < 30; i++) v.dessiner(s, cam, .1, .5); // chacun arrive à sa place, puis deux images à une seconde d'écart
        P = []; portes = 0; v.dessiner(s, cam, .03, .5); avant = P; if (portes) ouvert++; P = []; for (let i = 0; i < 10; i++) { P = []; v.dessiner(s, cam, .1, .5); } images++;
        avant.forEach((a, i) => { const b = P[i]; if (!b || a[3] || a[4] || Math.hypot(a[0] - b[0], a[1] - b[1]) > .02) return; debout++; if (a[5] === b[5] && Math.abs(a[2] - b[2]) < .002) figes++; });
        for (let i = 0; i < avant.length; i++) for (let j = 0; j < i; j++) { const a = avant[i], b = avant[j]; if (!a[3] && !b[3] && !a[4] && !b[4] && Math.hypot(a[0] - b[0], a[1] - b[1]) < 1.1 && a[5] === b[5]) pareils++; }
      }
      return { debout, figes, pareils, ouvert, images };
    };
    const n = un(false), c = un(true); vrai(n.debout > 200 && n.figes < n.debout * .02 && n.pareils < n.debout * .01, `${n.figes} figés et ${n.pareils} voisins identiques sur ${n.debout}`); vrai(c.figes > c.debout * .98, `mouvements réduits : ${c.debout - c.figes} bougent encore sur ${c.debout}`); vrai(n.ouvert > 2 && n.ouvert < n.images, `portières ouvertes sur ${n.ouvert} images de ${n.images}`);
    print(`  gestes : ${n.debout} personnes debout, ${n.figes} figées, ${n.pareils} voisines identiques ; mouvements réduits : ${c.debout - c.figes} en mouvement ; portière ouverte sur ${n.ouvert} images de ${n.images}`);
  }
  // 10. l'agence : un toit en volume dès le départ, un nom lisible à l'ouverture, quelque chose de plus à chaque niveau ; aucun mur ni toit d'une seule teinte
  {
    const F = n => { const v = ville(), s = X.complete(null); s.e.lieux[0].niveau = n; v.adapter(s); return v.biens.find(d => d.lieu === 0 && /^agence/.test(d.m.nom)).m.forme; }, L = [1, 2, 3, 4, 5].map(F);
    const mesure = f => { let pente = 0, x0 = 1e9, x1 = -1e9, h = 0; const murs = new Set(), toits = new Set(), V = f.v; for (let i = 0; i < f.i.length; i += 3) { const [a, b, c] = [0, 1, 2].map(k => f.i[i + k] * 16), u = [0, 1, 2].map(k => V[b + k] - V[a + k]), w = [0, 1, 2].map(k => V[c + k] - V[a + k]), N = [u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0]], l = Math.hypot(...N), aire = l / 2, ny = Math.abs(N[1]) / (l || 1), t = V.slice(a + 6, a + 10).join(); h = Math.max(h, V[a + 1], V[b + 1], V[c + 1]); if (ny > .25 && ny < .97 && aire > .5) { pente += aire; toits.add(t); } if (ny < .05 && aire > .5) murs.add(t); if (V[a + 9] === T.M.SIGNE) { x0 = Math.min(x0, V[a], V[b], V[c]); x1 = Math.max(x1, V[a], V[b], V[c]); } } return { pente, large: x1 - x0, h, murs: murs.size, toits: toits.size }; };
    const M = L.map(mesure); let nom = 1e9; for (const [w, h] of TAILLES) { const cam = new T.Camera(); regler(cam, w, h, 1); nom = Math.min(nom, M[0].large * cam.zoom); }
    vrai(M[0].pente > 60 && M[0].toits > 1, `agence de départ : ${M[0].pente.toFixed(0)} m² de toit en pente, ${M[0].toits} teintes`); vrai(nom >= 90, `nom de l’agence : ${nom.toFixed(0)} px de large à l’ouverture`); vrai(M.every(m => m.murs > 1), 'un mur d’une seule teinte'); vrai(L.every((f, i) => !i || f.i.length !== L[i - 1].i.length), 'un niveau de l’agence n’ajoute rien');
    print(`  agence : ${M.map(m => m.pente.toFixed(0) + ' m² en pente, ' + m.murs + ' teintes de murs').join(' ; ')} ; nom de ${nom.toFixed(0)} px au moins à l’ouverture`);
  }
  // 11. une partie neuve s'ouvre vide, et la première voiture est tout entière à l'écran en moins de cinq secondes
  {
    let pire = 0, vides = 0, n = 0; for (const [w, h] of TAILLES) for (let g = 1; g <= 12; g++) {
      const s = new X(null, g * 7919), cam = new T.Camera(); regler(cam, w, h, 1); if (!s.e.clients.length && !s.e.vehicules.length) vides++; n++; let t = 1e9;
      for (let i = 1; i <= 300 && t > 1e8; i++) { s.pas(); for (const v of s.e.vehicules) if (v.t === 'client' && v.x !== undefined && [[-1, -1], [-1, 1], [1, -1], [1, 1]].every(([a, b]) => [0, 1.6].every(y => { const p = cam.ecran(v.x + a * 2.4, y, v.z + b); return p[0] >= 0 && p[0] <= w && p[1] >= 58 && p[1] <= h - 78; }))) t = i / X.HZ; } pire = Math.max(pire, t);
    }
    vrai(vides === n && pire < 5, `ouverture : ${n - vides} parties déjà occupées, première voiture à l’écran en ${pire.toFixed(1)} s au pire`); print(`  ouverture : ${vides} parties vides sur ${n}, première voiture entière à l’écran en ${pire.toFixed(1)} s au pire`);
  }
  print(rates ? rates + ' ratée(s) sur ' + (ok + rates) : 'OK : ' + ok + ' contrôles de la vue');
  if (rates && typeof quit === 'function') quit(1);
})(globalThis.T);
