// Sauvegarde : port de Core/RevisionStore.cs. Deux emplacements alternés, une révision, une somme de contrôle.
// La révision précédente reste lisible si l'écriture est coupée.
var Usine = Usine || {};

(function (U) {
  'use strict';
  const HEADER = 'TYCOONUSINE';

  function crc(text) {
    let c = 0xffffffff;
    for (let i = 0; i < text.length; i++) {
      const v = text.charCodeAt(i);
      for (const b of [v & 255, v >> 8]) {
        c ^= b;
        for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1;
      }
    }
    return (~c >>> 0).toString(16).padStart(8, '0');
  }

  function decode(raw) {
    const lf = raw.indexOf('\n'), tags = lf > 0 && lf < 90 ? raw.slice(0, lf).split(' ') : [];
    if (tags.length !== 4 || tags[0] !== HEADER || tags[1] !== '1' || !/^\d+$/.test(tags[2]) || crc(raw.slice(lf + 1)) !== tags[3])
      throw new Error('Sauvegarde incomplète');
    return { revision: +tags[2], payload: raw.slice(lf + 1) };
  }

  class RevisionStore {
    // backend : localStorage, ou un objet équivalent pour les épreuves.
    constructor(folder, backend) {
      this.folder = folder; this.backend = backend;
      this.active = -1; this.revision = 0; this.read = false; this.recovered = false;
    }
    slot(i) { return `${this.folder}/usine-${'ab'[i]}.sav`; }

    // open construit la partie : un fichier n'est retenu que si le jeu l'accepte.
    load(open) {
      let best = null, failed = false;
      this.active = -1; this.revision = 0;
      for (let i = 0; i < 2; i++) {
        const raw = this.backend.getItem(this.slot(i));
        if (raw === null || raw === undefined) continue;
        try {
          const f = decode(raw);
          if (f.revision <= this.revision) continue;
          best = open(f.payload); this.active = i; this.revision = f.revision;
        } catch (e) { failed = true; }
      }
      if (!best && failed) throw new Error('Aucune sauvegarde lisible. Les fichiers abîmés seront gardés de côté.');
      this.recovered = failed; this.read = true;
      return best;
    }

    save(payload) {
      if (!this.read) throw new Error("Charger la partie avant d'enregistrer.");
      const next = this.revision + 1, slot = this.active === 0 ? 1 : 0;
      const raw = `${HEADER} 1 ${next} ${crc(payload)}\n${payload}`;
      this.backend.setItem(this.slot(slot), raw);
      decode(this.backend.getItem(this.slot(slot)));
      this.active = slot; this.revision = next;
      return true;
    }

    clear() { for (let i = 0; i < 2; i++) this.backend.removeItem(this.slot(i)); this.active = -1; this.revision = 0; this.read = true; }
  }
  U.RevisionStore = RevisionStore;

  // Port de Runtime/FixedStepper.cs : 30 pas par seconde, huit pas de rattrapage au plus.
  U.FixedStepper = class {
    constructor(hz) { this.dt = 1 / hz; this.acc = 0; }
    get interpolation() { return this.acc / this.dt; }
    advance(delta, paused, step) {
      if (paused) { this.acc = 0; return; }
      this.acc = Math.min(this.acc + delta, 8 * this.dt);
      while (this.acc >= this.dt) { step(); this.acc -= this.dt; }
    }
  };
})(Usine);
