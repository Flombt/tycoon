// Le grand clavier : chaque touche physique du joueur enfonce la sienne à l'écran.
(function (T) {
  'use strict';
  const C = T.rgb;
  const AZERTY = { KeyQ: 'A', KeyW: 'Z', KeyA: 'Q', KeyZ: 'W', Semicolon: 'M', KeyM: ',' };
  T.LABELS = [...'ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789', 'Échap', 'Tab', 'Verr', 'Maj', 'Ctrl', 'Alt', 'Cmd', 'Fn', 'Entrée', '⌫', ',', ';', ':', '=', '-', ')', '^', '$', '*', '<', '⇧', '⏎', '²', '\'', '!', '/', '.', 'ù'];
  const glyph = t => T.LABELS.indexOf(t);
  const base = code => AZERTY[code] || (code.startsWith('Key') ? code[3] : code.startsWith('Digit') ? code[5] : ({ Backquote: 'Échap', Escape: 'Échap', Minus: ')', Equal: '=', Backspace: '⌫', Tab: 'Tab', BracketLeft: '^', BracketRight: '$', Backslash: '*', CapsLock: 'Verr', Quote: 'ù', Enter: 'Entrée', ShiftLeft: 'Maj', ShiftRight: 'Maj', IntlBackslash: '<', Comma: ';', Period: ':', Slash: '!', ControlLeft: 'Ctrl', ControlRight: 'Ctrl', AltLeft: 'Alt', AltRight: 'Alt', MetaLeft: 'Cmd', MetaRight: 'Cmd', ContextMenu: 'Fn' }[code] || ''));
  const K = s => [...s].map(c => 'Key' + c);
  const FULL = [
    [['Escape', 1], ...[...'1234567890'].map(c => ['Digit' + c, 1]), ['Minus', 1], ['Equal', 1], ['Backspace', 2]],
    [['Tab', 1.5], ...K('QWERTYUIOP').map(c => [c, 1]), ['BracketLeft', 1], ['BracketRight', 1], ['Backslash', 1.5]],
    [['CapsLock', 1.75], ...K('ASDFGHJKL').map(c => [c, 1]), ['Semicolon', 1], ['Quote', 1], ['Enter', 2.25]],
    [['ShiftLeft', 1.25], ['IntlBackslash', 1], ...K('ZXCVBNM').map(c => [c, 1]), ['Comma', 1], ['Period', 1], ['Slash', 1], ['ShiftRight', 2.75]],
    [['ControlLeft', 1.25], ['AltLeft', 1.25], ['MetaLeft', 1.25], ['Space', 6.25], ['MetaRight', 1.25], ['AltRight', 1.25], ['ContextMenu', 1.25], ['ControlRight', 1.25]]
  ];
  // Téléphone : dix touches par rangée, assez larges pour le pouce
  const SMALL = [K('QWERTYUIOP').map(c => [c, 1]), [...K('ASDFGHJKL').map(c => [c, 1]), ['Semicolon', 1]], [['ShiftLeft', 1.5], ...K('ZXCVBNM').map(c => [c, 1]), ['Backspace', 1.5]], [['ControlLeft', 1.5], ['Space', 5.5], ['Enter', 3]]];

  T.Deck = class {
    constructor() { this.scene = new T.Scene(500); this.cam = new T.Camera(0, 1.02); this.cam.sun = (v => { const l = Math.hypot(...v); return v.map(x => x / l); })([-0.35, 0.86, 0.40]); this.learned = {}; this.waves = []; this.time = 0; this.set(false); }
    set(small) {
      if (this.small === small) return;
      this.small = small; this.keys = []; this.map = {};
      const rows = small ? SMALL : FULL;
      this.cols = small ? 10 : 15; this.rows = rows.length;
      rows.forEach((r, z) => { let x = -this.cols / 2; for (const [code, w] of r) { const k = { code, w, x: x + w / 2, z: z - (this.rows - 1) / 2, y: 0, v: 0, held: 0, glow: 0, mod: code === 'Enter' || code === 'Escape' ? 2 : /^(Key|Digit|Space|Comma|Period|Slash|Semicolon|Quote|Bracket|Minus|Equal|Backslash|IntlB)/.test(code) ? 0 : 1 }; this.keys.push(k); this.map[code] = k; x += w; } });
    }
    label(code) { return this.learned[code] || base(code); }
    letter(code) { const l = this.label(code); return /^[A-Z]$/.test(l) ? l : null; }
    // La vraie disposition du joueur se découvre à la frappe (ou par le navigateur, s'il la donne).
    learn(code, letter) { if (this.label(code) !== letter) this.learned[code] = letter; }
    find(letter) { return this.keys.find(k => this.label(k.code) === letter); }
    wide(code) { const k = this.map[code]; return !!k && k.w > 1.9; }

    down(code) {
      const k = this.map[code] || this.keys[Math.floor(Math.random() * this.keys.length)];
      k.held = 1; k.fall = this.time; this.waves.push({ x: k.x, z: k.z, t: 0, h: Math.random() });
      if (this.waves.length > 9) this.waves.shift();
      return k;
    }
    up(k) { k.held = 0; }
    releaseAll() { for (const k of this.keys) k.held = 0; }
    pick(px, py) {
      const g = this.cam.ground(px, py, 0.5);
      return this.keys.find(k => Math.abs(g[0] - k.x) <= k.w / 2 && Math.abs(g[1] - k.z) <= 0.5) || null;
    }

    update(dt, view) {
      this.time += dt;
      for (const k of this.keys) {
        const goal = k.held || this.time - (k.fall === undefined ? -9 : k.fall) < 0.045 ? -0.30 : 0;
        if (goal < 0) { k.y += (goal - k.y) * Math.min(1, dt * 60); k.v = 0; } else { k.v += (-k.y * 900 - k.v * 34) * dt; k.y += k.v * dt; if (!isFinite(k.y) || Math.abs(k.y) > 1) k.y = k.v = 0; }
        k.glow = Math.max(0, k.glow - dt * 2.4);
      }
      for (const w of this.waves) w.t += dt;
      while (this.waves.length && this.waves[0].t > 1.5) this.waves.shift();
      const c = this.cam, needW = this.cols + (this.small ? 0.5 : 1.6), needH = (this.rows + 0.9) * Math.sin(c.pitch) + 1.1;
      c.height = Math.max(needH, needW * view.h / view.w); c.z = 0.05; c.update(view, Math.max(10, this.cols * 0.72));
    }

    build(session, kitColors, world) {
      const G = this.scene, t = this.time, kit = kitColors, st = session.state, frenzy = session.frenzy > 0, boost = session.comboBoost;
      G.clear();
      const hw = this.cols + (this.small ? 0.36 : 0.7), hd = this.rows + (this.small ? 0.36 : 0.7), dark = T.mix(kit[3], C('#15181c'), 0.55);
      G.box(0, -1.55, 0.2, 90, 0.5, this.cam.height * 1.5, C(world.mat), 0.35, 0, 1, -1, 0.05);
      const hz = -this.cam.height * 0.75 + 0.2; G.box(0, -1.3, hz + 0.12, 90, 0.06, 0.09, T.mix(C(world.mat), C('#ffffff'), 0.4), 0.02, 0, 1, -1, 0);
      G.box(0, -0.78, 0, hw, 1.05, hd, kit[3], 0.24, 0, 1, -1, 0.6); G.box(0, -0.24, 0, hw - 0.28, 0.08, hd - 0.28, dark, 0.03, 0, 1, -1, 0.2);
      const next = this.find(session.word[st.typed]), ready = st.charge >= 100;
      for (const k of this.keys) {
        let e = k.glow, hue = 0.55;
        for (const w of this.waves) { const d = Math.hypot(k.x - w.x, k.z - w.z), g = Math.exp(-((d - w.t * 13) ** 2) * 0.55) * Math.max(0, 1 - w.t / 1.1) * (0.35 + 0.65 * boost); if (g > 0.02) { e += g; hue = w.h; } }
        const on = frenzy ? 1 : Math.min(1, 0.12 + boost * 0.35 + e), light = T.hue(frenzy ? k.x * 0.05 + k.z * 0.06 - t * 1.1 : e > 0.1 ? hue : 0.5 + k.x * 0.02 + t * 0.05);
        G.bit(k.x, -0.17, k.z, k.w - 0.02, 0.08, 0.98, T.mix(dark, light, on), 0.02, on * 0.85);
        let col = kit[k.mod], glow = frenzy ? 0.18 : Math.min(0.5, e * 0.4);
        if (glow) col = T.mix(col, light, Math.min(0.6, glow * 1.3));
        if (k === next) { const b = 0.55 + 0.45 * Math.sin(t * 7); col = T.mix(col, C('#ffc93c'), 0.55 + 0.4 * b); glow = 0.25 + 0.3 * b; }
        if (k.code === 'Enter' && ready) { const b = 0.5 + 0.5 * Math.sin(t * 9); col = T.mix(C('#ff4f7b'), C('#ffd23c'), b); glow = 0.55 + 0.35 * b; }
        const text = glyph(this.label(k.code));
        G.box(k.x, 0.2 + k.y, k.z, k.w - 0.09, 0.66, 0.91, col, 0.11, glow, k.w > 1.9 ? 0.93 : 0.82, text, 0.5);
      }
    }
  };
})(globalThis.T = globalThis.T || {});
