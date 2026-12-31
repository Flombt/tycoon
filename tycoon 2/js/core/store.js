// Deux emplacements alternés, un numéro de révision et une somme de contrôle : portage de Core/RevisionStore.cs.
// `disk` est localStorage, ou un simple objet dans les épreuves.
(function () {
  'use strict';
  const HEAD = 'VALLEE';
  const table = Array.from({ length: 256 }, (_, n) => { for (let k = 0; k < 8; k++) n = n & 1 ? 0xedb88320 ^ (n >>> 1) : n >>> 1; return n >>> 0; });
  const crc = text => {
    let c = 0xffffffff;
    for (let i = 0; i < text.length; i++) { const u = text.charCodeAt(i); c = table[(c ^ u) & 255] ^ (c >>> 8); c = table[(c ^ (u >> 8)) & 255] ^ (c >>> 8); }
    return (~c >>> 0).toString(16).toUpperCase().padStart(8, '0');
  };
  const decode = raw => {
    const lf = raw.indexOf('\n'), tags = lf > 0 && lf < 90 ? raw.slice(0, lf).split(' ') : [];
    const body = raw.slice(lf + 1), revision = +tags[2];
    if (tags.length !== 4 || tags[0] !== HEAD || tags[1] !== '1' || !Number.isSafeInteger(revision) || revision < 1 || crc(body) !== tags[3]) throw new Error('Sauvegarde incomplète');
    return { revision, body };
  };

  class RevisionStore {
    constructor(disk, folder) { this.disk = disk; this.folder = folder; this.active = -1; this.revision = 0; this.read = false; this.recovered = false; }
    slot(i) { return this.folder + (i ? '/parc-b' : '/parc-a'); }
    // `open` construit la partie : un emplacement n'est cru que si le jeu l'accepte.
    load(open) {
      let best = null, failed = false;
      this.active = -1; this.revision = 0;
      for (let i = 0; i < 2; i++) {
        const raw = this.disk.getItem(this.slot(i));
        if (raw === null || raw === undefined) continue;
        try {
          const { revision, body } = decode(raw);
          if (revision <= this.revision) continue;
          const session = open(body);
          best = session; this.active = i; this.revision = revision;
        } catch (e) { failed = true; }
      }
      this.recovered = failed && !!best;
      this.damaged = failed && !best;
      this.read = true;
      return best;
    }
    // Une autre fenêtre a enregistré plus récemment : on ne l'écrase pas.
    get stale() {
      for (let i = 0; i < 2; i++) {
        try { const raw = this.disk.getItem(this.slot(i)); if (raw && decode(raw).revision > this.revision) return true; } catch (e) { /* illisible : rien à protéger */ }
      }
      return false;
    }
    save(body) {
      if (!this.read) throw new Error('Charger la partie avant d’enregistrer');
      if (this.stale) return false;
      const next = this.revision + 1, slot = this.active === 0 ? 1 : 0, key = this.slot(slot);
      const raw = HEAD + ' 1 ' + next + ' ' + crc(body) + '\n' + body;
      this.disk.setItem(key, raw);
      if (this.disk.getItem(key) !== raw) return false;
      this.active = slot; this.revision = next;
      return true;
    }
    // Une partie illisible est mise de côté, jamais effacée.
    setAside(stamp) {
      for (let i = 0; i < 2; i++) { const raw = this.disk.getItem(this.slot(i)); if (raw) this.disk.setItem(this.slot(i) + '.illisible-' + stamp, raw); }
      this.clear();
    }
    clear() { for (let i = 0; i < 2; i++) this.disk.removeItem(this.slot(i)); this.active = -1; this.revision = 0; }
  }
  T.RevisionStore = RevisionStore;
})();
