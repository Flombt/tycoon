// L'interface : équivalent de Park/ParkHud.cs. Quatre boutons sur la carte, une feuille qui monte du bas, une fenêtre à la fois.
// Le HTML n'est remplacé que s'il a changé, et jamais pendant un appui.
var Usine = Usine || {};

(function (U) {
  'use strict';
  const { icon, money, duration, Pages, Modals } = U;

  U.Hud = class {
    constructor(root, game) {
      this.root = root; this.game = game; this.page = null; this.modal = null; this.stack = []; this.holding = false; this.cache = {};
      root.innerHTML = `
        <div class="top"><button class="pill gems" data-do="shop" data-tab="joyaux" aria-label="Joyaux">${icon('gem')}<b id="gems"></b><i class="dot" id="giftdot" hidden></i></button><button class="pill coins" data-do="shop" data-tab="pieces" aria-label="Pièces">${icon('coin')}<b id="coins"></b></button></div>
        <button class="deal" id="offer" data-do="offer" hidden></button>
        <button class="round" id="recentre" data-do="recentre" aria-label="Recentrer" hidden>${icon('target')}</button>
        <div class="bottom" id="bar">
          <button class="tile ticket" data-do="boost-open"><span id="boost"></span></button>
          <button class="tile cream" data-do="page" data-page="carnet">${icon('book')}<span id="goal"></span></button>
          <button class="tile teal" data-do="page" data-page="usine">${icon('factory')}<span>Usine</span><i class="dot" id="workdot" hidden></i></button>
          <button class="tile square" data-do="page" data-page="reglages" aria-label="Réglages">${icon('gear')}</button>
        </div>
        <div class="toasts" id="toasts" aria-hidden="true"></div>
        <section class="sheet" id="sheet" role="dialog" aria-hidden="true" inert><header><h1 id="tab"></h1><button class="close" data-do="close" aria-label="Fermer">${icon('close')}</button></header><div class="body" id="body"></div><footer id="foot"></footer></section>
        <div class="veil" id="veil" hidden><section class="modal" role="dialog" aria-modal="true"><header><h1 id="mtitle"></h1><span id="mside"></span><button class="close" id="mclose" data-do="close-modal" aria-label="Fermer">${icon('close')}</button></header><div class="body" id="mbody"></div><footer id="mfoot"></footer></section></div>`;
      this.el = {}; root.querySelectorAll('[id]').forEach(e => this.el[e.id] = e);
      this.listen();
    }

    listen() {
      const { root, game } = this, release = () => { this.holding = false; };
      root.addEventListener('pointerdown', () => { this.holding = true; });
      for (const k of ['pointerup', 'pointercancel']) window.addEventListener(k, () => setTimeout(release, 60));
      root.addEventListener('click', e => {
        const b = e.target.closest('[data-do]');
        if (b && root.contains(b)) { if (!b.disabled) game.act(b.dataset.do, b.dataset, b); return; }
        if (e.target === this.el.veil && this.modal && !this.view(this.modal, true).locked) game.act('close-modal', {});
      });
      root.addEventListener('input', e => { const k = e.target.dataset.slide; if (k) { const v = e.target.value / 100; e.target.nextElementSibling.textContent = `${e.target.value}\u202f%`; game.set(k, v); } });
      root.addEventListener('keydown', e => { if (e.target.id === 'name' && e.key === 'Enter') game.act('set-name', {}); });
      // Glisser l'en-tête vers le bas ferme la feuille.
      const head = this.el.sheet.querySelector('header'); let y0 = null;
      head.addEventListener('pointerdown', e => { if (e.target.closest('button')) return; y0 = e.clientY; head.setPointerCapture(e.pointerId); });
      head.addEventListener('pointermove', e => { if (y0 !== null) this.el.sheet.style.transform = `translate(var(--mid), ${Math.max(0, e.clientY - y0)}px)`; });
      const end = e => { if (y0 === null) return; const d = e.clientY - y0; y0 = null; this.el.sheet.style.transform = ''; if (d > 60) game.act('close', {}); };
      head.addEventListener('pointerup', end); head.addEventListener('pointercancel', end);
    }

    text(id, value) { if (this.cache[id] !== value) { this.cache[id] = value; this.el[id].innerHTML = value; return true; } return false; }
    show(id, on) { if (this.el[id].hidden === on) this.el[id].hidden = !on; }
    // Remplace un contenu en gardant le défilement et le focus clavier.
    fill(id, html) {
      if (this.cache[id] === html) return;
      const box = this.el[id], top = box.scrollTop, f = box.contains(document.activeElement) ? document.activeElement : null, key = f && [f.dataset.do, f.dataset.key, f.dataset.index, f.dataset.slide].join('|');
      this.cache[id] = html; box.innerHTML = html; box.scrollTop = top;
      if (f) { const same = [...box.querySelectorAll('[data-do],[data-slide]')].find(e => [e.dataset.do, e.dataset.key, e.dataset.index, e.dataset.slide].join('|') === key); if (same) same.focus({ preventScroll: true }); }
    }

    view(v, modal) { return (modal ? Modals : Pages)[v.name](this.game.session, v, this.game); }
    open(name, o = {}) {
      const fresh = !this.page || this.page.name !== name || this.page.index !== o.index;
      this.page = Object.assign({ name }, o);
      if (fresh) { this.cache.body = null; this.el.body.scrollTop = 0; }
      const s = this.el.sheet; s.classList.add('on'); s.inert = false; s.setAttribute('aria-hidden', 'false'); this.root.classList.add('sheeted');
      this.refresh(true); this.el.body.scrollTop = 0;
      if (this.game.keyboard) this.el.sheet.querySelector('.close').focus({ preventScroll: true });
    }
    close() {
      if (!this.page) return;
      this.page = null; const s = this.el.sheet, inside = s.contains(document.activeElement); s.classList.remove('on'); s.inert = true; s.setAttribute('aria-hidden', 'true'); this.root.classList.remove('sheeted');
      if (inside) this.game.canvas.focus({ preventScroll: true });
    }
    ask(name, o = {}) { this.modal = Object.assign({ name }, o); this.cache.mbody = this.cache.mfoot = null; this.show('veil', true); this.refresh(true); const f = this.el.veil.querySelector(name === 'nom' ? '#name' : '#mfoot button, #mbody button, #mclose'); if (f && (this.game.keyboard || name === 'nom')) f.focus({ preventScroll: true }); if (name === 'nom') f.select(); }
    dismiss() { this.modal = null; this.show('veil', false); }

    // Carte cachée par la feuille : [en bas, à droite] (téléphone couché).
    get covered() { if (!this.page) return [0, 0]; const s = this.el.sheet, side = s.offsetLeft > innerWidth / 2 - 1; return side ? [0, innerWidth - s.offsetLeft] : [s.offsetHeight, 0]; }

    // Les places prises par les boutons, relues quand l'interface change.
    get busy() { return this.places || (this.places = [...this.root.querySelectorAll('.top button, .bottom button, #offer, #recentre, #sheet')].filter(b => !b.hidden && (b.id === 'sheet' ? this.page : !(this.page && b.closest('.bottom')))).map(b => { const r = b.getBoundingClientRect(); return [r.left, r.top, r.right, r.bottom]; }).filter(r => r[2] > r[0])); }

    refresh(force) {
      this.places = null;
      const g = this.game.session, w = g.state.wallet, s = g.state;
      this.text('coins', g.unlimited ? '∞' : money(s.coins)); this.text('gems', money(w.gems));
      this.show('giftdot', w.giftReady);
      const left = g.boostLeft / 30;
      this.text('boost', left ? `<b>Gains ×2</b><small>${duration(left)}</small>` : '<b>Gains ×2</b><small>30 min</small>');
      const goal = g.site.goals[s.goal];
      this.text('goal', goal ? `Carnet<small>${goal.kind === 'stars' ? U.decimal(Math.min(goal.count, g.goalProgress(goal)) / 10) + '/' + goal.count / 10 : money(Math.min(goal.count, g.goalProgress(goal))) + '/' + money(goal.count)}</small>` : 'Carnet');
      this.show('workdot', this.anything(g));
      this.show('recentre', this.game.camera.moved && !this.page);
      const offer = w.offer && !this.page && !g.showcase;
      if (offer) this.text('offer', w.offer === 'prime' ? `${icon('film')}<span>+${money(w.offerCash)}</span>` : `${icon('film')}<span>50 clients</span>`);
      this.show('offer', !!offer);
      if (this.holding && !force) return;
      if (this.page) { const p = this.view(this.page); this.text('tab', icon(p.icon) + `<span>${p.title}</span>`); if (!this.sliding()) this.fill('body', p.html); this.fill('foot', p.foot || ''); this.el.sheet.classList.toggle('footed', !!p.foot); }
      if (this.modal) { const m = this.view(this.modal, true); this.text('mtitle', m.title); this.text('mside', m.side || ''); this.show('mclose', !m.locked); if (this.modal.name !== 'nom' || force) this.fill('mbody', m.html); this.fill('mfoot', m.foot || ''); }
    }
    sliding() { return document.activeElement && document.activeElement.dataset.slide && this.el.body.contains(document.activeElement); }
    anything(g) { if (g.unlimited || g.showcase) return false; if (g.state.zones < g.site.zones.length && g.quote('zone', g.state.zones).available) return true; return g.site.facilities.some((f, i) => g.quote('level', i).available); }

    toast(html, tone = '') {
      const t = document.createElement('div'); t.className = 'toast ' + tone; t.innerHTML = html; this.el.toasts.append(t);
      document.getElementById('live').textContent = t.textContent;
      while (this.el.toasts.children.length > 2) this.el.toasts.firstChild.remove();
      setTimeout(() => t.classList.add('out'), 2600); setTimeout(() => t.remove(), 3000);
    }
  };
})(Usine);
