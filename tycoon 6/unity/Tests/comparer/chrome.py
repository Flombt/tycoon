# Pilote un Chrome sans fenêtre, avec un profil jetable : sert à prendre les références du jeu web.
import shutil,json,socket,os,base64,struct,subprocess,time,urllib.request,sys,tempfile
class WS:
    def __init__(s,url):
        h,p=url[5:].split('/',1);host,port=h.split(':');s.s=socket.create_connection((host,int(port)));k=base64.b64encode(os.urandom(16)).decode()
        s.s.sendall(f"GET /{p} HTTP/1.1\r\nHost: {h}\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Key: {k}\r\nSec-WebSocket-Version: 13\r\n\r\n".encode());b=b''
        while b'\r\n\r\n' not in b:b+=s.s.recv(1)
        s.n=0
    def send(s,t):
        d=t.encode();m=os.urandom(4);l=len(d);h=b'\x81'+(bytes([128|l]) if l<126 else bytes([254])+struct.pack('>H',l) if l<65536 else bytes([255])+struct.pack('>Q',l));s.s.sendall(h+m+bytes(c^m[i&3] for i,c in enumerate(d)))
    def r(s,n):
        b=b''
        while len(b)<n:
            c=s.s.recv(n-len(b))
            if not c:raise EOFError
            b+=c
        return b
    def recv(s):
        o=b''
        while True:
            a,l=s.r(2);l&=127
            if l==126:l=struct.unpack('>H',s.r(2))[0]
            elif l==127:l=struct.unpack('>Q',s.r(8))[0]
            o+=s.r(l)
            if a&128:return o.decode('utf8','replace')
    def call(s,m,**p):
        s.n+=1;s.send(json.dumps(dict(id=s.n,method=m,params=p)))
        while True:
            r=json.loads(s.recv())
            if r.get('id')==s.n:
                if 'error' in r:raise Exception(r['error'])
                return r['result']
    def js(s,e):
        r=s.call('Runtime.evaluate',expression=e,awaitPromise=True,returnByValue=True)
        if 'exceptionDetails' in r:raise Exception(r['exceptionDetails'])
        return r['result'].get('value')
    def photo(s,f):open(f,'wb').write(base64.b64decode(s.call('Page.captureScreenshot',format='png')['data']))
def libre():
    with socket.socket() as q:q.bind(('127.0.0.1',0));return q.getsockname()[1]
RACINE=os.environ.get('TRONE_WEB') or os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../..')      # TRONE_WEB : une autre copie du jeu web, pour comparer
SERVEUR="import sys,http.server as h;h.ThreadingHTTPServer.request_queue_size=128;h.ThreadingHTTPServer(('127.0.0.1',int(sys.argv[1])),h.SimpleHTTPRequestHandler).serve_forever()"      # file d'attente large : sinon un script demandé en même temps que vingt autres peut être refusé
class Jeu:
    """Le jeu web servi et ouvert le temps d'un « with » ; tout est refermé à la sortie, même après une erreur."""
    def __init__(s,w=486,h=864,dpr=2):s.t=(w,h,dpr)
    def __enter__(s):
        a,b=libre(),libre();w,h,dpr=s.t;s.d=tempfile.mkdtemp(prefix='chrome-')
        s.srv=subprocess.Popen([sys.executable,'-c',SERVEUR,str(a)],cwd=RACINE,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
        s.p=subprocess.Popen(['/Applications/Google Chrome.app/Contents/MacOS/Google Chrome','--headless=new','--use-angle=metal','--enable-gpu',f'--remote-debugging-port={b}',f'--user-data-dir={s.d}','--no-first-run','--hide-scrollbars','--autoplay-policy=no-user-gesture-required','about:blank'],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
        try:
            for _ in range(100):
                try:l=[t for t in json.load(urllib.request.urlopen(f'http://127.0.0.1:{b}/json')) if t['type']=='page'];break
                except Exception:time.sleep(.2)
            c=WS(l[0]['webSocketDebuggerUrl']);c.call('Page.enable');c.call('Emulation.setDeviceMetricsOverride',width=w,height=h,deviceScaleFactor=dpr,mobile=False);c.call('Page.navigate',url=f'http://127.0.0.1:{a}/index.html')
            for _ in range(150):      # le jeu calcule ses modèles : attendre qu'il soit prêt, pas une durée fixe
                time.sleep(.2)
                try:
                    if c.js("typeof TF!='undefined'&&!!TF.jeu&&!!TF.jeu.s&&!!TF.jeu.monde"):return c
                except Exception:pass
            raise Exception('le jeu web ne démarre pas')
        except BaseException:s.__exit__();raise
    def __exit__(s,*_):s.p.terminate();s.p.wait();s.srv.terminate();s.srv.wait();shutil.rmtree(s.d,ignore_errors=True)
