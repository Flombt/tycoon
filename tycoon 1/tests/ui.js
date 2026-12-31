// À coller dans la console du jeu : parcourt toutes les pages et fenêtres, et signale textes coupés, débordements et cibles trop petites.
// Utilise la vitrine (jamais enregistrée) puis revient à la partie en cours.
async function auditer() {
  const g = Usine.game, wait = t => new Promise(r => setTimeout(r, t)), bad = [], P = Usine.Layout.PARC;
  const look = name => {
    const W = innerWidth, H = innerHeight;
    for (const e of document.querySelectorAll('#hud *')) {
      if (e.closest('[hidden]') || e.closest('svg') || (e.closest('.sheet') && !g.hud.page) || (e.closest('.bottom') && g.hud.page)) continue;
      const r = e.getBoundingClientRect(); if (!r.width) continue;
      const id = `${name} ${e.tagName.toLowerCase()}.${String(e.className).split(' ')[0]} « ${e.textContent.trim().slice(0, 24)} »`;
      if (r.left < -1 || r.right > W + 1) bad.push('sort de l’écran : ' + id);
      if (e.children.length === 0 && e.scrollWidth > e.clientWidth + 1 && getComputedStyle(e).display !== 'inline') bad.push('texte coupé : ' + id);
      if (e.tagName === 'BUTTON' && !e.disabled && (r.width < 40 || r.height < 40)) bad.push(`cible ${r.width | 0}×${r.height | 0} : ` + id);
      const p = e.parentElement.getBoundingClientRect(); if (e.parentElement.id !== 'hud' && !e.closest('.gauge,.switch,.toasts') && !e.classList.contains('dot') && !e.classList.contains('veil') && r.right > p.right + 1.5) bad.push('déborde du parent : ' + id);
    }
    const s = document.querySelector('.sheet'); if (g.hud.page && W < 720 && s.offsetHeight > H * .77) bad.push('feuille trop haute : ' + name);
  };
  const tour = async label => {
    g.hud.dismiss(); g.hud.close(); await wait(30); look(label + ' carte');
    for (let i = 0; i < g.session.n; i++) { g.hud.open('facility', { index: i }); look(`${label} bâtiment ${i}`); }
    g.hud.open('parc', { index: P }); look(label + ' parc');
    for (const p of ['usine', 'carnet', 'reglages', 'aide']) { g.hud.open(p); look(`${label} ${p}`); }
    g.hud.close();
    for (const [m, o] of [['boutique', { tab: 'pieces' }], ['boutique', { tab: 'joyaux' }], ['boost', { quote: g.session.quoteBoost() }], ['retour', {}], ['video', { age: 1, length: 4 }], ['nom', {}], ['recommencer', {}], ['millesime', {}], ['ailleurs', {}], ['offre', {}]]) { g.hud.ask(m, o); look(`${label} fenêtre ${m}`); }
    g.hud.dismiss();
  };
  const root = document.documentElement, large = root.classList.contains('large');
  root.classList.add('reduced');
  for (const big of [false, true]) { root.classList.toggle('large', big); const l = big ? 'grand' : 'normal'; await tour(l); g.toggle('showcase'); await tour(l + ' vitrine'); g.toggle('showcase'); }
  // Chaque aller et retour ne doit laisser qu'une écoute par partie : à deux, les sons et les gains se doublent.
  if (g.session.listeners.length !== 1) bad.push(`partie écoutée ${g.session.listeners.length} fois après la vitrine : sons doublés`);
  root.classList.toggle('large', large); root.classList.toggle('reduced', g.settings.reduced); g.hud.close();
  return [...new Set(bad)];
}
