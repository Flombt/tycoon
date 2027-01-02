// Boutons de la carte et feuille coulissante. Un même nœud reste en place d'une mise à jour à l'autre.
(function (g) {
  const O = g.O, I = O.ICONS, $ = id => document.getElementById(id);
  const sync = (a, b) => {
    let x = a.firstChild, y = b.firstChild;
    while (y) {
      const next = y.nextSibling;
      if (!x) { a.appendChild(y); y = next; continue; }
      if (!x.isEqualNode(y)) {
        if (x.nodeType !== y.nodeType || x.nodeName !== y.nodeName) { const n = x.nextSibling; a.replaceChild(y, x); x = n; y = next; continue; }
        if (x.nodeType === 3) x.data = y.data;
        else {
          for (const t of Array.from(x.attributes)) if (!y.hasAttribute(t.name)) x.removeAttribute(t.name);
          for (const t of y.attributes) if (x.getAttribute(t.name) !== t.value) x.setAttribute(t.name, t.value);
          sync(x, y);
        }
      }
      x = x.nextSibling; y = next;
    }
    while (x) { const n = x.nextSibling; a.removeChild(x); x = n; }
  };
  const patch = O.patch = (el, html) => { if (el.last === html) return; el.last = html; const t = document.createElement('template'); t.innerHTML = html; sync(el, t.content); };

  O.Hud = class {
    constructor(app) {
      this.app = app; this.pages = new O.Pages(app); this.page = null; this.coins = -1;
      $('shut').innerHTML = I.close; $('center').innerHTML = I.center; $('tune').innerHTML = I.gear; $('book').innerHTML = I.book + '<span class="t">Carnet</span>'; $('plant').innerHTML = I.plant + '<span class="t">Usine</span><i class="dot" hidden></i>';
      document.addEventListener('click', e => { const b = e.target.closest('[data-act]'); if (!b || this.swallow) { this.swallow = false; return; } this.press(b); });
      document.addEventListener('input', e => { const k = e.target.dataset.opt; if (k) app.option(k, k === 'name' ? e.target.value : e.target.value / 100); });
      this.hold(); this.slide();
    }
    press(b) {
      const a = b.dataset.act, app = this.app;
      if (a === 'buy') { this.buy(b); return; }
      if (b.classList.contains('off') && b.classList.contains('buy')) { this.refuse(b); return; }
      if (a === 'fiche') app.inspect(/^\d+$/.test(b.dataset.what) ? +b.dataset.what : b.dataset.what);
      else if (a === 'tab') { this.page.tab = b.dataset.tab; this.wipe(); this.render(); $('page').scrollTop = 0; }
      else app.act(a, b.dataset);
      app.sound.play('tap');
    }
    refuse(b) { this.app.sound.play('no'); b.classList.remove('shake'); void b.offsetWidth; b.classList.add('shake'); setTimeout(() => b.classList.remove('shake'), 280); }
    buy(b) { const key = b.dataset.key, q = this.pages.quotes[key]; this.app.chosen = key; const ok = this.app.purchase(q); if (!ok) this.refuse(b); this.render(); return ok; }
    // Appui maintenu : chaque achat repasse par son propre devis affiché.
    hold() {
      let t = 0; const stop = () => { clearTimeout(t); t = 0; };
      document.addEventListener('pointerdown', e => {
        this.swallow = false; const b = e.target.closest('[data-act=buy]'); if (!b || b.classList.contains('off')) return; stop(); const key = b.dataset.key; let wait = 380, n = 0;
        const again = () => { const now = document.querySelector(`[data-act=buy][data-key="${key}"]`); if (!now || now.classList.contains('off')) { stop(); return; } this.swallow = true; if (!this.buy(now)) { stop(); return; } wait = n++ > 5 ? 90 : 150; t = setTimeout(again, wait); }; t = setTimeout(again, wait);
      });
      for (const k of ['pointerup', 'pointercancel', 'blur']) addEventListener(k, () => { stop(); if (this.swallow) setTimeout(() => { this.swallow = false; }, 60); }, true);
    }
    slide() {
      const grip = $('grip'), s = $('sheet'); let y = null, d = 0;
      grip.addEventListener('pointerdown', e => { y = e.clientY; d = 0; grip.setPointerCapture(e.pointerId); s.classList.add('held'); });
      grip.addEventListener('pointermove', e => { if (y === null) return; d = Math.max(0, e.clientY - y); s.style.transform = `translateY(${d}px)`; });
      const end = () => { if (y === null) return; y = null; s.classList.remove('held'); s.style.transform = ''; if (d > 70) this.close(); }; grip.addEventListener('pointerup', end); grip.addEventListener('pointercancel', end);
    }
    open(page) {
      const s = $('sheet'), was = this.page, same = was && was.name === page.name && was.what === page.what; if (was) this.spots = Object.assign(this.spots || {}, { [was.name + (was.what ?? '')]: $('page').scrollTop }); else this.back = document.activeElement;
      this.page = page; this.pages.boostQuote = null; this.pages.rate = 0; this.pages.sure = page.sure; clearTimeout(this.gone); s.classList.remove('leave');
      if (!same) { this.app.chosen = null; this.wipe(); } if (s.hidden) { s.hidden = false; s.classList.add('enter'); this.render(); void s.offsetHeight; s.classList.remove('enter'); } else this.render();
      if (!same) $('page').scrollTop = this.spots && (page.name === 'usine') ? this.spots.usine || 0 : 0;
    }
    close() {
      if (!this.page) return; const s = $('sheet'); this.spots = Object.assign(this.spots || {}, { [this.page.name + (this.page.what ?? '')]: $('page').scrollTop }); this.page = null; s.classList.add('leave'); clearTimeout(this.gone); this.gone = setTimeout(() => { s.hidden = true; }, 250); this.app.closed(); if (s.contains(document.activeElement)) (this.back && this.back.isConnected ? this.back : $('scene')).focus({ preventScroll: true });
    }
    // partie de l'écran que la feuille laisse libre
    free(w, h) { const s = $('sheet'); if (!this.page) return { x: 0, y: 0, w, h }; if (w >= h) return { x: 0, y: 60, w: Math.max(200, w - s.offsetWidth - 12), h: h - 150 }; return { x: 0, y: 66, w, h: Math.max(90, h - s.offsetHeight - 66 - 24) }; }
    // ce que l'interface recouvre : les cadrans de la carte n'y passent pas
    blocks() { const o = []; for (const e of document.querySelectorAll('#hud button, #coins, #offer, #sheet')) if (e.offsetParent !== null || e.id === 'sheet' && !e.hidden) { const r = e.getBoundingClientRect(); if (r.width) o.push(r); } return o; }
    // Une autre page repart de nœuds neufs : ses jauges ne glissent pas depuis celles d'avant.
    wipe() { const p = $('page'); p.textContent = ''; p.last = null; }
    render() { if (!this.page) return; patch($('tab'), this.pages.title(this.page)); patch($('page'), this.pages.html(this.page)); }
    // Quatre fois par seconde : les nœuds ne changent que si leur texte change.
    update() {
      const app = this.app, G = app.game, s = G.state, w = s.wallet, W = O.Wallet, gift = W.giftReady(w), pct = Math.floor(G.clean * 100);
      patch($('gems'), `${I.gem}<span>${O.num(w.gems)}</span><em>+</em>`); $('gems').classList.toggle('wink', gift);
      const c = 2 * Math.PI * 22.5; patch($('planet'), `<svg class="ring" viewBox="0 0 50 50"><circle cx="25" cy="25" r="22.5" fill="#DCEBFA" stroke="#d8cfba" stroke-width="4"/><circle cx="25" cy="25" r="22.5" fill="none" stroke="#2F9FD8" stroke-width="4" stroke-linecap="round" stroke-dasharray="${G.clean * c} ${c}" ${G.clean < .004 ? 'opacity="0"' : ''}/></svg><b${pct > 99 ? ' class="full"' : ''}>${pct}\u202F%</b>`);
      const left = G.boostLeft; patch($('boost'), `<b>Gains ×2</b><span>${left ? O.time(left) : '30 min'}</span>`);
      $('center').hidden = !app.cam.moved || !!this.page;
      const z = G.quote('zone'), news = !app.showcase && (!z.reason || s.lines.some((l, i) => !l.level && !G.quote('level', i).reason)); $('plant').lastChild.hidden = !news;
      const offer = w.offer && app.opt.offers && !this.page && !app.showcase; $('offer').hidden = !offer; if (offer) patch($('offer'), `<button class="go" data-act="epave" aria-label="Épave en vue"><img src="${app.world.photo('wreck', 0)}" alt=""></button><button class="off" data-act="hush" aria-label="Masquer"><i>${I.close}</i></button>`);
      this.render();
    }
    money(dt) {
      const app = this.app, G = app.game; if (app.showcase) { patch($('coins'), I.coin + '<span>Max</span>'); this.coins = -1; return; } if (G.unlimited) { patch($('coins'), I.coin + '<span>∞</span>'); this.coins = -1; return; }
      const to = G.state.coins; if (this.coins < 0 || to < this.coins) this.coins = to; else this.coins += Math.max((to - this.coins) * Math.min(1, dt * 9), Math.min(1, to - this.coins)); patch($('coins'), I.coin + `<span>${O.num(Math.floor(this.coins))}</span>`);
    }
    toast(html) { const t = $('toast'); t.innerHTML = `<div>${html}</div>`; t.classList.add('on'); clearTimeout(this.tt); this.tt = setTimeout(() => t.classList.remove('on'), 2800); }
  };
})(globalThis);
