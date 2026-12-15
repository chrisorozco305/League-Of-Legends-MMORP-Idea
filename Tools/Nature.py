"""Generate village flora and granite in Blender: blender -b -P Tools/Nature.py."""
from math import sin, cos, pi
from mathutils import Vector as V, Matrix
from pathlib import Path
import bpy, bmesh, random

bpy.ops.wm.read_factory_settings(use_empty=True)
out=Path(__file__).resolve().parents[1]/'Assets/Resources/Village/Nature'
out.mkdir(parents=True,exist_ok=True)
random.seed(32840)
rng=random.uniform
mesh=bmesh.new()
colors=[]

def tint(face,c):
    if c not in colors: colors.append(c)
    face.material_index=colors.index(c)

def finish(name):
    bmesh.ops.recalc_face_normals(mesh,faces=mesh.faces[:])
    data=bpy.data.meshes.new(name)
    mesh.to_mesh(data)
    for c in colors:
        key='Briar_'+c
        mat=bpy.data.materials.get(key)
        if not mat:
            mat=bpy.data.materials.new(key)
            mat.diffuse_color=[(v/255)**2.2 for v in bytes.fromhex(c)]+[1]
        data.materials.append(mat)
    obj=bpy.data.objects.new(name,data)
    bpy.context.scene.collection.objects.link(obj)
    bpy.context.view_layer.objects.active=obj
    obj.select_set(True)
    bpy.context.view_layer.update()
    print(name,obj.dimensions[:],len(mesh.faces),colors)
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,bake_anim=False,object_types={'MESH'})
    obj.select_set(False)
    mesh.clear()
    colors.clear()

def radial(radius,a,z): return V((radius*cos(a),radius*sin(a),z))

def cluster(base,scale,palette,detail=2,jitter=.12):
    verts=bmesh.ops.create_icosphere(mesh,subdivisions=detail,radius=1)['verts']
    rot=Matrix.Rotation(rng(-pi,pi),3,'Z')
    faces=set()
    for v in verts:
        v.co=V(base)+(rot@v.co)*V(scale)*rng(1-jitter,1+jitter)
        faces.update(v.link_faces)
    for f in sorted(faces,key=lambda f:f.calc_center_median().x):
        h=(f.calc_center_median().z-base[2])/scale[2]
        idx=0 if h<-.32 else 2 if h>.45 else 1
        tint(f,palette[min(idx,len(palette)-1)])

bark=['603827','875030']
def branch(a,b,r,t,n=7):
    delta=V(b)-V(a)
    turn=delta.to_track_quat('Z','Y').to_matrix()
    rings=[[mesh.verts.new(V(p)+turn@radial(radius,2*pi*i/n,0)) for i in range(n)] for p,radius in [(a,r),(b,t)]]
    tint(mesh.faces.new(rings[0][::-1]),bark[0])
    tint(mesh.faces.new(rings[1]),bark[0])
    for i in range(n):
        tint(mesh.faces.new([rings[0][i-1],rings[0][i],rings[1][i],rings[1][i-1]]),bark[i%3==0])

def root():
    branch((0,0,-.06),(.105,.02,.74),.419,.262,10)
    for i in range(7):
        branch((.05,.01,.49),radial(rng(.56,.87),i*.898,-.01),.199,.055,5)

for name,pal in [('Oak',['236848','438744','75AB39','A8CE47']),('Maple',['AC3D23','DB6822','FFAB27','FFDB55'])]:
    root()
    crook=V((-.14,-.03,2.18))
    branch((.105,.02,.63),crook,.279,.246,9)
    branch(crook,(.05,.13,4.9),.269,.158)
    for i in range(8):
        a=i*2.399
        z=1.65+.263*i
        elbow=radial(.886,a,z+.67)
        tip=radial(rng(1.22,1.64),a+.19,z+1.68)
        branch((-.09,0,z),elbow,.181,.121)
        branch(elbow,tip,.134,.059)
        aux=radial(1.88,a-.28,z+1.3)
        branch(elbow,aux,.086,.039)
        r=rng(.917,1.21)
        tone=pal[1:] if i>=5 else pal
        cluster(tip,(r,r*.96,r*.931),tone)
        cluster(aux,(.684,.708,.629),pal)
        cluster(tip+radial(.757,a+.519,.286),(.631,.642,.528),tone[1:])
    cluster((0,0,4.34),(1.5,1.54,1.23),pal)
    cluster((.121,.026,5.43),(1.26,1.19,1.15),pal[1:])
    finish(name)

root()
branch((.105,.02,.63),(0,0,5.89),.272,.043,8)
pine=['164838','1F6445','2D8353','5BA151']
for k in range(5):
    z=1.19+k*.938
    r=1.714-k*.237
    n=24
    rings=[]
    for j,(rad,h) in enumerate([(.15,.219),(1,0),(.67,.661),(.029,2.11-.11*k)]):
        ring=[]
        for i in range(n):
            a=2*pi*i/n+k*1.517
            droop=.253 if i%2==1 and j==1 else 0
            p=radial(rad*r*rng(.893,1.1)*(1-droop),a,z+h+droop+rng(-.104,.104))
            ring.append(mesh.verts.new(p))
        if rings:
            for i in range(n):
                old=rings[-1]
                tint(mesh.faces.new([old[i-1],old[i],ring[i],ring[i-1]]),pine[min(3,j-1+(k>=3))])
        rings.append(ring)
    tint(mesh.faces.new(rings[0][::-1]),pine[0])
    tint(mesh.faces.new(rings[-1]),pine[-1])
bmesh.ops.triangulate(mesh,faces=mesh.faces[:])
finish('Pine')

stone=['545564','777887','A8A4A1']
cluster((-.222,.119,.412),(.819,.767,.817),stone)
cluster((.551,-.031,.236),(.575,.513,.496),stone,1)
cluster((-.377,-.51,.137),(.439,.412,.339),stone,1)
for i in range(6):
    cluster(radial(.954,i*2.399,.038),(.164,.161,.139),stone,1)
for v in mesh.verts:
    v.co.z=max(-.042,min(v.co.z,1.134-.119*v.co.x))
finish('Rock')

leaf=['205D3E','3C8645','81B83E']
cluster((0,0,.45),(.604,.564,.54),leaf)
for i in range(5):
    a=i*2*pi/5
    pivot=radial(.456,a,.312)
    cluster(pivot,(.431,.401,.404),leaf)
    for j in range(2):
        p=pivot+radial(.212,a+j*.96,.318)
        for t in range(5):
            cluster(p+radial(.079,t*2*pi/5,.021),(.063,.063,.059),['FFF3CE' if i%2 else 'FF7581'],1)
        cluster(p+V((0,0,.051)),(.063,.063,.056),['FFC332'],1)
finish('Bush')
mesh.free()
