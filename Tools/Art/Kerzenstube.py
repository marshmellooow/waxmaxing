"""Hand-turned candle bench, spindle, plaited wick and paper lights. Unity Y axis."""
from pathlib import Path
from math import sin,cos,tau,pi
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parent))
import Kerzental
import WorkerModels as art
from WorkerModels import block, shell, mesh, oval, tube, hose
from FoundryModels import lathe, disk
from Presswerk import row, spindle

def ring(y,r,h,colour):
    lathe("Drehring",0,0,[(y,r-.07),(y+.04,r),(y+h-.036,r),(y+h,r-.07)],colour,48)

def brass():
    lathe("Standsockel",0,0,[(-2.01,.01),(-2.01,4.27),(-1.92,4.43),(-1.77,4.49),
        (-1.6,4.45),(-1.5,4.28),(-1.38,4.23),(-.83,4.16),(-.62,3.98),(-.6,.01)],"marine",48)
    ring(-1.83,4.51,.16,"gilt")
    ring(-1.51,4.37,.13,"copper")
    ring(-.92,4.29,.17,"brass")
    lathe("Wachsschale",0,0,[(-.74,2.4),(-.59,3.76),(-.52,4.1),(-.37,4.32),(-.19,4.3),
        (-.11,4.12),(-.21,3.9),(-.29,3.52),(-.11,3.28),(-.051,.012)],"brass",48)
    spindle("Schiefer",0,0,-.157,.143,3.44,"shellblue",48,.025)
    for x,z,a in row(4.21,24):
        tube("Niet",(x*.961,-1.147,z*.961),(x*1.014,-1.147,z*1.014),.113,"gilt",n=8,bevel=.012)
    for i,(x,z,a) in enumerate(row(3.887,48)):
        block("Teilung",(x,-.185,z),(.054,.06,.36 if i%4==0 else .19),"sail",.012).rotation_euler.z=-a
    for s in (-1,1):
        block("Holzauflage",(s*3.1,-2.16,0),(1.54,.48,6.03),"cedar",.15)

def cabinet():
    # A shallow alcove behind the portable bench. At the demonstration angle
    # only the edges reveal the pots, shelves, pins and the sides of the arch.
    block("Hinterwand",(-6,6,-6.43),(54,38,.68),"deepblue",.17)
    for i in range(-19,12):
        x=i*1.72
        block("Leiste",(x,6,-5.985),(1.695,36,.29),"shellblue" if i%7 else "marine",.075)
        if i%2==0:
            block("Fuge",(x-.86,7,-5.793),(.047,30,.079),"copper",.013)
    block("Fassung",(0,7,-5.732),(14.59,29,.48),"brass",.38)
    block("Filz",(0,7,-5.394),(14.27,29,.41),"deepblue",.27)
    for s in (-1,1):
        x=s*6.79
        block("Messleiste",(x,5.64,-5.145),(.21,15,.09),"brass",.038)
        for i in range(25):
            block("Teilstrich",(x-s*(.19 if i%4==0 else .105),i*.5,-5.061),(.47 if i%4==0 else .22,.059,.059),"sailshade",.012)
        for level in (-.57,12.74):
            disk("Lager",(x,level,-5.04),.211,.107,"gilt",12)
            disk("Schlitz",(x,level,-4.975),.07,.121,"copper",6)
        for k in range(3):
            path=[]
            for i in range(31):
                a=i*pi/60
                path.append((s*cos(a)*(6.81-.233*k),12.54+sin(a)*(4.69-.2*k),-5.01))
            hose("Rundbogen",path,.069 if k!=1 else .043,"brass" if k!=1 else "castgold",1)
        for i in range(4):
            disk("Stern",(s*(4.59+.51*sin(i*1.44)),13.03-i*2.88,-5.128),.162,.078,"brass",4)
        for i in range(3):
            y=i*5.36+.072
            block("Regal",(s*10.56,y-1.42,-4.155),(6.16,.41,3.55),"cedar",.107)
            block("Kante",(s*10.56,y-1.266,-2.36),(6.19,.197,.191),"brass",.042)
            for k in range(2):
                x=s*(8.86+2.67*k)
                u=y-1.19
                col=["candle","verdigris","poppy","sail","firjade","gilt"][(i*2+k)%6]
                lathe("Glasur",x,-3.69,[(u,.74),(u+.12,1),(u+2.4,.983),(u+2.62,.75),
                    (u+2.92,.55),(u+3.1,.55),(u+3.13,.01)],col,20)
                spindle("Korken",x,-3.69,u+3.02,.37,.59,"auburn",16,.024)
                spindle("Hals",x,-3.69,u+2.793,.135,.68,"brass",16,.02)
                block("Etikett",(x,u+1.12,-2.637),(1.21,.916,.105),"paper",.048)
                disk("Wachssiegel",(x,u+1.12,-2.561),.296,.087,"copper",6)
    for j in range(8):
        z=-5.4+j*1.649
        block("Holztisch",(-5,-2.71,z),(41,.67,1.63),"auburn" if j%3==0 else "cedar",.073)
        for s in (-1,1):
            spindle("Tischnagel",s*6.42,z,-2.432,.089,.092,"gilt",8)
    for s in (-1,1):
        x=s*6.41
        spindle("Farbtopf",x,.24,-2.39,2.77,1.123,"marine",24,.061)
        spindle("Rand",x,.24,.199,.27,1.194,"brass",24,.054)
        spindle("Farbe",x,.24,.391,.094,1.033,"tangerine" if s==1 else "hotcore",24,.007)
        for i in range(3):
            a=(i-1)*.52
            start=(x+a,.09,.16)
            end=(x+a*1.47,.66+i*.43,.33+.17*i)
            tube("Rührholz",start,end,.114,"sailshade",n=8)

def wick():
    for j in range(3):
        path=[]
        for i in range(14):
            a=tau*j/3+i*.795
            path.append((.109*cos(a)+.0017*i*i,11.67+.12*i,.109*sin(a)+.007*i))
        hose("Gedrehter Docht",path,.096,"wick" if j else "cord",1)
    oval("Glut",(.275,13.16,.093),(.221,.28,.22),"heat")

def scraper():
    # Tool tip at origin, extends out to the left side in workshop coordinates.
    tube("Griff",(.91,0,0),(3.36,0,0),.208,"cedar",r2=.269,n=18,bevel=.057)
    for x,r,col in ((.93,.235,"brass"),(1.13,.221,"paper"),(2.94,.274,"brass"),(3.28,.281,"gilt")):
        tube("Band",(x,0,0),(x+.107,0,0),r,col,n=18,bevel=.026)
    block("Klinge",(.54,-.007,0),(1.11,.123,.417),"steel",.036)
    block("Lippe",(.09,.032,0),(.18,.087,.45),"gilt",.024)
    tube("Griffende",(3.372,0,0),(3.413,0,0),.186,"marine",n=12,bevel=.021)

def lantern():
    lathe("Leuchtballon",0,0,[(0,.215),(.16,.29),(.34,.36),(.59,.362),(.75,.306),(.88,.211),
                               (.924,.106),(.924,.01)],"hotcore",12)
    for x,z,a in row(1,6):
        hose("Seide",[(x*r,y,z*r) for y,r in [(0,.224),(.26,.35),(.55,.375),(.765,.321),(.89,.198)]],.014,"tangerine",1)
    for y,r in ((.0,.22),(.841,.251)):
        spindle("Rand",0,0,y,.048,r,"castgold",12,.008)
    for x,z,a in row(.34,6):
        tube("Punkt",(x,.43,z),(x*1.14,.43,z*1.14),.061,"gilt",n=6)
    spindle("Licht",0,0,-.105,.157,.082,"copper",12,.008)

for key,make in (("TurningBench",brass),("LightWick",wick),("TurningTool",scraper),("SilkLantern",lantern),("GlazeCase",cabinet)):
    if "--" in sys.argv and len(sys.argv)>sys.argv.index("--")+1 and key not in sys.argv[sys.argv.index("--")+1:]: continue
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    make()
    art.finish(key)
