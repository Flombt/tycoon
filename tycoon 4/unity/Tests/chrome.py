"""Pilote un Chrome sans fenêtre, profil jetable, pour interroger et photographier la version web (lecture seule)."""
import base64, http.server, json, os, shutil, socket, struct, subprocess, tempfile, threading, time, urllib.parse, urllib.request, functools
BIN = '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome'
WEB = os.environ.get('WEB') or os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))   # WEB=dossier : une autre version du jeu

class Quiet(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *a): pass

class Server(http.server.ThreadingHTTPServer):
    request_queue_size = 64          # la page demande onze scripts d'un coup

class Chrome:
    def __init__(self, w=486, h=864, dpr=2, port=8624):
        self.server = Server(('127.0.0.1', port), functools.partial(Quiet, directory=WEB))
        threading.Thread(target=self.server.serve_forever, daemon=True).start()
        self.dir = tempfile.mkdtemp(prefix='thock-chrome-'); self.n = 0; self.log = []
        self.p = subprocess.Popen([BIN, '--headless=new', '--remote-debugging-port=0', '--user-data-dir=' + self.dir, '--no-first-run', '--no-default-browser-check', '--mute-audio', '--disable-background-networking', '--disable-sync', '--autoplay-policy=no-user-gesture-required', 'about:blank'], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        f = os.path.join(self.dir, 'DevToolsActivePort')
        for _ in range(200):
            if os.path.exists(f) and open(f).read().count('\n'): break
            time.sleep(.1)
        dp = open(f).read().split('\n')[0]
        for _ in range(50):
            pages = [t for t in json.load(urllib.request.urlopen(f'http://127.0.0.1:{dp}/json')) if t['type'] == 'page']
            if pages: break
            time.sleep(.1)
        path = pages[0]['webSocketDebuggerUrl'].split(dp, 1)[1]
        self.s = socket.create_connection(('127.0.0.1', int(dp))); self.s.settimeout(120)
        self.s.sendall(f'GET {path} HTTP/1.1\r\nHost: 127.0.0.1:{dp}\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Key: {base64.b64encode(os.urandom(16)).decode()}\r\nSec-WebSocket-Version: 13\r\n\r\n'.encode())
        self.buf = b''
        while b'\r\n\r\n' not in self.buf: self.buf += self.s.recv(4096)
        self.buf = self.buf.split(b'\r\n\r\n', 1)[1]
        self.call('Runtime.enable'); self.call('Page.enable'); self.size(w, h, dpr)
    def _read(self, n):
        while len(self.buf) < n:
            d = self.s.recv(1 << 20)
            if not d: raise EOFError
            self.buf += d
        r, self.buf = self.buf[:n], self.buf[n:]; return r
    def _message(self):
        out = b''
        while True:
            a, b = self._read(2); n = b & 127
            if n == 126: n = struct.unpack('>H', self._read(2))[0]
            elif n == 127: n = struct.unpack('>Q', self._read(8))[0]
            d = self._read(n)
            if a & 15 in (0, 1): out += d
            if a & 128 and a & 15 in (0, 1): return json.loads(out)
    def call(self, method, **params):
        self.n += 1; d = json.dumps({'id': self.n, 'method': method, 'params': params}).encode(); m = os.urandom(4)
        head = bytes([129, 128 | (len(d) if len(d) < 126 else 126 if len(d) < 65536 else 127)]) + (b'' if len(d) < 126 else struct.pack('>H', len(d)) if len(d) < 65536 else struct.pack('>Q', len(d)))
        self.s.sendall(head + m + bytes(c ^ m[i & 3] for i, c in enumerate(d)))
        while True:
            r = self._message()
            if r.get('method') in ('Runtime.exceptionThrown', 'Runtime.consoleAPICalled'): self.log.append(json.dumps(r['params'])[:600])
            if r.get('id') == self.n:
                if 'error' in r: raise RuntimeError(r['error'])
                return r['result']
    def size(self, w, h, dpr=2): self.call('Emulation.setDeviceMetricsOverride', width=w, height=h, deviceScaleFactor=dpr, mobile=False)
    def open(self, path='index.html', wait=1.5): self.call('Page.navigate', url=f'http://127.0.0.1:{self.server.server_address[1]}/{path}'); time.sleep(wait)
    def run(self, js):
        r = self.call('Runtime.evaluate', expression=js, awaitPromise=True, returnByValue=True)
        if 'exceptionDetails' in r: raise RuntimeError(json.dumps(r['exceptionDetails'])[:1500])
        return r['result'].get('value')
    def mouse(self, kind, x, y): self.call('Input.dispatchMouseEvent', type={'down': 'mousePressed', 'up': 'mouseReleased', 'move': 'mouseMoved'}[kind], x=x, y=y, button='none' if kind == 'move' else 'left', buttons=1 if kind == 'down' else 0, clickCount=0 if kind == 'move' else 1)
    def key(self, kind, code, key): self.call('Input.dispatchKeyEvent', type={'down': 'keyDown', 'up': 'keyUp'}[kind], code=code, key=key)
    def shot(self, file): open(file, 'wb').write(base64.b64decode(self.call('Page.captureScreenshot', format='png')['data']))
    def close(self):
        try: self.call('Browser.close')
        except Exception: pass
        try: self.p.wait(10)
        except Exception: self.p.terminate()
        self.server.shutdown(); shutil.rmtree(self.dir, ignore_errors=True)
