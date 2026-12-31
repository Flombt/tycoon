// Charge le moteur hors navigateur, avec le « jsc » fourni par macOS (ou « node -e » via vm).
var BASE = typeof BASE === 'undefined' ? './' : BASE;
['js/core/geometry.js', 'js/core/wallet.js', 'js/core/store.js', 'js/core/layout.js', 'js/core/session.js', 'js/config/site.js'].forEach(f => load(BASE + f));
