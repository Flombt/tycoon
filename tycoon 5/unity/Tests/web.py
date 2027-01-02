"""Relève les images de référence du jeu web, aux mêmes instants que Assets/Jeu/Capture.cs.

  python3 Tests/web.py <dossier> [largeur hauteur]

Chrome tourne sans fenêtre, avec un profil jetable ; le jeu avance au pas fixe d'un soixantième de seconde."""
import base64, functools, http.server, json, os, re, shutil, socket, struct, subprocess, sys, tempfile, threading, time, urllib.request
from pathlib import Path

CHROME = "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
JEU, PORT = Path(__file__).resolve().parents[2], 8625
dossier = Path(sys.argv[1]); dossier.mkdir(parents=True, exist_ok=True)
W, H = (int(sys.argv[2]), int(sys.argv[3])) if len(sys.argv) > 3 else (486, 864)


class Muet(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *a): pass


class Fil:
    """Le strict nécessaire du protocole WebSocket pour parler à Chrome."""
    def __init__(self, url):
        hote, chemin = re.match(r"ws://([^/]+)(/.*)", url).groups(); h, p = hote.split(":")
        self.s = socket.create_connection((h, int(p)), 60); self.n = 0; self.erreurs = []
        self.s.sendall(f"GET {chemin} HTTP/1.1\r\nHost: {hote}\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Key: {base64.b64encode(os.urandom(16)).decode()}\r\nSec-WebSocket-Version: 13\r\n\r\n".encode())
        t = b""
        while b"\r\n\r\n" not in t: t += self.s.recv(1)
    def lire(self, n):
        t = b""
        while len(t) < n:
            m = self.s.recv(min(1 << 20, n - len(t)))
            if not m: raise EOFError
            t += m
        return t
    def message(self):
        t = b""
        while True:
            a, b = self.lire(2); n = b & 127
            if n == 126: n = struct.unpack(">H", self.lire(2))[0]
            elif n == 127: n = struct.unpack(">Q", self.lire(8))[0]
            t += self.lire(n)
            if a & 128: return json.loads(t)
    def __call__(self, methode, **p):
        self.n += 1; d = json.dumps({"id": self.n, "method": methode, "params": p}).encode(); m = os.urandom(4)
        tete = bytes([129]) + (bytes([128 | len(d)]) if len(d) < 126 else bytes([254]) + struct.pack(">H", len(d)) if len(d) < 65536 else bytes([255]) + struct.pack(">Q", len(d)))
        self.s.sendall(tete + m + bytes(c ^ m[i % 4] for i, c in enumerate(d)))
        while True:
            r = self.message()
            if r.get("method") == "Runtime.exceptionThrown": self.erreurs.append(r["params"]["exceptionDetails"].get("text", "") + " " + str(r["params"]["exceptionDetails"].get("exception", {}).get("description", "")))
            if r.get("id") == self.n:
                if "error" in r: raise RuntimeError(r["error"])
                return r["result"]


http.server.ThreadingHTTPServer.request_queue_size = 128          # sinon un script est parfois refusé quand le Mac est chargé
serveur = http.server.ThreadingHTTPServer(("127.0.0.1", PORT), functools.partial(Muet, directory=str(JEU)))
threading.Thread(target=serveur.serve_forever, daemon=True).start()
profil = tempfile.mkdtemp(prefix="orbitri-chrome-")
chrome = subprocess.Popen([CHROME, "--headless=new", "--remote-debugging-port=0", f"--user-data-dir={profil}", "--no-first-run", "--no-default-browser-check", "--hide-scrollbars", "--mute-audio", "--use-angle=metal", f"--window-size={W},{H}", "about:blank"], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
try:
    porte = Path(profil) / "DevToolsActivePort"
    for _ in range(300):
        if porte.exists() and porte.read_text().strip(): break
        time.sleep(.2)
    port = porte.read_text().split()[0]
    pages = json.load(urllib.request.urlopen(f"http://127.0.0.1:{port}/json"))
    f = Fil(next(p["webSocketDebuggerUrl"] for p in pages if p["type"] == "page"))
    f("Runtime.enable"); f("Page.enable")
    f("Emulation.setDeviceMetricsOverride", width=W, height=H, deviceScaleFactor=1, mobile=False)
    f("Page.addScriptToEvaluateOnNewDocument", source="window.requestAnimationFrame = () => 0;")
    f("Page.navigate", url=f"http://127.0.0.1:{PORT}/index.html")

    def js(texte):
        r = f("Runtime.evaluate", expression=texte, returnByValue=True)
        if "exceptionDetails" in r: raise RuntimeError(r["exceptionDetails"])
        return r["result"].get("value")
    for _ in range(600):   # une minute : le chargement est lent quand le Mac est occupé
        if js("!!(globalThis.O && O.app && O.app.hud)"): break
        time.sleep(.1)
    else: raise SystemExit(f"Le jeu web ne démarre pas : {f.erreurs or 'délai dépassé'}")
    js("O.app.last = 0; globalThis.temps = 0; globalThis.avance = n => { for (let i = 0; i < n; i++) O.app.frame(temps += 1000 / 60); }")
    # comme dans Unity, la feuille prend sa taille avant que la vue ne se cale
    def vue(nom, images, action=""):
        js(action); js(f"avance({images})"); time.sleep(.45); js("0")
        (dossier / f"{nom}.png").write_bytes(base64.b64decode(f("Page.captureScreenshot", format="png")["data"]))
    vue("01-depart", 360)
    vue("02-usine", 60, "O.app.act('usine')")
    for nom, quoi in (("03-presse", 0), ("04-verrerie", 1), ("05-quai", "'dock'"), ("06-portique", "'scanner'"), ("07-envol", "'pad'"), ("08-incinerateur", "'burner'")):
        vue(nom, 60, f"O.app.inspect({quoi})")
    vue("09-carnet", 60, "O.app.open('carnet', { tab: '' })"); vue("10-trouvailles", 60, "O.app.open('carnet', { tab: '1' })")
    for nom, page in (("11-joyaux", "gems"), ("12-boost", "boost"), ("13-reglages", "reglages"), ("14-aide", "aide"), ("15-effacer", "effacer"), ("16-orbite", "orbite"), ("17-epave", "epave")):
        vue(nom, 60, f"O.app.act('{page}')")
    js("O.app.act('close'); avance(30)")
    vue("20-maximum", 360, "O.app.exhibit(true)"); vue("21-maximum-usine", 60, "O.app.act('usine')")
    for i in range(7): vue(f"22-maximum-ligne{i}", 60, f"O.app.inspect({i})")
    vue("23-maximum-envol", 60, "O.app.inspect('pad')"); vue("24-maximum-trouvailles", 60, "O.app.open('carnet', { tab: '1' })")
    js("O.app.act('close'); O.app.exhibit(false); avance(30); O.app.act('flip', { k: 'big' })")
    vue("30-grand-usine", 60, "O.app.act('usine')"); vue("31-grand-presse", 60, "O.app.inspect(0)"); vue("32-grand-reglages", 60, "O.app.act('reglages')")
    print(f"{len(list(dossier.glob('*.png')))} images dans {dossier}, erreurs : {f.erreurs or 'aucune'}")
finally:
    chrome.terminate(); chrome.wait(20); serveur.shutdown(); shutil.rmtree(profil, ignore_errors=True)
