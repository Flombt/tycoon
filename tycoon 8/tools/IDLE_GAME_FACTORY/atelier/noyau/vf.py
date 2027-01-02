"""Via Ferrata Tycoon : noyau de modélisation.
Repère : mètres, façade vers -Y (caméra du jeu), X vers l'est, Z en haut, origine au sol au centre de l'emprise.
Un `part` devient un objet nommé dans le .blend. Un `@module` est un maillage partagé : le modifier une fois met à jour
toutes ses copies. Les ancrages (`anc`) et les tracés (`chemin`) sont posés avec la géométrie et partent dans le manifeste."""
import bpy,bmesh,math,random,os
NUANCES={}      # couleur du thème -> rôle, rempli par batir.py : voir clair() et fonce()
def clair(m):return NUANCES[m]+'_c' if m in NUANCES else m
def fonce(m):return NUANCES[m]+'_f' if m in NUANCES else m
FIGES=0      # personnages dessinés dans un modèle, donc immobiles pour toujours
from mathutils import Vector as V,Matrix,Euler
from mathutils.bvhtree import BVHTree
TAU=2*math.pi;R=math.radians;HAUT=V((0,0,1))

if __package__:
    from .palette import COUL as _COUL, ROLES_NUANCES
else:  # l’atelier Blender place le noyau dans sys.path
    from palette import COUL as _COUL, ROLES_NUANCES
COUL = _COUL.copy()  # les retouches d'un jeu restent locales à son export
NOMS=[k for k in COUL if k not in('eau','eau2','verre')]
LUM={'lueur':1.0,'chaud':.45}
def lin(h):
    f=lambda x:x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4
    return tuple(f(int(h[i:i+2],16)/255) for i in(0,2,4))
_m={}
def M(n):
    if n in _m:return _m[n]
    m=bpy.data.materials.new('VF '+n);m.use_nodes=True;b=next(x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED');c=(*lin(COUL[n]),1)
    b.inputs['Base Color'].default_value=c;b.inputs['Roughness'].default_value=.08 if n=='verre' else .14 if n[:3]=='eau' else .8;b.inputs['Specular IOR Level'].default_value=.25;m.diffuse_color=c
    if n=='verre':b.inputs['Alpha'].default_value=.13
    if n in LUM:b.inputs['Emission Color'].default_value=c;b.inputs['Emission Strength'].default_value=1.1*LUM[n]
    if n[:3]=='eau':b.inputs['Emission Color'].default_value=c;b.inputs['Emission Strength'].default_value=.22
    _m[n]=m;return m

# ---------------------------------------------------------------- tampon géométrique
class Buf:
    def __init__(s):s.v=[];s.f=[];s.m=[];s.s=[];s.d=[];s.u=[]
    def merge(s,b,mx=None):
        o=len(s.v);s.v+=[mx@p for p in b.v] if mx else b.v;s.f+=[tuple(o+i for i in f) for f in b.f];s.m+=b.m;s.s+=b.s;s.d+=b.d;s.u+=b.u
PILE=[Buf()];ANCS=[[]];MOD=[0];COLL=[None];CACHE={}
def maille(b,nom):
    me=bpy.data.meshes.new(nom);me.from_pydata([tuple(p) for p in b.v],[],b.f);sl={}
    for m in b.m:
        if m not in sl:sl[m]=len(sl);me.materials.append(M(m))
    me.polygons.foreach_set('material_index',[sl[m] for m in b.m]);me.polygons.foreach_set('use_smooth',b.s)
    a=me.attributes.new('detail','INT','FACE');a.data.foreach_set('value',b.d)
    if any(m[:3]=='eau' for m in b.m):
        uv=me.uv_layers.new(name='UVMap')
        for l in me.loops:uv.data[l.index].uv=b.u[l.vertex_index]
    me.update();return me
def objet(nom,me,mx=None):
    o=bpy.data.objects.new(nom,me);COLL[0].objects.link(o)
    if mx:o.matrix_world=mx
    # Origine de la pièce dans la parcelle, avant le rangement des niveaux.
    # Un module instancié peut avoir une origine propre, distincte du pivot animé.
    o["usine_origine"]=list(o.matrix_world.translation)
    return o
class part:
    """groupe de pièces : un objet nommé, modifiable dans Blender"""
    def __init__(s,nom):s.n=nom
    def __enter__(s):PILE.append(Buf())
    def __exit__(s,*a):
        b=PILE.pop()
        if not b.v or a[0]:return
        if MOD[0]:PILE[-1].merge(b)
        else:objet(s.n,maille(b,s.n))
def module(f):
    """élément réutilisable, un seul maillage partagé par toutes ses copies"""
    def g(*a,at=(0,0,0),yaw=0,s=1,inc=0,**k):
        cle=f.__name__+repr(a)+repr(sorted(k.items()))
        if cle not in CACHE:
            PILE.append(Buf());ANCS.append([]);MOD[0]+=1
            f(*a,**k);MOD[0]-=1;CACHE[cle]=[PILE.pop(),ANCS.pop(),None]
        c=CACHE[cle];mx=Matrix.Translation(V(at))@Matrix.Rotation(R(yaw),4,'Z')@Matrix.Rotation(R(inc),4,'X')@Matrix.Scale(s,4)
        if MOD[0]:PILE[-1].merge(c[0],mx)
        elif c[0].v:
            c[2]=c[2] or maille(c[0],f.__name__);objet(f.__name__,c[2],mx)
        for x in c[1]:
            y=dict(x)
            if 'p' in y:y['p']=mx@V(y['p']);y['cap']=y['cap']-yaw
            else:y['pts']=[mx@V(p) for p in y['pts']]
            ANCS[-1].append(y)
    g.__name__=f.__name__;return g
def anc(t,p,cap=0,**k):
    """ancrage ; cap en degrés boussole (0 = +Y/nord, 90 = est), identique à la rotation Y dans Unity"""
    ANCS[-1].append(dict(t=t,p=V(p),cap=cap,**k))
def chemin(nom,mode,pts,**k):
    """tracé ; deux points confondus feraient un arrêt involontaire dans le jeu, ils sont retirés"""
    L=[]
    for p in pts:
        if not L or (V(p)-L[-1]).length>.02:L.append(V(p))
    ANCS[-1].append(dict(nom=nom,mode=mode,pts=L,**k))
APPUIS=[]
def appuis(nom,f,nu,nv):
    """noeuds d'un filet f(u,v), avec la direction de surface : prises de main et de pied pour le jeu"""
    for j in range(1,nv):
        for i in range(1,nu):
            p=f(i/nu,j/nv);n=(f(min(1,i/nu+.02),j/nv)-f(i/nu-.02,j/nv)).cross(f(i/nu,min(1,j/nv+.02))-f(i/nu,j/nv-.02)).normalized();APPUIS.append((nom,p,n if n.z>0 else -n))

class Surf:
    """surface interrogeable, pour poser prises, câbles et barreaux exactement sur la paroi"""
    def __init__(s,vs,fs):s.b=BVHTree.FromPolygons([tuple(v) for v in vs],[list(f) for f in fs])
    def ray(s,o,d):
        h=s.b.ray_cast(V(o),V(d))
        if h[0] is None:return None
        n=h[1] if h[1].dot(V(d))<0 else -h[1];return h[0],n
    def face(s,x,z,d=(0,1,0)):
        d=V(d);o=V((x,0,z))-d*60 if abs(d.x)<.5 else V((0,x,z))-d*60
        return s.ray(o,d)
    def sol(s,x,y):
        h=s.ray((x,y,90),(0,0,-1));return h[0].z if h else 0

def mat3(rot):return rot.to_4x4() if isinstance(rot,Matrix) else Euler([R(a) for a in rot]).to_matrix().to_4x4()
# forme : famille de la primitive, rangée dans l'attribut « detail » (bit 0 = petit détail, le reste = famille). Le LOD0 n'en dépend pas ;
# batir.leger() s'en sert pour simplifier chaque famille dans le LOD1. 1 boîte, 2 prise, 3 touffe, 10^6 tube, 2.10^6 loft, 3.10^6 boule, 4.10^6 anneau
def emit(vs,fs,m,smooth=False,at=None,rot=None,sens='vol',uv=None,detail=None,forme=0):
    vs=[V(v) for v in vs]
    if rot is not None:q=mat3(rot);vs=[q@v for v in vs]
    if at is not None:a=V(at);vs=[v+a for v in vs]
    if sens is not None:
        if sens=='vol':
            c=sum(vs,V())/len(vs);t=0
            for f in fs:
                a=vs[f[0]]-c
                for i in range(1,len(f)-1):t+=a.dot((vs[f[i]]-c).cross(vs[f[i+1]]-c))
        else:
            t=0;q=V(sens)
            for f in fs:
                a=vs[f[0]]
                for i in range(1,len(f)-1):t+=q.dot((vs[f[i]]-a).cross(vs[f[i+1]]-a))
        if t<0:fs=[tuple(f[::-1]) for f in fs]
    b=PILE[-1];o=len(b.v);n=len(fs)
    if detail is None:
        L=[max(v[i] for v in vs)-min(v[i] for v in vs) for i in range(3)];detail=1 if max(L)<.32 else 0
    b.v+=vs;b.f+=[tuple(o+i for i in f) for f in fs];b.m+=[m]*n if isinstance(m,str) else list(m);b.s+=[smooth]*n if isinstance(smooth,bool) else list(smooth);b.d+=[detail+2*forme]*n;b.u+=uv or [(0,0)]*len(vs)
    return Surf(vs,fs) if n<0 else (vs,fs)

# ---------------------------------------------------------------- primitives
def _boite():
    vs=[];ix={}
    for sx in(-1,1):
        for sy in(-1,1):
            for sz in(-1,1):
                for k in range(3):ix[sx,sy,sz,k]=len(vs);vs.append((sx,sy,sz,k))
    F=[]
    for k in range(3):
        o=[i for i in range(3) if i!=k]
        for s in(-1,1):
            q=[]
            for a,b in((-1,-1),(1,-1),(1,1),(-1,1)):t=[0]*3;t[k]=s;t[o[0]]=a;t[o[1]]=b;q.append(ix[(*t,k)])
            F.append(q)
        for a in(-1,1):
            for b in(-1,1):
                t=[0]*3;t[o[0]]=a;t[o[1]]=b;q=[]
                for s,kk in((-1,o[0]),(1,o[0]),(1,o[1]),(-1,o[1])):t[k]=s;q.append(ix[(*t,kk)])
                F.append(q)
    for sx in(-1,1):
        for sy in(-1,1):
            for sz in(-1,1):F.append([ix[sx,sy,sz,k] for k in range(3)])
    P=[V([.8*a if i!=k else a for i,a in enumerate((sx,sy,sz))]) for sx,sy,sz,k in vs];G=[]
    for f in F:
        c=sum((P[i] for i in f),V())/len(f);n=(P[f[1]]-P[f[0]]).cross(P[f[2]]-P[f[0]]);G.append(tuple(f if n.dot(c)>0 else f[::-1]))
    return vs,G
_BV,_BF=_boite()
_CV=[(sx,sy,sz) for sx in(-1,1) for sy in(-1,1) for sz in(-1,1)];_CF=[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]
def box(c,d,m,rot=None,b=.03,detail=None):
    """boîte ; chanfrein réservé aux pièces assez grosses pour qu'il se voie"""
    x,y,z=[a/2 for a in d];q=sorted(d)
    if not b or q[1]<.2 or q[2]<.5 or q[0]<.05:return emit([(a*x,e*y,f*z) for a,e,f in _CV],_CF,m,at=c,rot=rot,sens=None,detail=detail)
    b=min(b,q[0]*.35);h=(x,y,z)
    return emit([[s*(h[i]-(0 if i==k else b)) for i,s in enumerate((sx,sy,sz))] for sx,sy,sz,k in _BV],_BF,m,at=c,rot=rot,sens=None,detail=detail,forme=1)
def bloc(x0,x1,y0,y1,z0,z1,m,b=.03):return box(((x0+x1)/2,(y0+y1)/2,(z0+z1)/2),(x1-x0,y1-y0,z1-z0),m,b=b)
def poutre(a,b,w,h,m,bv=.02):
    a,b=V(a),V(b);d=b-a;x=d.normalized();y=(HAUT if abs(x.z)<.98 else V((0,1,0))).cross(x).normalized();z=x.cross(y)
    return box((a+b)/2,(d.length,w,h),m,rot=Matrix((x,y,z)).transposed(),b=bv)
def tube(pts,r,m,n=6,smooth=True,ferme=False):
    pts=[V(p) for p in pts];vs=[];fs=[];k=len(pts)
    for i,p in enumerate(pts):
        t=((pts[(i+1)%k] if ferme or i<k-1 else p)-(pts[i-1] if ferme or i>0 else p)).normalized()
        a=t.cross(HAUT if abs(t.z)<.95 else V((0,1,0))).normalized();c=t.cross(a);rr=r[i] if isinstance(r,(list,tuple)) else r
        vs+=[p+(a*math.cos(TAU*j/n)+c*math.sin(TAU*j/n))*rr for j in range(n)]
    for i in range(k if ferme else k-1):
        q=(i+1)%k
        for j in range(n):fs.append((i*n+j,q*n+j,q*n+(j+1)%n,i*n+(j+1)%n))
    s=[smooth]*len(fs)
    if not ferme:fs+=[tuple(range(n)),tuple((k-1)*n+j for j in range(n-1,-1,-1))];s+=[False]*2
    return emit(vs,fs,m,s,forme=(4 if ferme else 1)*10**6+n*1000+k)
def cyl(p,r,h,m,n=12,r2=None,smooth=True):p=V(p);return tube([p,p+V((0,0,h))],[r,r if r2 is None else r2],m,n,smooth)
def loft(S,m,n=10,smooth=True,at=None,rot=None):
    """sections (z, rx, ry, décalage y)"""
    vs=[];fs=[];k=len(S)
    for z,a,b,y in S:vs+=[(a*math.cos(TAU*j/n),y+b*math.sin(TAU*j/n),z) for j in range(n)]
    for i in range(k-1):
        for j in range(n):fs.append((i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j))
    s=[smooth]*len(fs)+[False]*2;fs+=[tuple(range(n-1,-1,-1)),tuple((k-1)*n+j for j in range(n))];return emit(vs,fs,m,s,at=at,rot=rot,forme=2*10**6+n*1000+k)
def boule(p,r,m,n=9,k=6,sq=(1,1,1),demi=False,rot=None):
    vs=[(0,0,r*sq[2])];top=k if demi else k-1
    for i in range(1,top+1):
        t=math.pi*(i/k)*(.5 if demi else 1);vs+=[(r*sq[0]*math.sin(t)*math.cos(TAU*j/n),r*sq[1]*math.sin(t)*math.sin(TAU*j/n),r*sq[2]*math.cos(t)) for j in range(n)]
    fs=[(0,1+j,1+(j+1)%n) for j in range(n)]
    for i in range(top-1):
        a=1+i*n;fs+=[(a+j,a+n+j,a+n+(j+1)%n,a+(j+1)%n) for j in range(n)]
    a=1+(top-1)*n;s=[True]*len(fs)
    if demi:fs.append(tuple(a+j for j in range(n))[::-1]);s.append(False)
    else:vs.append((0,0,-r*sq[2]));fs+=[(a+(j+1)%n,a+j,len(vs)-1) for j in range(n)];s+=[True]*n
    return emit(vs,fs,m,s,at=p,rot=rot,forme=3*10**6+n*1000+k*10+demi)
def crv(P,n):
    P=[V(p) for p in P];r=[];L=len(P)-1
    for q in range(n+1):
        t=q/n*L;i=min(int(t),L-1);u=t-i;a,b,c,d=[P[max(0,min(L,i+k))] for k in(-1,0,1,2)]
        r.append(.5*(2*b+(c-a)*u+(2*a-5*b+4*c-d)*u*u+(3*b-a-3*c+d)*u**3))
    return r
def chainette(a,b,f,n=10):
    """câble ou pont qui pend de f mètres au milieu"""
    a,b=V(a),V(b);return [a.lerp(b,i/n)-V((0,0,4*f*(i/n)*(1-i/n))) for i in range(n+1)]
def cercle(x,y,r,n=20,a0=0):return [(x+r*math.cos(a0+TAU*i/n),y+r*math.sin(a0+TAU*i/n)) for i in range(n)]
def rect(x0,x1,y0,y1):return [(x0,y0),(x1,y0),(x1,y1),(x0,y1)]
def arrondi(P,r,n=5):
    P=[V((*p[:2],0)) for p in P];out=[];k=len(P)
    for i,p in enumerate(P):
        a=(P[i-1]-p).normalized();b=(P[(i+1)%k]-p).normalized();h=a.angle(b)/2;t=r/math.tan(h);c=p+(a+b).normalized()*(r/math.sin(h));u=p+a*t-c;v=p+b*t-c;g=math.atan2(u.cross(v).z,u.dot(v))
        for j in range(n+1):q=g*j/n;out.append((c.x+u.x*math.cos(q)-u.y*math.sin(q),c.y+u.x*math.sin(q)+u.y*math.cos(q)))
    return out
def decale(P,d):
    """vers l'extérieur si d>0 (polygone en sens direct)"""
    P=[V((*p[:2],0)) for p in P];k=len(P);o=[]
    for i,p in enumerate(P):
        a=(p-P[i-1]).normalized();b=(P[(i+1)%k]-p).normalized();na=V((a.y,-a.x,0));n=na+V((b.y,-b.x,0));n=n.normalized() if n.length>1e-6 else na;q=p+n*(d/max(.5,n.dot(na)));o.append((q.x,q.y))
    return o
def prisme(P,z0,z1,m,dessus=None,b=0):
    """polygone extrudé ; b = chanfrein du dessus"""
    n=len(P);vs=[(x,y,z0) for x,y in P]+[(x,y,z1-b) for x,y in P];k=2
    if b:vs+=[(x,y,z1) for x,y in decale(P,-b)];k=3
    fs=[tuple(range(n-1,-1,-1))]
    for r in range(k-1):fs+=[(r*n+i,r*n+(i+1)%n,(r+1)*n+(i+1)%n,(r+1)*n+i) for i in range(n)]
    fs.append(tuple((k-1)*n+i for i in range(n)));return emit(vs,fs,[m]*(len(fs)-1)+[dessus or m])
def extr(P,ep,m,at=(0,0,0),rot=None,face=None):
    """silhouette dessinée en (x,z), d'épaisseur ep suivant y, face vers -Y"""
    n=len(P);vs=[(x,-ep/2,z) for x,z in P]+[(x,ep/2,z) for x,z in P];fs=[tuple(range(n)),tuple(range(2*n-1,n-1,-1))]+[(i,n+i,n+(i+1)%n,(i+1)%n) for i in range(n)]
    return emit(vs,fs,[face or m]+[m]*(n+1),at=at,rot=rot)
_T={}
FT=[None]
def _police():
    """Inter, livrée avec Unity sous Windows et avec Blender partout"""
    import os
    L=['C:/Program Files/Unity/Hub/Editor/6000.2.13f1/Editor/Data/Resources/Fonts/Inter-SemiBold.ttf',os.path.join(bpy.utils.resource_path('LOCAL'),'datafiles/fonts/Inter.woff2'),os.path.join(bpy.utils.resource_path('SYSTEM'),'datafiles/fonts/Inter.woff2')]
    return next(f for f in L if os.path.isfile(f))
_L={}
def _encrer(me,gras=.018):
    """remplissage par enroulement non nul, la règle des polices : la barre du A est un contour à part, qui chevauche ses jambes"""
    from mathutils.geometry import delaunay_2d_cdt
    suite={}
    for e in me.edges:
        for i,j in (e.vertices,e.vertices[::-1]):suite.setdefault(i,[]).append(j)
    vus=set();C=[]
    for i in range(len(me.vertices)):
        if i in vus or i not in suite:continue
        L=[i];vus.add(i);j=i+1 if i+1 in suite[i] else suite[i][0]
        while j not in vus:L.append(j);vus.add(j);j=next((k for k in suite[j] if k not in vus),i)
        if len(L)>2:C.append([me.vertices[k].co.xy for k in L])
    aire=lambda c:sum(u.x*v.y-v.x*u.y for u,v in zip(c,c[1:]+c[:1]));s=1 if aire(max(C,key=lambda c:abs(aire(c)),default=[]) or [V((0,0)),V((1,0)),V((0,1))])>0 else -1
    def graisser(c):     # chaque contour s'écarte de l'encre : les jambes grossissent, les trous se resserrent
        R_=[]
        for a,p,q in zip(c[-1:]+c[:-1],c,c[1:]+c[:1]):
            u,v=(p-a).normalized(),(q-p).normalized();n=V((u.y+v.y,-u.x-v.x));n=n.normalized() if n.length>1e-6 else V((u.y,-u.x));R_.append(p+n*s*gras/max(.5,n.dot(V((u.y,-u.x)))))
        return R_
    C=[graisser(c) for c in C]
    b=bmesh.new();P=[p for c in C for p in c];d=0;E=[]
    for c in C:E+=[(d+k,d+(k+1)%len(c)) for k in range(len(c))];d+=len(c)
    if not P:return b
    vs,_,fs,*_r=delaunay_2d_cdt(P,E,[],0,1e-5);V_=[b.verts.new((*v,0)) for v in vs]
    def tours(q):
        n=0
        for c in C:
            for u,v in zip(c,c[1:]+c[:1]):
                if (u.y>q.y)!=(v.y>q.y) and q.x<(v.x-u.x)*(q.y-u.y)/(v.y-u.y)+u.x:n+=1 if v.y>u.y else -1
        return n
    for f in fs:
        if tours(sum((vs[k] for k in f),vs[0]*0)/len(f)):b.faces.new([V_[k] for k in f])
    seuls=[v for v in b.verts if not v.link_faces];bmesh.ops.delete(b,geom=seuls,context='VERTS');return b
def _lettres(t,cote='CENTER'):
    """sommets, faces et largeur d'un mot dessiné d'un bloc"""
    if (t,cote) not in _L:
        FT[0]=FT[0] or bpy.data.fonts.load(_police())
        c=bpy.data.curves.new(t,'FONT');c.body=t;c.font=FT[0];c.size=1;c.align_x=cote;c.align_y='CENTER';c.space_character=1.05;c.resolution_u=2;c.fill_mode='NONE'
        o=bpy.data.objects.new('t',c);sc=bpy.context.scene;sc.collection.objects.link(o);bpy.context.view_layer.update();me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        b=_encrer(me);bmesh.ops.remove_doubles(b,verts=b.verts,dist=.001);bmesh.ops.dissolve_limit(b,angle_limit=.12,verts=b.verts,edges=b.edges);b.to_mesh(me);b.free()
        _L[t,cote]=([v.co.copy() for v in me.vertices],[tuple(f.vertices) for f in me.polygons],o.dimensions.x);bpy.data.objects.remove(o);bpy.data.meshes.remove(me);bpy.data.curves.remove(c)
    return _L[t,cote]
def texte(t,p,s,m='ivoire',rot=(90,0,0)):
    """lettrage plat, posé 1 cm devant son support"""
    if t not in _T:
        # une lettre à la fois : deux lettres grasses qui se touchent faussent le remplissage, la barre du A disparaissait
        pas=lambda x:_lettres('.'+x+'.')[2]-_lettres('..')[2]
        vs,fs,l=[],[],pas(t)
        for i,q in enumerate(t):
            if q==' ':continue
            a,b,_=_lettres(q,'LEFT');x=pas(t[:i+1])-pas(q)-l/2;fs+=[tuple(len(vs)+k for k in f) for f in b];vs+=[v+V((x,0,0)) for v in a]
        _T[t]=(vs,fs)
    vs,fs=_T[t];q=mat3(rot);return emit([v*s for v in vs],fs,m,at=p,rot=rot,sens=q@HAUT)

# ---------------------------------------------------------------- roches et murs d'escalade
OCRE=('ocre','ocre2','ocre3','ocre4');CALC=('calcaire','calcaire2','calcaire3','calcaire4');GRIS=('roche','calcaire2','calcaire4','acier')
NATUREL=(OCRE,CALC,GRIS)
_lum=lambda m:sum(int(COUL[m][i:i+2],16)*k for i,k in((0,.3),(2,.59),(4,.11)))
def dans(P,x,y):
    ok=False;j=len(P)-1
    for i in range(len(P)):
        a,b=P[i],P[j]
        if (a[1]>y)!=(b[1]>y) and x<(b[0]-a[0])*(y-a[1])/(b[1]-a[1])+a[0]:ok=not ok
        j=i
    return ok
def _dseg(p,a,b):
    d=b-a;t=max(0,min(1,(p-a).dot(d)/max(1e-9,d.length_squared)));return (p-a-d*t).length
def _plateau(top,h,bosse,bruit,r):
    """dessus de falaise : maillage régulier, à plat, au lieu d'un éventail autour du centre"""
    from mathutils.geometry import delaunay_2d_cdt
    B=[V((p.x,p.y)) for p in top];n=len(B);S=abs(sum(B[i].x*B[(i+1)%n].y-B[(i+1)%n].x*B[i].y for i in range(n)))/2;g=max(.85,math.sqrt(S/70));I=[]
    x0,x1,y0,y1=min(p.x for p in B),max(p.x for p in B),min(p.y for p in B),max(p.y for p in B);j=0;y=y0
    while y<y1:
        x=x0+(g/2 if j%2 else 0)
        while x<x1:
            p=V((x+r.uniform(-.2,.2)*g,y+r.uniform(-.2,.2)*g))
            if dans(B,p.x,p.y):
                d=min(_dseg(p,B[i],B[(i+1)%n]) for i in range(n))
                if d>.42*g:
                    w=[1/max(.05,(p-b).length)**2 for b in B];zi=sum(k*q.z for k,q in zip(w,top))/sum(w);t=min(1,d/1.1);t=t*t*(3-2*t);I.append(V((p.x,p.y,zi*(1-t)+(h(p.x,p.y)+bosse)*t+r.uniform(-.25,.25)*bruit*.5)))
            x+=g
        y+=g*.87;j+=1
    q=delaunay_2d_cdt(B+[V((p.x,p.y)) for p in I],[(i,(i+1)%n) for i in range(n)],[tuple(range(n))],1,1e-5);A=list(top)+I;V_=[];
    for v,o in zip(q[0],q[3]):V_.append(A[o[0]] if o else V((v.x,v.y,sum(p.z for p in top)/n)))
    return V_,[tuple(f) if (q[0][f[1]]-q[0][f[0]]).cross(q[0][f[2]]-q[0][f[0]])>0 else tuple(f[::-1]) for f in q[2]]
def massif(P,H,rangs=4,retrait=.35,bruit=.18,mats=CALC,dessus='herbe',seed=0,z0=-.05,pas=1.6,bosse=.25,strates=True,ressaut=.5,sommet=None,enneige=None):
    """roche à facettes sur un contour en sens direct. H : hauteur, ou fonction (x,y)->hauteur. sommet : (x,y,z) pour un pic."""
    r=random.Random(seed);rc=random.Random(seed+991);Q=[];k=len(P);nat=tuple(mats) in NATUREL or tuple(mats)[0][:4]=='ocre'
    for i in range(k):
        a,b=V(P[i]),V(P[(i+1)%k]);n=max(1,round((b-a).length/pas));Q+=[a.lerp(b,j/n) for j in range(n)]
    n=len(Q);c=sum(Q,V((0,0)))/n;c=V(sommet[:2]) if sommet else c;h=H if callable(H) else lambda x,y:H
    G=[];e=0;T=[i/rangs for i in range(rangs+1)]
    for j,t in enumerate(T):
        if j:e+=retrait/rangs*(ressaut if j%2 else 2-ressaut)
        L=[]
        for i,q in enumerate(Q):
            d=(c-q);l=d.length;w=q+d*(e if e<.97 else .97)+V((r.uniform(-1,1),r.uniform(-1,1)))*bruit*(.5 if j==0 else 1);g=h(q.x,q.y)
            L.append(V((w.x,w.y,z0+(g-z0)*t+(r.uniform(-1,1)*bruit*.8 if 0<j<rangs else r.uniform(-.4,.4)*bruit if j else 0))))
        G.append(L)
    vs=[p for L in G for p in L];fs=[];ms=[];cl=max(mats,key=_lum)
    for j in range(rangs):
        for i in range(n):
            a,b,cc,d=j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i;u=TAU*i/n;q=math.sin(u*2+j*1.9+seed)+math.sin(u*5+seed*3+j*.7)
            if nat:m=mats[3] if j==0 and q>-.2 else mats[1] if (j%2 and q>-.9) or q>1.1 else mats[0]
            else:m=rc.choice((mats[0],mats[0],mats[1],mats[2])) if rc.random()<.86 else mats[3]
            for f in(((a,b,cc),(a,cc,d)) if r.random()<.5 else ((a,b,d),(b,cc,d))):
                nn=(vs[f[1]]-vs[f[0]]).cross(vs[f[2]]-vs[f[0]]).normalized();fs.append(f)
                ms.append(('neige' if nn.z<.75 else 'nuage') if enneige and (j+.5+.45*math.sin(u*3+seed)+.25*math.sin(u*7))/rangs>enneige else cl if nat and nn.z>.62 else m)
    top=G[-1];zt=sum(p.z for p in top)/n;ct=V(sommet) if sommet else V((sum(p.x for p in top)/n,sum(p.y for p in top)/n,zt+bosse))
    D=[dessus] if isinstance(dessus,str) else list(dessus);o=rangs*n
    def teinte(p):
        q=math.sin(p.x*.85+seed)+math.sin(p.y*1.05+p.x*.35+seed*2);return D[0] if q>-.35 or len(D)<2 else D[1]
    if sommet:
        for w in((.34,.70) if n>9 else (.5,)):
            s=len(vs)
            for p in top:q=p.lerp(ct,w);vs.append(V((q.x+r.uniform(-1,1)*bruit*.7,q.y+r.uniform(-1,1)*bruit*.7,q.z+r.uniform(-.25,.35)*bruit)))
            for i in range(n):
                a,b,c_,d=o+i,o+(i+1)%n,s+(i+1)%n,s+i
                for f in(((a,b,c_),(a,c_,d)) if (i+s)%2 else ((a,b,d),(b,c_,d))):fs.append(f);ms.append(teinte((vs[f[0]]+vs[f[1]]+vs[f[2]])/3))
            o=s
        s=len(vs);vs.append(ct)
        for i in range(n):f=(o+i,o+(i+1)%n,s);fs.append(f);ms.append(teinte(ct))
    else:
        W,F=_plateau(top,h,bosse,bruit,r);s=len(vs);vs+=W
        for f in F:fs.append(tuple(s+i for i in f));ms.append(teinte((W[f[0]]+W[f[1]]+W[f[2]])/3))
    S=Surf(*emit(vs,fs,ms,sens=None,detail=0))
    if not sommet and D[0] in('herbe','herbe2','mousse','neige','nuage','feuille','gazon'):
        # le tapis d'herbe ou de neige déborde sur l'arête : finition nette entre dessus et paroi
        m2='gazon2' if D[0]!='neige' and D[0]!='nuage' else 'neige';A=[];B=[];E=[]
        for i,p in enumerate(top):
            t=top[(i+1)%n]-top[i-1];o_=V((t.y,-t.x,0)).normalized();A.append(p-o_*.10+V((0,0,.035)));B.append(p+o_*.10+V((0,0,-.02)));E.append(p+o_*.13-V((0,0,.14+.20*rc.random()+(.12 if i%2 else 0))))
        M_=[]
        for i,p in enumerate(top):
            q=(i+1)%n;m_=(E[i]+E[q])/2+V((0,0,rc.uniform(-.10,.16)));M_.append(m_)
        w=A+B+E+M_;F=[]
        for i in range(n):q=(i+1)%n;F+=[(i,n+i,n+q,q),(n+i,2*n+i,3*n+i),(n+i,3*n+i,n+q),(n+q,3*n+i,2*n+q)]
        emit(w,F,[D[0],m2,m2,m2]*n,sens=None,detail=0)
    return S
def rocher(p,rx,ry,rz,mats=GRIS,seed=0,n=8,dessus=None):
    r=random.Random(seed);vs=[];N=[(.92,-.05),(1,.3),(.8,.72),(.42,.98)]
    for q,(k,z) in enumerate(N):
        for j in range(n):a=TAU*(j+.5*(q%2))/n;u=k*(1+r.uniform(-.13,.13));vs.append((rx*u*math.cos(a),ry*u*math.sin(a),rz*z*(1+(r.uniform(-.1,.1) if q else 0))))
    vs.append((0,0,rz*1.04));fs=[]
    for i in range(3):
        for j in range(n):a,b,c,d=i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j;fs+=[(a,b,d),(b,c,d)]
    k=len(fs);fs+=[(3*n+j,3*n+(j+1)%n,4*n) for j in range(n)];o=sorted(mats,key=_lum);ms=[]
    for f in fs:
        a,b,c=[V(vs[i]) for i in f];z=(b-a).cross(c-a).normalized().z+r.uniform(-.12,.12);ms.append(o[3] if z>.72 else o[2] if z>.38 else o[1] if z>.02 else o[0])
    if dessus:ms=[dessus if i>=2*2*n and (i>=k or r.random()<.45) else m for i,m in enumerate(ms)]
    return Surf(*emit(vs,fs,ms,sens=None,at=p))
def nappe(f,nu,nv,mats=('panneau',),ep=.18,seed=0,relief=0,poids=.72,dos='sombre'):
    """mur à facettes : f(u,v) -> point, u de gauche à droite, v de bas en haut, vu de face"""
    r=random.Random(seed);G=[[V(f(i/nu,j/nv)) for i in range(nu+1)] for j in range(nv+1)];N=[[None]*(nu+1) for _ in G]
    for j in range(nv+1):
        for i in range(nu+1):
            a=G[j][min(i+1,nu)]-G[j][max(i-1,0)];b=G[min(j+1,nv)][i]-G[max(j-1,0)][i];N[j][i]=a.cross(b).normalized()
    if relief:
        for j in range(nv+1):
            for i in range(nu+1):
                if 0<i<nu and 0<j<nv:G[j][i]=G[j][i]+N[j][i]*r.uniform(-.25,1)*relief
    w=nu+1;vs=[p for L in G for p in L];fs=[];ms=[]
    for j in range(nv):
        for i in range(nu):
            a,b,c,d=j*w+i,j*w+i+1,(j+1)*w+i+1,(j+1)*w+i
            for t in(((a,b,c),(a,c,d)) if (i+j)%2==0 else ((a,b,d),(b,c,d))):fs.append(t);ms.append(mats[0] if r.random()<poids else r.choice(mats))
    k=len(vs);S=Surf(vs,fs);vs=vs+[p-n*ep for L,Z in zip(G,N) for p,n in zip(L,Z)];B=[i for i in range(w)]+[j*w+nu for j in range(1,nv+1)]+[nv*w+i for i in range(nu-1,-1,-1)]+[j*w for j in range(nv-1,0,-1)];q=len(B)
    fs+=[(B[(i+1)%q],B[i],k+B[i],k+B[(i+1)%q]) for i in range(q)];ms+=['bois']*q
    for j in range(nv):
        for i in range(nu):fs.append((k+j*w+i,k+(j+1)*w+i,k+(j+1)*w+i+1,k+j*w+i+1));ms.append(dos)
    emit(vs,fs,ms,sens=None,detail=0);return S
def pan(a,b,c,d,nu=4,nv=4,**k):
    a,b,c,d=map(V,(a,b,c,d));return nappe(lambda u,v:a.lerp(b,u).lerp(d.lerp(c,u),v),nu,nv,**k)
def base_n(n):
    n=V(n).normalized();x=(HAUT.cross(n) if abs(n.z)<.95 else V((1,0,0))).normalized();return Matrix((x,n.cross(x),n)).transposed()
def prise(p,n,m,s=.11,r=None,forme=None):
    """prise à facettes, collée à la paroi"""
    r=r or random;q=base_n(n);f=forme or r.choice('abc');w,h,e={'a':(1.25,.75,.7),'b':(.9,.9,.85),'c':(1.6,.6,.6)}[f];k=5;t=r.random()*6;vs=[];sk=r.uniform(-.25,.35)
    for g,z in((1,-.05),(.55,e)):vs+=[(s*w*g*math.cos(t+TAU*j/k),s*h*(g*math.sin(t+TAU*j/k)+(sk if z>0 else 0)),s*z) for j in range(k)]
    return emit(vs,[(j,(j+1)%k,k+(j+1)%k,k+j) for j in range(k)]+[tuple(range(k,2*k))],m,at=p,rot=q,sens=None,detail=0,forme=2)
def volume(p,n,s,m,seed=0,k=4):
    """gros volume pyramidal d'escalade"""
    r=random.Random(seed);q=base_n(n);vs=[(s*math.cos(TAU*j/k+.5)*r.uniform(.8,1.15),s*math.sin(TAU*j/k+.5)*r.uniform(.8,1.15),-.04) for j in range(k)]+[(s*r.uniform(-.2,.2),s*r.uniform(-.2,.25),s*.55)]
    return emit(vs,[(j,(j+1)%k,k) for j in range(k)],m,at=p,rot=q,sens=None,detail=0)
VOIES=('corail','bleu','jaune','vert','violet','framboise','turquoise','orange')
def voie(S,x0,z0,x1,z1,m,seed=0,pas=.42,s=.145,d=(0,1,0),nom=None,mode='grimpe',large=.24,corde=None):
    """ligne de prises d'une couleur, avec le tracé du grimpeur. corde : hauteur du relais"""
    r=random.Random(seed*7+3);n=max(2,round(math.hypot(z1-z0,x1-x0)/pas));T=[]
    for i in range(n+1):
        t=i/n;h=S.face(x0+(x1-x0)*t+(large if i%2 else -large)*r.uniform(.5,1.2)*(z1!=z0),z0+(z1-z0)*t+r.uniform(-.06,.06),d)
        if h:prise(h[0],h[1],m,s*r.uniform(.85,1.35),r)
    for i in range(max(3,round(n*.7))+1):
        t=i/max(3,round(n*.7));h=S.face(x0+(x1-x0)*t,z0+(z1-z0)*t+.55,d)
        if h:q=h[0]+h[1]*.24;T.append(V((q.x,q.y,q.z-.55)))
    if nom and len(T)>1:chemin(nom,mode,T,cap=round(math.degrees(math.atan2(d[0],d[1]))))
    if corde and T:
        h=S.face(x1,z1+.1,d)
        if h:a=h[0]+h[1]*.16;b=V((T[0].x+.05,T[0].y+V(d).y*-.75,.9));boule(a,.07,'argent',6,4);tube([a,a.lerp(b,.5)-V(d)*.05,b],.022,corde,4)
    return T
def semis(S,x0,x1,z0,z1,n,seed=0,coul=VOIES,d=(0,1,0),s=.13):
    r=random.Random(seed)
    for i in range(n):
        h=S.face(r.uniform(x0,x1),r.uniform(z0,z1),d)
        if h:prise(h[0],h[1],r.choice(coul),s*r.uniform(.8,1.4),r)

# ---------------------------------------------------------------- eau
# Les nappes à dégradé portent UV.x = -1 et la profondeur de teinte en UV.y.
# Les chutes conservent leur convention. La berge et l'écume ont leurs propres matériaux.
def _remplir(P):
    from mathutils.geometry import tessellate_polygon
    F=[]
    for t in tessellate_polygon([[V((*p,0)) for p in P]]):
        a,b,c=[V(P[i]) for i in t];F.append(tuple(t) if (b-a).cross(c-a)>0 else tuple(t[::-1]))
    return F
def aplat(P,z,m,uv=None):emit([(x,y,z) for x,y in P],_remplir(P),m,sens=None,uv=uv,detail=0)
def _anneau(A,za,B,zb,m,saut=()):
    n=len(A);z=lambda q,i:q[i] if isinstance(q,list) else q
    emit([(x,y,z(za,i)) for i,(x,y) in enumerate(A)]+[(x,y,z(zb,i)) for i,(x,y) in enumerate(B)],[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n) if i not in saut],m,sens=(0,0,1),detail=0)
def bande(L,w,bouts=True):
    """contour d'un ruban autour d'une ligne : renvoie d -> polygone direct élargi de d ; saut = arêtes de bout ouvertes"""
    L=[V((*p[:2],0)) for p in L];n=len(L);W=[w[min(i,len(w)-1)] if isinstance(w,(list,tuple)) else w for i in range(n)];T=[(L[min(i+1,n-1)]-L[max(i-1,0)]).normalized() for i in range(n)]
    def O(d):
        dr=[(p.x+t.y*(q/2+d),p.y-t.x*(q/2+d)) for p,t,q in zip(L,T,W)];ga=[(p.x-t.y*(q/2+d),p.y+t.x*(q/2+d)) for p,t,q in zip(L,T,W)][::-1]
        if not bouts:return dr+ga
        c=lambda p,t,q,s:[(p.x+(t.y*math.cos(a)+t.x*math.sin(a))*s*(q/2+d),p.y+(-t.x*math.cos(a)+t.y*math.sin(a))*s*(q/2+d)) for a in [math.pi*k/7 for k in range(1,7)]]
        return dr+c(L[-1],T[-1],W[-1],1)+ga+c(L[0],T[0],W[0],-1)
    O.saut=() if bouts else (n-1,2*n-1);O.axe=(L,T,W);return O
def bras(P,L,w):
    """ajoute à un lac P un bras de rivière qui part de L[0] (dans le lac) : un seul contour, donc une seule berge"""
    C=crv(L,14);Q=bande(C,w)(0);n=len(Q);I=[dans(P,*q) for q in Q];i0=next(i for i in range(n) if I[i-1] and not I[i]);R_=[Q[(i0+k)%n] for k in range(n) if not I[(i0+k)%n]]
    def pr(q):
        d=[_dseg(V(q),V(P[i]),V(P[(i+1)%len(P)])) for i in range(len(P))];return d.index(min(d))
    a,b=pr(R_[0]),pr(R_[-1]);out=[];i=(b+1)%len(P);g=0
    while g<len(P):
        out.append(P[i]);g+=1
        if i==a:break
        i=(i+1)%len(P)
    return out+R_
def onde(p,t,l,w,z,m):
    """fuseau clair posé sur l'eau, dans le sens t"""
    p=V((*p[:2],0));t=V((*t[:2],0)).normalized();s=V((-t.y,t.x,0));emit([p-t*l/2+V((0,0,z)),p-t*l*.12-s*w/2+V((0,0,z)),p+t*l*.2-s*w*.42+V((0,0,z)),p+t*l/2+V((0,0,z)),p+t*l*.12+s*w/2+V((0,0,z)),p-t*l*.2+s*w*.42+V((0,0,z))],[(0,1,2,3,4,5)],m,sens=(0,0,1),detail=0)
def nappe_eau(contour, z, largeur_degrade):
    """Un seul plan, avec une profondeur de teinte portée par les UV d’eau."""
    if not largeur_degrade:
        aplat(contour, z, 'eau')
        return
    points = [V(p) for p in contour]
    bords = list(zip(points, points[1:] + points[:1]))
    faces, milieu = [], {}

    def bord_interieur(a, b):
        cle = tuple(sorted((a, b)))
        if cle not in milieu:
            milieu[cle] = len(points)
            points.append((points[a] + points[b]) * .5)
        return milieu[cle]

    # Un point au milieu des diagonales évite une rupture du dégradé
    # entre deux triangles voisins. Le découpage conserve toute la rive.
    for a,b,c in _remplir(contour):
        i,j,k = bord_interieur(a,b), bord_interieur(b,c), bord_interieur(c,a)
        centre = len(points)
        points.append((points[a] + points[b] + points[c])/3)
        l = (a,i,b,j,c,k)
        faces.extend((u,v,centre) for u,v in zip(l, l[1:]+l[:1]))

    def profondeur(p):
        d = float('inf')
        for a,b in bords:
            ab = b-a
            t = max(0., min(1., (p-a).dot(ab) / max(1e-12, ab.length_squared)))
            d = min(d, (p-a-ab*t).length)
        return min(1.,d/largeur_degrade)

    # Une première coordonnée négative identifie cette convention. Les
    # UV des cascades et des modèles déjà exportés gardent leur apparence.
    emit([(*p,z) for p in points], faces, 'eau', sens=None,
         uv=[(-1.,profondeur(p)) for p in points], detail=0)

def plan_eau(O,z=.06,berge=('gazon2','sable'),haut=.13,fond=None,seed=0,galets=0,pierres=GRIS,ecume=.4,large=.52,rides=None):
    """étendue d'eau dans un lit creusé. O : d -> contour décalé de d (positif vers l'extérieur)"""
    r=random.Random(seed);n=len(O(0));saut=getattr(O,'saut',());no=[.75+.35*math.sin(i*1.3+seed)+.2*math.sin(i*2.9) for i in range(n)]
    if berge:
        a=O(large);b=O(large*.45);c=O(-.03);k=[b[i][0]+(a[i][0]-b[i][0])*max(.45,no[i]) for i in range(n)],[b[i][1]+(a[i][1]-b[i][1])*max(.45,no[i]) for i in range(n)];zc=[z-.06+haut*(.8+.3*no[i]) for i in range(n)]
        _anneau(list(zip(*k)),-.03,b,zc,berge[0],saut);_anneau(b,zc,c,z-.05,berge[1],saut)
    e=O(.0);nappe_eau(e,z,fond)
    g=O(-.17);i_=O(-.30);h=[(p[0]+(q[0]-p[0])*max(0,min(1,no[i])),p[1]+(q[1]-p[1])*max(0,min(1,no[i]))) for i,(p,q) in enumerate(zip(g,i_))];_anneau(e,z+.014,h,z+.014,'onde1',saut)
    f0,f1=O(-.02),O(-.10);i=0
    while i<n-1:
        l=r.randint(1,3)
        if r.random()<ecume:
            for k in range(i,min(i+l,n-1)):
                if k not in saut:emit([(*f0[k],z+.028),(*f0[k+1],z+.028),(*f1[k+1],z+.028),(*f1[k],z+.028)],[(0,1,2,3)],'ecume',sens=(0,0,1),detail=0)
        i+=l+1
    if galets:
        b=O(large*.42)
        for k in range(galets):i=r.randrange(n);q=r.uniform(.14,.34);x,y=b[i];rocher((x+r.uniform(-.12,.12),y+r.uniform(-.12,.12),0),q*1.15,q,q*.85+.08,pierres if r.random()<.65 else GRIS,seed*7+k,6)
    if rides:
        P=O(-.45);x0,x1,y0,y1=min(p[0] for p in P),max(p[0] for p in P),min(p[1] for p in P),max(p[1] for p in P);k=0
        for _ in range(rides*12):
            x,y=r.uniform(x0,x1),r.uniform(y0,y1)
            if dans(P,x,y):l=r.uniform(.45,1.0);onde((x,y),(1,.12),l,.075,z+.03,'onde1' if k%3 else 'ecume');k+=1
            if k>=rides:break
def riviere(L,larg,bouts=True,berge=('gazon2','sable'),seed=0,galets=None,pierres=GRIS,z=.06,courant=1.0,haut=.13):
    """ruisseau au fil d'une ligne, bouts arrondis (source et mare) ou ouverts pour l'abouter"""
    O=bande(L,larg,bouts);A,T,W=O.axe;lo=sum((b-a).length for a,b in zip(A,A[1:]));w=sum(W)/len(W);r=random.Random(seed+5)
    plan_eau(O,z,berge,haut,fond=w*.34 if w>1.3 else None,seed=seed,galets=round(lo*.8) if galets is None else galets,pierres=pierres,ecume=.3)
    for k in range(int(lo*1.15*courant)):
        i=r.randrange(1,len(A)-1);d=r.uniform(-.30,.30)*W[i];p=A[i].lerp(A[i+1],r.random())+V((T[i].y,-T[i].x,0))*d;onde(p,T[i],r.uniform(.4,.95),r.uniform(.05,.10),z+.03,'ecume' if k%3==0 else 'onde1')
def bassin(P,z,rides=2):
    """eau d'une cuve ou d'une vasque : pas de berge, le contenant est déjà modelé"""
    e=lambda d:decale(P,d);w=min(max(p[i] for p in P)-min(p[i] for p in P) for i in(0,1));plan_eau(e,z,None,seed=len(P),ecume=.25,rides=rides if w>1.4 else 0,fond=.62 if w>2.6 else None)
def lac(P,z=.06,bras_=None,w=1.6,**k):
    """lac, avec un éventuel bras de sortie"""
    P=bras(P,bras_,w) if bras_ else P;plan_eau(lambda d:decale(P,d),z,**k);return P
def ruban(L,larg,seed=0):
    """nappe d'eau qui glisse sur une pente, entre deux lèvres de roche"""
    L=[V(p) for p in L];r=random.Random(seed);n=len(L);A=(-1,-.6,-.2,.2,.6,1);vs=[];U=[];fs=[];ms=[]
    for i,p in enumerate(L):
        t=L[min(i+1,n-1)]-L[max(i-1,0)];s=V((t.y,-t.x,0)).normalized();vs+=[p+s*(a*larg/2)+V((0,0,.03 if j%2 else 0)) for j,a in enumerate(A)];U+=[((a+1)/2,1) for a in A]
    for i in range(n-1):
        for j in range(5):a=i*6+j;fs.append((a,a+1,a+7,a+6));ms.append('ecume' if (j in(0,4) and (i+j)%3==0) or (j==2 and i%4==1) else 'onde1' if (i//2+j)%3==0 else 'eau2')
    emit(vs,fs,ms,smooth=False,sens=(0,-.4,1),uv=U,detail=0)
def _voile(prof,w,f,seed,z0,ecume=True):
    """chute d'eau : veines verticales en relief, bords irréguliers, joues jusqu'à la roche et pied d'écume"""
    r=random.Random(seed);P=[prof[0]]
    for a,b in zip(prof,prof[1:]):
        k=max(1,round(math.hypot(b[0]-a[0],b[1]-a[1])/.42));P+=[(a[0]+(b[0]-a[0])*i/k,a[1]+(b[1]-a[1])*i/k) for i in range(1,k+1)]
    n=max(4,round(w/.27));K=len(P);vs=[];U=[];fs=[];ms=[];R_=[r.uniform(.05,.15) for _ in range(n)];bo=[(r.uniform(-.05,.05),r.uniform(-.05,.05)) for _ in P]
    for k,(y,z) in enumerate(P):
        la=w*(1+.16*(k/K)**1.5)
        for i in range(2*n+1):
            a=i/(2*n);dx=(a-.5)*la+(bo[k][0] if i==0 else bo[k][1] if i==2*n else 0);vs.append(f(dx,y-(R_[i//2] if i%2 else 0)*min(1,k/2),z));U.append((a,1))
    m=2*n+1;col=[[] for _ in range(n)]
    for i in range(n):
        k=0;q=r.random()
        while k<K-1:
            l=r.randint(2,6);q=r.random();c='ecume' if q<.24 else 'onde1' if q<.55 else 'eau2'
            for kk in range(k,min(k+l,K-1)):col[i].append(c)
            k+=l
        # chaque veine commence et finit en pointe
        for kk in range(K-1):
            a=kk*m+2*i;c=col[i][kk];h=col[i][kk-1] if kk else c;b=col[i][kk+1] if kk<K-2 else c;g=c if h==c else 'eau2';e=c if b==c else 'eau2'
            fs+=[(a,a+m,a+m+1),(a,a+m+1,a+1),(a+1,a+m+1,a+m+2),(a+1,a+m+2,a+2)];ms+=[c if e==c else e,g,c if e==c else e,g] if c!='eau2' else [c]*4
    q0=f(0,0,0);av=f(0,-1,0)-q0;emit(vs,fs,ms,smooth=False,sens=av+V((0,0,.6)),uv=U,detail=0)
    for s in(-1,1):
        L=[(f(s*w*(1+.16*(k/K)**1.5)/2+(bo[k][0] if s<0 else bo[k][1]),y,z),f(s*w*.40,y+.55,z)) for k,(y,z) in enumerate(P) if y<=prof[1][0]-.02];emit([p for q in L for p in q],[(2*k,2*k+1,2*k+3,2*k+2) for k in range(len(L)-1)],'onde2',sens=f(s,0,0)-q0,detail=0)
    y0=P[-1][0]
    if ecume:
        E=lambda a,b,c:[tuple(f(a*math.cos(TAU*i/16)*(1+.08*math.sin(i*2.3)),y0-c+b*math.sin(TAU*i/16)*(1+.10*math.sin(i*1.7)),0))[:2] for i in range(16)]
        A,B,C,D=E(w*.92,.86,.22),E(w*.80,.68,.2),E(w*.70,.52,.18),E(w*.02,.02,.15);_anneau(A,z0+.034,B,z0+.034,'onde1');aplat(C,z0+.04,'ecume')
        N=max(6,round(w*4.2))
        for i in range(N):
            t=(i+.5)/N;x=(t-.5)*w*1.18;boule(f(x+r.uniform(-.06,.06),y0-.10-.22*math.sin(math.pi*t)+r.uniform(-.08,.08),z0+.03),r.uniform(.15,.27),'ecume' if i%3 else 'onde1',7,4,(1.15,1,.85),True)
    return y0
def chute(S,x,z0,z1,w,n=9,ecart=.30):
    """cascade moulée sur la paroi : elle suit le relief et ne recule jamais en descendant"""
    L=[];y=None
    for k in range(n+1):
        z=z1+(z0-z1)*k/n;h=[S.face(x+d*w,min(z,z1-.25)) for d in(-.55,-.25,0,.25,.55)];h=[q[0].y for q in h if q]
        if h:y=min(h) if y is None else min(y,min(h))
        L.append((y-ecart*(.7+.6*k/n),z))
    return _voile([(L[0][0]+1.0,z1+.06),(L[0][0]+.3,z1+.05)]+L[1:],w,lambda dx,y,z:V((x+dx,y,z)),int(x*9+w*5),z0)
def cascade(x,y,z0,z1,w,avance=.5,yaw=0,ecume=True):
    q=Matrix.Rotation(R(yaw),3,'Z');return _voile([(.55,z1+.05),(.05,z1+.03),(-avance*.45,z1-.22),(-avance*.8,z1-(z1-z0)*.35),(-avance,z0)],w,lambda dx,dy,z:V((x,y,z))+q@V((dx,dy,0)),int(x*9+w*5),z0,ecume)
