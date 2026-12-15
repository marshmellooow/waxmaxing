"""Assay lockers and the surveyor's plumb. Y up, +Z faces the player."""
import sys
import bpy
from pathlib import Path
from math import sin,cos,tau,pi

sys.path.insert(0,str(Path(__file__).resolve().parent))
import Kerzental
import WorkerModels as art
from WorkerModels import block,prism,hose,tube
from FoundryCrew import oval
from Presswerk import row,seal,spindle

def case_outline(w,d,b):
    return [(w,d-b),(w-b,d),(-w+b,d),(-w,d-b),(-w,-d+b),(-w+b,-d),(w-b,-d),(w,-d+b)]

def torso():
    for y,h,w,d,mat in [
        (-.198,.032,.374,.219,"rubber"),(-.179,.033,.403,.233,"brass"),
        (-.161,.245,.391,.216,"lagoon"),(.069,.031,.408,.23,"copper"),
        (.094,.013,.394,.221,"gilt")]:
        prism("Messingkoffer",case_outline(w,d,.058),y,y+h,mat,.006)
    prism("Innenfutter",case_outline(.365,.187,.041),.102,.109,"seam",.002)
    prism("Samt",case_outline(.354,.174,.035),.108,.111,"bottlecoat",.002)
    for s in (-1,1):
        for v in (-1,1):
            o=block("Eckenschutz",(s*.369,-.043,v*.195),(.083,.218,.019),"brass",.006)
            o.rotation_euler.z=-s*v*pi*.25
            for y in (-.123,.041):
                oval("Niete",(s*.38,y,v*.206),(.011,.011,.011),"gilt",10,5)
        for z in (-.116,.116):
            tube("Griffauge",(s*.38,-.039,z),(s*.423,-.039,z),.023,"brass",n=12)
        hose("Ledergriff",[(s*.419,-.039,-.115),(s*.439,-.096,-.095),
             (s*.448,-.108,0),(s*.439,-.096,.095),(s*.419,-.039,.115)],.016,"saddle",2)
        block("Scharnierlasche",(s*.235,.047,-.219),(.099,.088,.013),"brass",.003)
        tube("Drehachse",(s*.153,.107,-.216),(s*.313,.107,-.216),.024,"steel",n=12)
        tube("Pfanne",(s*.185,.107,-.216),(s*.283,.107,-.216),.033,"brass",n=16)
        block("Messingband",(s*.316,-.035,.219),(.028,.253,.023),"brass",.006)
        for j in range(3):
            block("Lüftung",(s*(.298+j*.019),-.038,-.215),(.008,.113,.008),"night",.002)
    block("Keramikfassung",(0,-.038,.222),(.56,.211,.051),"brass",.023)
    block("Abdeckung",(0,-.038,.249),(.535,.184,.023),"marine",.017)
    for x in (-.242,.242):
        for y in (-.105,.029):tube("Niete",(x,y,.258),(x,y,.27),.01,"gilt",n=10)
        o=block("Index",(x,-.037,.262),(.026,.026,.008),"lapis",.002)
        o.rotation_euler.y=pi*.25
    for i in (-1,0,1):
        block("Prägerahmen",(i*.145,-.038,.257),(.138,.141,.029),"copper",.011)
        block("Ausschnitt",(i*.145,-.038,.269),(.126,.132,.029),"night",.008)
    for y in (-.109,.033):
        block("Ader",(0,y,.27),(.435,.012,.014),"gilt",.004)
    tube("Kurbelwelle",(.37,0,0),(.465,0,0),.044,"brass",n=20,bevel=.004)
    for x in (.42,.446):
        tube("Kurbelwelle",(x,0,0),(x+.012,0,0),.051,"rubber",n=18)
    for z in (-.119,.119):block("Rahmen",(0,.11,z),(.6,.006,.009),"thread",.001)

def cover():
    for y,h,w,d,mat in [
        (.118,.036,.406,.232,"gilt"),(.145,.044,.39,.22,"bottlecoat"),
        (.175,.02,.356,.185,"brass"),(.191,.011,.342,.171,"lagoon")]:
        prism("Gepresster Deckel",case_outline(w,d,.052),y,y+h,mat,.007)
    for s in (-1,1):
        block("Lederriemen",(s*.278,.167,0),(.042,.077,.438),"leather",.008)
        for z in (-.182,.182):
            block("Messingschnalle",(s*.278,.207,z),(.056,.013,.041),"brass",.004)
            spindle("Schraube",s*.278,z,.209,.008,.01,"gilt",8)
        block("Scharnier",(s*.237,.151,-.212),(.067,.089,.056),"copper",.008)
        for i in range(3):
            length=.139-.026*i
            block("Strahl",(s*(.232-length*.5),.205,.038*(i-1)),(length,.006,.017),"gilt",.002)
        for v in (-1,1):
            spindle("Schraube",s*.348,v*.17,.173,.018,.012,"gilt",10)
    spindle("Medaille",0,0,.2,.012,.127,"copper",28)
    spindle("Kordel",0,0,.209,.009,.118,"gilt",28)
    spindle("Lack",0,0,.216,.009,.106,"bottlecoat",28)
    seal(0,.222,0,.112)
    for x,z,a in row(.112,12):
        spindle("Meißel",x,z,.216,.006,.005,"paper",8,0)
    for i in range(3):
        block("Verriegelung",((i-1)*.177,.128,.235),(.069,.059,.02),"brass",.005)
    prism("Innenplatte",case_outline(.328,.155,.037),.111,.12,"copper",.002)
    prism("Beschlag",case_outline(.318,.145,.035),.106,.117,"marine",.002)
    for s in (-1,1):
        block("Kante",(s*.227,.108,0),(.022,.007,.255),"brass",.002)

def roller():
    tube("Porzellan",(-.054,0,0),(.054,0,0),.077,"paper",n=24,bevel=.003)
    for s in (-1,1):
        tube("Saum",(s*.041,0,0),(s*.053,0,0),.078,"waxcream",n=24)
    for j in range(6):
        a=j*tau/6
        m=("signalred","marine","brass")[j%3]
        c=(0,.075*sin(a),.075*cos(a))
        tip=(0,.081*sin(a),.081*cos(a))
        tube("Rune",c,tip,.023,m,n=(6,4,10)[j%3])
        tube("Punkt",tip,(0,.084*sin(a),.084*cos(a)),.009,"gilt",n=8)

def lever():
    tube("Nabe",(-.033,0,0),(.022,0,0),.041,"copper",n=14)
    tube("Achsmutter",(.019,0,0),(.027,0,0),.022,"gilt",n=7)
    tube("Zughebel",(0,0,0),(0,.184,.063),.023,"brass",.013,n=12)
    tube("Buchse",(0,.137,.047),(0,.171,.06),.021,"night",n=12)
    oval("Knauf",(0,.189,.067),(.049,.05,.049),"signalred",16,8)
    oval("Reflex",(.024,.204,.104),(.008,.008,.008),"paper",10,5)

def stake():
    # Copper spike, a diagonal orange enamel lozenge, a pierced plumb window.
    for y,h,r,mat in [(-.29,.34,.031,"steel"),(.024,.535,.026,"brass"),
                      (.029,.082,.043,"marine"),(.117,.017,.033,"gilt"),
                      (.45,.049,.043,"marine"),(.48,.021,.051,"gilt")]:
        spindle("Schaft",0,0,y,h,r,mat,12)
    for i in range(5):
        spindle("Teilung",0,0,.199+.049*i,.023,.0275,"signalred" if i%2 else "paper",10,0)
    spindle("Fuß",0,0,.008,.024,.094,"brass",6)
    for outer,inner,material in ((.224,.144,"orange"),(.24,.213,"gilt"),(.15,.128,"marine")):
        for i in range(4):
            a=pi*.5*i+.25*pi
            r=(outer+inner)*.353553
            o=block("Lotfenster",(r*sin(a),.664+r*cos(a),0),(.71*(outer+inner),.71*(outer-inner),.066),material,.0035)
            o.rotation_euler.y=a
    spindle("Zapfen",0,0,.85,.047,.044,"marine",8)
    spindle("Leuchte",0,0,.897,.061,.033,"flamecore",12)
    spindle("Haube",0,0,.955,.018,.043,"brass",12)
    for s in (-1,1):
        for x in (-.179,.179):
            tube("Niete",(x,.664,s*.03),(x,.664,s*.041),.014,"paper",n=8)

def plumb():
    spindle("Schnur",0,0,-.061,.064,.005,"night",9,0)
    tube("Lot",(0,-.159,0),(0,-.086,0),.002,"gilt",.041,8,0)
    spindle("Kopf",0,0,-.092,.029,.041,"marine",8)
    spindle("Ring",0,0,-.073,.008,.042,"gilt",8)

if __name__=="__main__":
    for key,build in [("LotteryCase",torso),("LotteryLid",cover),("LotteryReel",roller),
                      ("LotteryLever",lever),("SurveyStake",stake),("PlumbBob",plumb)]:
        if "--" in sys.argv and key not in sys.argv[sys.argv.index("--")+1:]: continue
        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.object.delete(use_global=False)
        build()
        art.finish(key)
