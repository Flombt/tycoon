"""Blender 5.3, background mode. Pass a new output directory after --.
Original short-field helicopter and landing deck. Rebuild the runtime mesh from the editable parts.
The scene uses metres, +Y aft, +Z up. Runtime space is +Z aft, +Y up."""
import sys
import math
import struct
from pathlib import Path
import bpy
import bmesh
from mathutils import Vector, Matrix
from math import sin, cos, pi

out = Path(sys.argv[sys.argv.index('--') + 1])
out.mkdir(parents=True, exist_ok=True)
if (out / 'Alouette.blend').exists():
    raise FileExistsError('Choose a new directory to preserve the existing scene.')
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.render.engine = 'BLENDER_WORKBENCH'
scene.display.shading.light = 'STUDIO'
scene.display.shading.studio_light = 'paint.sl'
scene.display.shading.color_type = 'MATERIAL'
scene.display.shading.show_cavity = True
scene.display.shading.cavity_type = 'WORLD'
scene.display.shading.show_shadows = True
scene.display.shading.show_specular_highlight = False
scene.view_settings.view_transform = 'Standard'
scene.render.resolution_x = 760
scene.render.resolution_y = 700
scene.render.resolution_percentage = 100
scene.render.film_transparent = False
scene.world = bpy.data.worlds.new('Neige bleutée')
scene.world.color = (.56,.69,.79)

colors = {
    'Carbone':'182E42','Bord':'35546B','Titane':'718D99','Étain':'A8C2CE','Ivoire':'FFF8DB',
    'Soleil':'FFB622','Safran':'F78314','Vermillon':'E95432','Teinte':'C84331','Prune':'802F31',
    'Marine':'123A58','Verre':'186486','Reflet':'3A9CB1','Éclat':'9FE7E6','Feu':'FA392F',
    'Pin':'0E8B83','Menthe':'50E6BD','Piste':'365368','Centre':'46697A','Béton':'8BA6B5',
    'Blanc':'F2FBFF','Ombre':'254156','Bleu':'2C7094'
}
palette = {}
for key, value in colors.items():
    m = bpy.data.materials.new(key)
    m.diffuse_color = [((int(value[k:k+2],16)/255+.055)/1.055)**2.4 for k in (0,2,4)] + [1]
    m.roughness = .38 if key in ['Verre','Reflet','Éclat'] else .72
    palette[key] = m

def root(name, origin):
    o = bpy.data.objects.new(name, None)
    scene.collection.objects.link(o)
    o.location = origin
    o.empty_display_size = .13
    return o

pad = root('01 · Hélistation',(0,0,0))
body = root('02 · Cellule',(0,0,.20))
main = root('03 · Rotor principal',(0,-.18,1.66))
tail = root('04 · Anticouple',(-.137,2.38,1.01))
main.parent = tail.parent = body
groups = [pad,body,main,tail]
group = pad

def mesh(name, v, f, mat, bevel=0):
    data = bpy.data.meshes.new(name)
    data.from_pydata(v, [], f)
    data.update()
    bm = bmesh.new()
    bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(data)
    bm.free()
    colors_used = list(dict.fromkeys(mat)) if isinstance(mat,list) else [mat]
    for key in colors_used:
        data.materials.append(palette[key])
    if isinstance(mat,list):
        for face, color in zip(data.polygons, mat):
            face.material_index = colors_used.index(color)
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    obj.parent = group
    if bevel:
        b = obj.modifiers.new('Chanfrein ajustable','BEVEL')
        b.width, b.segments = bevel, 2
        b.limit_method = 'ANGLE'
    return obj

def box(name, center, size, mat, bevel=0, angle=0):
    x,y,z = [i/2 for i in size]
    v = [(i,j,k) for k in (-z,z) for i,j in [(-x,-y),(x,-y),(x,y),(-x,y)]]
    f = [(3,2,1,0),(4,5,6,7)]+[(k,(k+1)%4,(k+1)%4+4,k+4) for k in range(4)]
    o=mesh(name,v,f,mat,bevel)
    o.location=center
    o.rotation_euler.z=angle
    return o

def rod(name, a,b,r,mat,n=10,r2=None):
    v=Vector(b)-Vector(a)
    h=v.length*.5
    vs=[(cos(i*2*pi/n)*rr,sin(i*2*pi/n)*rr,z) for rr,z in [(r,-h),(r if r2 is None else r2,h)] for i in range(n)]
    f=[tuple(reversed(range(n))),tuple(range(n,n*2))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)]
    o=mesh(name,vs,f,mat)
    o.rotation_euler=v.to_track_quat('Z','Y').to_euler()
    o.location=(Vector(a)+Vector(b))*.5
    return o

def disc(name,x,y,z,rad,h,mat,n=24):
    return rod(name,(x,y,z),(x,y,z+h),rad,mat,n)

def ring(name,radius,width,z,mat,lo=0,hi=2*pi,n=48):
    vs=[]
    closed = hi-lo>2*pi-.00001
    for i in range(n if closed else n+1):
        a = lo+(hi-lo)*i/n
        for h in [z,z+.007]:
            for r in [radius-width/2,radius+width/2]: vs.append((cos(a)*r,sin(a)*r,h))
    f=[]
    for i in range(n):
        k=4*i
        j=(k+4)%len(vs)
        for a,b in [(0,1),(1,3),(3,2),(2,0)]:
            f.append((k+a,k+b,j+b,j+a))
    if not closed: f.extend([(0,2,3,1),tuple(len(vs)+offset for offset in (-4,-3,-1,-2))])
    mesh(name,vs,f,mat)

# A short concrete plinth, chevrons, diagonal safety panels and flush lights.
disc('Fondation',0,0,-.18,2.79,.27,'Béton',16)
disc('Bande de rive',0,0,.086,2.75,.066,'Ombre',16)
disc('Tablier',0,0,.151,2.71,.03,'Piste',32)
disc('Disque',0,0,.181,1.84,.01,'Centre',48)
ring('Cercle doré',1.97,.176,.183,'Soleil')
ring('Liseré',2.52,.045,.183,'Étain')
for k in range(12):
    a=2*pi*k/12
    ring('Repère',2.31,.10,.183,'Ivoire',a-.078,a+.078,4)
for x in [-.59,.59]: box('H · jambage',(x,0,.195),(.335,2.13,.01),'Blanc')
box('H · traverse',(0,0,.195),(.85,.35,.01),'Blanc')
for k in range(8):
    a=(k+.5)*pi/4
    x,y=cos(a)*2.65,sin(a)*2.65
    disc('Socle de feu',x,y,.17,.121,.113,'Carbone',8)
    disc('Feu encastré',x,y,.283,.084,.085,'Menthe' if k%2 else 'Safran',8)
    disc('Optique',x,y,.368,.067,.012,'Ivoire',8)

group=body
# Loft: one polygon per facet, tinted glazing between structural frames.
profiles=[(-1.43,.19,.57,.79),(-1.33,.42,.42,1.0),(-1.02,.58,.32,1.23),
          (-.60,.65,.29,1.31),(-.13,.65,.30,1.30),(.36,.60,.34,1.20),(.68,.49,.42,1.11),(.99,.26,.56,.98)]
shape=[(0,0),(.68,.035),(.94,.16),(1,.40),(.98,.73),(.77,.94),(.41,1),(0,1),
       (-.41,1),(-.77,.94),(-.98,.73),(-1,.40),(-.94,.16),(-.68,.035)]
vs=[]
for y,w,b,t in profiles:
    vs.extend((x*w,y,b+(t-b)*z) for x,z in shape)
N=len(shape)
f=[tuple(range(N))]; mats=['Safran']
for k in range(len(profiles)-1):
    for i in range(N):
        a=k*N+i; b=k*N+(i+1)%N
        f.append((a,b,b+N,a+N))
        j=min(i,N-1-i)
        col=['Carbone','Vermillon','Safran','Soleil','Soleil','Soleil','Soleil'][j]
        if j==2 and k>=2: col='Ivoire'
        if k<=1 and j>=3: col='Marine' if j==3 else 'Verre' if j<6 else 'Reflet'
        if k==2 and j>=3: col='Verre' if j<5 else 'Reflet'
        if k in [3,4] and j in [3,4]: col='Marine' if j==3 else 'Verre'
        mats.append(col)
f.append(tuple(range(len(vs)-N,len(vs))))
mats.append('Safran')
mesh('Fuselage · verrière panoramique',vs,f,mats)
def edge(a,b,r,mat):
    rod('Cadre de verrière',vs[a],vs[b],r,mat,7)
for side in [-1,1]:
    def ix(k,i):return k*N+(i if side>0 else (N-i)%N)
    for k in [3,4,5]:
        for i in [3,4]:
            edge(ix(k,i),ix(k,i+1),.027 if k==4 else .032,'Soleil')
    for k in range(5):edge(ix(k,3),ix(k+1,3),.023,'Carbone')
    for k in (3,4):edge(ix(k,5),ix(k+1,5),.024,'Soleil')
    edge(ix(1,5),ix(2,5),.015,'Éclat')
    box('Poignée',(side*.655,.069,.618),(.047,.16,.042),'Carbone',.012)
    box('Marchepied',(side*.695,-.06,.273),(.085,1.01,.058),'Étain',.012)
    # Shock struts and raised noses of the skids.
    for y in [-.69,.42]:
        rod('Jambe de patin',(side*.38,y,.43),(side*.639,y,.06),.041,'Bord',8)
        rod('Amortisseur',(side*.38,y,.43),(side*.53,y,.214),.067,'Ivoire',8)
    rod('Patin',(side*.64,.91,.047),(side*.64,-1.06,.047),.047,'Carbone',10)
    rod('Patin avant',(side*.64,-1.06,.047),(side*.64,-1.25,.148),.047,'Carbone',10)
    rod('Feu de navigation',(side*.65,-.55,.65),(side*.69,-.55,.65),.048,'Menthe' if side>0 else 'Feu',8)
    box('Écope',(side*.314,.19,1.29),(.141,.75,.173),'Safran',.055)
    for i in range(3):box('Ouïe',(side*.387,.03+.119*i,1.286),(.028,.057,.118),'Bord',.007)
for k in range(3):edge(k*N+7,(k+1)*N+7,.026,'Soleil')
rod('Phare',(0,-1.35,.59),(0,-1.453,.59),.078,'Ivoire',12)
box('Capot moteur',(0,.112,1.263),(.63,1.07,.224),'Soleil',.095)
for x in [-.19,.19]:
    rod('Turbine',(x,.459,1.27),(x,.82,1.337),.112,'Titane',12)
    rod('Échappement',(x,.82,1.337),(x,.84,1.341),.078,'Carbone',12)
# Rising tail with two contrast bands.
for a,b,mat in [(.65,1.07,'Safran'),(1.07,1.39,'Ivoire'),(1.39,1.58,'Vermillon'),(1.58,2.43,'Soleil')]:
    def at(y): return (0,y,.738+(y-.65)*.15)
    def r(y): return .26-(y-.65)*.097
    rod('Poutre de queue',at(a),at(b),r(a),mat,10,r(b))
for side in [-1,1]:
    box('Stabilisateur',(side*.358,1.885,.99),(.718,.241,.06),'Vermillon',.024,side*.12)
    box('Dérive latérale',(side*.66,1.925,1.036),(.044,.27,.198),'Ivoire',.019)
fin=[(2.07,.904),(2.38,1.51),(2.60,1.51),(2.51,.94),(2.34,.631),(2.24,.631)]
vs=[(x,y,z) for x in [-.049,.049] for y,z in fin]
mesh('Dérive',vs,[tuple(range(6)),tuple(range(6,12))]+[(i,(i+1)%6,(i+1)%6+6,i+6) for i in range(6)],'Vermillon',.013)
box('Sommet de dérive',(0,2.491,1.51),(.118,.23,.041),'Ivoire',.013)
disc('Feu anticollision',0,2.48,1.529,.041,.077,'Feu',8)
rod('Axe arrière',(-.168,2.38,1.01),(.102,2.38,1.01),.059,'Carbone',10)
for z,r,h,mat in [(1.342,.227,.072,'Bord'),(1.411,.075,.22,'Étain'),(1.491,.111,.043,'Carbone'),(1.582,.144,.069,'Bord')]:
    disc('Mât',0,-.18,z,r,h,mat,12)
group=main
disc('Moyeu',0,0,-.035,.162,.116,'Titane',12)
disc('Chapeau',0,0,.081,.12,.064,'Vermillon',12)
for i in range(3):
    a=i*2*pi/3+.26
    for x1,x2,width,mat in [(.105,.395,.088,'Étain'),(.39,2.128,.134,'Carbone'),(2.127,2.275,.137,'Ivoire'),(2.274,2.44,.14,'Soleil')]:
        x=(x1+x2)/2
        box('Pale '+str(i+1),(cos(a)*x,sin(a)*x,.018),(x2-x1,width,.036),mat,.009,a)
group=tail
for i in range(4):
    a=i*pi/2+.39
    for d,w,mat in [(.168,.32,'Carbone'),(.354,.065,'Ivoire')]:
        o=box('Pale anticouple',(0,cos(a)*d,sin(a)*d),(.028,w,.065),mat,.008)
        o.rotation_euler.x=a
rod('Axe apparent',(-.045,0,0),(.019,0,0),.074,'Soleil',10)

# Export flat-shaded triangles in pivot space, using the evaluated bevels.
bpy.context.view_layer.update()
dg=bpy.context.evaluated_depsgraph_get()
with (out/'FlightDeck.bytes').open('wb') as stream:
    stream.write(b'HL01')
    for anchor in groups:
        vs=[]
        origin=anchor.location if anchor in [main,tail] else Vector((0,0,0))
        for obj in sorted(anchor.children,key=lambda o:o.name):
            if obj.type!='MESH':continue
            ev=obj.evaluated_get(dg)
            m=ev.to_mesh()
            m.calc_loop_triangles()
            basis=anchor.matrix_world.inverted() @ ev.matrix_world
            for tri in m.loop_triangles:
                if tri.area < 1e-10: continue
                rgb=bytes.fromhex(colors[m.materials[tri.material_index].name])
                for i in reversed(tri.vertices):
                    p=basis @ m.vertices[i].co
                    vs.append(struct.pack('<fff',p.x,p.z,p.y)+rgb)
            ev.to_mesh_clear()
        print(anchor.name,len(vs)//3,'triangles',flush=True)
        stream.write(struct.pack('<fffi',origin.x,origin.z,origin.y,len(vs)))
        stream.writelines(vs)

cam=bpy.data.objects.new('Caméra de contrôle',bpy.data.cameras.new('Vue orthographique'))
scene.collection.objects.link(cam)
scene.camera=cam
cam.data.type='ORTHO'
cam.data.ortho_scale=6.9
def shoot(p,label,center=.66):
    cam.location=p
    cam.rotation_euler=(Vector((0,0,center))-Vector(p)).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=str(out/(label+'.png'))
    bpy.ops.render.render(write_still=True)
for o in pad.children:o.hide_render=True
shoot((-4,-5,-4),'Dessous',.98)
for o in pad.children:o.hide_render=False
shoot((6,7,3),'Arriere')
shoot((-6,-7,7.6),'Trois-quarts')
scene.render.filepath='//Apercu.png'
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Alouette.blend'),compress=True)
