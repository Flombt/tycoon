// Deux emplacements alternés, un numéro de révision et une somme de contrôle : la révision
// précédente survit à une coupure. Reprend RevisionStore.cs.
(function (g) {
  const O = g.O;
  const crc = O.crc = text => {
    let c = -1;
    for (let i = 0; i < text.length; i++) {
      c ^= text.charCodeAt(i) & 255; for (let k = 0; k < 8; k++) c = c & 1 ? (c >>> 1) ^ 0xedb88320 : c >>> 1;
      c ^= text.charCodeAt(i) >> 8; for (let k = 0; k < 8; k++) c = c & 1 ? (c >>> 1) ^ 0xedb88320 : c >>> 1;
    }
    return (~c >>> 0).toString(16);
  };
  O.Store = class {
    constructor(disk, name) { this.disk = disk; this.name = name; this.slot = -1; this.revision = 0; this.recovered = false; }
    key(i) { return `${this.name}.${i ? 'b' : 'a'}`; }
    // open(contenu) construit la partie : un fichier n'est cru que si le jeu l'accepte.
    load(open) {
      let best = null, failed = false;
      this.slot = -1; this.revision = 0;
      for (let i = 0; i < 2; i++) {
        let raw = null;
        try { raw = this.disk.getItem(this.key(i)); } catch (e) { failed = true; }
        if (!raw) continue;
        try {
          const cut = raw.indexOf('\n'), [mark, rev, sum] = raw.slice(0, cut).split(' '), body = raw.slice(cut + 1);
          if (mark !== 'ORBITRI' || crc(body) !== sum) throw new Error('Sauvegarde incomplète');
          if (+rev <= this.revision) continue;
          const game = open(JSON.parse(body));
          best = game; this.slot = i; this.revision = +rev;
        } catch (e) { failed = true; }
      }
      this.recovered = failed && !!best;
      this.lost = failed && !best;
      return best;
    }
    save(state) {
      const body = JSON.stringify(state), slot = this.slot === 0 ? 1 : 0, rev = this.revision + 1, key = this.key(slot);
      const raw = `ORBITRI ${rev} ${crc(body)}\n${body}`;
      try {
        this.disk.setItem(key, raw);
        if (this.disk.getItem(key) !== raw) return false;
      } catch (e) { return false; }
      this.slot = slot; this.revision = rev;
      return true;
    }
  };
})(globalThis);
