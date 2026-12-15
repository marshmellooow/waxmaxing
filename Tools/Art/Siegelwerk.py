"""Foundry pocket seals, loose split-wax plate and an underground radio cassette.
Blender 4.3. All dimensions in metres. The crests are real reliefs and use no decals.
"""
from pathlib import Path
from math import sin,cos,pi,tau
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parent))
import Kerzental
import WorkerModels as art
from WorkerModels import block, tube, hose, prism
from Presswerk import spindle,row
from FoundryModels import lathe

art.FINISH.update({
    "jam":("913C6D",.28,.626), "blackberry":("4D244F",.39,.657),
    "menthol":("16A697",.27,.655), "foam":("A0F4D6",.1,.64),
    "port":("851E29",.28,.609), "meadow":("508E81",.14,.445),
    "mandarin":("F67726",.07,.54)})

def relief(name,points,y,h,colour,bevel=.0012):
    if sum(a[0]*b[1]-b[0]*a[1] for a,b in zip(points,points[1:]+points[:1]))<0:
        points=list(reversed(points))
    return prism(name,points,y,y+h,colour,bevel)

def stroke(name,points,y,r,colour):
    hose(name,[(x,y,z) for x,z in points],r,colour,1)

def seal(base,accent):
    # The lathe already caps both ends. Zero-radius rings collapse into
    # overlapping vertices and produce invalid end faces in the FBX importer.
    lathe("Messingdose",0,0,[(-.043,.135),(-.039,.155),(-.028,.168),(-.012,.179),
        (.008,.176),(.023,.167),(.028,.155)],"brass",40)
    spindle("Dosenboden",0,0,-.045,.011,.133,base,32)
    spindle("Riffelband",0,0,-.023,.022,.18,base,40)
    for x,z,a in row(.179,36):
        spindle("Randkerbe",x,z,-.022,.02,.0026,"gilt",5,0)
    lathe("Siegellack",0,0,[(.022,.15),(.028,.171),(.041,.163),(.051,.14),(.053,.121)],accent,40)
    spindle("Doppelrand",0,0,.048,.009,.146,"gilt",40,.002)
    spindle("Fassung",0,0,.05,.01,.139,base,40)
    spindle("Emailliertes Bildfeld",0,0,.058,.005,.127,accent,40,.002)
    for x,z,a in row(.133,24,.5):
        spindle("Punzen",x,z,.059,.004,.00365,"gilt",7,0)
    for x,z,a in row(.159,12):
        o=block("Klemmlasche",(x,.035,z),(.026,.013,.029),"brass",.005)
        o.rotation_euler.z=-a
        spindle("Nieten",x,z,.039,.006,.006,"honeycream",7,.0007)

def ribbon(name,first,curves):
    # Low, swept brass crests following the two tracks on the turquoise map seal.
    path=[first]
    for b,c,d in curves:
        a=path[-1]
        for i in range(1,8):
            t=i/7
            path.append(tuple((1-t)**3*a[k]+3*(1-t)**2*t*b[k]+3*(1-t)*t*t*c[k]+t**3*d[k] for k in (0,1)))
    path=path[:-1]
    relief(name+" Schatten",[(x+.002,z-.004) for x,z in path],.062,.008,"marine",.001)
    relief(name+" Messingkante",path,.068,.011,"gilt",.0014)
    relief(name+" Einlage",[(x-.001,z+.001) for x,z in path],.078,.005,"honeycream",.0012)

def glide():
    seal("lagoon","menthol")
    a=(-.016,.087)
    ribbon("Linke Spur",a,[
        ((-.061,.071),(-.109,.051),(-.109,.022)),
        ((-.109,-.012),(-.014,-.023),(-.013,-.053)),
        ((-.012,-.070),(-.029,-.088),(-.046,-.104)),
        ((-.014,-.097),(.029,-.075),(.027,-.048)),
        ((.025,-.014),(-.078,.002),(-.077,.026)),
        ((-.076,.049),(-.045,.071),a)])
    b=(.062,.098)
    ribbon("Rechte Spur",b,[
        ((-.008,.076),(-.052,.056),(-.052,.031)),
        ((-.05,.001),(.050,-.009),(.056,-.045)),
        ((.059,-.055),(.048,-.072),(.033,-.079)),
        ((.067,-.072),(.106,-.054),(.106,-.012)),
        ((.102,-.029),(.094,-.033),(.086,-.035)),
        ((.066,.003),(-.020,.011),(-.015,.035)),
        ((-.010,.061),(.04,.081),b)])

def split():
    seal("port","mandarin")
    # Two distinct top faces and step-downs rather than a bolt for electricity.
    left=[(-.112,-.004),(-.043,.032),(-.034,.029),(-.022,.008),(-.050,-.022),(-.059,-.045)]
    right=[(.022,.021),(.041,.028),(.112,-.006),(.065,-.043),(.033,-.018),(.032,.006)]
    for face in (left,right):
        relief("Bruchkante",[(x+.002,z-.017) for x,z in face],.062,.009,"port",.0014)
        relief("Seitenwand",[(x,z-.012) for x,z in face],.069,.008,"brass",.0016)
        relief("Wachsplatte",face,.075,.009,"honeycream",.0022)
    crack=[(.016,.117),(.031,.102),(.005,.074),(.027,.054),(.002,.021),
           (.022,-.002),(.030,-.027),(.060,-.049),(.017,-.036),(.002,-.010),
           (-.036,-.034),(-.054,-.057),(-.043,-.027),(-.008,.001),(-.024,.023),
           (.006,.055),(-.013,.074),(.020,.103)]
    relief("Vertiefung",[(x+.003,z-.003) for x,z in crack],.062,.009,"port",.001)
    relief("Gespaltene Ader",crack,.070,.013,"sail",.0015)

def bell():
    seal("blackberry","jam")
    # A hanging yoke and a flared skirt remain legible on a small distant seal.
    stroke("Bügel",[(-.049,.067),(-.027,.073),(0,.077),(.027,.073),(.049,.067)],.068,.006,"gilt")
    for x in (-.052,.052):
        block("Halter",(x,.069,.066),(.013,.015,.029),"honeycream",.003)
    block("Zapfen",(0,.072,.077),(.018,.021,.036),"honeycream",.003)
    silhouette=[(-.070,-.054),(-.053,-.024),(-.045,.020),(-.037,.041),(-.022,.053),
                (0,.057),(.022,.053),(.037,.041),(.045,.020),(.053,-.024),(.070,-.054)]
    relief("Glocke",silhouette,.063,.021,"gilt",.004)
    spindle("Klöppel",0,-.077,.064,.019,.017,"honeycream",20)
    block("Saum",(0,.079,-.055),(.151,.022,.018),"honeycream",.007)
    stroke("Glanz",[(-.030,-.020),(-.027,.014),(-.020,.032),(-.009,.040)],.084,.005,"sail")
    stroke("Zierband",[(-.042,.024),(0,.027),(.042,.024)],.084,.004,"honeycream")
    for r in (.079,.100):
        stroke("Schall",[(r*cos(a),.018+r*sin(a)) for a in (-.43,-.25,0,.25,.43)],.069,.005,"sail")

def tape():
    block("Bakélit",(0,-.002,0),(.522,.093,.331),"wick",.023)
    block("Gehäusenaht",(0,-.005,0),(.528,.01,.335),"brass",.005)
    block("Lack",(0,.04,0),(.517,.028,.324),"blackberry",.012)
    block("Aufkleber",(0,.054,.032),(.452,.012,.199),"sail",.005)
    for j,c in enumerate(["poppy","tangerine","apricot","lemon"]):
        block("Sonnenuntergang",(0,.061,.061+j*.017),(.425,.003,.0172),c,.0005)
    spindle("Abendsonne",.056,.088,.062,.003,.031,"sail",24,0)
    relief("Bergzug",[(-.212,.061),(-.16,.104),(-.096,.076),(-.069,.086),(-.032,.073),(.023,.093),
        (.095,.068),(.146,.088),(.212,.062),(.212,.045),(-.212,.045)],.065,.003,"verdigris",.0005)
    block("Bandfenster",(0,.067,.002),(.371,.007,.097),"marine",.003)
    block("Bandlauf",(0,.072,.005),(.165,.005,.063),"wick",.002)
    block("Magnetband",(0,.076,-.012),(.246,.004,.008),"copper",.001)
    for i in range(-4,5):
        block("Zählwerk",(i*.015,.077,.022),(.003,.003,.007 if i%2 else .013),"paper",.0005)
    for s in (-1,1):
        x=s*.127
        spindle("Rahmen",x,.004,.067,.01,.051,"wick",28,.002)
        spindle("Spulenteller",x,.004,.075,.008,.047,"copper",28)
        spindle("Kern",x,.004,.082,.007,.039,"sail",24)
        spindle("Zapfen",x,.004,.088,.005,.024,"rubber",16)
        for z in (-.129,.129):
            spindle("Schraube",s*.235,z,.055,.006,.011,"brass",12)
            block("Schlitz",(s*.235,.061,z),(.014,.001,.002),"wick",0)
        for j in range(5):
            block("Rippe",(s*.2,.056,-.077-j*.012),(.054,.005,.006),"jam",.002)
    relief("Kopfblende",[(-.17,-.162),(-.142,-.081),(.142,-.081),(.17,-.162)],.05,.019,"wick",.005)
    for i in range(-3,4):
        block("Senderskala",(i*.016,.069,-.123),(.009,.004,.038-.007*abs(i)),"gilt" if i%2 else "poppy",.001)
    for s in (-1,1):
        for x in (.091,.129):
            spindle("Bandführung",x*s,-.13,.069,.004,.014,"brass",16)
            spindle("Öffnung",x*s,-.13,.073,.003,.01,"wick",12,0)

def reel():
    for x,z,a in row(.028,6):
        o=block("Mitnehmer",(x,.004,z),(.01,.008,.017),"honeycream",.003)
        o.rotation_euler.z=-a
    spindle("Punkt",0,.034,.007,.003,.0047,"poppy",9,.0005)

def ladle():
    # A press-formed copper basin. The open lip stays under four independently
    # animated chunks. Local +Z runs from the butt of the handle into the bowl.
    z=.239
    def ring(name,profile,coat,n=40):
        art.shell(name,[(.018+y,0,z,r*1.05,r*1.22) for y,r in profile],coat,n,axis="y",hard=False)
    ring("Hammerschlag",[(-.048,.001),(-.048,.051),(-.043,.065),(-.03,.083),(-.017,.092),
        (.001,.102),(.021,.11),(.03,.113),(.036,.109),(.032,.104),(.017,.102),
        (.001,.096),(-.015,.084),(-.029,.072),(-.038,.052),(-.038,.001)],"copper")
    ring("Umgelegter Rand",[(.026,.111),(.029,.116),(.036,.115),(.039,.109),(.037,.103),(.033,.102)],"gilt")
    ring("Lackrand",[(-.023,.089),(-.013,.097),(.006,.107),(.014,.11)],"marine")
    ring("Linie",[(-.019,.094),(-.015,.097)],"gilt")
    ring("Linie",[(.007,.108),(.01,.11)],"brass")
    for x,w,a in row(.102,24):
        pt=(1.043*x,.016,z+w*1.22)
        edge=(1.114*x,.016,z+w*1.311)
        tube("Hohlniet",pt,edge,.0039,"gilt",n=9,bevel=.0005)
    spindle("Innenboden",0,z,-.022,.0045,.051,"brass",28)
    spindle("Bodenstempel",0,z,-.019,.003,.043,"shellac",24)
    spindle("Raute",0,z,-.017,.003,.027,"gilt",6)
    for i in (-1,1):
        p=(0,-.013,z+.009*i)
        block("Flügel",p,(.042,.002,.006),"shellac",.0007)
    tube("Einlass",(0,0,-.04),(0,0,.159),.019,"gunmetal",n=20)
    tube("Dunkles Holz",(0,0,-.03),(0,0,.069),.026,"saddle",.024,n=24,bevel=.003)
    for zz in (-.036,-.019,.058,.068):
        tube("Zwinge",(0,0,zz),(0,0,zz+.007),.026,"gilt",n=24)
    for side in (-1,1):
        hose("Feder",( (.007*side,0,.072),(.034*side,.015,.11),(.037*side,.023,.129)),.007,"brass",2)
        spindle("Kopfniet",.037*side,.122,.021,.009,.006,"edge",12)

def nugget(light):
    contour=[(-.051,-.017),(-.037,-.036),(-.01,-.048),(.032,-.041),(.052,-.007),(.042,.035),
             (.008,.049),(-.032,.039),(-.055,.009)]
    relief("Unterseite",contour,-.025,.031,"castgold" if not light else "rudbeckia",.006)
    relief("Wachs",[(x*.94,z*.96) for x,z in contour],.005,.014,"apricot" if not light else "waxcream",.004)
    relief("Bruch",[(x*.75-.005,z*.75+.004) for x,z in contour],.017,.009,"waxcream" if not light else "honeycream",.002)
    for x,z in [(-.017,.009),(-.007,.021),(.013,-.009)]:
        spindle("Linsen",x,z,.026,.0014,.006,"apricot" if light else "bee",6,0)

def slab():
    edge=[(-.301,-.05),(-.269,-.131),(-.146,-.119),(-.091,-.141),(.043,-.119),(.137,-.123),(.163,-.09),
          (.236,-.083),(.297,-.013),(.24,.116),(.156,.121),(.073,.099),(-.126,.133),(-.217,.118),(-.305,.047)]
    relief("Karamellkern",edge,-.027,.04,"castgold",.006)
    relief("Oberfläche",[(.979*x-.003,.963*z) for x,z in edge],.011,.016,"apricot",.004)
    stroke("Riss",[(-.271,-.023),(-.176,.012),(-.106,.013),(-.073,-.019),(.037,.01),(.208,.018)],.027,.003,"brass")
    for x,z in [(-.116,-.053),(-.084,-.06),(.054,.067),(.084,.073),(.102,.043)]:
        spindle("Tropfen",x,z,.026,.004,.016,"honeycream",6,.001)

if __name__=="__main__":
    for key,build in [("GlideSeal",glide),("SplitSeal",split),("BellSeal",bell),
                      ("RadioTape",tape),("TapeReel",reel),("WaxSlab",slab),("Ladle",ladle),
                      ("HoneyLump",lambda:nugget(False)),("CreamLump",lambda:nugget(True))]:
        if "--" in sys.argv and key not in sys.argv[sys.argv.index("--")+1:]: continue
        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.object.delete(use_global=False)
        build()
        art.finish(key)
