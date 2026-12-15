"""Rebuild with Blender --background --factory-startup --python Tools/Buildings.py.
Meters, base pivot. +Y fronts become Unity -Z. Material suffixes are sRGB.
"""
import bpy, bmesh, random
from math import pi, cos, sin, ceil
from mathutils import Vector as V, Matrix
from pathlib import Path

out=Path(__file__).resolve().parents[1]/'Assets/Resources/Village/Buildings'
out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(347)
pick=random.choice
oak='75412F'; wood='A56036'; honey='C68449'; dark='452B2B'; iron='37404D'
cream='FFE0AE'; lime='D8AC78'; gold='FFA737'; lit='FFE282'; pine='347345'
rocks=['89838A','ABA1A0','978E91','B9ACA0']; stone=rocks[1]
red=['AE4040','C25643','BA483A','D26948']
blue=['326483','337592','438AA0','3B7995']
verts=[]; faces=[]; colors=[]
def shell(points,inds,c):
    start=len(verts)
    verts.extend(points)
    for f in inds:
        faces.append([i+start for i in f])
        colors.append(c)
def prism(a,b,c):
    n=len(a)
    shell(a+b,[list(reversed(range(n))),list(range(n,n*2))]+[(i,(i+1)%n,n+(i+1)%n,i+n) for i in range(n)],c)
def shape(p,d,c,m=Matrix.Identity(3)):
    x,y,z=[k*.5 for k in d]
    prism(*[[V(p)+m@V((u*x,v*y,w*z)) for u,v in ((1,1),(-1,1),(-1,-1),(1,-1))] for w in (-1,1)],c)
def box(x,y,z,a,b,h,c,rot=0,axis='Z'):
    shape((x,y,z),(a,b,h),c,Matrix.Rotation(rot,3,axis))
def beam(a,b,w,c,t=None):
    v=V(b)-V(a)
    shape((V(a)+V(b))/2,(w,t or w,v.length),c,v.to_track_quat('Z','Y').to_matrix())
def cyl(x,y,z,r,h,c,n=10,top=None,axis='Z'):
    m=Matrix.Rotation(pi/2 if axis!='Z' else 0,3,'Y' if axis=='X' else 'X')
    prism(*[[V((x,y,z))+m@V((R*cos((i+.5)*2*pi/n),R*sin((i+.5)*2*pi/n),H)) for i in range(n)] for R,H in ((r,-h/2),(r if top==None else top,h/2))],c)
def export(name):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    mats=list(dict.fromkeys(colors))
    for c in mats:
        mat=bpy.data.materials.get('Briar_'+c)
        if not mat:
            mat=bpy.data.materials.new('Briar_'+c)
            mat.diffuse_color=[(int(c[i:i+2],16)/255)**2.2 for i in (0,2,4)]+[1]
        mesh.materials.append(mat)
    for f,c in zip(mesh.polygons,colors): f.material_index=mats.index(c)
    bm=bmesh.new(); bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
    bm.to_mesh(mesh); bm.free()
    o=bpy.data.objects.new(name,mesh)
    bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.objects.active=o; o.select_set(True)
    bpy.context.view_layer.update()
    print(name,o.dimensions[:],len(faces))
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,bake_anim=False,object_types={'MESH'})
    o.select_set(False)
    verts.clear(); colors.clear(); faces.clear()

def gable(x,y,z,w,d,h,palette):
    # Overlapping slate courses with flared eaves
    n=ceil(w/.42)
    for s in (-1,1):
        for i in range(n):
            def slope(k):
                u=k/n
                return x+s*w*u,z+h*(1-u)*(1-.27*u)
            a,b=slope(i); l,r=slope(i+1)
            for v in (y-d,y+d):
                beam((a,v,b),(l,v,r),.23,oak)
            count=ceil(d*2/.57)
            for j in range(count):
                v=y-d+(j+.5)*2*d/count
                offset=.12+random.random()*.035
                beam((a,v,b+offset),(l+.08*s,v,r+offset-.028),.145,pick(palette),2*d/count-.006)
    box(x,y,z+h+.22,.32,d*2+.4,.24,dark)
    for v in (y-d,y+d):
        for s in (-1,1):
            box(x+s*w,v,z,.25,.31,.32,honey)
            box(x+s*w,v,z+.22,.18,.19,.14,gold)
        box(x,v,z+h+.24,.28,.26,.42,honey)
        cyl(x,v,z+h+.58,.19,.32,gold,5,.02)

def window(x,y,z,flower=True,side=0):
    def part(u,v,H,w,d,h,c):
        if side: box(x+v*side,y+u,z+H,d,w,h,c)
        else: box(x+u,y+v,z+H,w,d,h,c)
    part(0,.035,0,1.11,.12,1.4,dark)
    part(0,.105,0,.86,.05,1.16,lit)
    part(0,.14,.13,1,.08,.08,oak)
    part(0,.14,0,.08,.08,1.2,oak)
    for s in (-1,1):
        part(0,.15,s*.7,1.28,.29,.12,wood)
        if flower:
            part(s*.69,.08,0,.26,.1,1.22,wood)
            for t in (-1,1): part(s*.69,.15,t*.4,.3,.06,.075,honey)
    if flower:
        part(0,.26,-.79,1.3,.42,.25,oak)
        part(0,.26,-.67,1.36,.46,.08,honey)
        for j in range(8):
            u=(j-3.5)*.15
            part(u,.31,-.54,.23,.28,.18,pick([pine,'78A442']))
            part(u,.34,random.uniform(-.54,-.32),.125,.125,.125,pick(['E64950',gold,cream]))

def house(inn):
    w,d,h,r=(3.58,2.62,5.05,3.35) if inn else (2.62,2.12,2.95,2.87)
    box(0,0,h/2,2*w,d*2,h,cream)
    prism(*[[(-w,v,h),(w,v,h),(0,v,h+r-.08)] for v in (-d,d)],lime)
    for j in range(2):
        for s in (-1,1):
            for k in range(8):
                box(w*(k-3.5)/4,s*d,.16+j*.33,w/4-.015,.32,.325,pick(rocks))
                box(s*w,d*(k-3.5)/4,.16+j*.33,.32,d/4-.015,.325,pick(rocks))
    for z in [.73,h]+([2.87] if inn else []):
        box(0,0,z,2*w+.26,2*d+.26,.21,oak)
        box(0,0,z+.12,2*w+.31,2*d+.31,.055,honey)
    for s in (-1,1):
        for u in (-w,-.93,.93,w):
            box(u,s*d,h/2+.26,.18,.24,h-.52,oak)
        for v in (-1,1):
            beam((v*w,s*d,h-.82),(v*(w-.85),s*d,h),.16,oak)
            beam((v*1.55,s*d,h),(0,s*d,h+1.65),.16,oak)
            box(s*w,v*d*.48,h/2+.22,.17,.16,h-.44,oak)
            window(s*w,v*d*.65,1.8,False,s)
        box(0,s*d,h+r*.45,.23,.22,r*.9,oak)
        window(0,s*d,h+.95,False)
        window(s*(w+.93)/2,d,1.79)
        if inn:
            window(s*2.24,d,3.99)
            window(s*w,0,3.99,True,s)
    if inn: window(0,d,3.99,False)
    box(0,d,.1,1.98,1.13,.2,stone)
    box(0,d+.1,.26,1.73,.66,.16,rocks[3])
    for v,R,c in ((.12,.82,dark),(.19,.67,wood)):
        cyl(0,d+v,1.77,R,.15,c,14,axis='Y')
        box(0,d+v,1,2*R,.15,1.58,c)
    for i in range(7): box((i-3)*.18,d+.273,1,.164,.05,1.39,pick([oak,wood,honey]))
    for z in (.57,1.55): box(0,d+.32,z,1.26,.08,.11,iron)
    cyl(.38,d+.4,1.09,.09,.14,gold,8,axis='Y')
    cyl(0,d+.29,1.94,.28,.05,iron,8,axis='Y')
    cyl(0,d+.33,1.94,.21,.05,lit,8,axis='Y')
    gable(0,0,h-.29,w+.34,d+.38,r+.43,blue if inn else red)
    x,y=w*.59,-d*.55
    box(x,y,h+r*.46,.74,.78,r*1.12,stone)
    for j in range(8):
        box(x+pick([.23,-.21]),y+.393,h+.32*j,.29,.06,.15,pick(rocks))
    for z,b,c in ((.02,.9,oak),(.21,1,wood),(.33,.62,dark)):
        box(x,y,h+r+z,b,b,.19,c)
    if inn:
        box(-1,d+.77,3.58,.12,1.7,.14,iron)
        for y in (d+.51,d+1.34): box(-1,y,3.24,.06,.06,.67,iron)
        cyl(-1,d+.93,2.87,.63,.15,dark,8,axis='X')
        cyl(-1,d+.93,2.87,.53,.18,gold,8,axis='X')
        box(-1,d+.93,2.86,.22,.46,.54,oak)
        box(-1,d+.93,3.1,.24,.54,.16,cream)
    export('Inn' if inn else 'Cottage')
house(False); house(True)

# Octagonal watchtower with a conical cap and a windblown pennant
cyl(0,0,3.25,2.35,6.5,rocks[0],8,2.14)
for j in range(13):
    R=2.35-j*.017
    for i in range(8):
        t=i*pi/4
        for k in (-1,1):
            u=k*R*.2
            box(R*.93*cos(t)-u*sin(t),R*.93*sin(t)+u*cos(t),j*.5+.25,.13,R*.41-.01,.476,pick(rocks),t)
for z,r,h,c in ((.24,2.58,.48,stone),(3,2.46,.17,oak),(5.85,2.39,.24,oak),(6.28,2.61,.43,wood),(6.65,2.65,.22,oak)):
    cyl(0,0,z,r,h,c,8)
for i in range(8):
    t=i*pi/4
    for r,z,w,d,h,c in ((2.13,4.61,.21,.57,1.45,dark),(2.23,4.61,.09,.22,1,lit),(2.29,5.85,.44,.4,.93,oak),(2.39,7.12,.46,1.08,.81,stone),(2.39,7.55,.54,1.16,.13,rocks[-1])):
        box(r*cos(t),r*sin(t),z,w,d,h,c,t)
cyl(0,0,1.69,1,.23,dark,14,axis='Y') # inset
box(0,2.22,.9,2,.21,1.8,dark)
cyl(0,2.22,1.77,1,.21,dark,14,axis='Y')
for j in range(8):
    box((j-3.5)*.21,2.36,1,.19,.1,2,pick([oak,wood]))
for z in (.46,1.6): box(0,2.41,z,1.7,.09,.16,iron)
cyl(0,0,7.15,1.46,1.4,cream,8)
for j in range(6):
    R=1.95-j*.31
    cyl(0,0,7.97+j*.43,R,.48,blue[j%4],8,R-.41)
cyl(0,0,10.91,.075,1.94,oak,8)
cyl(0,0,11.9,.16,.28,gold,6,.035)
prism(*[[(0,y,10.74),(2,y+.25,11),(1.59,y+.21,11.26),(2,y+.25,11.61),(0,y,11.72)] for y in (-.025,.025)],red[0])
export('Tower')

cyl(0,0,.48,.95,.96,rocks[0],12)
cyl(0,0,.98,.83,.05,'2A7586',12)
for j in range(3):
    for i in range(12):
        t=pi/6*(i+j*.5)
        box(.89*cos(t),.89*sin(t),.19+.365*j,.32 if j==2 else .26,.46,.35,pick(rocks),t)
for x in (-.89,.89): box(x,0,1.55,.21,.22,1.7,wood)
cyl(0,0,1.89,.092,2.4,oak,8,axis='X')
cyl(0,0,1.89,.132,.49,honey,12,axis='X')
cyl(.07,.11,1.49,.029,.83,honey)
gable(0,0,2.23,1.19,.91,.86,blue)
export('Well')

for x in (-1.48,1.48):
    for s in (-1,1):
        box(x,s*.71,1.17,.12,.12,2.34,oak)
    beam((x,-.78,2.58),(x,.85,2.21),.14,wood)
for j in range(10):
    x=(j-4.5)*.36
    c=cream if j%2 else red[0]
    box(x,0,2.47,.359,2.02,.12,c,-.23,'X')
    box(x,.96,2.13,.359,.12,.28,c)
    cyl(x,.96,2,.18,.12,c,10,axis='Y')
for j in range(16): box((j-7.5)*.2,.57,.48,.19,.62,.96,pick([wood,honey]))
for z in (.14,.88): box(0,.57,z,3.31,.72,.115,oak)
for j,c in enumerate(['CD3635','85B335','FFB631','854276']):
    x=.76*(j-1.5)
    box(x,.56,1,.73,.64,.14,wood)
    for a in range(4):
        for b in range(3):
            cyl(x+(a-1.5)*.17,.38+b*.18,1.13+random.random()*.06,.097,.18,c,5,.06)
export('Stall')

for x in (-1.39,1.39):
    box(x,0,.52,.21,.21,1.04,wood)
    cyl(x,0,1.12,.15,.16,honey,4,.035)
for z in (.33,.79): box(0,0,z,2.76,.14,.18,honey)
beam((-1.31,.085,.28),(1.31,.085,.85),.1,oak)
export('Fence')

box(-.18,0,1.38,.17,.17,2.76,oak)
box(-.18,0,.23,.34,.34,.46,stone)
box(0,0,2.69,.87,.16,.15,wood)
beam((-.18,0,2.35),(.19,0,2.71),.09,honey)
for z,r,h,c,t in ((2.43,.035,.43,iron,.035),(2.19,.34,.18,iron,.1),(1.92,.21,.37,lit,.27),(1.71,.14,.09,iron,.26),(1.6,.036,.16,gold,.1)):
    cyl(.29,0,z,r,h,c,6,t)
export('Lantern')

for s in (-1,1):
    box(.53*s,0,.57,.105,3,.102,oak)
    for j in range(3):
        box(.63*s,-.47,.79+j*.185,.11,1.76,.16,[honey,wood,honey][j])
        box(0,-.47+.83*s,.79+j*.185,1.23,.105,.16,wood)
    for t in (-1,1): box(.68*s,-.47+t*.79,.94,.1,.1,.73,oak)
    for j in range(14):
        a=2*pi*j/14
        box(.8*s,-.43+.52*cos(a),.56+.52*sin(a),.15,.105,.24,iron,a,'X')
        if j%2==0: beam((.8*s,-.43,.56),(.8*s,-.43+.51*cos(a),.56+.51*sin(a)),.07,honey)
    cyl(.8*s,-.43,.56,.135,.27,wood,8,axis='X')
box(0,-.47,.68,1.28,1.78,.11,oak)
for x,y in ((.28,-.83),(-.26,-.42)):
    cyl(x,y,1.11,.28,.77,wood,10)
    for z in (.99,1.36): cyl(x,y,z,.295,.076,iron)
    cyl(x,y,1.5,.24,.04,honey)
export('Cart')
