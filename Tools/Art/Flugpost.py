"""Fips, Rosi and Luma. Animated wing sockets and reliefs for the courier station.
All designs, shapes, palette and engraving are made here. Blender 4.3, +Z forward.
"""
from pathlib import Path
import math
from math import sin,cos,tau,pi,sqrt
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parent))
import WorkerModels as art
from WorkerModels import block, shell, hose, tube, mesh
from FoundryCrew import oval
from Kerzental import wing

art.OUT=art.ROOT/"Assets"/"WaxMaxing"/"Resources"/"Foundry"
art.FINISH.update({
    "pea":("54CEA9",.31,.62),"laguna":("248BAB",.24,.57),"lapis":("214579",.4,.62),
    "malachite":("159C87",.4,.51),"melon":("FA7746",.05,.42),"rose":("D9293C",.14,.62),
    "cherry":("950F30",.11,.55),"cheek":("FF9B64",.02,.37),"sugar":("FFF2CA",.01,.31),
    "indigo":("392759",.13,.53),"orchid":("9B4BA3",.16,.5),"lavender":("C694EA",.07,.58),
    "bloom":("FFCBCE",.06,.47),"straw":("CF7C29",.25,.36),"cloud":("FFD08A",.03,.22),
    "licorice":("2D1A31",.04,.43),"obsidian":("161A29",.16,.78),"choco":("523034",.08,.32),
    "limeglass":("95FFE8",.015,.82),"moonlight":("FFD869",.015,.82),
    "vanilla":("FFF9DC",.015,.82),"frenchblue":("134358",.13,.43),"ivory":("FFE6A5",.014,.52),
    "dapple":("171C33",.09,.32),"flagred":("D84433",.07,.48),"umber":("754026",.046,.33)
})

def face(x,h,z,r,iris="malachite",smile=True):
    for sign in (-1,1):
        cx=x*sign
        oval("Raised surround",(cx,h,z-.001),(r*1.17,r*1.24,r*.66),"sugar",22,13)
        oval("Tea glass",(cx,h,z+r*.187),(r,r*1.09,r*.63),"licorice",24,14)
        oval("Iris",(cx,h,z+r*.367),(r*.87,r*.913,r*.57),iris,20,12)
        oval("Deep pupil",(cx-sign*r*.066,h+r*.08,z+r*.51),(r*.676,r*.794,r*.47),"obsidian",20,12)
        oval("Sunlight",(cx-r*.28,h+r*.44,z+r*.937),(r*.259,r*.265,r*.105),"vanilla",14,8)
        oval("Lamp",(cx+r*.213,h-r*.344,z+r*.977),(r*.093,r*.11,r*.056),"sugar",11,6)
    if smile:
        hose("Ink smile",[(-.022,h-r*1.06,z+.008),(-.012,h-r*1.24,z+.011),
            (0,h-r*1.29,z+.012),(.011,h-r*1.26,z+.011),(.022,h-r*1.05,z+.008)],.0037,"licorice",1)

def feather(name,a,b,w,shade,depth=.009):
    x,y,z=a
    dx,dy,dz=(b[j]-a[j] for j in range(3))
    length=sqrt(dx*dx+dz*dz)
    rings=[]
    for f,width in [(0,.18),(.25,.68),(.62,1),(.83,.77),(.95,.39),(1,.046)]:
        height=w*width
        rings.append((x+dx*f,y+dy*f+sin(pi*f)*.008,z+dz*f,height))
    sides=10
    pts=[]; faces=[]
    for cx,cy,cz,r in rings:
        for i in range(sides):
            k=i*tau/sides
            pts.append((cx+dz/length*r*cos(k),cy+depth*sin(k)*sqrt(r/w),cz-dx/length*r*cos(k)))
    for j in range(len(rings)-1):
        for i in range(sides):
            u=j*sides+i; v=j*sides+(i+1)%sides
            faces.append((u,v,v+sides,u+sides))
    faces.extend([tuple(range(sides)),tuple(range(len(pts)-sides,len(pts)))])
    mesh(name,pts,faces,shade,True)

def swift():
    shell("Kingfisher coat",[(-.205,0,-.05,.012,.022),(-.133,0,-.043,.058,.052),
        (-.038,0,-.014,.088,.096),(.037,0,.005,.093,.083),(.122,0,.019,.063,.065)],"laguna",26)
    oval("Tangerine front",(0,-.044,.034),(.069,.067,.088),"cloud",24,14)
    oval("Crown",(0,.068,.071),(.107,.103,.105),"malachite",26,17)
    oval("Mask",(0,.049,.119),(.097,.075,.065),"sugar",26,14)
    face(.050,.076,.167,.033,"laguna",False)
    shell("Amber beak",[(.154,0,.042,.024,.016),(.183,0,.043,.027,.014),
        (.242,0,.040,.013,.008),(.318,0,.047,.0025,.0016)],"straw",18)
    hose("Fine bill",[(0,.054,.19),(0,.049,.263),(0,.047,.319)],.0036,"lemon",1)
    for s in (-1,1):
        oval("Blush",(s*.075,.029,.155),(.016,.01,.006),"melon",12,6)
        for k in range(3):
            fx=s*(.038-.012*k)
            feather("Crest",(fx,.141,.064),(s*.047,.191+k*.008,-.051-k*.016),.02,
                ("lapis","pea","lemon")[k],.012)
        for i in range(3):
            x=s*(.092-i*.03)
            feather("Forked tail",(s*.017,-.035,-.086),(x,-.081-i*.015,-.301+i*.031),
                .029,("lapis","laguna","pea")[i],.01)
        hose("Toes",[(s*.028,-.076,0),(s*.022,-.131,-.016),(s*.039,-.132,.012)],.006,"choco",1)
    shell("Knotted scarf",[(y,0,.051,r,r*.94) for y,r in [(-.024,.087),(-.016,.103),(.004,.099),(.012,.085)]],"rose",26,2,"y")
    oval("Scarf clasp",(-.064,-.012,.122),(.022,.022,.018),"lemon")
    for x in (-.11,-.066):
        hose("Windblown silk",[(-.061,-.01,.097),(-.09,-.038,.052),(x-.014,-.048,-.059),(x,-.038,-.135)],.013,"rose",1)
    tube("Letter tube",(-.064,-.09,.069),(.065,-.09,.069),.016,"ivory",n=18)
    for s in (-1,1): tube("End cap",(s*.049,-.09,.069),(s*.067,-.09,.069),.019,"brass",n=18)

def swiftwing():
    for k in range(8):
        f=k/7
        a=(.023*f,0,-.026*f)
        b=(.285-.137*f,.057-.026*f,.088-.249*f)
        feather("Etched flight feather",a,b,.024,("lapis","laguna","laguna","pea","laguna","malachite","pea","deepblue")[k],.008)
    for i in range(5):
        feather("Wing cover",(0,.011,0),(.193-.018*i,.075-.01*i,.067-.041*i),
            .021,"pea" if i%2 else "malachite",.011)
    hose("Gold ridge",[(0,.019,0),(.095,.059,.046),(.191,.073,.064)],.0052,"gilt",1)
    for i in range(3):
        oval("Inlaid dot",(.172-.017*i,.073-.006*i,.009-.041*i),(.012,.006,.015),"lemon",12,7)

def lady():
    oval("Beetle body",(0,-.011,-.051),(.122,.108,.146),"licorice",26,18)
    oval("Russet breast",(0,-.056,-.033),(.111,.077,.124),"choco",22,16)
    oval("Mulberry head",(0,.031,.079),(.124,.114,.111),"licorice",26,16)
    oval("Bright face",(0,.018,.116),(.109,.087,.078),"cloud",28,16)
    face(.051,.038,.183,.034,"cherry")
    for s in (-1,1):
        oval("Freckle",(s*.078,-.007,.172),(.019,.011,.007),"rose",16,7)
        for k in range(3):
            x=.073+k*.009
            hose("Silk slipper",[(s*x,-.046,.034-.076*k),(s*.122,-.096,.039-.082*k),
                (s*.097,-.146,.053-.087*k)],.009,"licorice",1)
            oval("Red boot",(s*.095,-.141,.053-.087*k),(.018,.012,.024),"rose",10,6)
        hose("Antenna",[(s*.052,.111,.094),(s*.065,.164,.097),(s*.116,.196,.117)],.006,"licorice",1)
        oval("Antenna lamp",(s*.116,.196,.117),(.017,.017,.017),"moonlight")
    # Folded parcel hat with a miniature enamel rose and two green leaves.
    oval("Peaked cap",(0,.133,.088),(.112,.034,.093),"cherry",26,12)
    oval("Peak",(0,.123,.14),(.112,.017,.082),"rose",24,9)
    for i in range(7):
        a=tau*i/7
        oval("Hat rose",(.039+.031*cos(a),.154+.022*sin(a),.159),(.015,.014,.017),"sugar",11,6)
    oval("Anther",(.039,.155,.174),(.021,.019,.016),"lemon")
    block("Parcel under wing",(0,-.094,.068),(.103,.061,.067),"straw",.011)
    block("Ribbon",(0,-.094,.068),(.014,.064,.071),"sugar",.003)
    block("Parcel tape",(0,-.094,.069),(.104,.012,.068),"sugar",.003)

def ladywing():
    # A two-colour arched carapace. Dots follow its curvature.
    path=[]
    for i in range(28):
        t=tau*i/28
        path.append((.082+.09*cos(t),.039+.016*cos(t),-.084+.156*sin(t)))
    wing("Elytron edge",path,(0,1,0),.014,"cherry")
    oval("Scarlet enamel",(.083,.045,-.084),(.094,.038,.151),"rose",26,14)
    for u,v,r in [(.056,-.026,.028),(.123,-.079,.024),(.065,-.167,.027),(.035,-.087,.012),(.129,-.15,.011)]:
        d=((u-.083)/.094)**2+((v+.084)/.151)**2
        y=.045+.038*sqrt(max(.001,1-d))
        oval("Inlaid spot",(u,y,-.084+(v+.084)),(r,.007,r),"dapple",17,7)
    for i in range(4):
        feather("Inner fan",(.03,.012,-.004),(.224-.021*i,-.039,.094-.062*i),.03,
            "sugar" if i%2 else "ivory",.0055)
    hose("Gilt rim",path+[path[0]],.0043,"brass",1)

def moth():
    oval("Soft mantle",(0,0,-.055),(.084,.083,.139),"indigo",26,16)
    for i in range(4):
        oval("Silk bands",(0,-.011-i*.01,-.07-i*.035),(.078-.009*i,.066-.009*i,.038),"orchid" if i%2 else "lavender",18,11)
    oval("Nightlight",(0,-.052,-.212),(.036,.039,.037),"moonlight",20,12)
    oval("Violet hood",(0,.03,.063),(.102,.117,.102),"orchid",28,17)
    oval("Frosted mask",(0,.025,.095),(.092,.092,.078),"bloom",26,17)
    face(.043,.037,.157,.031,"indigo")
    oval("Forehead moon",(0,.106,.141),(.014,.021,.013),"moonlight",14,8)
    for i in range(12):
        a=i*tau/12
        oval("Ruff",(.079*sin(a),-.005+.082*cos(a),.033),(.032,.032,.039),"sugar" if i%2 else "ivory",12,8)
    for s in (-1,1):
        for j in range(3):
            hose("Velvet slipper",[(s*.042,-.056,.032-j*.047),(s*.064,-.093,.021-j*.056),
                (s*.054,-.124,.033-j*.058)],.006,"indigo",1)
        hose("Feeler",[(s*.021,.111,.079),(s*.037,.173,.077),(s*.086,.221,.044),
            (s*.124,.217,.015)],.006,"indigo",1)
        for i in range(5):
            x=.041+i*.012
            y=.17+i*.01
            hose("Plume",[(s*x,y,.07-.007*i),(s*(x+.035),y-.003,.057-i*.006)],.006,"lavender",1)
        oval("Moonlight",(s*.124,.217,.015),(.012,.012,.012),"moonlight",12,8)
    hose("Gold mount",[(-.042,-.064,.093),(0,-.107,.11),(.042,-.064,.093)],.006,"brass",1)
    oval("Firefly lamp",(0,-.127,.106),(.029,.032,.028),"moonlight")
    for y in (-.153,-.101):
        tube("Socket",(0,y-.006,.106),(0,y+.006,.106),.023,"brass",n=16)

def mothwing():
    edge=[(0,0),(.052,.098),(.139,.175),(.222,.189),(.283,.177),(.249,.082),
          (.256,.041),(.218,-.006),(.172,-.02),(.213,-.056),(.201,-.11),(.146,-.137),
          (.125,-.201),(.092,-.251),(.079,-.181),(.089,-.119),(.039,-.091)]
    def at(x,z,h=0): return (x,h+.019*sin(x*9)-.022*z,z)
    wing("Night wing",[at(x,z) for x,z in edge],(0,1,0),.005,"indigo")
    for x,z in edge[1:14]:
        hose("Raised metallic vein",[at(.018,-.003,.003),at(x*.621,z*.498,.006),at(x,z,.005)],.0026,"lavender",1)
    for side in (-1,1):
        for x,z,r in [(.177,.083,.065),(.122,-.064,.044)]:
            for i,(shrink,shade) in enumerate([(1,"orchid"),(.812,"lavender"),(.61,"indigo"),(.334,"moonlight")]):
                oval("Moon marking",at(x,z,side*(.014+.006*i)),(r*shrink,.008,r*shrink),shade,24,7)
        for i,(x,z) in enumerate(edge[2:-2]):
            oval("Starlight",at(x*.916,z*.912,side*.008),(.006,.004,.006),"moonlight" if i%3==0 else "bloom",10,5)
    hose("Gilt edging",[at(x,z) for x,z in edge+[edge[0]]],.0035,"brass",1)

def dock():
    for y,r,h,mat in [(-.064,.256,.068,"frenchblue"),(-.055,.258,.01,"brass"),
                      (-.008,.271,.019,"gilt"),(.008,.249,.018,"umber"),(.022,.218,.019,"frenchblue"),
                      (.034,.166,.008,"brass"),(.039,.153,.009,"cherry")]:
        tube("Postal scale",(0,y,0),(0,y+h,0),r,mat,n=48,bevel=.004)
    for k in range(32):
        a=tau*k/32
        u,w=cos(a),sin(a)
        tube("Scale mark",(u*.19,.043,w*.19),(u*.215,.043,w*.215),.004 if k%4 else .007,
            "ivory" if k%4 else "moonlight",n=7,bevel=0)
        if k%2==0:
            oval("Clasp",(u*.258,-.025,w*.258),(.009,.009,.009),"lemon",11,5)
    for s in (-1,1):
        for x in (-.145,.145):
            tube("Brass foot",(x,-.095,s*.137),(x,-.059,s*.137),.026,"brass",.016,12)
    block("Scale badge",(0,-.029,.257),(.168,.052,.017),"brass",.008)
    block("Enamel plate",(0,-.029,.267),(.158,.042,.009),"frenchblue",.004)
    for k in range(3):
        x=(k-1)*.044
        hose("Wings of the post",[(x-.016,-.025,.274),(x,-.037,.274),(x+.016,-.025,.274)],.0037,"ivory",1)

def cocoon():
    shell("Enamel egg cup",[(-.167,0,0,.107,.107),(-.151,0,0,.126,.126),(-.129,0,0,.103,.103),
        (-.067,0,0,.154,.154),(-.018,0,0,.171,.171),(.012,0,0,.162,.162)],"frenchblue",36,2,"y")
    for y,r,mat in [(-.145,.127,"brass"),(-.068,.155,"gilt"),(-.016,.177,"brass"),(.007,.169,"moonlight")]:
        tube("Case rim",(0,y-.006,0),(0,y+.006,0),r,mat,n=36,bevel=.002)
    for i in range(12):
        a=tau*i/12
        tube("Gilt rivet",(.16*cos(a),-.038,.16*sin(a)),(.171*cos(a),-.038,.171*sin(a)),.009,"moonlight",n=8)

def lid():
    shell("Top shell",[(y,0,0,r,r) for y,r in [(.012,.166),(.046,.16),(.103,.132),(.15,.077),(.16,.034)]],
        "laguna",36,2,"y")
    for i in range(8):
        a=tau*i/8
        path=[(r*cos(a),y,r*sin(a)) for r,y in [(.166,.015),(.161,.048),(.131,.106),(.077,.151),(.034,.164)]]
        hose("Wax ribs",path,.007,"brass",1)
        oval("Amber",(.143*cos(a+.393),.086,.143*sin(a+.393)),(.014,.014,.014),"moonlight")
    tube("Boss",(0,.142,0),(0,.178,0),.058,"brass",n=24,bevel=.003)
    tube("Enamel jewel",(0,.17,0),(0,.185,0),.049,"cherry",n=24,bevel=.004)
    for s in (-1,1):
        feather("Postal feathers",(0,.185,0),(s*.098,.21,-.019),.025,"ivory",.006)

if __name__=="__main__":
    for name,builder in [("Swift",swift),("SwiftWing",swiftwing),("Lady",lady),("LadyWing",ladywing),
                         ("Moth",moth),("MothWing",mothwing),("PostDock",dock),("PostEgg",cocoon),("PostLid",lid)]:
        if "--" in sys.argv and sys.argv[sys.argv.index("--")+1:] and name not in sys.argv[sys.argv.index("--")+1:]: continue
        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.object.delete(use_global=False)
        builder()
        art.finish(name)
