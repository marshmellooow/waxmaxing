"""Blender source for two enamel arcade cabinets and their independent moving parts."""
import math
import sys
from pathlib import Path
import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from FoundryModels import art, block, tube, disk, hose, lathe

art.FINISH.update({"berry":("8C3844",.32,.56),"cherry":("BD5452",.28,.59),
                   "ivory":("F5D89B",.13,.52),"ochre":("E8AD51",.51,.65),
                   "aqua":("78B9AB",.24,.56),"umber":("4C3232",.19,.39)})


def plaque(word, x,y,z, size, material):
    label=art.legend(word,x,y,z,size,material)
    label.rotation_euler=(math.pi*.5,0,math.pi)
    label.data.extrude=.002
    label.data.bevel_depth=.0007
    label.data.space_character=1.09
    return label


def relief(name,coords,z,thickness,mat):
    count=len(coords)
    verts=[(x,y,depth) for depth in (z-thickness,z) for x,y in coords]
    faces=[tuple(reversed(range(count))),tuple(range(count,2*count))]
    faces.extend((i,(i+1)%count,(i+1)%count+count,i+count) for i in range(count))
    return art.mesh(name,verts,faces,mat)


def crest():
    coords=[(0,.32),(.067,.15),(.145,.024),(.15,-.051),(.113,-.138),(.043,-.174),
            (-.041,-.175),(-.12,-.133),(-.158,-.061),(-.154,.020),(-.083,.143)]
    relief("Amber enamel wax drop",[(x,y+2.418) for x,y in coords],.224,.034,"ochre")
    relief("Ivory glint",[(x*.24-.055,y*.41+2.417) for x,y in coords],.232,.01,"ivory")


def base(paint):
    for x in (-.55,.55):
        for z in (-.29,.29):
            block("Iron foot",(x,.064,z),(.19,.128,.194),"gunmetal",.024)
    block("Lower rolled iron base",(0,.183,0),(1.55,.23,.89),"night",.076)
    block("Toe edging",(0,.22,0),(1.55,.045,.89),"brass",.019)
    block("Cabinet",(0,.64,-.03),(1.37,.86,.76),paint,.072)
    block("Door inset",(0,.63,.354),(1.12,.65,.037),"night",.05)
    block("Stamped door",(0,.64,.377),(1.043,.57,.038),paint,.042)
    for x in (-.46,.46):
        for y in (.406,.863): disk("Countersunk bronze screw",(x,y,.409),.022,.014,"brass",10)
    for j in range(4): block("Coin return fluting",(0,.49+j*.060,.404),(.53-.057*j,.014,.01),"brass",.004)
    block("Mouth of wax cup",(0,.776,.416),(.45,.089,.054),"night",.021)
    block("Burnished lower lip",(0,.726,.45),(.47,.026,.088),"brass",.01)
    block("Work counter",(0,1.02,.005),(1.54,.13,.92),"night",.055)
    block("Rolled front nosing",(0,1.047,.04),(1.56,.045,.90),"brass",.017)
    for x in (-.697,.697):
        disk("Cabinet maker's rosette",(x,1.012,.487),.036,.013,"copper",12)


def slots():
    base("berry")
    block("Wine red enamel belly",(0,1.57,-.077),(1.44,1.08,.69),"berry",.10)
    block("Upper scalloped molding",(0,2.14,-.092),(1.40,.30,.60),"cherry",.105)
    disk("Stepped crown",(0,2.23,-.085),.39,.50,"berry")
    for side in (-1,1):
        for i in range(3):
            h=.07+i*.07
            block("Sunray gallery",(side*(.515-i*.110),2.258+h*.49,-.033),(.131,h,.32),"brass",.021)
        block("Bronze reel pilaster",(side*.649,1.62,.254),(.096,.72,.085),"brass",.025)
        for i in range(3):
            block("Side grille",(side*.708,1.38+i*.095,-.035),(.022,.029,.28),"ochre",.009)
    block("Trommelhaus",(0,1.64,.264),(1.237,.555,.07),"night",.049)
    for x in (-.208,.208):
        block("Divider",(x,1.637,.337),(.035,.462,.112),"brass",.012)
    for py in (1.389,1.902):
        block("Window rolled lip",(0,py,.36),(1.26,.038,.136),"ochre",.017)
    for side in (-1,1):
        relief("Payline arrow",[(side*.687,1.699),(side*.591,1.648),(side*.687,1.598)],.399,.025,"ivory")
    block("Ivory sign rim",(0,2.034,.252),(1.17,.219,.086),"brass",.062)
    block("Maroon sign",(0,2.035,.302),(1.126,.173,.03),"umber",.043)
    plaque("HONIGWALZE",0,2.034,.322,.126,"ivory")
    crest()
    block("Stake register",(0,1.213,.296),(1.11,.193,.055),"umber",.027)
    plaque("DREI GLEICHE   ·   7 FACH",0,1.216,.33,.073,"ivory")
    disk("Lever bearing",(-.745,1.414,.099),.147,.223,"brass")
    for j in range(5):
        a=math.pi*(.14+.18*j)
        disk("Marquee bulb",(math.cos(a)*.31,2.25+math.sin(a)*.314,.185),.038,.042,"ivory",12)


def lever():
    tube("Arched handle",(0,0,0),(0,.51,.10),.035,"brass",n=16)
    tube("Cherry grip stem",(0,.46,.09),(0,.57,.119),.061,"umber",r2=.069,n=16)
    art.oval("Cherry bakelite", (0,.615,.128),(.115,.125,.111),"cherry")
    art.oval("Handle shine",(.035,.659,.215),(.029,.042,.016),"ivory")
    tube("Pivot pin",(-.062,0,0),(.08,0,0),.082,"copper",n=18)


def reel():
    tube("Brass drum",(-.184,0,0),(.184,0,0),.235,"brass",n=32)
    tube("Printed ivory band",(-.162,0,0),(.162,0,0),.239,"ivory",n=32)
    shapes=[
        [(math.sin(i*math.pi/3)*.084,math.cos(i*math.pi/3)*.087) for i in range(6)],
        [(0,.108),(.028,.051),(.062,.004),(.069,-.032),(.048,-.073),(0,-.09),(-.05,-.071),(-.069,-.032),(-.057,.009)],
        [(0,.102),(.084,0),(0,-.102),(-.084,0)],
        [(math.sin(i*math.pi/5)*(.100 if i%2==0 else .041),math.cos(i*math.pi/5)*(.100 if i%2==0 else .041)) for i in range(10)]]
    for i,(s,mat) in enumerate(zip(shapes,["ochre","berry","lagoon","copper"])):
        rim=relief("Champleve surround",[(x*1.13,y*1.13) for x,y in s],.243,.013,"night")
        mark=relief("Stamped lucky symbol",s,.25,.009,mat)
        shine=relief("Handpainted highlight",[(x*.23-.017,y*.34+.012) for x,y in s],.252,.004,"paper")
        # In Blender coordinates the visual front is +Y; raising a symbol is rotation around X.
        for part in (rim,mark,shine): part.matrix_world=Matrix.Rotation(i*math.pi/2,4,"X") @ part.matrix_world


def wheel_case():
    base("lagoon")
    for side in (-1,1):
        hose("Cast wheel stay",[(side*.52,.99,-.16),(side*.65,1.13,-.16),(side*.65,1.52,-.16),
                (side*.55,1.93,-.13),(side*.36,2.24,-.09)],.102,"lagoon")
        for j in range(3):
            block("Rising pinstripe",(side*(.651-j*.082),1.14,.145),(.035,.163+.09*j,.035),"brass",.009)
    disk("Dark outer drum",(0,1.71,.058),.815,.39,"night",48)
    disk("Wheel body turquoise",(0,1.71,.261),.813,.082,"lagoon",48)
    disk("Buffed roulette bezel",(0,1.71,.305),.786,.036,"brass",48)
    disk("Lubricated running clearance",(0,1.71,.333),.755,.029,"night",48)
    for j in range(16):
        a=j*math.tau/16
        disk("Bezel pearl",(.788*math.sin(a),1.71+.788*math.cos(a),.326),.019,.018,"ivory",12)
    block("Pointer support",(0,2.518,.146),(.194,.176,.44),"gunmetal",.042)
    relief("Counterweighted pointer",[(-.085,2.568),(.085,2.568),(.055,2.429),(0,2.368),(-.055,2.429)],.507,.074,"cherry")
    disk("Pointer rivet",(0,2.531,.516),.024,.017,"ochre",12)
    block("Lower sign rim",(0,.871,.419),(.926,.173,.032),"brass",.035)
    block("Lower sign enamel",(0,.874,.438),(.879,.136,.015),"lagoon",.022)
    plaque("DOCHTRAD",0,.874,.452,.096,"ivory")


def wheel():
    disk("Turned brass wheel",(0,0,0),.728,.095,"copper",48)
    amounts=(0,1,0,2,0,1,0,4)
    for j,v in enumerate(amounts):
        a=j*math.pi/4
        angles=[a+math.radians(-22+44*i/6) for i in range(7)]
        outline=[(.696*math.sin(u),.696*math.cos(u)) for u in angles]
        outline+=list(reversed([(.157*math.sin(u),.157*math.cos(u)) for u in angles]))
        relief("Enamel pocket",outline,.058,.016,["night","aqua","berry","ochre"][{0:0,1:1,2:2,4:3}[v]])
        numeral=plaque(str(v),.522*math.sin(a),.522*math.cos(a),.070,.185,"ivory" if v!=4 else "umber")
        bpy.context.view_layer.update()
        pivot=Matrix.Translation(numeral.location)
        numeral.matrix_world=pivot @ Matrix.Rotation(a,4,"Y") @ pivot.inverted() @ numeral.matrix_world
        disk("Rim pin",(.66*math.sin(a),.66*math.cos(a),.067),.024,.031,"brass",10)
    disk("Hub ring",(0,0,.065),.178,.08,"brass")
    disk("Hub enamel",(0,0,.118),.132,.038,"lagoon")
    relief("Foundry compass rose",[(math.sin(i*math.pi/4)*(.10 if i%2==0 else .032),math.cos(i*math.pi/4)*(.10 if i%2==0 else .032)) for i in range(8)],.145,.012,"ivory")
    disk("Porcelain spinner crank",(.252,-.178,.121),.049,.132,"brass",16)
    art.oval("Ivory spinner grip",(.252,-.178,.205),(.064,.064,.072),"ivory")


for name,build in [("Honigwalze",slots),("HonigwalzeHebel",lever),("HonigwalzeTrommel",reel),
                   ("DochtradGehause",wheel_case),("DochtradScheibe",wheel)]:
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    build()
    art.finish(name)
