"""Author and export WaxMaxing's workshop hand tools and glove in Blender 4.3.

blender -b -t 2 -P Tools/Art/WorkerModels.py
FoundryCrew.py authors the dressed and weighted player bodies.
"""
import math
import struct
import zlib
from pathlib import Path
import bpy
import bmesh
from mathutils import Vector, Matrix


ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/"Assets"/"WaxMaxing"/"Resources"/"WorkerModels"
OUT.mkdir(parents=True,exist_ok=True)
PI=math.pi
# sRGB paint, metallic fraction, smoothness. The game uses a single vertex-colour material.
FINISH={
    "lagoon":("236E70",.38,.62),"turquoise":("458F89",.34,.58),"night":("233C41",.32,.48),
    "rubber":("243033",.02,.29),"gunmetal":("46565A",.74,.56),"steel":("A7B8B4",.82,.74),
    "edge":("DAE4D9",.88,.82),"brass":("D39B43",.75,.65),"copper":("B97045",.64,.57),
    "orange":("D26039",.33,.58),"signal":("F4AC45",.21,.53),"paper":("EEE3BE",.10,.42),
    "leather":("B06D39",.02,.34),"stitch":("DBA665",.04,.35),"seam":("745033",.05,.29),
    "cloth":("326667",.01,.24),"denim":("294C51",.02,.27),"visor":("314F59",.75,.88),
    "glass":("8BBEB2",.49,.86),"ember":("FF9B40",.16,.58)}
FINISH.update({
    "ashwood":("AA7141",.02,.37),"saddle":("815337",.03,.34),"waxcream":("ECD18C",.14,.47),
    "gloveheel":("AC9074",.02,.34),"glovepalm":("BFAC91",.01,.36),
    "gloveback":("547475",.02,.33),"binding":("353E3F",.05,.32),
    "bluedsteel":("434749",.78,.53),"tempered":("676760",.79,.61),"filed":("B7B6A3",.82,.70),
    "bottlecoat":("294C47",.45,.49),"thread":("BE925E",.03,.30)})

FINISH.update({
    "marine":("184553",.47,.655),"signalred":("D9472E",.21,.555),
    "verdigris":("247F75",.44,.491),"shellac":("8B4F27",.15,.505),
    "lapis":("338D97",.38,.632),"gilt":("FDC35C",.61,.737)})
for i in range(5): FINISH["charge"+str(i)]=("3B443F",.071+.055*i,.922)

# Detail coordinates stay in the model's rest pose, including on the animated crew.
DETAIL_GROUPS=(
    {"ashwood"},
    {"leather","saddle","seam","glovepalm","gloveheel","boot","webbing","strap"},
    {"edge","steel","filed","gunmetal","copper","brass","rivets","lagoon","turquoise","hatgold","orange"},
    {"cloth","denim","gloveback","binding","canvas","trouser","trouserpanel","coatyoke","fieldcoat","coatshadow"},
    {"bluedsteel","tempered"},{"bottlecoat","marine","verdigris","signalred","lapis"})

def export_grain():
    """Four seamless monochrome surfaces in one linear RGBA sample, at a 12 cm repeat."""
    import numpy as np
    side=256
    rng=np.random.default_rng(1284)
    y,x=np.mgrid[0:side,0:side]*2*math.pi/side
    def grain(freq_x,freq_y,terms):
        waves=np.zeros_like(x)
        for _ in range(terms):
            waves+=np.sin(rng.integers(1,freq_x+1)*x+rng.integers(-freq_y,freq_y+1)*y+rng.uniform(0,2*math.pi))
        return waves/math.sqrt(terms)
    fibre=18*x+.70*np.sin(2*y+x)+.31*np.sin(5*y-3*x)
    wood=.57+.13*np.sin(fibre)+.075*np.sin(fibre*2)+.051*grain(45,5,11)+.04*grain(6,2,6)
    pores=grain(34,28,21)
    hide=.56+.065*grain(8,7,9)+.066*pores-.22*np.exp(-np.square(3*pores))
    brushed=.53+.11*grain(3,60,24)+.042*grain(9,8,7)
    twill=.51+.130*np.sin(45*x)*np.sin(45*y)+.115*np.cos(23*x-23*y)+.03*grain(7,8,15)
    def chunk(tag,body):
        return struct.pack('>I',len(body))+tag+body+struct.pack('>I',zlib.crc32(tag+body))
    def packed(name,channels):
        data=(np.clip(np.stack(channels,axis=-1),0,1)*255).astype('uint8')
        rows=b''.join(b'\x00'+row.tobytes() for row in data)
        (OUT/(name+".png")).write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>2I5B',side,side,8,6,0,0,0))+
            chunk(b'IDAT',zlib.compress(rows,9))+chunk(b'IEND',b''))
    packed("WorkshopGrain",(wood,hide,brushed,twill))
    # Fine tool marks have a direction; rim chips and oxidized islands break up the larger planes.
    scuffs=np.zeros_like(x)
    for _ in range(72):
        dx=(x-rng.uniform(0,2*PI)+PI)%(2*PI)-PI;dy=(y-rng.uniform(0,2*PI)+PI)%(2*PI)-PI
        angle=rng.normal(.93,.41)
        along=dx*np.cos(angle)+dy*np.sin(angle);across=dy*np.cos(angle)-dx*np.sin(angle)
        mark=np.exp(-np.square(along/rng.uniform(.09,.55))**2-np.square((across+.025*along**2)/rng.uniform(.010,.022)))
        scuffs=np.maximum(scuffs,mark*rng.uniform(.48,1))
    oxidation=grain(5,5,14)+.46*grain(23,21,17)+.17*grain(83,77,13)
    chips=np.clip((oxidation-1.42)*2.6,0,1)
    rubbed=np.clip(.44+.24*grain(3,3,11)+.13*grain(14,11,7),0,1)
    pits=np.clip((.65*oxidation+grain(64,58,18)-1.30)*1.8,0,1)
    packed("MetalWear",(scuffs,chips,rubbed,pits))


def linear(x):
    x=int(x,16)/255
    return x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4


def swatch(code):
    return tuple(linear(code[i:i+2]) for i in (0,2,4))


def p(x,y,z):
    return Vector((x,z,y))


def setup(o,name,material):
    o.name=name
    mat=bpy.data.materials.get(material)
    if mat is None:
        rgb,metal,gloss=FINISH[material]
        mat=bpy.data.materials.new(material)
        mat.diffuse_color=(*swatch(rgb),1)
        mat.metallic=metal;mat.roughness=1-gloss
    o.data.materials.append(mat)
    return o


def rounded(o,radius,segments=3):
    if radius>0:
        mod=o.modifiers.new("Rolled edge","BEVEL")
        mod.width=radius;mod.segments=segments;mod.harden_normals=True
        mod.affect="EDGES"
        weighted=o.modifiers.new("Face-weighted finish","WEIGHTED_NORMAL");weighted.keep_sharp=True
    return o


def block(name,center,size,mat,bevel=.004):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p(*center))
    o=setup(bpy.context.object,name,mat)
    o.dimensions=p(*size);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    return rounded(o,bevel)


def shell(name,rings,mat,sides=24,power=2,axis="z",hard=False):
    # Each ring specifies axial station, two transverse centre offsets and radii.
    verts=[];faces=[]
    def signed(v):return math.copysign(abs(v)**(2/power),v)
    for s,u,v,a,b in rings:
        for i in range(sides):
            angle=2*PI*i/sides
            x=u+a*signed(math.cos(angle));y=v+b*signed(math.sin(angle))
            verts.append((x,y,s) if axis=="z" else (x,s,y) if axis=="y" else (s,y,x))
    faces.append(tuple(reversed(range(sides))))
    for j in range(len(rings)-1):
        for i in range(sides):
            a=j*sides+i;b=j*sides+(i+1)%sides
            faces.append((a,b,b+sides,a+sides))
    faces.append(tuple(range(len(verts)-sides,len(verts))))
    return mesh(name,verts,faces,mat,not hard)


def mesh(name,verts,faces,mat,smooth=False):
    m=bpy.data.meshes.new(name);m.from_pydata([p(*v) for v in verts],[],faces);m.update()
    bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(m);bm.free()
    o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);setup(o,name,mat)
    for f in m.polygons:f.use_smooth=smooth
    return o


def tube(name,a,b,r,material,r2=None,n=20,bevel=.001):
    start,end=p(*a),p(*b);d=end-start
    bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=r,radius2=r if r2 is None else r2,depth=d.length,location=(start+end)*.5)
    o=setup(bpy.context.object,name,material);o.rotation_euler=d.to_track_quat("Z","Y").to_euler()
    for f in o.data.polygons:f.use_smooth=len(f.vertices)==4
    return rounded(o,bevel,2)


def hose(name,xyz,r,mat,bevel_res=2):
    curve=bpy.data.curves.new(name,"CURVE");curve.dimensions="3D"
    curve.resolution_u=5;curve.bevel_depth=r;curve.bevel_resolution=bevel_res;curve.use_fill_caps=True
    s=curve.splines.new("BEZIER");s.bezier_points.add(len(xyz)-1)
    for point,pos in zip(s.bezier_points,xyz):
        point.co=p(*pos);point.handle_left_type=point.handle_right_type="AUTO"
    o=bpy.data.objects.new(name,curve);bpy.context.collection.objects.link(o);return setup(o,name,mat)


def oval(name,center,radii,mat):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=12,location=p(*center))
    o=setup(bpy.context.object,name,mat);o.scale=p(*radii)
    for f in o.data.polygons:f.use_smooth=True
    return o


def legend(text,x,y,z,size,mat):
    curve=bpy.data.curves.new(text,"FONT");curve.body=text;curve.align_x="CENTER";curve.align_y="CENTER"
    curve.size=size;curve.extrude=.00015;curve.resolution_u=3
    o=bpy.data.objects.new(text,curve);bpy.context.collection.objects.link(o);o.location=p(x,y,z)
    return setup(o,text,mat)


def bolt(x,y,z,r=.006):
    tube("Counterbore",(x,y-.001,z),(x,y+.0004,z),r*1.32,"night",n=16)
    tube("Slotted fastener",(x,y+.0004,z),(x,y+.0022,z),r,"brass",n=12,bevel=.0004)
    o=block("Slot",(x,y+.0024,z),(r*1.13,.0005,r*.23),"gunmetal",.00025);o.rotation_euler.z=.49


def grip(length=.20,mat="ashwood"):
    shell("Turned handle",[(z,0,0,rx,ry) for z,rx,ry in [
        (-.038,.017,.016),(-.036,.022,.021),(-.030,.025,.024),(-.015,.024,.026),
        (.045,.027,.028),(min(.083,length-.030),.024,.025),(length-.020,.022,.022),(length,.019,.019)]],mat,power=2.4)
    for z in (-.027,-.019,.052,.065,.078):
        if z+.0035>=length-.023:break
        width=.0254 if z<0 else .027
        shell("Rondelle",[(z,0,0,width,width*.93),(z+.0035,0,0,width,width*.93)],"saddle" if mat=="ashwood" else "rubber")
    tube("Ferrule",(0,0,length-.023),(0,0,length+.003),.023,"brass",r2=.021)


def prism(name,contour,base,top,mat,bevel=.002):
    n=len(contour);verts=[(x,y,z) for y in (base,top) for x,z in contour]
    faces=[tuple(reversed(range(n))),tuple(range(n,2*n))]
    faces.extend((i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n))
    return rounded(mesh(name,verts,faces,mat),bevel)


def knife():
    grip(.095)
    shell("Blade bolster",[(.080,0,0,.020,.019),(.092,0,.002,.025,.017),
          (.101,0,.003,.026,.011)],"brass",power=2.7)
    edge=[(-.023,.081),(.024,.081),(.030,.109),(.052,.126),(.048,.205),(.038,.235),
          (-.075,.209),(-.066,.165),(-.031,.127)]
    prism("Tempered palette knife",edge,-.0055,.003,"tempered",.0018)
    prism("Honed working edge",[(-.072,.194),(.043,.219),(.038,.235),(-.075,.209)],.003,.0041,"filed",.00045)
    prism("Hammered tang",[(-.018,.089),(.017,.089),(.019,.122),(.009,.144),(-.008,.138)],
          .003,.0078,"bluedsteel",.0015)
    for z in (.104,.121):bolt(.003,.008,z,.0037)
    prism("Dark enamel shoulder",[(-.031,.126),(-.012,.133),(-.005,.148),
          (.011,.132),(.048,.128),(.038,.152),(.016,.162),(-.022,.158),(-.055,.149)],.003,.0056,"marine",.0012)
    hose("Bright inset",[(-.054,.0055,.15),(-.019,.0055,.16),(.013,.0055,.164),(.037,.0055,.155)],.00121,"gilt",1)
    for x in (-.033,.030):bolt(x,.0057,.144,.0033)
    for i in range(5):
        x=-.019+i*.009
        block("Temper window",(x,.00635,.148+x*.128),(.0061,.0017,.008),"charge"+str(i),.00065)
    legend("W M",-.014,.00335,.182,.014,"gunmetal")
    for z in (.063,.071):
        tube("Hilt binding",(0,0,z),(0,0,z+.004),.022,"verdigris",n=18,bevel=.00065)


def scraper():
    grip(.13)
    shell("Forged blade shoulder",[(.129,0,0,.018,.013),(.157,0,.007,.021,.011),
        (.195,0,.017,.047,.007),(.214,0,.019,.084,.007)],"gunmetal",power=3.8)
    outline=[(-.086,.204),(.086,.204),(.104,.218),(.118,.280),(.108,.293),(-.110,.293),(-.119,.283),(-.102,.221)]
    prism("Spring steel scraper",outline,.009,.014,"tempered",.0025)
    prism("Sharpened lip",[(-.119,.276),(.118,.276),(.108,.293),(-.11,.293)],.014,.0148,"filed",.0003)
    block("Clamping bar",(0,.023,.22),(.188,.018,.035),"signalred",.007)
    for s in (-1,1):
        hose("Spring inlay",[(s*.017,.020,.163),(s*.039,.023,.193),(s*.077,.026,.209)],.0035,"brass",1)
        for i in range(3):
            x=.041+.013*i
            hose("Polished lands",[(s*x,.01505,.231),(s*(x+.013),.01505,.261)],.0016,"filed",1)
    block("Carriage indicator",(0,.0159,.248),(.072,.004,.014),"marine",.002)
    for i in range(5):
        block("Power segment",((i-2)*.0123,.0186,.248),(.008,.002,.0066),"charge"+str(i),.001)
    block("Maker plaque",(0,.0321,.22),(.066,.0012,.021),"brass",.001)
    legend("W M   /   02",0,.0329,.22,.0092,"night")
    for x in (-.076,.076):bolt(x,.032,.22)


def scoop():
    grip(.20,"ashwood")
    tube("Hardwood shaft",(0,0,.197),(0,.016,.325),.02,"ashwood",r2=.017)
    tube("Socket",(0,.016,.288),(0,.012,.352),.025,"bluedsteel",r2=.026)
    tube("Socket collar",(0,.016,.284),(0,.016,.295),.0255,"brass",r2=.0255)
    for n in range(3):
        tube("Lacquered shaft",(0,.010+.001*n,.239+.011*n),(0,.011+.001*n,.248+.011*n),
             .0204,"marine" if n!=1 else "signalred",n=18,bevel=.0009)
    handle=set(bpy.context.scene.objects)
    # A pressed, doubly curved bowl with a rolled rim and a bright replaceable toe.
    width_z=[(.288,.038,.020),(.307,.074,.023),(.332,.106,.019),(.395,.125,.003),
             (.454,.134,-.006),(.481,.130,-.006),(.497,.122,-.003),(.514,.101,.001)]
    def bowl_height(x,z):
        i=next((i for i in range(len(width_z)-1) if z<=width_z[i+1][0]),len(width_z)-2)
        a,b=width_z[i:i+2];t=max(0,min(1,(z-a[0])/(b[0]-a[0])))
        w=(1-t)*a[1]+t*b[1]
        return (1-t)*a[2]+t*b[2]+.043*abs(x/w)**2.5
    def toe(z,k):
        return z+max(0,(z-.454)/(.514-.454))*.038*(1-k*k)
    verts=[];faces=[];steps=16
    for side in (0,1):
        for z,w,base in width_z:
            for i in range(steps+1):
                k=i/steps*2-1
                verts.append((w*k,base+.043*abs(k)**2.5-.008*side,toe(z,k)))
    row=steps+1;layer=row*len(width_z)
    for side in (0,1):
        for j in range(len(width_z)-1):
            for i in range(steps):
                a=side*layer+j*row+i;faces.append((a,a+1,a+row+1,a+row))
    rim=list(range(row))+[j*row+steps for j in range(1,len(width_z))]+list(range(layer-2,layer-row-1,-1))+[j*row for j in range(len(width_z)-2,0,-1)]
    for i,a in enumerate(rim):
        b=rim[(i+1)%len(rim)];faces.append((a,b,b+layer,a+layer))
    bowl=mesh("Forged spade with worn cutting shoe",verts,faces,"bluedsteel",True)
    # Assign the two wear zones directly on the solid. A thin overlay disappears with backface culling.
    for mat in ("tempered","filed"):
        setup(bowl,bowl.name,mat)
    for face in bowl.data.polygons:
        ring=min((v%layer)//row for v in face.vertices)
        face.material_index=2 if ring>=6 else 1 if ring==5 else 0
    for side in (-1,1):
        hose("Rolled rim",[(w*side,y+.043,z) for z,w,y in width_z[:6]],.0048,"brass")
        hose("Hand finished bead",[(w*.81*side,bowl_height(w*.81*side,z)+.001,z) for z,w,y in width_z[1:7]],.0062,"verdigris")
        for z,w,y in width_z[1:6]:
            bolt(w*.81*side,bowl_height(w*.81*side,z)+.004,z,.0038)
    for i in range(5):
        x=(i-2)*.0102
        block("Load window",(x,.0272,.341),(.007,.005,.0064),"charge"+str(i),.001)
    hose("Cutting lip",[(.101*k/8,.001+.043*abs(k/8)**2.5,toe(.514,k/8)) for k in range(-8,9)],.0024,"filed")
    for x in (-.062,0,.062):
        hose("Pressed flute",[(dx,bowl_height(dx,z)+.0015,z) for dx,z in
             [(x*.52,.326),(x,.370),(x,.422),(x*.98,.463)]],.0032,"tempered")
    prism("Pressed socket shield",[(-.024,.312),(.024,.312),(.026,.353),(0,.376),(-.026,.353)],.016,.025,"bluedsteel",.002)
    for x in (-.015,.015):bolt(x,.025,.332,.0038)
    prism("Gilded registration mark",[(0,.346),(.006,.353),(0,.362),(-.006,.353)],.0252,.026,"brass",.0003)
    # The visibly dished shovel has a cranked socket, like the lifting angle of a coal scoop.
    # Rotate only the presswork about its actual joint with the shaft.
    bpy.context.view_layer.update()
    pivot=p(0,.016,.315)
    crank=Matrix.Translation(pivot) @ Matrix.Rotation(math.radians(26),4,'X') @ Matrix.Translation(-pivot)
    for part in set(bpy.context.scene.objects)-handle:part.matrix_world=crank @ part.matrix_world


def lighter():
    rings=[(-.057,.036,.026),(-.052,.043,.030),(-.034,.046,.030),(.054,.046,.030),(.068,.041,.029)]
    shell("Spun brass body",[(y,0,0,rx,rz) for y,rx,rz in rings],"brass",axis="y",power=4.5)
    shell("Worn enamel wrapper",[(-.049,0,0,.0434,.0307),(-.033,0,0,.0466,.0307),
          (.044,0,0,.0466,.0307),(.050,0,0,.0464,.0306)],"bottlecoat",axis="y",power=4.5)
    shell("Upper lip",[(.052,0,0,.0468,.0308),(.058,0,0,.0466,.0306)],"brass",axis="y",power=4.5)
    for s in (-1,1):
        hose("Exposed case corner",[(s*.038,-.049,-.0215),(s*.040,-.036,-.024),
            (s*.040,.026,-.024),(s*.040,.050,-.0235)],.0019,"brass",1)
    block("Windguard",(0,.084,.006),(.064,.034,.041),"brass",.007)
    for x in (-.03,.03):
        for z in (-.005,.007,.019):
            tube("Vent",(x,.087,z),(x+math.copysign(.002,x),.087,z),.0038,"gunmetal",n=12)
    for y in (.078,.090):
        for x in (-.012,.003,.018):
            tube("Burner screen aperture",(x,y,-.014),(x,y,-.016),.0039,"gunmetal",n=12,bevel=.0003)
    tube("Striker wheel",(-.035,.101,-.013),(-.015,.101,-.013),.016,"gunmetal",n=24)
    for i in range(13):
        a=i*2*PI/13
        tube("Wheel knurl",(-.036,.101+.016*math.cos(a),-.013+.016*math.sin(a)),(-.015,.101+.016*math.cos(a),-.013+.016*math.sin(a)),.0015,"steel",n=6,bevel=0)
    for z in (-.025,-.006,.013):
        tube("Hinge barrel",(.041,.063,z),(.041,.063,z+.014),.006,"brass",n=16)
    # Both sides of the drawn cap share a rolled brass rim. The open lid pivots on the real pin.
    rings=[(.117,.035,.023),(.114,.042,.029),(.108,.045,.031),(.073,.045,.031),
           (.065,.044,.031),(.065,.039,.025),(.074,.039,.026),(.105,.037,.023)]
    lid=shell("Hollow hinged lid",[(y,0,0,a,b) for y,a,b in rings],"brass",sides=32,axis="y",power=4.4)
    setup(lid,lid.name,"bottlecoat");setup(lid,lid.name,"gunmetal")
    for face in lid.data.polygons:
        ring=min(i//32 for i in face.vertices)
        if ring==2:face.material_index=1
        elif ring>=6:face.material_index=2
    pivot=p(.041,.063,0)
    lid.matrix_world=Matrix.Translation(pivot) @ Matrix.Rotation(math.radians(116),4,"Y") @ Matrix.Translation(-pivot)
    block("Igniter button",(-.025,.060,-.026),(.029,.009,.019),"rubber",.004)
    tube("Braided wick",(.012,.098,.008),(.012,.110,.008),.006,"rubber",r2=.004,n=12)
    for i in range(2):block("Case fluting",(0,-.040+i*.007,-.031),(.054,.0018,.0018),"brass",.0007)
    block("Maker cartouche",(0,.029,-.0303),(.056,.026,.004),"brass",.003)
    block("Enamel inlay",(0,.030,-.0328),(.049,.021,.002),"bottlecoat",.002)
    for i in range(3):
        x=-.012+i*.011
        hose("Embossed pilot spark",[(x-.004,.026,-.034),(x,.034+i*.001,-.034)],.0014,"paper",1)
    for i in range(5):
        block("Glow glass",((i-2)*.009,.009,-.0314),(.006,.0028,.0022),"charge"+str(i),.00066)
    for x in (-.032,.032):
        tube("Fine stripe",(x,-.033,-.027),(x,.041,-.027),.0025,"copper",n=8)
    shell("Auburn band",[(.041,0,0,.048,.032),(.047,0,0,.048,.032)],"signalred",axis="y",power=4.5)


def gauge(x,y,z,r):
    tube("Instrument bezel",(x,y-.01,z),(x,y,z),r,"brass",n=32)
    tube("Gauge face",(x,y,z),(x,y+.001,z),r*.86,"paper",n=32,bevel=0)
    for j in range(9):
        a=(-135+j*33.75)*PI/180
        tube("Graduation",(x+math.sin(a)*r*.62,y+.0017,z+math.cos(a)*r*.62),(x+math.sin(a)*r*.78,y+.0017,z+math.cos(a)*r*.78),r*.026,"orange" if j>=7 else "night",n=6,bevel=0)
    tube("Dial indicator",(x-r*.08,y+.002,z-r*.13),(x+r*.36,y+.002,z+r*.53),r*.047,"orange",n=8,bevel=0)
    tube("Dial centre",(x,y+.0018,z),(x,y+.003,z),r*.076,"night",n=10)


def hot_scraper():
    grip(.116,"rubber")
    shell("Die-cast heater shell",[(.094,0,.009,.032,.035),(.114,0,.017,.047,.043),(.153,0,.025,.053,.044),
         (.210,0,.026,.052,.040),(.232,0,.02,.042,.031)],"lagoon",power=3.6)
    gauge(.002,.070,.17,.027)
    for i in range(4):
        tube("Heat sink",(0,.019,.211+i*.013),(0,.019,.218+i*.013),.045-i*.002,"gunmetal",n=26)
    shell("Sealed heating head",[(.247,0,.014,.034,.024),(.281,0,.014,.066,.020),
          (.311,0,.019,.094,.013)],"copper",power=3.5)
    prism("Heated sole",[(-.089,.295),(.089,.295),(.119,.356),(.105,.377),(-.104,.377),(-.119,.357)],.001,.014,"steel",.0035)
    block("Warmth indicator",(0,.017,.350),(.184,.004,.005),"ember",.002)
    hose("Braided return",[(-.035,.019,.119),(-.062,-.009,.114),(-.067,-.021,.168),(-.059,-.004,.216),(-.035,.008,.253)],.006,"rubber")
    for x in (-.037,.037):bolt(x,.048,.137,.004)
    for i in range(5):
        x=(i-2)*.027
        block("Heat transfer",(x,.016,.329),(.024,.003,.022),"marine",.003)
        block("Enamel segment",(x,.018,.326),(.017,.002,.008),"charge"+str(i),.001)
    for s in (-1,1):
        hose("Copper tracing",[(s*.042,.038,.117),(s*.050,.048,.17),(s*.039,.061,.205)],
             .004,"brass",1)
        tube("Heat manifold",(s*.043,.037,.277),(s*.08,.031,.315),.006,"copper",n=12)


def lance():
    # Fictional broad wax applicator. A cast body, inspection dial and flared diffuser distinguish it at arm's length.
    grip(.129,"rubber")
    shell("Heat applicator body",[(.077,0,.016,.037,.039),(.107,0,.033,.054,.056),(.137,0,.046,.059,.058),
         (.202,0,.047,.057,.052),(.235,0,.048,.043,.037)],"orange",power=3)
    gauge(0,.108,.148,.032)
    block("Model plaque",(0,.092,.194),(.066,.006,.021),"night",.004)
    legend("WX  06",0,.0955,.194,.011,"paper")
    hose("Heat guard",[(-.047,.034,.098),(-.080,.010,.101),(-.084,-.017,.175),(-.073,.002,.233),(-.040,.034,.25)],.007,"brass")
    tube("Ceramic core",(0,.049,.227),(0,.056,.375),.035,"paper",r2=.029)
    for i in range(6):
        tube("Cooling collar",(0,.049+i*.001,.235+i*.021),(0,.049+i*.001,.242+i*.021),.043-i*.001,"gunmetal",n=30)
    shell("Flared diffuser",[(.352,0,.054,.036,.034),(.381,0,.054,.043,.039),(.437,0,.058,.078,.045),
        (.452,0,.060,.082,.045)],"lagoon",power=2.7)
    shell("Terminal rim",[(.443,0,.059,.081,.045),(.454,0,.060,.084,.047),(.461,0,.061,.082,.045)],"brass",power=2.7)
    shell("Ceramic grid",[(.460,0,.061,.076,.039),(.463,0,.061,.075,.038)],"gunmetal",power=2.7)
    for i in range(-4,5):
        u=i*.014; h=.030*(1-(abs(i)/5)**2)**.5
        block("Diffuser vane",(u,.061,.464),(.004,2*h,.006),"copper",.0015)
    for s in (-1,1):
        hose("Alignment rail",[(s*.047,.064,.191),(s*.05,.078,.243),(s*.043,.084,.34),(s*.035,.080,.397)],.004,"steel")
        hose("Warm circuit",[(s*.041,.091,.149),(s*.054,.073,.202),(s*.046,.054,.22),(s*.042,.036,.224)],.004,"brass",1)
        for j in range(3):
            tube("Casing rivet",(s*.053,.05,.134+.026*j),(s*.062,.05,.134+.026*j),.006,"gunmetal",n=9)
    shell("Diffuser shoulder",[(.399,0,.055,.057,.044),(.411,0,.058,.068,.046)],"brass",power=2.7)
    for i in range(5):
        block("Sensor",((i-2)*.011,.0906,.21),(.0076,.005,.0067),"charge"+str(i),.0015)


def finger(name,points,mat,across_axis=(0,0,1)):
    # A tapered elliptical sweep follows the finger from knuckle to a closed, rounded tip.
    verts=[]; faces=[]; n=10
    for i,(center,width,height) in enumerate(points):
        tangent=(Vector(points[min(i+1,len(points)-1)][0])-Vector(points[max(i-1,0)][0])).normalized()
        across=Vector(across_axis)
        if abs(tangent.dot(across))>.90:across=Vector((0,1,0))
        up=tangent.cross(across).normalized();across=up.cross(tangent).normalized()
        for j in range(n):
            angle=j*2*PI/n
            verts.append(tuple(Vector(center)+math.cos(angle)*width*across+math.sin(angle)*height*up))
    for i in range(len(points)-1):
        for j in range(n):
            a=i*n+j;b=i*n+(j+1)%n;faces.append((a,b,b+n,a+n))
    faces.extend([tuple(range(n)),tuple(range(len(verts)-n,len(verts)))])
    return mesh(name,verts,faces,mat,True)


def glove(upright=False):
    # The loose work jacket gathers above a short rib-knit wrist. Its folds lean towards the elbow.
    shell("Gathered jacket sleeve", [
        (-.56,.160,-.133,.078,.069),(-.32,.113,-.084,.071,.061),
        (-.253,.095,-.066,.061,.052),(-.226,.099,-.064,.070,.057),
        (-.208,.091,-.057,.069,.055),(-.185,.084,-.057,.054,.044),
        (-.168,.080,-.045,.063,.050),(-.151,.074,-.039,.056,.046),
        (-.140,.068,-.037,.051,.041),(-.127,.064,-.034,.046,.037)],
        "cloth",sides=24,power=2.2)
    cuff=[]
    for i in range(25):
        t=i/24
        rib=.0015*math.sin(math.pi*i/3)**2
        cuff.append((-.143+.050*t,.068-.024*t,-.037+.024*t,
                     .051-.015*t+rib,.040-.010*t+rib))
    shell("Rib-knit wrist",cuff,"binding",sides=28,power=2.25)
    shell("Leather turnback",[(-.107,.051,-.020,.044,.035),(-.103,.050,-.018,.044,.036),
          (-.090,.044,-.011,.041,.035),(-.086,.043,-.010,.038,.033)],
          "saddle",sides=32,power=2.32)
    shell("Cuff seam",[(-.094,.046,-.013,.044,.036),(-.092,.045,-.012,.043,.036)],
          "stitch",sides=32,power=2.32)
    import sys
    sys.path.insert(0,str(Path(__file__).resolve().parent))
    import Handschuhe
    Handschuhe.build(sys.modules[__name__],"box" if upright else "shaft",True)
    # Hand-wound leather cuff with a small five-window flywheel gauge. It follows
    # the sleeve, including when a second hand reaches for the furnace scoop.
    stations=[(-.182,.084,-.056,.059,.049),(-.175,.083,-.052,.064,.052),
              (-.143,.069,-.038,.057,.047),(-.139,.067,-.036,.055,.045)]
    shell("Flywheel strap",stations,"saddle",sides=32,power=2.27)
    for idx in (1,2):
        z,x,y,w,h=stations[idx]
        shell("Golden seam",[(z+d,x,y,w+.0015,h+.002) for d in (-.0016,.0016)],"stitch",32,power=2.29)
    center=(.055,.003,-.158)
    watch=set(bpy.context.scene.objects)
    block("Charge bezel",center,(.069,.018,.038),"brass",.006)
    block("Charge face",(.055,.014,-.158),(.060,.008,.032),"marine",.004)
    for i in range(5):
        block("Resin cell",(.055+(i-2)*.0104,.019,-.158),(.0067,.0048,.018),"charge"+str(i),.0018)
    bpy.context.view_layer.update()
    pivot=p(*center)
    orient=Matrix.Translation(pivot) @ Matrix.Rotation(.368,4,'Y') @ Matrix.Rotation(.289,4,'X') @ Matrix.Translation(-pivot)
    for part in set(bpy.context.scene.objects)-watch:part.matrix_world=orient @ part.matrix_world
    for j in range(2):
        z=-.252-.011*j
        shell("Reflective cuff",[(z+d,.098,-.067,.064+j*.0015,.055) for d in (-.0033,.0033)],"stitch" if j else "binding",32,power=2.251)


GLOVE_DYES={"cloth":(.75,.75,.75,.2)}

def export_hand_poses():
    import sys
    import Handschuhe
    for name,key in [("OpenPalm","open"),("ShankGrip","shaft"),("CaseGrip","box")]:
        bpy.ops.object.select_all(action="SELECT");bpy.ops.object.delete(use_global=False)
        Handschuhe.build(sys.modules[__name__],key)
        finish(name)


def patina(m,glove=None):
    """Short-range occlusion on the clothing folds and poured wax.
    Deterministic cosine-weighted rays, baked before FBX export. No runtime
    screen-space noise when zooming or drawing small portrait tiles.
    """
    from mathutils.bvhtree import BVHTree
    vertices=[v.co.copy() for v in m.vertices]
    faces=[tuple(f.vertices) for f in m.polygons]
    if glove:
        import Handschuhe
        Handschuhe.grip_shadow(glove,p,vertices,faces)
    reach=.056 if glove else .083
    tree=BVHTree.FromPolygons(vertices,faces)
    rays=[]
    for j in range(24):
        r=((j+.5)/24)**.5
        a=j*2.39996323
        rays.append((math.cos(a)*r,math.sin(a)*r,math.sqrt(1-r*r)))
    values=[]
    for v in m.vertices:
        normal=v.normal.copy()
        if normal.length_squared<.5:
            values.append(0.)
            continue
        tangent=normal.orthogonal().normalized()
        cross=normal.cross(tangent)
        at=v.co+normal*(.00048 if glove else .0014)
        occlusion=0.
        for x,y,z in rays:
            length=tree.ray_cast(at,tangent*x+cross*y+normal*z,reach)[3]
            if length is not None:occlusion+=1.-length/reach
        values.append(occlusion/len(rays))
    # A gentle blur follows the mesh and never bleeds onto neighbouring pieces.
    total=[v*4. for v in values]; count=[4]*len(values)
    for edge in m.edges:
        a,b=edge.vertices
        total[a]+=values[b];total[b]+=values[a];count[a]+=1;count[b]+=1
    return [s/c for s,c in zip(total,count)]

def finish(name, bind=None, dyes=None):
    parts=[o for o in bpy.context.scene.objects if o.type in {"MESH","FONT","CURVE"}]
    bpy.ops.object.select_all(action="DESELECT")
    for o in parts:o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.convert(target="MESH")
    if bind: bind.prepare_weights(list(bpy.context.selected_objects))
    bpy.ops.object.join()
    model=bpy.context.object;model.name=name
    bpy.context.scene.cursor.location=(0,0,0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR");bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    m=model.data;m.name=name
    glove=name if name in {"GloveSleeve","LighterGlove","OpenPalm","ShankGrip","CaseGrip"} else None
    shade=patina(m,glove) if glove or name.startswith("Operator") else None
    if m.color_attributes.get("Finish"):m.color_attributes.remove(m.color_attributes["Finish"])
    attr=m.color_attributes.new(name="Finish",type="BYTE_COLOR",domain="CORNER");m.color_attributes.active_color=attr
    while len(m.uv_layers):m.uv_layers.remove(m.uv_layers[0])
    m.uv_layers.new(name="FinishParameters")
    detailed=name in {"BenchKnife","DrawScraper","WaxScoop","PilotLighter","ThermalScraper","MeltLance",
                      "GloveSleeve","LighterGlove","OpenPalm","ShankGrip","CaseGrip"} or name.startswith("Operator")
    if detailed:
        m.uv_layers.new(name="SurfaceCoordinates",do_init=False)
        m.uv_layers.new(name="SurfaceFinish",do_init=False)
    uv=m.uv_layers["FinishParameters"]
    attr=m.color_attributes["Finish"]
    for f in m.polygons:
        mat=m.materials[f.material_index];rgb,metal,gloss=FINISH[mat.name]
        if detailed:
            group=next((k for k,mats in enumerate(DETAIL_GROUPS) if mat.name in mats),-1)
            axis=max(range(3),key=lambda j:abs(f.normal[j]))
            u,v=((2,1),(0,2),(0,1))[axis]
            weight=(.62,.49,.34,.39,.61,.45)[group] if group>=0 else 0
            if mat.name in {"glovepalm","gloveheel","buckskin","brindle","chamois","edgehide"}:weight*=.34
        for index in f.loop_indices:
            tint=(*swatch(rgb),1) if not dyes or mat.name not in dyes else dyes[mat.name]
            if shade is not None and mat.name not in {"glint","wickspark","flamecore","pupil","eyering","eyecream"}:
                dark=shade[m.loops[index].vertex_index]
                amount=.71 if glove else .37 if tint[3]==.4 else .61 if tint[3]==.6 else .49
                tint=(*(c*(1-amount*dark) for c in tint[:3]),tint[3])
            attr.data[index].color=tint
            uv.data[index].uv=(metal,gloss)
            if detailed:
                pos=m.vertices[m.loops[index].vertex_index].co
                m.uv_layers[1].data[index].uv=(pos[u]*8,pos[v]*8)
                m.uv_layers[2].data[index].uv=(max(0,group),weight)
    m.materials.clear()
    for f in m.polygons:f.material_index=0
    bpy.ops.object.select_all(action="DESELECT");model.select_set(True)
    if bind: bind.attach(model)
    # Four calibration points preserve the artist's grip/feet pivot across FBX import conventions.
    for label,location in [("WaxPivot",(0,0,0)),("WaxForward",(0,0,.1)),("WaxUp",(0,.1,0)),("WaxRight",(.1,0,0))]:
        o=bpy.data.objects.new(label,None);bpy.context.collection.objects.link(o);o.location=p(*location);o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+".fbx")),use_selection=True,object_types={"MESH","EMPTY","ARMATURE"},
        use_mesh_modifiers=True,mesh_smooth_type="FACE",colors_type="LINEAR",prioritize_active_color=True,
        axis_forward="-Z",axis_up="Y",bake_space_transform=True,apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",add_leaf_bones=False,bake_anim=False,path_mode="STRIP")
    print(name,"vertices",len(m.vertices),"polygons",len(m.polygons))


if __name__=="__main__":
    if "--mesh-only" not in __import__("sys").argv: export_grain()
    for name,build in [("BenchKnife",knife),("DrawScraper",scraper),("WaxScoop",scoop),("PilotLighter",lighter),
                       ("ThermalScraper",hot_scraper),("MeltLance",lance),("GloveSleeve",glove),
                       ("LighterGlove",lambda:glove(True))]:
        if "--gloves-only" in __import__("sys").argv and name not in ("GloveSleeve","LighterGlove"): continue
        bpy.ops.object.select_all(action="SELECT");bpy.ops.object.delete(use_global=False)
        build();finish(name,dyes=GLOVE_DYES if name in ("GloveSleeve","LighterGlove") else None)
    export_hand_poses()
