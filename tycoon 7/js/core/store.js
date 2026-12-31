// Deux révisions alternées avec somme de contrôle, comme Core/RevisionStore.cs :
// si l'écriture est coupée, la révision précédente reste lisible.
(function (T) {
  'use strict';
  let table;
  function crc(s) {
    if (!table) table = Uint32Array.from({ length: 256 }, (_, n) => { for (let k = 0; k < 8; k++) n = n & 1 ? 0xedb88320 ^ (n >>> 1) : n >>> 1; return n; });
    let c = 0xffffffff;
    for (let i = 0; i < s.length; i++) { const k = s.charCodeAt(i); c = table[(c ^ k) & 255] ^ (c >>> 8); c = table[(c ^ (k >> 8)) & 255] ^ (c >>> 8); }
    return (~c >>> 0).toString(16).padStart(8, '0');
  }
  class Archive {
    constructor(magasin, profil) { this.m = magasin; this.cle = 'cles-en-main/' + profil + '/'; this.active = -1; this.revision = 0; this.reparee = false; }
    lire(ouvrir) {
      let mieux = null, echec = false;
      this.active = -1; this.revision = 0;
      for (let i = 0; i < 2; i++) {
        let brut = null;
        try { brut = this.m.getItem(this.cle + i); } catch (e) { return null; }
        if (!brut) continue;
        try {
          const t = brut.indexOf('\n'), [marque, rev, somme] = brut.slice(0, t).split(' '), corps = brut.slice(t + 1);
          if (marque !== 'CLES1' || crc(corps) !== somme) throw new Error('Sauvegarde incomplète');
          if (+rev <= this.revision) continue;
          mieux = ouvrir(JSON.parse(corps));
          this.active = i; this.revision = +rev;
        } catch (e) { echec = true; }
      }
      this.reparee = echec && !!mieux; this.illisible = echec && !mieux;
      if (this.illisible) this.mettreDeCote();
      return mieux;
    }
    // Rien n'est effacé : une partie illisible est gardée à part.
    mettreDeCote() {
      try { for (let i = 0; i < 2; i++) { const b = this.m.getItem(this.cle + i); if (b) this.m.setItem(this.cle + 'illisible-' + i, b); } } catch (e) { /* plein */ }
    }
    ecrire(etat) {
      const corps = JSON.stringify(etat), i = this.active === 0 ? 1 : 0, rev = this.revision + 1;
      try {
        this.m.setItem(this.cle + i, 'CLES1 ' + rev + ' ' + crc(corps) + '\n' + corps);
      } catch (e) { return false; }
      this.active = i; this.revision = rev;
      return true;
    }
    effacer() { for (let i = 0; i < 2; i++) this.m.removeItem(this.cle + i); this.active = -1; this.revision = 0; }
  }
  T.Archive = Archive;

  // Pas fixe à 30 Hz, rattrapage limité à huit pas (Runtime/FixedStepper.cs).
  T.Cadence = class {
    constructor() { this.reste = 0; }
    avancer(delta, pause, pas) {
      if (pause) { this.reste = 0; return; }
      this.reste = Math.min(this.reste + delta, 8 / 30);
      while (this.reste >= 1 / 30) { pas(); this.reste -= 1 / 30; }
    }
    get part() { return this.reste * 30; }
  };
})(globalThis.T);
