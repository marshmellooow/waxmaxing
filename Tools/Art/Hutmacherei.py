"""Accessories around the HatSeat socket of both wax workers. Z points forward."""
import sys
import math
import bpy
from pathlib import Path
from math import sin,cos,tau

sys.path.insert(0,str(Path(__file__).resolve().parent))
import WorkerModels as art
from WorkerModels import block, shell, mesh, rounded, hose, tube
from FoundryCrew import oval, body_shell

art.FINISH.update({
    "skylens":("215260",.36,.826), "twilight":("142733",.12,.62),
    "skylight":("A4DECB",.12,.74), "pewter":("7F9298",.73,.46),
    "honey":("EDA025",.21,.57),"honeyshade":("934719",.29,.43),
    "elastic":("533129",.07,.27),"bluebell":("549C9A",.12,.4),
    "coral":("E9663F",.05,.43),"mint":("43A889",.01,.31),
    "pollen":("FFBD29",.04,.27),"fur":("3A2526",.025,.23),
    "silkwing":("D5F5EA",.16,.71),"foxfelt":("BF4925",.01,.21),
    "foxfluff":("FFE3A4",.02,.36),"lapblue":("205884",.27,.55),
    "checker":("FAEBC7",.15,.42),"lapred":("FA5E35",.32,.56),
    "cornflower":("1C6F95",.27,.58),"citrine":("FF8028",.28,.8)
})

def band(width,depth,y,r,mat):
    path=[(width*sin(t),y-.018*(1-cos(t)),depth*cos(t)-.008) for t in (tau*j/40 for j in range(41))]
    hose("Keder",path,r,mat,1)

def goggles():
    for k in (-1,0,1):
        band(.254,.207,.007+k*.015,.012,"elastic")
    for s in (-1,1):
        x=s*.097
        oval("Leather cup",(x,.021,.185),(.097,.090,.044),"elastic",24,10)
        oval("Enamel frame",(x,.021,.201),(.091,.085,.043),"coated",24,10)
        oval("Brass ring",(x,.021,.222),(.084,.078,.034),"rivets",28,12)
        oval("Rubber lip",(x,.021,.229),(.074,.069,.033),"twilight",28,12)
        oval("Lens",(x,.021,.237),(.067,.062,.032),"skylens",28,14)
        hose("Lenticular reflection",[(x+.049,.043,.258),(x+.032,.058,.259),
             (x+.014,.066,.259),(x-.013,.066,.259)],.0052,"skylight",1)
        oval("Sky reflection",(x-.036,.056,.258),(.010,.008,.003),"glint",10,6)
        for k in range(6):
            a=tau*(k+.3)/6
            oval("Frame screw",(x+cos(a)*.078,.021+sin(a)*.073,.238),(.0045,.0045,.006),"pewter",9,5)
        for y in (-.007,.035):
            tube("Hinge",(s*.19,y,.177),(s*.232,y,.122),.015,"brass",n=10)
        oval("Friction lock",(s*.246,.002,.078),(.021,.036,.033),"coated",14,8)
        oval("Knurled nut",(s*.262,.002,.078),(.014,.019,.019),"rivets",10,6)
    hose("Nose bridge",[(-.038,.013,.217),(0,.032,.221),(.038,.013,.217)],.013,"rivets",1)

def miner():
    # A shallow fluted brass hardhat. The crown is OPEN around the character's wick.
    rings=[(-.038,0,.002,.261,.227),(-.029,0,.008,.278,.248),(-.019,0,.013,.278,.257),
        (-.011,0,.008,.268,.24),(.001,0,-.006,.25,.222),(.035,0,-.006,.237,.202),
        (.065,0,-.006,.201,.183),(.089,0,-.008,.144,.129),(.098,0,-.009,.085,.073),
        (.105,0,-.009,.077,.068),(.101,0,-.009,.064,.057),(.063,0,-.009,.056,.049)]
    top=body_shell("Embossed brass safety cap",rings,"honey",48,2.44)
    art.setup(top,top.name,"honeyshade")
    for f in top.data.polygons:
        if max(f.vertices)<97: f.material_index=1
    for s in (-1,1):
        hose("Fluted crown",[(s*.108,.008,.19),(s*.11,.044,.169),(s*.121,.064,.124),
                (s*.129,.084,.032),(s*.128,.083,-.044),(s*.116,.065,-.145),(s*.096,.022,-.197)],
                .012,"hatlight",2)
        for j in range(3):
            block("Slot",(s*.248,.017,-.035*j+.025),(.013,.031,.019),"elastic",.004)
        tube("Hearing cup",(s*.224,-.061,-.029),(s*.268,-.061,-.029),.053,"coated",n=18,bevel=.012)
        tube("Pad",(s*.259,-.061,-.029),(s*.278,-.061,-.029),.036,"copper",n=18,bevel=.005)
    for k in (-1,0,1):band(.257,.224,.017+.009*k,.011,"coated")
    block("Lamp cradle",(0,.048,.193),(.12,.082,.065),"elastic",.018)
    tube("Lamphouse",(0,.048,.185),(0,.048,.253),.071,"coated",.071,26,.011)
    tube("Helmet reflector",(0,.048,.249),(0,.048,.271),.064,"brass",.069,26,.006)
    oval("Opal glass",(0,.048,.264),(.056,.056,.022),"flamecore",22,11)
    for i in range(5):
        a=tau*i/5
        oval("Retaining screw",(.061*sin(a),.048+.061*cos(a),.275),(.006,.006,.003),"gunmetal",9,5)

def meadow():
    band(.245,.211,.014,.017,"lagoon")
    band(.25,.213,-.001,.009,"brass")
    for i in range(16):
        a=tau*i/16
        o=oval("Laurel leaf",(.253*sin(a),.017+.022*sin(3*a),.21*cos(a)),
               (.053,.019,.019),"mint" if i%2 else "lagoon",14,6)
        o.rotation_euler[2]=-a
        o.rotation_euler[1]=.47 if i%2 else -.56
    for j,(x,y,z,s) in enumerate([(-.207,.002,.133,1),(-.165,.046,.179,.86),(-.101,.031,.208,.67),
                 (.198,.021,.143,.79),(.239,.003,.075,.53),(.172,.021,-.177,.74),(-.156,.009,-.182,.68)]):
        for i in range(8):
            a=tau*i/8
            o=oval("Dahlia petal",(x+.047*s*cos(a),y+.047*s*sin(a),z),
                   (.034*s,.022*s,.017*s),("coral","waxcream","hatgold")[j%3],12,6)
            o.rotation_euler.y=-a
        oval("Golden centre",(x,y,z+.014),(.029*s,.029*s,.026*s),"honey",14,7)
        for i in range(6):
            a=tau*i/6
            oval("Sunlight on pollen",(x+.019*s*cos(a),y+.019*s*sin(a),z+.033*s),(.005,.005,.006),"glint",9,4)

def plate(label,points,z,depth,mat,bevel=.002):
    n=len(points)
    vv=[(x,y,z+dz) for dz in (0,depth) for x,y in points]
    ff=[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]
    for i in range(n):
        j=(i+1)%n
        ff.append((i,j,n+j,n+i))
    return rounded(mesh(label,vv,ff,mat),bevel,2)

def bumble():
    # The stuffed hat rolls down over the hair. Curved antennae leave room for the candle flame.
    rings=[(-.053,0,-.013,.231,.201),(-.048,0,-.01,.26,.219),(-.025,0,-.014,.269,.23),
        (.006,0,-.016,.266,.231),(.034,0,-.016,.258,.224),(.064,0,-.016,.237,.206),
        (.092,0,-.018,.205,.18),(.116,0,-.021,.151,.133),(.129,0,-.023,.098,.085),
        (.124,0,-.024,.071,.061),(.084,0,-.024,.062,.054)]
    cap=body_shell("Gestreifter Samt",rings,"pollen",36,2.4)
    art.setup(cap,cap.name,"fur")
    for f in cap.data.polygons:
        j=min(f.vertices)//36
        if j in (0,1,5,8,9):f.material_index=1
    band(.262,.226,-.025,.013,"fur")
    oval("Gesicht",(0,.029,.193),(.181,.089,.056),"pollen",24,12)
    for s in (-1,1):
        x=.078*s
        oval("Honigauge",(x,.04,.241),(.029,.033,.014),"fur",14,8)
        oval("Glanzpunkt",(x+.009,.05,.255),(.008,.009,.005),"glint",10,5)
        oval("Wange",(s*.118,.008,.232),(.027,.013,.008),"coral",12,6)
        hose("Fühler",[(s*.132,.077,.124),(s*.14,.136,.115),(s*.188,.18,.1)],.01,"fur",2)
        oval("Fühlerspitze",(s*.192,.184,.1),(.025,.025,.025),"fur",16,8)
        oval("Fühlerglanz",(s*.199,.193,.121),(.007,.007,.004),"hatgold",10,4)
        for i in range(2):
            root=(s*.213,-.014,-.084-i*.064)
            tip=(s*(.321-i*.03),.124-.055*i,-.153-i*.084)
            x,y,z=[(a+b)*.5 for a,b in zip(root,tip)]
            wing=oval("Schleifenflügel",(x,y,z),(.042,.037,.103-.02*i),"silkwing",16,8)
            wing.rotation_euler=(art.p(*tip)-art.p(*root)).to_track_quat("Z","Y").to_euler()
            hose("Flügelader",[root,(x,y-.008,z+.035),tip],.006,"bluebell",1)
    hose("Summen",[(-.033,.015,.248),(0,.002,.25),(.033,.015,.248)],.005,"fur",1)

def phones():
    # A sprung headband is split around the wick at its highest point.
    for z in (.082,-.093):
        hose("Federstahl",[(.263*sin(a),-.122+.244*cos(a),z) for a in
             (math.pi*(j/20-.5) for j in range(21))],.012,"brass",1)
        hose("Lederpolster",[(.255*sin(a),-.122+.229*cos(a),z) for a in
             (math.pi*(j/20-.5) for j in range(3,18))],.016,"elastic",1)
    for s in (-1,1):
        def ear(label,p,q,r,mat):
            tube(label,(s*p,-.133,-.006),(s*q,-.133,-.006),r,mat,n=24,bevel=.01)
        ear("Ohrpolster",.216,.268,.095,"fur")
        ear("Messingrand",.255,.281,.091,"hatgold")
        ear("Lackmuschel",.274,.307,.083,"lagoon")
        ear("Lautsprecher",.301,.32,.067,"twilight")
        for j,h in enumerate((.031,.066,.094,.047,.067)):
            block("Pegel",(s*.321,-.14,.017*(j-2)-.006),(.008,h,.011),"pollen" if j!=2 else "coral",.003)
        block("Scharnier",(s*.253,-.03,-.006),(.052,.085,.134),"marine",.017)
        for z in (-.039,.028):
            tube("Rändelmutter",(s*.278,-.016,z),(s*.29,-.016,z),.015,"rivets",n=9)
        def tuft(points,z,d,mat):
            plate("Fuchsohr",[(s*x,y) for x,y in points],z,d,mat,.006)
        tuft([(.081,.074),(.16,.135),(.223,.186),(.244,.15),(.232,-.014),(.181,.004)],-.047,.115,"fur")
        tuft([(.093,.069),(.159,.122),(.22,.172),(.232,.133),(.221,-.003),(.18,.015)],.064,.026,"foxfelt")
        tuft([(.129,.063),(.213,.14),(.205,.021),(.193,.04),(.183,.037)],.089,.012,"foxfluff")
        for j in range(3):
            oval("Sommersprosse",(s*(.184+.009*j),.062+.017*(j%2),.102),(.004,.004,.003),"honeyshade",8,5)
    hose("Mikrofonbügel",[(.288,-.15,.051),(.269,-.241,.143),(.175,-.277,.212),(.115,-.277,.234)],.008,"elastic",1)
    oval("Windschutz",(.11,-.277,.236),(.041,.02,.023),"night",14,8)
    block("Sendelicht",(.111,-.276,.258),(.031,.01,.004),"coral",.003)

def race():
    # Curved peak and an inlaid checker flag that follows the forehead.
    band(.252,.218,.019,.032,"lapblue")
    band(.256,.223,-.008,.01,"lapred")
    band(.255,.221,.044,.008,"brass")
    for i in range(-14,14):
        a=(i+.5)*.084
        for j in (0,1):
            o=block("Startflagge",(.284*sin(a),.007+.021*j-.018*(1-cos(a)),.245*cos(a)-.008),
                 (.023,.021,.01),"checker" if (i+j)%2==0 else "twilight",.001)
            o.rotation_euler[2]=-a
    for y,material in ((-.019,"lapred"),(-.01,"lapblue")):
        vv=[]; ff=[]
        for i in range(21):
            t=i/10-1
            for j in (0,1):
                at=y-.029*t*t
                vv.extend([(.236*t,at+h-.016*j,.207-.105*t*t+j*(.122-.094*t*t)) for h in (0,.013)])
            if i:
                p=4*i
                for j,k in ((0,1),(1,3),(3,2),(2,0)):
                    ff.append((p+j-4,p+k-4,p+k,p+j))
        ff.extend([(0,2,3,1),(80,81,83,82)])
        rounded(mesh("Schirm",vv,ff,material),.003,2)
    for s in (-1,1):
        for j in range(3):
            root=(s*.242,-.021+.019*j,.027)
            tip=(s*(.311+.009*j),.044+.045*j,-.153-.039*j)
            tube("Sturmfeder",root,tip,.025,("lapred","checker","lapblue")[j],.004,10)
            hose("Federrand",[root,(s*.293,.036+.032*j,-.032),tip],.006,"gilt",1)
        tube("Drehpunkt",(s*.244,-.001,.02),(s*.29,-.001,.02),.046,"brass",n=20,bevel=.005)
        tube("Silbermarke",(s*.284,-.001,.02),(s*.298,-.001,.02),.032,"checker",n=20)
    tube("Medaille",(0,.023,.228),(0,.023,.256),.059,"hatgold",n=22)
    tube("Metalleinlage",(0,.023,.253),(0,.023,.26),.049,"lapred",n=22)
    plate("Blitz",[(-.006,.061),(.025,.061),(.005,.032),(.025,.032),(-.022,-.016),
        (-.009,.014),(-.025,.014)],.259,.008,"checker")

def crown():
    band(.254,.218,.003,.026,"cornflower")
    band(.25,.213,-.021,.012,"gilt")
    band(.254,.217,.024,.014,"hatgold")
    def radial(a,h,m=1):return (m*.268*sin(a),h-.018*(1-cos(a)),m*.232*cos(a)-.008)
    for j in range(12):
        a=tau*j/12
        h=.182 if j in (0,6) else .14 if j%2==0 else .096
        path=[radial(a-.244,.021),radial(a-.118,h*.42,1.04),radial(a,h,1.143),
              radial(a+.118,h*.42,1.04),radial(a+.244,.021)]
        for k in range(4):tube("Zacke",path[k],path[k+1],.012,"gilt",n=10)
        oval("Spitze",path[2],(.018,.021,.018),"gilt",12,6)
        oval("Perle",radial(a,.001,1.078),(.014,.014,.014),"silkwing",12,6)
        if j%2==0:
            tube("Achse",radial(a,.016),radial(a,h*.89,1.12),.016,"brass",.006,9)
            oval("Fassung",radial(a,h*.44,1.05),(.038,.049,.033),"gilt",12,6)
            gem=oval("Bernstein",radial(a,h*.44,1.135),(.024,.037,.022),"citrine",8,5)
            for f in gem.data.polygons:f.use_smooth=False
            oval("Licht",radial(a-.015,h*.52,1.21),(.007,.009,.007),"glint",9,5)
        else:
            oval("Aquamarin",radial(a,.042,1.075),(.02,.031,.02),"bluebell",10,6)

if __name__=="__main__":
    for name,builder in [("Goggles",goggles),("MinersCap",miner),("Wreath",meadow),
                         ("BumbleCap",bumble),("SignalPhones",phones),("SpeedVisor",race),("SunCrown",crown)]:
        if "--" in sys.argv and name not in sys.argv[sys.argv.index("--")+1:]: continue
        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.object.delete(use_global=False)
        builder()
        art.finish(name)
