// Les commandes posées sur la carte, la fiche ouverte et leurs gestes.
(function () {
  'use strict';
  const I = T.icones, { nombre, duree } = T.format, HZ = T.Session.HZ;

  // Met à jour une page sans la reconstruire : le doigt, le défilement et le champ actif restent en place.
  function patch(to, html) {
    if (to._html === html) return;
    to._html = html;
    const t = document.createElement('template');
    t.innerHTML = html;
    sync(to, t.content);
  }
  function sync(a, b) {
    const old = [...a.childNodes], now = [...b.childNodes];
    now.forEach((n, i) => {
      const o = old[i];
      if (!o) a.appendChild(n);
      else if (o.nodeType !== n.nodeType || o.nodeName !== n.nodeName) a.replaceChild(n, o);
      else if (n.nodeType === 3) { if (o.data !== n.data) o.data = n.data; }
      else {
        for (const { name, value } of [...n.attributes]) if (o.getAttribute(name) !== value) { o.setAttribute(name, value); if (name === 'value' && o !== document.activeElement) o.value = value; }
        for (const { name } of [...o.attributes]) if (!n.hasAttribute(name)) o.removeAttribute(name);
        sync(o, n);
      }
    });
    for (let i = now.length; i < old.length; i++) a.removeChild(old[i]);
  }

  class Interface {
    constructor(game, root) {
      this.g = game;
      this.page = '';
      this.choice = 'level';
      this.notes = [];
      this.solid = [];                               // ce que les commandes couvrent, pour ne rien dessiner dessous
      root.innerHTML = '<div class="essai"></div><div class="haut"></div><div class="milieu"></div><div class="bas"></div><div class="fiche"></div>';
      [this.trial, this.top, this.middle, this.bottom, this.sheet] = root.children;
      this.root = root;
      root.addEventListener('click', e => this.click(e));
      root.addEventListener('pointerdown', e => this.press(e));
      for (const k of ['pointerup', 'pointercancel', 'blur']) window.addEventListener(k, () => this.release());
      root.addEventListener('contextmenu', e => e.preventDefault());
      root.addEventListener('input', e => { const k = e.target.dataset.set; if (k) game.set(k, e.target.value); });
      window.addEventListener('keydown', e => {
        if (e.key === 'Escape') this.close();
        if (e.key === 'Enter' && e.target.dataset && e.target.dataset.set === 'nom') e.target.blur();
      });
    }
    open(page, arg) {
      if (page === 'double') this.quote = this.g.session.quoteBoost();
      const same = this.page === page && this.arg === arg;
      if (!same) { this.choice = 'level'; this.sheet.innerHTML = ''; this.body = null; this.focusFrom = this.focusFrom || document.activeElement; }
      this.page = page;
      this.arg = arg;
      this.update();
      if (!same) { const c = this.sheet.querySelector('.fermer'); if (c && this.g.keyboard) c.focus(); }
    }
    close() {
      if (!this.page) return;
      // Refermer la fiche du retour garde simplement les gains déjà versés.
      if (this.page === 'retour') this.g.collect(1, this.g.session.state.wallet.ticket);
      this.page = '';
      this.arg = undefined;
      this.sheet.innerHTML = '';
      this.body = null;
      if (this.focusFrom && this.g.keyboard) this.focusFrom.focus();
      this.focusFrom = null;
      this.update();
    }
    // La place laissée à la carte quand une fiche est ouverte, en pixels.
    area() {
      const w = innerWidth, h = innerHeight, q = this.sheet.firstChild, s = q ? { x: q.offsetLeft, y: q.offsetTop } : { x: w, y: h };
      return w < h || w < 720 ? { x0: 8, x1: w - 8, y0: 66, y1: Math.max(150, s.y - 20) } : { x0: 12, x1: s.x - 12, y0: 16, y1: h - 84 };
    }
    say(icon, text, value) { this.notes.push({ icon, text, value, until: 0 }); this.update(); }

    // Maintenir un bouton d'achat le répète : 0,32 s, puis toutes les 0,17 s.
    press(e) {
      const b = e.target.closest('[data-repeat]');
      this.repeated = false;
      if (!b || e.button) return;
      const act = b.dataset.act;
      const again = () => { this.repeated = true; if (this.act(act, true)) this.timer = setTimeout(again, 170); };
      this.timer = setTimeout(again, 320);
    }
    release() { clearTimeout(this.timer); }
    click(e) {
      const b = e.target.closest('[data-act]');
      if (!b) return;
      if (b.dataset.repeat && this.repeated) { this.repeated = false; return; }
      this.act(b.dataset.act);
    }
    act(text, quiet) {
      const g = this.g, [name, a, b] = text.split(':');
      let done = true;
      g.sound.wake();
      switch (name) {
        case 'page': this.open(a); break;
        case 'fermer': this.close(); break;
        case 'batiment': g.show(+a); break;
        case 'choisir': this.choice = a; break;
        case 'acheter': if (this.page === 'batiment') this.choice = a; done = g.buy(a, +b, quiet); break;
        case 'refus': case 'rien': done = false; if (!quiet) g.sound.fx('refus'); break;
        case 'recentrer': g.camera.goHome(); g.follow = null; break;
        case 'suivre': g.followOne(+a); break;
        case 'lacher': g.follow = null; break;
        case 'double': done = g.boost(this.quote); break;
        case 'echange': done = g.exchange(+a, +b); break;
        case 'cadeau': done = g.claimGift(); break;
        case 'offre': done = g.redeem(a, +b); break;
        case 'retour': done = g.collect(+a, +b); if (done) this.close(); break;
        case 'saison': done = g.season(); break;
        case 'regler': g.set(a, !g.settings[a]); break;
        case 'offres': g.toggleOffers(); break;
        case 'essai': g.toggleTrial(); break;
        case 'maximum': g.toggleShowcase(); break;
        case 'sauver': g.save(true); break;
        case 'effacer': g.erase(); break;
        case 'bulle': g.hintNext(); break;
      }
      if (done && !['acheter', 'cadeau', 'offre', 'saison', 'double', 'echange', 'effacer'].includes(name)) g.sound.fx('touche');
      this.update();
      return done;
    }

    update() {
      this.refresh();
      this.solid = [...this.root.querySelectorAll('.pilule, .touche, .annonce, .suivi, .bulle, .feuille')].filter(e => getComputedStyle(e).visibility !== 'hidden').map(e => { const q = e.getBoundingClientRect(); return { x0: q.left, x1: q.right, y0: q.top, y1: q.bottom }; });
    }
    refresh() {
      const g = this.g, s = g.session, st = s.state, w = st.wallet, boost = s.boostLeft, open = !!this.page;
      document.body.classList.toggle('ouvert', open);
      patch(this.trial, s.showcase ? '<button class="touche" data-act="maximum"><span>Revenir<span class="long"> à ma vallée</span></span></button>' : g.profile === 'essai' ? '<button class="touche" data-act="page:reglages">Vallée d’essai</button>' : '');
      patch(this.top, '<div class="pilule" role="status" aria-label="Pièces"><i>' + I.piece + '</i>' + (s.unlimited ? '∞' : nombre(st.coins)) + '</div><button class="pilule flocons" data-act="page:flocons" aria-label="Flocons : ' + w.gems + '"><i>' + I.flocon + '</i>' + w.gems + '<em>+</em></button>');
      const news = !s.showcase && (s.site.facilities.some((f, i) => f.zone < st.zones && !s.raised(i) && !s.quote('level', i).reason) || !s.quote('zone', st.zones).reason);
      patch(this.bottom, '<div class="groupe"><button class="touche double" data-act="page:double"><i>' + I.double + '</i><span>Gains ×2<small>' + (boost ? duree(boost / HZ) : '30 min') + '</small></span></button></div>' +
        '<div class="groupe"><button class="touche" data-act="page:carnet"><i>' + I.livre + '</i>Carnet' + (w.giftReady ? '<span class="point"></span>' : '') + '</button><button class="touche parc" data-act="page:parc"><i>' + I.liste + '</i>Parc' + (news ? '<span class="point"></span>' : '') + '</button><button class="touche carre" data-act="page:reglages" aria-label="Réglages"><i>' + I.reglages + '</i></button></div>');
      let mid = '';
      const now = performance.now();
      const n = this.notes[0];
      if (n) { if (!n.until) n.until = now + 3200; else if (now > n.until) { this.notes.shift(); } }
      const note = this.notes[0];
      if (note) mid += '<div class="annonce" role="status"><i>' + I[note.icon] + '</i><span>' + note.text + (note.value ? ' <b>' + note.value + '</b>' : '') + '</span></div>';
      if (g.follow) mid += '<div class="suivi"><span>' + g.followText() + '</span><button data-act="lacher" aria-label="Ne plus suivre">' + I.fermer + '</button></div>';
      else if (g.camera.moved && !g.camera.goal) mid += '<button class="touche carre recentrer" data-act="recentrer" aria-label="Revenir à l’entrée"><i>' + I.centrer + '</i></button>';
      if (w.offer && !s.showcase && !note) mid += '<button class="touche appel" data-act="page:' + w.offer + '"><i>' + I[w.offer === 'traineau' ? 'traineau' : 'bonnet'] + '</i><span>' + (w.offer === 'traineau' ? 'Cadeau du ciel' : 'La chorale') + '<small>' + (w.offer === 'traineau' ? '+ ' + nombre(w.offerCash) : T.Wallet.K.CoachSize + ' visiteurs') + '</small></span></button>';
      const hint = g.hint();
      if (hint && !open && !note) mid += '<div class="bulle' + (hint.free ? ' libre' : '') + '">' + hint.text + '</div>';
      patch(this.middle, mid);
      if (!open) return;
      if ((this.page === 'traineau' || this.page === 'chorale') && w.offer !== this.page || this.page === 'retour' && !w.baseCash) { this.close(); return; }
      const p = T.PAGES[this.page](g, this.arg, this);
      if (!this.body) {
        this.sheet.innerHTML = '<section class="feuille" role="dialog"><h1 class="onglet"></h1><button class="fermer" data-act="fermer" aria-label="Fermer">' + I.fermer + '</button><div class="contenu"></div></section>';
        this.tab = this.sheet.querySelector('.onglet');
        this.body = this.sheet.querySelector('.contenu');
      }
      if (this.tab.textContent !== p.title) { this.tab.textContent = p.title; this.sheet.firstChild.setAttribute('aria-label', p.title); }
      patch(this.body, p.html);
    }
  }
  T.Interface = Interface;
})();
