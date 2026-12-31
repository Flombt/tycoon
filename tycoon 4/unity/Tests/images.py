"""Met des images côte à côte (et l'écart en dernier s'il y en a deux) : images.py sortie.png a.png b.png [...]. Chrome fait le dessin."""
import base64, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from chrome import Chrome
def sheet(c, out, files, height=0):
    urls = ['data:image/png;base64,' + base64.b64encode(open(f, 'rb').read()).decode() for f in files]
    r = c.run('''(async(urls,H)=>{const im=await Promise.all(urls.map(u=>new Promise(r=>{const i=new Image();i.onload=()=>r(i);i.src=u})));const h=H||im[0].height,w=im.map(i=>Math.round(i.width*h/i.height)),two=im.length===2;
const c=document.createElement('canvas');c.width=w.reduce((a,b)=>a+b,0)+(two?w[0]:0);c.height=h;const x=c.getContext('2d',{willReadFrequently:true});let at=0;im.forEach((i,k)=>{x.drawImage(i,at,0,w[k],h);at+=w[k]});let mean=0,far=0;
if(two&&w[0]===w[1]){const a=x.getImageData(0,0,w[0],h),b=x.getImageData(w[0],0,w[0],h),d=a.data,e=b.data;for(let i=0;i<d.length;i+=4){let m=0;for(let k=0;k<3;k++){const v=Math.abs(d[i+k]-e[i+k]);mean+=v;m=Math.max(m,v);d[i+k]=Math.min(255,v*3)}if(m>24)far++}x.putImageData(a,w[0]*2,0);mean/=d.length*.75;far/=d.length/4}
return [c.toDataURL().split(',')[1],mean,far]})(%s,%d)''' % (repr(urls), height))
    open(out, 'wb').write(base64.b64decode(r[0])); return r[1], r[2]
if __name__ == '__main__':
    c = Chrome(port=8625)
    try: m, f = sheet(c, sys.argv[1], sys.argv[2:]); print(f'écart moyen {m:.2f} / 255, pixels nettement différents {f*100:.1f} %')
    finally: c.close()
