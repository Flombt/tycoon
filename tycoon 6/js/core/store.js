// Port de RevisionStore.cs : deux emplacements alternés, numéro de révision et somme de contrôle.
// Une écriture coupée laisse toujours la révision précédente intacte.
(function (TF) {
  'use strict';
  const HEADER = 'TRONEPARK';
  function crc(text) {
    let c = 0xffffffff;
    for (let i = 0; i < text.length; i++) {
      const u = text.charCodeAt(i);
      for (const b of [u & 255, u >> 8]) { c ^= b; for (let k = 0; k < 8; k++) c = c & 1 ? (c >>> 1) ^ 0xedb88320 : c >>> 1; }
    }
    return (~c >>> 0).toString(16).padStart(8, '0');
  }
  class RevisionStore {
    constructor(storage, folder) { this.s = storage; this.folder = folder; this.active = -1; this.revision = 0; this.recovered = false; }
    slot(i) { return `${this.folder}/partie-${i ? 'b' : 'a'}.sav`; }
    static decode(raw) {
      const n = raw.indexOf('\n'), [tag, version, revision, sum] = raw.slice(0, Math.max(0, n)).split(' '), body = raw.slice(n + 1);
      if (tag !== HEADER || version !== '1' || !(+revision > 0) || crc(body) !== sum) throw new Error('Sauvegarde incomplète');
      return { revision: +revision, body };
    }
    // open construit la partie : un fichier n'est cru que si le jeu l'accepte.
    load(open) {
      let best = null, failed = false;
      this.active = -1; this.revision = 0;
      for (let i = 0; i < 2; i++) {
        const raw = this.s.getItem(this.slot(i));
        if (raw == null) continue;
        try {
          const { revision, body } = RevisionStore.decode(raw);
          if (revision <= this.revision) continue;
          best = open(JSON.parse(body)); this.active = i; this.revision = revision;
        } catch (e) { failed = true; }
      }
      this.recovered = failed;
      if (!best && failed) for (let i = 0; i < 2; i++) {          // illisible : mise de côté, jamais effacée
        const raw = this.s.getItem(this.slot(i));
        if (raw != null) this.s.setItem(this.slot(i) + '.illisible', raw);
      }
      return best;
    }
    save(state) {
      const body = JSON.stringify(state), next = this.revision + 1, slot = this.active === 0 ? 1 : 0;
      const raw = `${HEADER} 1 ${next} ${crc(body)}\n${body}`;
      this.s.setItem(this.slot(slot), raw);
      if (this.s.getItem(this.slot(slot)) !== raw) throw new Error('Écriture refusée');
      this.active = slot; this.revision = next;
    }
  }
  // Un réglage absent ou abîmé reprend seul sa valeur d'origine, les autres restent. Les volumes tiennent entre 0 et 100.
  TF.relireReglages = (texte, origine) => {
    let lus = null; try { lus = JSON.parse(texte); } catch (e) { /* illisible en entier */ }
    return Object.fromEntries(Object.entries(origine).map(([k, v]) => { const o = lus && typeof lus === 'object' ? lus[k] : undefined; return [k, typeof o !== typeof v ? v : typeof v === 'number' ? Math.round(Math.max(0, Math.min(100, o))) : o]; }));
  };
  TF.RevisionStore = RevisionStore;
})(globalThis.TF = globalThis.TF || {});
