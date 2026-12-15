"""Original parade pieces for the one-screen Kerzental cup, Blender 4.3."""
from pathlib import Path
import sys
import bpy
from math import cos,sin,pi,tau
sys.path.insert(0,str(Path(__file__).resolve().parent))
import Kerzental
import WorkerModels as art
from WorkerModels import block, shell, mesh, rounded, hose, tube, oval
from FoundryModels import lathe, disk
from Presswerk import row,seal,spindle

def podium():
    # Nominal height 40 cm. The assembled line varies the height by finishing place.
    block("Gussfuß",(0,.044,0),(.968,.088,.926),"deepblue",.035)
    block("Zierband",(0,.068,0),(.954,.027,.91),"brass",.012)
    block("Zarge",(0,.208,0),(.921,.293,.881),"lagoon",.043)
    block("Kante",(0,.335,0),(.942,.041,.904),"gilt",.018)
    block("Tritt",(0,.367,0),(.98,.066,.927),"marine",.024)
    for i in range(-5,6):
        block("Leiste",(0,.397,i*.074),(.861,.006,.052),"verdigris",.003)
    for s in (-1,1):
        block("Eckstück",(s*.406,.197,.429),(.095,.244,.056),"copper",.014)
        for y in (.127,.263):
            disk("Niete",(s*.406,y,.461),.021,.021,"gilt",6)
        for i in range(3):
            block("Strebe",(s*(.211+.041*i),.193,.443),(.025,.114,.021),"seaglass",.007)
def medal():
    disk("Schild",(0,0,.001),.121,.048,"brass",12)
    disk("Prägung",(0,0,.027),.097,.021,"night",12)
    for i in range(6):
        a=tau*i/6
        disk("Wabe",(.054*cos(a),.054*sin(a),.043),.023,.018,"gilt",6)
    disk("Kern",(0,0,.042),.022,.025,"hotcore",6)

def backdrop():
    # A portable, pleated stage cloth with sewn-on contrasting panels.
    art.FINISH.update({"velour":("174859",.06,.27),"inset":("215568",.06,.28),
                       "ribbon":("A8363F",.05,.26),"hem":("7B2A31",.04,.28)})
    for j in range(19):
        x=(j-9)*.36
        mat="velour" if j%2==0 else "inset"
        if j<3 or j>15: mat="ribbon" if j in (1,17) else "hem"
        ring=[(x-.18+.045*i,.028*cos(i*pi*.5)) for i in range(9)]
        ring+= [(x+.18,-.066),(x-.18,-.066)]
        Kerzental.joined("Samtbahn",[[(a,y,b) for a,b in ring] for y in (.16,2.994)], mat,False)
    for h in (.18,2.93,3.027):
        tube("Messingstange",(-3.52,h,.032),(3.52,h,.032),.043,"brass",n=10)
    for side in (-1,1):
        x=side*3.411
        tube("Stütze",(x,0,.026),(x,3.104,.026),.053,"shellblue",n=10)
        oval("Kugel",(x,3.103,.026),(.095,.12,.095),"gilt")
        for u in (2.37,2.43,3.24):
            block("Borte",(side*u,1.56,.037),(.024,2.66,.018),"apricot",.004)
        for i in range(11):
            u=(i+1)*.243
            h=2.995-.237*sin(u/2.95*pi)
            tube("Girlande",(side*(u-.245),2.995-.237*sin((u-.245)/2.95*pi),.096),(side*u,h,.096),.015,"cord",n=6)
            disk("Lichterkette",(side*u,h-.045,.103),.043,.038,"hotcore",8)
        for j in range(6):
            h=2.457-.406*j
            disk("Paillette",(side*2.844,h,.067),.093,.031,"apricot",4)
            disk("Kern",(side*2.844,h,.095),.051,.022,"velvet",4)
        for i in range(3):
            h=2.74-i*.088
            tube("Schwinge",(side*.223,h,.081),(side*(1.189-.237*i),h+.114,.081),
                 .039,"brass",.012,8)
    disk("Zunftsiegel",(0,2.694,.09),.329,.087,"brass",12)
    disk("Zunftfarbe",(0,2.694,.15),.289,.069,"night",12)
    for i in range(6):
        a=tau*i/6
        disk("Waben",(.149*cos(a),2.694+.149*sin(a),.19),.071,.032,"gilt",6)
    disk("Mitte",(0,2.694,.19),.066,.034,"hotcore",6)

def cup():
    # Inverted petals make the bowl read as a single flower of amber in a brass setting.
    lathe("Mahagoni",0,0,[(0,.152),(.016,.16),(.03,.16),(.054,.14),(.083,.136),(.093,.131)],"saddle",12)
    spindle("Sockelband",0,0,.014,.017,.163,"brass",12)
    spindle("Fuß",0,0,.083,.022,.137,"gilt",24)
    lathe("Stiel",0,0,[(.097,.112),(.13,.103),(.177,.051),(.212,.042),(.251,.065),(.26,.061)],"brass",24)
    spindle("Ring",0,0,.16,.031,.072,"marine",16)
    spindle("Fassung",0,0,.193,.013,.067,"gilt",16)
    lathe("Blütenkelch",0,0,[(.231,.043),(.268,.109),(.335,.152),(.393,.171),(.435,.175),
            (.473,.188),(.471,.158),(.451,.152),(.354,.113),(.319,.068)],"gilt",32)
    spindle("Kragen",0,0,.41,.031,.18,"verdigris",32)
    spindle("Kante",0,0,.442,.014,.184,"brass",32)
    for x,z,a in row(.158,16):
        tube("Lichtgrat",(.39*x,.259,.39*z),(x,.39,z),.008,"apricot",.004,8)
    for s in (-1,1):
        hose("Ranke",[(s*.152,.41,0),(s*.261,.491,0),(s*.303,.421,0),
            (s*.236,.344,0),(s*.158,.298,0),(s*.092,.269,0)],.021,"brass",2)
        disk("Perle",(s*.253,.457,.009),.029,.032,"gilt",12)
        for j in range(4):
            leaf=oval("Lorbeer",(s*(.261-.039*j),.354-.024*j,.012),(.021,.036,.012),"gilt")
            leaf.rotation_euler.y=s*.66
    disk("Fassung",(0,.374,.163),.082,.031,"copper",12)
    disk("Kamee",(0,.374,.184),.07,.022,"marine",12)
    for s in (-1,1):
        p=oval("Flügel",(s*.037,.395,.202),(.021,.03,.008),"paper")
        p.rotation_euler.y=s*.57
    disk("Kopf",(0,.402,.206),.022,.008,"brass",12)
    oval("Biene",(0,.366,.201),(.027,.036,.013),"gilt")
    for y in (.357,.373):
        block("Streifen",(0,y,.215),(.042,.006,.004),"saddle",.001)
    for x,z,a in row(.096,8):
        tube("Bernsteinsplitter",(x*.51,.411,z*.51),(x*1.14,.533,z*1.14),.053,"apricot",.003,6,0)
    shell("Honigtropfen",[(h,0,0,r,r) for h,r in [(.426,.021),(.48,.069),(.524,.077),
               (.575,.064),(.632,.022),(.681,.002)]],"hotcore",9,axis="y",hard=True)

if __name__=="__main__":
    for key,build in [("Podium",podium),("PodiumSeal",medal),("CupCloth",backdrop),("HoneyCup",cup)]:
        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.object.delete(use_global=False)
        build()
        art.finish(key)
