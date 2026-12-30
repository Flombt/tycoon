"""Variante 04 : silhouette d'hiver et deux tenues, construite depuis Skieurs-ValDesPins-03.blend.
Les pivots, les parents, les marqueurs, la tête, les moufles et les accessoires restent ceux de la 03.
usage : blender --background --factory-startup --python tenues.py -- 04"""
from pathlib import Path
import math,sys
import bpy,bmesh
from mathutils import Vector

HOME=Path(__file__).resolve().parent
VERSION=sys.argv[sys.argv.index('--')+1]
target=HOME/('Skieurs-ValDesPins-'+VERSION+'.blend')
if not VERSION.isdigit():raise ValueError('Numéro de version attendu')
if target.exists():raise FileExistsError(target)
bpy.ops.wm.open_mainfile(filepath=str(HOME/'Skieurs-ValDesPins-03.blend'),load_ui=False)
scene=bpy.data.scenes['Atelier des skieurs']
bpy.context.window.scene=scene
ROOT=scene.objects['SV_Rider']
pivots={o.name:o.matrix_world.copy() for o in ROOT.children_recursive if o.type=='EMPTY'}

def col(c):
    return [(v/255/12.92 if v<=10 else ((v/255+.055)/1.055)**2.4) for v in bytes.fromhex(c)]+[1]
def matter(name,code):
    m=bpy.data.materials.new(name)
    m.diffuse_color=col(code);m.roughness=.68
    if m.node_tree is None:m.use_nodes=True
    s=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    s.inputs['Base Color'].default_value=m.diffuse_color
    s.inputs['Roughness'].default_value=.68
    return m
# Quatre cases libres de la palette deviennent des zones de tenue (RiderBuilder.Colors).
mats={int(m.name[1:3]):m for m in bpy.data.materials if m.name[:1]=='R' and m.name[1:3].isdigit()}
for k,label,code in [(28,'Empiecement','FFC044'),(30,'Manchon','CD6330'),(31,'Chausson','F3EFE6')]:
    mats[k]=matter('R%02d %s'%(k,label),code)

def V(p):
    x,y,z=p
    return Vector((x,-z,y))
class Body:
    """Même construction que skieurs.py : X transversal, Y vertical, Z avant, en mètres."""
    def __init__(self):self.v=[];self.f=[];self.mi=[];self.smooth=[]
    def face(self,ids,m,s=False):self.f.append(tuple(ids));self.mi.append(m);self.smooth.append(s)
    def rings(self,rings,m,smooth=False,caps=True,low=None):
        n=len(rings[0]);base=len(self.v)
        for row in rings:self.v.extend(V(q) for q in row)
        count=len(rings)-1
        pick=lambda j:m if type(m)==int else m[j]
        for j in range(count):
            for i in range(n):
                a=base+j*n+i;c=base+j*n+(i+1)%n
                self.face([a,c,c+n,a+n],pick(j),smooth)
        if caps:
            self.face(range(base,base+n),pick(0) if low is None else low)
            self.face(range(base+count*n,base+(count+1)*n),pick(count-1))
    def loft(self,layers,m,n=10,smooth=True,expo=1,low=None):
        rings=[]
        soft=lambda t:math.copysign(abs(t)**expo,t)
        for layer in layers:
            y,w,d,z,x=(*layer,0,0)[:5]
            rings.append([(x+w*soft(math.sin(t*math.tau/n)),y,z+d*soft(math.cos(t*math.tau/n))) for t in range(n)])
        self.rings(rings,m,smooth,low=low)
    def box(self,p,size,m):
        x,y,z=p;a,b,d=[v*.5 for v in size]
        self.rings([[(x+i,y+h,z+j) for i,j in [(-a,-d),(a,-d),(a,d),(-a,d)]] for h in (-b,b)],m)
    def rod(self,a,b,r,m,n=6):
        vec=(Vector(b)-Vector(a)).normalized()
        u=vec.orthogonal().normalized()*r;v=vec.cross(u).normalized()*r
        self.rings([[Vector(q)+u*math.sin(math.tau*j/n)+v*math.cos(math.tau*j/n) for j in range(n)] for q in (a,b)],m,True)
    def shell(self,xy,z,thick,m,curve=0):
        self.rings([[(x,y,z+d-x*x*curve) for x,y in xy] for d in (-thick,0)],m)
    def into(self,piece):
        obj=scene.objects['Skin_'+piece]
        old=obj.data
        mesh=bpy.data.meshes.new('Skin_'+piece+'-'+VERSION)
        mesh.from_pydata(self.v,[],self.f)
        used=sorted(set(self.mi))
        for k in used:mesh.materials.append(mats[k])
        for p,k,s in zip(mesh.polygons,self.mi,self.smooth):p.material_index=used.index(k);p.use_smooth=s
        bm=bmesh.new();bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        bm.to_mesh(mesh);bm.free();mesh.update()
        uv=mesh.uv_layers.new(name='ValDesPins')
        for p in mesh.polygons:
            for i in p.loop_indices:uv.data[i].uv=((used[p.material_index]+.5)/32,.5)
        obj.data=mesh
        if old.users==0:bpy.data.meshes.remove(old)

# Bas de veste évasé, porté par le bassin. Son dessous reste au niveau de l'assise.
p=Body()
p.loft([(-.084,.205,.170),(-.060,.224,.186),(-.034,.224,.186),(.030,.216,.178),(.090,.196,.156)],[1,1,0,0],14,True,.88,low=5)
p.into('Hip')
# Deux boudins de matelassage, épaules rondes, capuche et col montant.
p=Body()
p.loft([(-.050,.196,.156),(-.010,.222,.176),(.040,.232,.184),(.082,.212,.168),(.094,.212,.168),(.132,.234,.186),
    (.176,.232,.183),(.206,.211,.166),(.218,.211,.166),(.252,.232,.178),(.304,.220,.158),(.350,.166,.126)],
    [0,0,0,1,0,0,0,1,28,28,28],14,True,.86)
p.loft([(.286,.166,.156,-.072),(.352,.208,.172,-.080),(.410,.190,.140,-.062),(.436,.140,.090,-.045)],28,10)
p.loft([(.321,.148,.154),(.377,.191,.179),(.411,.164,.160),(.449,.144,.123)],[15,15,12],12)
p.box((0,.130,.181),(.020,.300,.016),22)
p.shell([(.064,.228),(.098,.276),(.114,.251),(.129,.267),(.154,.228)],.192,.03,12,1.5)
p.into('Chest')
for side,tag in [(-1,'L'),(1,'R')]:
    p=Body()
    p.loft([(-.225,.054,.058),(-.190,.080,.082),(-.134,.090,.092),(-.114,.079,.081),(-.092,.092,.094),
        (-.030,.099,.101),(.036,.090,.087),(.074,.062,.064),(.090,.030,.032)],[0,0,12,28,28,28,28,28],8)
    p.into('Shoulder'+tag)
    p=Body()
    p.loft([(-.181,.062,.066),(-.166,.079,.083),(-.140,.079,.083),(-.066,.090,.094),(.022,.070,.072),(.050,.035,.038)],[1,1,0,0,0],8)
    p.into('Elbow'+tag)
    p=Body()
    p.loft([(-.304,.048,.050,.009),(-.258,.085,.090),(-.190,.094,.101),(-.057,.101,.114),(.026,.085,.096)],6,10)
    p.loft([(-.262,.087,.091,.009),(-.225,.098,.104,.008),(-.168,.094,.101,.009)],5,8)
    p.into('Leg'+tag)
    # Pantalon rentré : il bouffe au-dessus du manchon et laisse la botte lisible.
    p=Body()
    p.loft([(-.181,.066,.069),(-.112,.082,.085),(-.060,.094,.098),(.008,.084,.087),(.035,.047,.050)],[7,6,6,6],8)
    p.into('Shin'+tag)
    # Même empreinte au sol que la 03. La pointe se relève plus tôt pour dérouler le pas.
    p=Body()
    sole=[(-.059,-.106),(.059,-.106),(.081,-.088),(.078,.008),(.090,.091),(.088,.152),(.060,.197),(.016,.211),(-.038,.205),(-.081,.165),(-.090,.083),(-.076,-.084)]
    if side>0:sole=[(-x,z) for x,z in reversed(sole)]
    p.rings([[(x*u,y+max(0,z-.128)*.52,z*k) for x,z in sole] for y,u,k in [(-.106,.92,.95),(-.092,1.03,1.02),(-.070,1.03,1.02)]],10)
    p.loft([(-.076,.088,.148,.046),(-.030,.096,.152,.042),(.012,.095,.132,.028),(.048,.092,.104,.008),(.100,.092,.096)],31,12,True,.72)
    p.loft([(.084,.090,.094),(.096,.103,.107),(.134,.103,.107),(.148,.086,.090)],30,10)
    p.loft([(.004,.0985,.142,.0325),(.028,.0975,.128,.0230)],30,12,True,.72)
    p.into('Sole'+tag)

# Tenue 2 posée à côté, sur les mêmes maillages. Toute retouche de forme se voit sur les deux.
second={0:'35AFA7',1:'2A7579',28:'FFF4DC',5:'27728A',6:'339B98',7:'FFF4DC',30:'FFF4DC',31:'22324A',15:'F08157',2:'B1DBC8'}
swap={mats[k].name:matter('T2-%02d'%k,c) for k,c in second.items()}
first=Vector((-1.15,0,0))
stage=bpy.data.collections.new('Aperçu tenue 2, hors export')
scene.collection.children.link(stage)
bpy.context.view_layer.update()
for o in list(ROOT.children_recursive):
    if o.type!='MESH' or o.name in ('Skin_Alpine','Skin_Snowboard','Skin_Pole','Skin_Cap'):continue
    c=bpy.data.objects.new('Tenue2_'+o.name[5:],o.data)
    stage.objects.link(c)
    c.matrix_world=o.matrix_world.copy();c.location+=first
    for slot in c.material_slots:
        base=slot.material
        slot.link='OBJECT';slot.material=swap.get(base.name,base)
for name,m in pivots.items():
    assert (scene.objects[name].matrix_world.translation-m.translation).length<1e-7,name
tri=0
for o in ROOT.children_recursive:
    if o.type=='MESH':
        o.data.calc_loop_triangles()
        if o.name[5:] not in ('Alpine','Snowboard','Pole','Cap'):tri+=len(o.data.loop_triangles)
ROOT['Variante']='04 · veste évasée, bottes à manchon, deux tenues'
bpy.ops.wm.save_as_mainfile(filepath=str(target),compress=True)
print('TENUES',target.name,'personnage',tri,'triangles (03 : 4288)')
# Aperçu rapide des deux tenues, sans lancer de rayons.
scene.render.engine='BLENDER_WORKBENCH'
scene.display.shading.light='STUDIO';scene.display.shading.color_type='MATERIAL';scene.display.shading.show_cavity=True
scene.render.resolution_x=1100;scene.render.resolution_y=900
cam=scene.camera;cam.data.ortho_scale=2.5
for tag,eye in [('face',(1.0,1.5,4.0)),('jeu',(-1.2,4.4,3.2)),('dos',(-2.4,1.7,-3.4))]:
    look=Vector((-.45,-0,.72));cam.location=V(eye)+Vector((-.45,0,0))
    cam.rotation_euler=(look-cam.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=str(HOME/('apercu-'+tag+'.png'));bpy.ops.render.render(write_still=True)
