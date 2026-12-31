// Pictogrammes dessinés pour le jeu, et écriture des nombres.
(function (g) {
  const O = g.O, svg = (b, box = '0 0 32 32') => `<svg viewBox="${box}" aria-hidden="true">${b}</svg>`;
  const I = O.ICONS = {
    coin: svg('<circle cx="16" cy="17.5" r="13" fill="#C97A06"/><circle cx="16" cy="15.5" r="13" fill="#FFC93C"/><circle cx="16" cy="15.5" r="9" fill="none" stroke="#E79A12" stroke-width="2.4"/><path d="M12 9.5c-2.5 1.4-3.8 3.6-3.6 6" fill="none" stroke="#FFF0B0" stroke-width="2.4" stroke-linecap="round"/><circle cx="16" cy="15.5" r="3.4" fill="#E79A12"/>'),
    gem: svg('<path d="M8 5h16l6 8-14 15L2 13z" fill="#1AA79B"/><path d="M8 5h16l6 8H2z" fill="#6FE9DC"/><path d="M11 13l5 15 5-15-5-8z" fill="#37CBBD"/><path d="M8 5l3 8 5-8z" fill="#B5F8F0"/>'),
    ticket: svg('<path d="M4 9a3 3 0 013-3h18a3 3 0 013 3v4a3 3 0 000 6v4a3 3 0 01-3 3H7a3 3 0 01-3-3v-4a3 3 0 000-6z" fill="#7A3E06"/><text x="16" y="21.5" text-anchor="middle" font-size="13" font-weight="900" fill="#FFD84F" font-family="ui-rounded,system-ui">×2</text>'),
    book: svg('<rect x="5" y="3" width="22" height="26" rx="4" fill="#E0573A"/><rect x="9" y="3" width="18" height="26" rx="3" fill="#FF7A2F"/><rect x="13" y="8" width="10" height="7" rx="2" fill="#FFF3DC"/><path d="M13 20h10M13 24h6" stroke="#FFD9B8" stroke-width="2.2" stroke-linecap="round"/>'),
    plant: svg('<path d="M3 28V14l7-5v5l7-5v5h12v14z" fill="#fff"/><path d="M23 14V4h4v10z" fill="#CFF7F2"/><rect x="7" y="18" width="4" height="5" rx="1" fill="#0E8C82"/><rect x="14" y="18" width="4" height="5" rx="1" fill="#0E8C82"/><rect x="21" y="18" width="4" height="5" rx="1" fill="#0E8C82"/>'),
    gear: svg('<path d="M13.5 2h5l.8 4 2.8 1.2L25.600 5l3.400 3.500-2.300 3.400 1.100 2.800 4.200.8v5l-4.200.7-1.100 2.800 2.300 3.500-3.500 3.400-3.400-2.300-2.800 1.200-.8 4h-5l-.8-4-2.800-1.200-3.400 2.300L3 27.500l2.300-3.500-1.200-2.800-4-.7v-5l4-.8 1.200-2.800L3 8.500 6.500 5l3.400 2.200L12.700 6z" fill="#54617A" transform="translate(1.500 .5) scale(.91)"/><circle cx="16" cy="16.300" r="5" fill="#FFF8E9"/>'),
    close: svg('<path d="M9 9l14 14M23 9L9 23" stroke="#fff" stroke-width="4.600" stroke-linecap="round"/>'),
    center: svg('<circle cx="16" cy="16" r="6" fill="#1FB5A8"/><path d="M16 2v7M16 23v7M2 16h7M23 16h7" stroke="#54617A" stroke-width="3.400" stroke-linecap="round"/>'),
    speed: svg('<path d="M4 22a12 12 0 1124 0" fill="none" stroke="#1FB5A8" stroke-width="4.500" stroke-linecap="round"/><path d="M16 22l6-8" stroke="#E0573A" stroke-width="3.600" stroke-linecap="round"/><circle cx="16" cy="22" r="3.400" fill="#1B2A52"/>'),
    fare: svg('<path d="M3 13L14 3h11a4 4 0 014 4v11L18 29a3 3 0 01-4 0L3 17a3 3 0 010-4z" fill="#FFC93C"/><circle cx="23" cy="9" r="2.800" fill="#fff"/><path d="M11 16l5 5M15 12l5 5" stroke="#B66A00" stroke-width="2.600" stroke-linecap="round"/>'),
    level: svg('<path d="M16 2l12 11h-7v8H11v-8H4z" fill="#6BCB3C"/><rect x="11" y="24" width="10" height="5" rx="1.500" fill="#4BA625"/>'),
    clock: svg('<circle cx="16" cy="16" r="13" fill="#1B2A52"/><circle cx="16" cy="16" r="9.500" fill="#FFF8E9"/><path d="M16 10v6l4 3" fill="none" stroke="#1B2A52" stroke-width="2.800" stroke-linecap="round"/>'),
    stack: svg('<rect x="4" y="18" width="11" height="10" rx="2" fill="#4A66E8"/><rect x="17" y="18" width="11" height="10" rx="2" fill="#1FB5A8"/><rect x="10" y="5" width="12" height="11" rx="2" fill="#FF7A2F"/>'),
    rocket: svg('<path d="M16 2c6 5 7 12 5 19H11C9 14 10 7 16 2z" fill="#E8EDF5"/><path d="M16 2c3 2.500 4.600 5.400 5.300 8.500H10.700C11.400 7.400 13 4.500 16 2z" fill="#FF7A2F"/><path d="M11 15l-5 7 5 1zM21 15l5 7-5 1z" fill="#E0573A"/><circle cx="16" cy="14.500" r="2.800" fill="#2FC4E0"/><path d="M13 23h6l-3 7z" fill="#FFC93C"/>'),
    hand: svg('<path d="M12 28l-7-9c-1.500-2 1-4 3-2l3 3V6a2.500 2.500 0 015 0v8l8 2c2 .500 3 2 2.500 4l-2 8z" fill="#FFE0BD" stroke="#1B2A52" stroke-width="2" stroke-linejoin="round"/>'),
    check: svg('<path d="M6 17l7 7L27 8" fill="none" stroke="#fff" stroke-width="5.500" stroke-linecap="round" stroke-linejoin="round"/>'),
    gift: svg('<rect x="4" y="13" width="24" height="16" rx="3" fill="#E0573A"/><rect x="2.500" y="9" width="27" height="7" rx="2" fill="#FF7A2F"/><path d="M13.500 9h5v20h-5z" fill="#FFD84F"/><path d="M16 9C9 9 8 2 12 3s4 6 4 6zm0 0c7 0 8-7 4-6s-4 6-4 6z" fill="#FFD84F"/>'),
    barge: svg('<path d="M2 17h28l-4 9H7z" fill="#E0573A"/><rect x="7" y="9" width="8" height="8" rx="1.500" fill="#FFC93C"/><rect x="16" y="6" width="9" height="11" rx="1.500" fill="#1FB5A8"/><path d="M2 17h28l-1 3H3z" fill="#FF7A2F"/>'),
    belt: svg('<rect x="8" y="5" width="12" height="11" rx="2" fill="#FF7A2F"/><rect x="2" y="17" width="28" height="10" rx="5" fill="#54617A"/><circle cx="8" cy="22" r="2.600" fill="#fff"/><circle cx="16" cy="22" r="2.600" fill="#fff"/><circle cx="24" cy="22" r="2.600" fill="#fff"/>'),
    machine: svg('<rect x="4" y="11" width="24" height="17" rx="3" fill="#4A66E8"/><rect x="9" y="4" width="6" height="8" rx="1.500" fill="#8391AC"/><circle cx="12" cy="19.500" r="4.500" fill="#FFC93C"/><rect x="19" y="16" width="6" height="7" rx="1.500" fill="#FFF8E9"/>'),
    fire: svg('<path d="M17 2c1 6 9 9 9 17a10 10 0 01-20 0c0-5 3-7 4-11 2 1 3 3 3 5 3-2 5-6 4-11z" fill="#FF7A2F"/><path d="M16 15c1 3 5 4 5 8a5 5 0 01-10 0c0-3 4-4 5-8z" fill="#FFC93C"/>'),
    map: svg('<path d="M3 8l9-4 8 4 9-4v20l-9 4-8-4-9 4z" fill="#8ADBD2"/><path d="M12 4v20M20 8v20" stroke="#fff" stroke-width="2"/><circle cx="16" cy="15" r="3.400" fill="#E0573A"/>'),
    planet: svg('<circle cx="16" cy="16" r="10" fill="#2F8FD8"/><path d="M9 12c4-4 7 0 5 3s-5 1-6 3M19 20c3-3 5-1 6-3" stroke="#6BCB3C" stroke-width="4" fill="none" stroke-linecap="round"/><ellipse cx="16" cy="17" rx="15" ry="4.500" fill="none" stroke="#FFC93C" stroke-width="2.600" transform="rotate(-18 16 16)"/>'),
    lock: svg('<rect x="6" y="14" width="20" height="14" rx="4" fill="#8391AC"/><path d="M10 14v-3a6 6 0 0112 0v3" fill="none" stroke="#8391AC" stroke-width="4"/>'),
    star: svg('<path d="M16 2l4.300 8.800 9.700 1.400-7 6.800 1.700 9.600L16 24l-8.700 4.600L9 19l-7-6.800 9.700-1.400z" fill="currentColor"/>'),
  };
  const shapes = ['<path d="M7 9h18v14H7z"/><circle cx="16" cy="16" r="4" fill="#fff"/>', '<path d="M13 4h6v4l3 4v15H10V12l3-4z"/>', '<path d="M16 3l9 10-9 16-9-16z"/>', '<path d="M8 8h16v16H8z"/><path d="M12 4v4M20 4v4M12 24v4M20 24v4M4 12h4M4 20h4M24 12h4M24 20h4" stroke="currentColor" stroke-width="2.600"/>', '<path d="M18 3L7 18h7l-2 11 12-16h-7z"/>', '<path d="M4 8h24v16H4z"/><path d="M12 8v16M20 8v16M4 16h24" stroke="#fff" stroke-width="2"/>', '<circle cx="16" cy="16" r="6"/><ellipse cx="16" cy="16" rx="13" ry="5" fill="none" stroke="currentColor" stroke-width="2.600"/>'];
  O.matIcon = i => `<svg viewBox="0 0 32 32" aria-hidden="true" style="color:${O.SITE.lines[i].color}" fill="currentColor">${shapes[i]}</svg>`;
  const units = [[1e15, 'Bd'], [1e12, 'Bn'], [1e9, 'Md'], [1e6, 'M']];
  O.num = n => {
    n = Math.max(0, Math.round(n)); for (const [v, u] of units) if (n >= v) { const x = n / v, d = x < 10 ? 2 : x < 100 ? 1 : 0, f = 10 ** d; return (Math.floor(x * f) / f).toString().replace('.', ',') + '\u202F' + u; }
    return n >= 1e6 ? '' : n.toString().replace(/\B(?=(\d{3})+(?!\d))/g, '\u202F');
  };
  O.dec = (n, d = 1) => (d ? n.toFixed(d).replace(/\.?0+$/, '') : n.toFixed(0)).replace('.', ',');
  O.time = s => { s = Math.ceil(s); const h = Math.floor(s / 3600), m = Math.floor(s % 3600 / 60); return h ? `${h}\u202Fh ${String(m).padStart(2, '0')}` : `${m}:${String(s % 60).padStart(2, '0')}`; };
})(globalThis);
