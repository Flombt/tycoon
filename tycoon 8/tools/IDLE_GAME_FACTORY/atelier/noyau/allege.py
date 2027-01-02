"""LOD1 : chaque famille de primitives est simplifiée à sa manière, d'après la marque posée par vf.emit.
Les roches, les silhouettes découpées, les supports et les câbles restent ; seuls partent les chanfreins, les pans de
cylindre en trop et les faces tournées vers le sol. Le LOD0 n'est jamais modifié."""
import numpy as np
from mathutils import Vector as V
_ICO=[]
def _ico(F):
    """les vingt faces d'origine de l'icosphère, retrouvées par la valence des sommets"""
    if _ICO:return _ICO
    val={};ar=set()
    for f in F:
        for i in range(3):val[f[i]]=val.get(f[i],0)+1;ar.add((f[i],f[(i+1)%3]));ar.add((f[(i+1)%3],f[i]))
    voi={}
    for a,b in ar:voi.setdefault(a,set()).add(b)
    for k,f in enumerate(F):
        if all(val[i]==6 for i in f):     # face centrale : chaque coin est le voisin à 5 arêtes commun à deux milieux
            c=[next(i for i in voi[f[j]]&voi[f[(j+1)%3]] if val[i]==5) for j in range(3)];_ICO.append((c,k))
    return _ICO
def _anneaux(k,picks,b,sens,ferme=False):
    """quads entre anneaux (indices relatifs), dans le sens des faces d'origine"""
    for i in range(k if ferme else k-1):
        q=(i+1)%k
        for t,j in enumerate(picks):
            u=picks[(t+1)%len(picks)];f=(b[i][j],b[q][j],b[q][u],b[i][u]);yield i,j,(f if sens else f[::-1])
def leger(me):
    """renvoie (sommets, triangles, matière, lissage) du maillage simplifié"""
    nv=len(me.vertices);co=np.empty(nv*3,np.float32);me.vertices.foreach_get('co',co);co=[V(p) for p in co.reshape(-1,3)];F=[tuple(p.vertices) for p in me.polygons];n_=len(F);D=np.zeros(n_,np.int32)
    if 'detail' in me.attributes:me.attributes['detail'].data.foreach_get('value',D)
    MI=[m.name[3:].split('.')[0] for m in me.materials];M=[MI[p.material_index] for p in me.polygons];S=[p.use_smooth for p in me.polygons];tri={}
    for t in me.loop_triangles:tri.setdefault(t.polygon_index,[]).append(tuple(t.vertices))
    vs=list(co);T=[];C=[];L=[]
    def pose(f,m,s):
        for i in range(1,len(f)-1):T.append((f[0],f[i],f[i+1]));C.append(m);L.append(s)
    def nouveau(p):vs.append(p);return len(vs)-1
    p=0
    while p<n_:
        d=int(D[p]);c=d>>1;det=d&1
        if c==0:
            if not det:
                for t in tri.get(p,()):T.append(t);C.append(M[p]);L.append(S[p])
            p+=1;continue
        g=c//10**6;k=c%1000;n=c//1000%1000
        nf=26 if c==1 else 6 if c==2 else 80 if c==3 else n*(k-1)+2 if g in(1,2) else n*k if g==4 else None
        if g==3:demi=c%10;k=c%1000//10;top=k if demi else k-1;nf=n+(top-1)*n+(1 if demi else n)
        G=F[p:p+nf];o=min(min(f) for f in G);m=M[p];s=S[p]
        if det:p+=nf;continue
        if c==1:
            ce=sum((co[o+i] for i in range(24)),V())/24;K=[]
            for q in range(8):
                a,b,e=[co[o+q*3+i] for i in range(3)];w=(a-b).length/2**.5;x=(b-a).cross(e-a).normalized();mo=(a+b+e)/3;K.append(nouveau(mo+x*(w*2/3**.5*(1 if x.dot(mo-ce)>0 else -1))))
            for f in((0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)):
                f=[K[i] for i in f];x=(vs[f[1]]-vs[f[0]]).cross(vs[f[2]]-vs[f[0]]);pose(f if x.dot(vs[f[0]]-ce)>0 else f[::-1],m,False)
        elif c==2:
            a=nouveau(sum((co[o+5+i] for i in range(5)),V())/5);f0=G[0];sens=(f0[f0.index(o)-3]==o+1) if o in f0 and len(f0)==4 else True
            for j in range(5):t=(o+j,o+(j+1)%5,a);pose(t if sens else t[::-1],M[p+j],False)
        elif c==3:
            ce=sum((co[o+i] for i in range(42)),V())/42;R=[tuple(i-o for i in f) for f in G];nw={}
            for f,q in _ico(R):
                for i in f:
                    if i not in nw:nw[i]=nouveau(ce+(co[o+i]-ce)*1.09)
                t=[nw[i] for i in f];x=(vs[t[1]]-vs[t[0]]).cross(vs[t[2]]-vs[t[0]]);pose(t if x.dot(vs[t[0]]-ce)>0 else t[::-1],M[p+q],False)
        elif g in(1,2,4):
            r=max((co[o+q*n]-sum((co[o+q*n+j] for j in range(n)),V())/n).length for q in range(k));w=min(n,3 if r<.06 else 4 if r<.17 else 6 if r<.4 else max(8,round(.7*n)));P=sorted({round(t*n/w)%n for t in range(w)});f0=[i-o for i in G[0]];sens=n in f0 and f0[(f0.index(0)+1)%4]==n
            I=list(range(k))
            if g==4 and k>=8 and r<.12:I=I[::2]
            for i,j,f in _anneaux(len(I),P,[[o+q*n+j for j in range(n)] for q in I],sens,g==4):pose(f,M[p+I[i]*n+j],s)
            if g!=4 and r>.1:
                for q in(-2,-1):pose([v for v in G[q] if (v-o)%n in P],M[p+nf+q],False)
        else:
            gros=max((co[o+i]-co[o]).length for i in range(1,1+top*n))>.9;w=n if gros else max(5,-(-n*3//5));kk=max(2 if demi else 3,-(-k*3//5));P=sorted({round(t*n/w)%n for t in range(w)});I=[round(t*k/kk) for t in range(1,kk+(1 if demi else 0))];A=[[o+1+(i-1)*n+j for j in range(n)] for i in I];sens=G[0][(G[0].index(o)+1)%3]==o+1
            for t,j in enumerate(P):
                u=P[(t+1)%len(P)];f=(o,A[0][j],A[0][u]);pose(f if sens else f[::-1],m,s)
                if not demi:f=(A[-1][u],A[-1][j],o+1+top*n);pose(f if sens else f[::-1],m,s)
            for i,j,f in _anneaux(len(A),P,A,sens):pose(f,m,s)
        p+=nf
    return np.array(vs,np.float32).reshape(-1,3),np.array(T,np.int32).reshape(-1,3),np.array(C,'U20'),np.array(L,bool)
