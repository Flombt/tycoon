# 24 secondes de son du jeu web, puis l'écart avec celles de « Tests -- sound <fichier> » :  python3 son.py <fichier unity>
import sys,os,array,math;ICI=os.path.dirname(os.path.abspath(__file__));sys.path.insert(0,ICI);from chrome import *
with Jeu(400,600,1) as c:
    d=c.js("""(async()=>{TF.jeu.image=()=>{};const O=new OfflineAudioContext(1,48000*24,48000);const s=new TF.Son({musique:40,effets:70});
      const A=globalThis.AudioContext,si=globalThis.setInterval;globalThis.AudioContext=function(){return O};globalThis.setInterval=()=>0;Object.defineProperty(O,'state',{get:()=>'running'});s.eveiller();globalThis.AudioContext=A;globalThis.setInterval=si;
      const F=['clic','refus','achat','ouverture','objectif','chasse','vente'];s.composer();const q=[];
      const T=new Map();for(let i=1;i<120;i++){const t=Math.ceil(i*9600/128)*128/48000;T.set(t,[...(T.get(t)||[]),()=>s.composer()]);}F.forEach((f,k)=>{const t=(3+k*3);T.set(t,[...(T.get(t)||[]),()=>s.jouer(f)]);});
      for(const [t,l] of T)O.suspend(t).then(()=>{l.forEach(f=>f());O.resume();});
      const b=await O.startRendering();const u=new Uint8Array(b.getChannelData(0).buffer);let r='';for(let i=0;i<u.length;i+=32768)r+=String.fromCharCode(...u.subarray(i,i+32768));return btoa(r)})()""")
    a=array.array('f');a.frombytes(base64.b64decode(d))
b=array.array('f');b.frombytes(open(sys.argv[1],'rb').read())
for s in range(0,24,3):
    r=range(s*48000,min((s+3)*48000,len(a)),3);e=sum((a[i]-b[i])**2 for i in r);p=sum(a[i]**2 for i in r);print(f'{s:2}-{s+3} s  niveau web {math.sqrt(p/len(r)):.4f}  écart {100*math.sqrt(e/p):.2f} %')
