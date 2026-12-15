"""Run blender -b -t 2 -P Tools/Actors.py from the project root.
Append -- --save to also save the editable animated models in Tools.
Art direction: faceted storybook silhouettes with exaggerated headgear.
Oak, cream and saffron for the village, enamel blue and crimson for the watch.
Pale brows and muzzles distinguish the wildlife against grass.
"""
import bpy, math, struct, sys
from math import sin, cos, pi, radians
from pathlib import Path
from mathutils import Vector, Euler
out=Path(__file__).resolve().parents[1]/'Assets/Resources/Village/Actors'
out.mkdir(parents=True,exist_ok=True)
oak='603725'; leather='8b4726'; gold='f9b745'; straw='ec9839'; black='201831'
cream='fff0be'; iron='50607c'; steel='92acc9'; rim='d4ecf4'; red='ce2c45'
blue='2449a1'; green='197771'; peach='ed9765'; pink='fb8f89'
def joint(name,p,parent=None):
    global current
    o=bpy.data.objects.new(name,None)
    bpy.context.collection.objects.link(o)
    bones[name]=current=o
    base[o]=Vector(p)
    o.parent=parent
    o.location=base[o]-(base[parent] if parent else Vector())
    return o

def shape(c,p,s,rot=(0,0,0),kind=1):
    if kind==1: bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1)
    elif kind==0: bpy.ops.mesh.primitive_cube_add(size=2)
    else: bpy.ops.mesh.primitive_cone_add(vertices=10,radius1=1,radius2=kind-2,depth=2)
    o=bpy.context.object
    o.location=Vector(p)-base[current]
    o.rotation_euler=Euler(tuple(map(radians,rot)))
    o.scale=s
    o.parent=current
    if c not in palette:
        mat=bpy.data.materials.new(c)
        mat.diffuse_color=[(v/255)**2.2 for v in bytes.fromhex(c)]+[1]
        palette[c]=mat
    o.data.materials.append(palette[c])

def box(c,p,s,rot=(0,0,0)): shape(c,p,s,rot,0)
def tube(c,p,s,k=1,rot=(0,0,0)): shape(c,p,s,rot,2+k)

def human(knight,baker):
    skin='b96842' if baker else peach
    hair='452331' if baker else oak
    cloth=blue if knight else red if baker else green
    body=joint('Chest',(0,0,.71))
    tube(iron if knight else cloth,(0,0,.99),(.26,.17,.31),1.12)
    tube(cloth,(0,0,.68),(.335,.235,.12),.77)
    if knight:
        shape(steel,(0,.02,1.12),(.344,.214,.236))
        box(blue,(0,.211,1.04),(.116,.016,.293))
        box(gold,(0,.233,1.105),(.068,.014,.068),(0,45,0))
        tube(iron,(0,0,1.315),(.237,.225,.066),1.15)
        tube(rim,(0,0,1.377),(.271,.259,.017))
        box(red,(0,-.268,.93),(.279,.039,.409),(-12,0,0))
    elif baker:
        tube(red,(0,0,.595),(.389,.308,.257),.69)
        tube(cream,(0,0,.37),(.394,.31,.022))
        box(cream,(0,.192,1.063),(.148,.018,.178))
        box(cream,(0,.258,.634),(.184,.019,.242),(16,0,0))
        for s in [-1,1]: box(cream,(s*.13,.18,1.227),(.025,.029,.08))
    else:
        tube(cream,(0,0,1.266),(.236,.188,.072),.7)
        shape(straw,(0,.173,1.242),(.098,.058,.081))
        shape(leather,(.225,.171,.778),(.104,.078,.117))
        box(gold,(.226,.242,.791),(.029,.019,.031))
    tube(oak,(0,0,.837),(.304,.247,.065))
    box(gold,(0,.244,.837),(.086,.022,.058))
    box(leather,(0,.269,.837),(.046,.01,.03))
    joint('Head',(0,0,1.32),body)
    if knight:
        tube(steel,(0,0,1.56),(.244,.231,.176))
        shape(steel,(0,0,1.725),(.248,.231,.139))
        tube(gold,(0,0,1.741),(.258,.243,.02))
        box(black,(0,.192,1.626),(.202,.059,.058))
        box(rim,(0,.205,1.692),(.222,.06,.018))
        box(iron,(0,.206,1.495),(.178,.044,.081))
        for i in range(-2,3): box(steel,(i*.067,.253,1.492),(.018,.014,.074))
        box(gold,(0,.266,1.617),(.021,.019,.092))
        for s in [-1,1]: shape(gold,(s*.244,0,1.596),(.036,.052,.052))
        tube(gold,(0,0,1.86),(.086,.086,.072),.76)
        shape(red,(0,-.067,2.0),(.092,.192,.136),(15,0,0))
        shape('841d45',(0,-.258,1.949),(.071,.137,.09),(28,0,0))
    else:
        shape(skin,(0,0,1.53),(.243,.236,.239))
        shape(hair,(0,-.059,1.612),(.268,.231,.219))
        for s in [-1,1]:
            shape(skin,(s*.231,0,1.529),(.049,.05,.075))
            shape(black,(s*.092,.209,1.532),(.023,.021,.037))
            shape(hair,(s*.184,.132,1.651),(.106,.082,.082))
            box(hair,(s*.099,.213,1.59),(.048,.012,.013),(0,s*7,0))
        shape('d87351',(0,.235,1.486),(.044,.042,.044))
        if baker:
            shape(cream,(0,-.066,1.774),(.291,.264,.134))
            shape(cream,(0,-.214,1.695),(.235,.148,.135))
            tube(cream,(0,0,1.707),(.267,.233,.044),.964)
            box(hair,(0,.211,1.431),(.048,.012,.009))
            for i in range(4):
                shape(hair,(-.206,.079+i*.042,1.545-i*.112),(.079,.085,.106))
            shape(gold,(-.21,.224,1.176),(.058,.066,.043))
        else:
            shape(hair,(0,.128,1.387),(.209,.136,.142))
            for s in [-1,1]: shape(leather,(s*.081,.234,1.435),(.104,.055,.046),(0,14*s,0))
            tube(gold,(0,0,1.714),(.441,.417,.028),.94)
            tube(straw,(0,0,1.813),(.269,.264,.088),.7)
            tube(oak,(0,0,1.77),(.263,.254,.032),.91)
    for s in [-1,1]:
        x=s*.147
        joint('Leg'+str(s),(x,0,.695))
        tube(iron if knight else '483747',(x,0,.455),(.113,.115,.247),1.04)
        tube(steel if knight else leather,(x,0,.221),(.109,.109,.142),1.09)
        tube(rim if knight else oak,(x,0,.343),(.128,.132,.038))
        shape(iron if knight else oak,(x,.052,.102),(.135,.204,.103))
        x=s*.358
        joint('Arm'+str(s),(x,0,1.232),body)
        shape(iron if knight else cream,(x,.008,1.098),(.132,.138,.224))
        tube(steel if knight else skin,(x,.059,.92),(.095,.093,.132),1,(13,0,0))
        shape(iron if knight else skin,(x,.11,.783),(.099,.096,.109))
        tube(gold if knight else cloth,(x,.032,1.006),(.134,.13,.036))
        if knight:
            shape(steel,(x,0,1.228),(.192,.206,.168))
            tube(rim,(x,0,1.201),(.196,.21,.031))
            if s==1:
                for c,y,r in [(gold,.237,.351),(blue,.265,.311)]:
                    tube(c,(x,y,.905),(r,r,.042),1,(90,0,0))
                box(gold,(x,.322,.905),(.124,.019,.124),(0,45,0))
                shape(rim,(x,.336,.905),(.081,.036,.081))
            else:
                tube(oak,(x,.148,.772),(.04,.04,.192),1,(-32,0,0))
                box(gold,(x,.253,.949),(.175,.039,.035),(-32,0,0))
                box(rim,(x,.423,1.219),(.063,.028,.326),(-32,0,0))
                tube(steel,(x,.633,1.556),(.078,.035,.085),0,(-32,0,0))

def animal(wolf):
    c='586585' if wolf else pink
    dark='2e3757' if wolf else 'cd505b'
    light='ccd6e1' if wolf else 'ffb699'
    h=.584 if wolf else .422
    body=joint('Chest',(0,0,h))
    shape(c,(0,0,h),(.285 if wolf else .337,.522,.286 if wolf else .337))
    shape(c,(0,-.29,h),(.278,.313,.281))
    if wolf:
        shape(dark,(0,.203,.699),(.327,.334,.302))
        shape(light,(0,.395,.603),(.267,.196,.267))
    else:
        for s in [-1,1]: shape('ed6b6d',(s*.194,-.155,.591),(.117,.144,.1))
    joint('Tail',(0,-.511,h),body)
    if wolf:
        shape(dark,(0,-.723,.487),(.139,.312,.128),(27,0,0))
        shape(light,(0,-.929,.374),(.1,.168,.089),(27,0,0))
    else:
        for i in range(10):
            a=i*.55
            shape(dark,(0,-.624+.091*cos(a),.542+.091*sin(a)),(.027,.034,.034))
    z=h+(.213 if wolf else .047)
    joint('Head',(0,.367,z),body)
    shape(c,(0,.519,z),(.262,.265,.232))
    if wolf:
        shape(light,(0,.715,z-.063),(.158,.208,.12))
        shape(black,(0,.886,z-.025),(.097,.061,.057))
        for s in [-1,1]:
            shape(light,(s*.165,.593,z-.071),(.132,.135,.101))
            shape(black,(s*.128,.721,z+.033),(.063,.034,.043))
            shape(gold,(s*.126,.747,z+.031),(.036,.02,.027))
            tube(dark,(s*.159,.498,z+.225),(.11,.101,.155),0,(0,s*14,0))
            tube('c27c80',(s*.159,.549,z+.222),(.067,.062,.115),0,(0,s*14,0))
    else:
        shape(light,(0,.734,z-.049),(.154,.096,.109))
        for s in [-1,1]:
            shape(dark,(s*.054,.817,z-.042),(.024,.022,.039))
            shape(black,(s*.139,.734,z+.039),(.03,.024,.034))
            tube(dark,(s*.18,.548,z+.196),(.134,.069,.115),.24,(-17,s*28,0))
    for s in [-1,1]:
        for end in [-1,1]:
            x=s*.167
            y=end*.326
            joint(('Leg' if end==1 else 'Rear')+str(s),(x,y,h))
            shape(c,(x,y,h*.754),(.129,.137,h*.465))
            tube(light if wolf else c,(x,y,h*.362),(.067,.075,h*.26),1.27)
            shape(light if wolf else oak,(x,y+.027,.069),(.093,.114,.073))

def animate(wolf,animal):
    scene=bpy.context.scene
    scene.render.fps=24
    scene.frame_end=76
    for start,n in [(1,44),(46,16),(63,13)]:
        for j in range(n+1):
            t=j/n
            phase=t*2*pi
            stride=sin(phase) if start==46 else 0
            breath=sin(phase) if start==1 else 0
            strike=sin(t*pi)**2 if start==63 else 0
            for name,o in bones.items():
                o.location=base[o]-(base[o.parent] if o.parent else Vector())
                x=y=z=0
                if name=='Chest':
                    o.location.z+=.019*breath+.045*stride**2+.055*strike
                    o.location.y+=.219*strike
                    x=-13*strike
                    z=5*stride+12*strike
                elif name=='Head':
                    x=4*breath-7*stride**2-13*strike
                    z=11*breath
                elif name=='Tail':
                    z=24*stride+19*breath
                else:
                    side=-1 if '-' in name else 1
                    if name.startswith('Arm'):
                        x=-side*stride*21+3*breath
                        if side<0:
                            x+=strike*(-51 if animal else 79*cos(phase)+28*sin(phase))
                            y=15*strike
                        else: x+=22*strike
                    else:
                        swing=side*stride*(-1 if name.startswith('Rear') else 1)
                        x=(36 if animal else 25)*swing
                        o.location.z+=.083*max(0,side*cos(phase)*(-1 if name.startswith('Rear') else 1))**2 if start==46 else 0
                o.rotation_euler=tuple(map(radians,[x,y,z]))
                o.keyframe_insert('location',frame=start+j)
                o.keyframe_insert('rotation_euler',frame=start+j)

def export(name):
    scene=bpy.context.scene
    # Mirror Y/Z for Unity. Flip winding and the quaternion axis as well.
    with open(out/(name+'.bytes'),'wb') as f:
        def pack(fmt,*vals): f.write(struct.pack('<'+fmt,*vals))
        pack('ii',len(bones),len(palette))
        for c in palette: f.write(bytes.fromhex(c))
        scene.frame_set(1)
        for b in bones.values():
            points=[]
            for o in b.children:
                if o.type!='MESH': continue
                mat=list(palette).index(o.data.materials[0].name)
                for tri in o.data.loop_triangles:
                    for i in reversed(tri.vertices[:]):
                        p=o.matrix_local@o.data.vertices[i].co
                        points.append((p.x,p.z,p.y,mat))
            assert len(points)>0
            pack('ii',list(bones.values()).index(b.parent) if b.parent else -1,len(points))
            for p in points: pack('fffB',*p)
        for i in range(1,77):
            scene.frame_set(i)
            for o in bones.values():
                p=o.location
                q=o.rotation_euler.to_quaternion()
                pack('7f',p.x,p.z,p.y,-q.x,-q.z,-q.y,q.w)
    print(name,(out/(name+'.bytes')).stat().st_size)
    scene.frame_set(1)
    if '--save' in sys.argv: bpy.ops.wm.save_as_mainfile(filepath=str(Path(__file__).parent/('Actors'+name+'.blend')))

for name in ['Farmer','Baker','Knight','Wolf','Pig']:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bones,base,palette={},{},{}
    quad=name in ('Wolf','Pig')
    if quad: animal(name=='Wolf')
    else: human(name=='Knight',name=='Baker')
    animate(name=='Wolf',quad)
    export(name)
