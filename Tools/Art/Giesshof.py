"""Goldschicht. Workshop furniture replacement kit. One draw per finished object."""
from pathlib import Path
import math
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parent))
import Kerzental
import WorkerModels as art
from WorkerModels import block, shell, mesh, rounded, hose, tube, oval
from FoundryModels import lathe, disk, gauge
from math import sin, cos, pi, tau

def line():
    for side in (-1,1):
        for x in (-1.015,1.015):
            block("Ständer",(x,.38,side*.35),(.132,.73,.131),"shellblue",.02)
            block("Schuh",(x,.071,side*.35),(.239,.127,.237),"gunmetal",.02)
        block("Schutz",(0,.54,side*.356),(2.32,.361,.134),"shellblue",.046)
        block("Gurtführung",(0,.776,side*.48),(2.518,.246,.087),"seaglass",.041)
        block("Kante",(0,.887,side*.479),(2.431,.056,.112),"brass",.012)
        for k in range(7):
            x=(k-3)*.355
            disk("Schrauben",(x,.78,side*.53),.044,.034,"gunmetal",8)
            disk("Kopf",(x,.78,side*.55),.026,.018,"brass",6)
    for i in range(16):
        x=(i-7.5)*.153
        tube("Walze",(x,.809,-.468),(x,.809,.468),.069,"steel" if i%2 else "tempered",n=14,bevel=.004)
    for i in (-1,1):
        disk("Rolle",(1.121*i,.605,.431),.174,.166,"night",24)
        disk("Kupfer",(1.121*i,.605,.529),.113,.036,"copper",20)
        disk("Nabe",(1.121*i,.605,.559),.059,.063,"brass",9)
    for x,z in [(-.87,-.09),(-.32,.09)]:
        block("Form",(x,.925,z),(.505,.089,.605),"copper",.024)
        block("Heller Barren",(x,1.063,z),(.465,.221,.576),"apricot",.061)
        block("Siegel",(x,1.174,z),(.131,.007,.091),"honeycream",.016)
    block("Klemmkasten",(.666,.419,.501),(.531,.342,.143),"deepblue",.045)
    for i in range(3):
        disk("Leuchte",(.508+i*.15,.443,.59),.051,.055,"hotcore" if i==1 else "poppy",16)
    hose("Kabel",[(.557,.42,.3),(.367,.237,.391),(0,.224,.32),(-.711,.61,.27)],.03,"rubber")

def locker():
    block("Spind",(0,.949,0),(.917,1.84,.683),"deepblue",.046)
    for d in (-1,1):
        x=d*.22
        block("Tür",(x,.936,.341),(.416,1.757,.066),"shellblue",.027)
        block("Füllung",(x,.948,.374),(.333,1.62,.023),"kilnBlue",.014)
        for y in (.22,.284,.348,1.511,1.575,1.639):
            block("Lüftung",(x,y,.39),(.272,.035,.038),"deepblue",.011)
            block("Lippe",(x,y+.013,.41),(.287,.024,.021),"seaglass",.007)
        block("Namensschild",(x,1.338,.398),(.23,.093,.027),"brass",.011)
        block("Einlage",(x,1.338,.411),(.205,.063,.023),"sail",.007)
        hose("Griff",[(x*.57,1.04,.391),(x*.57,1.03,.473),(x*.57,.88,.473),(x*.57,.87,.391)],.025,"brass",1)
        disk("Schloss",(x*.57,.805,.407),.046,.044,"brass",16)
        disk("Loch",(x*.57,.805,.44),.017,.023,"night",9)
        for h in (.151,.881,1.68):
            tube("Angel",(d*.412,h-.046,.393),(d*.412,h+.046,.393),.026,"filed",n=8)
    block("Haube",(0,1.88,0),(.968,.107,.743),"tangerine",.027)
    block("Sockel",(0,.071,0),(.966,.137,.716),"gunmetal",.017)
    block("Kante",(0,1.899,.372),(.85,.031,.019),"brass",.004)

def valves():
    block("Verteiler",(0,.82,0),(.772,1.57,.571),"kilnBlue",.04)
    block("Tür",(0,.894,.283),(.736,1.375,.054),"lagoon",.037)
    block("Montagesockel",(0,.083,0),(.811,.153,.618),"gunmetal",.024)
    block("Front",(0,1.16,.333),(.57,.597,.067),"deepblue",.021)
    for x in (-.163,.163):
        disk("Manometer",(x,1.291,.387),.127,.074,"brass",22)
        disk("Skala",(x,1.291,.434),.105,.035,"paper",22)
        tube("Zeiger",(x,1.291,.458),(x+.055,1.346,.458),.008,"poppy",n=6)
        disk("Nadel",(x,1.291,.458),.019,.011,"night",9)
    for i in range(4):
        x=.124*(i-1.5)
        disk("Ampel",(x,1,.364),.044,.069,"hotcore" if i<2 else "orange",14)
    block("Hebelplatte",(0,.623,.356),(.178,.341,.074),"rubber",.025)
    tube("Hebel",(0,.565,.407),(0,.721,.507),.021,"filed",n=12)
    tube("Knauf",(-.091,.731,.521),(.091,.731,.521),.036,"tangerine",n=12,bevel=.011)
    for side in (-1,1):
        hose("Zuleitung",[(.228*side,1.584,0),(.228*side,1.712,0),(.264*side,1.781,-.16),(.347*side,1.472,-.254)],.039,"copper")
        for i in range(4):block("Schlitz",(.235*side,.406+i*.068,.327),(.141,.034,.034),"deepblue",.013)

def primer():
    # The desktop kit sits between the vise and terminal without obstructing its screen.
    block("Buchdeckel",(0,.043,0),(.271,.078,.304),"poppy",.016)
    block("Seiten",(0,.043,.01),(.261,.051,.306),"paper",.006)
    block("Ecke",(.104,.09,.121),(.068,.014,.078),"brass",.005)
    block("Einband",(-.119,.043,.008),(.057,.092,.331),"cord",.014)
    lathe("Becher",.258,-.022,[(0,.076),(.01,.08),(.173,.084),(.179,.074),(.162,.07),(.14,.07)],"sail",24)
    tube("Kaffee",(.258,.149,-.022),(.258,.16,-.022),.071,"cord",n=24)
    hose("Henkel",[(.318,.151,-.017),(.391,.128,-.017),(.387,.066,-.017),(.322,.05,-.017)],.013,"sail",1)
    for k in range(3):tube("Bleistift",(-.151,.103-.024*k,.159+k*.027),(.109,.13-.023*k,.171+k*.031),.011,"orange",n=6)

def crate():
    block("Dunkler Rahmen",(0,.33,0),(.773,.61,.674),"cord",.012)
    for s in (-1,1):
        for j in range(6):
            x=(j-2.5)*.126
            block("Lamelle",(x,.333,s*.341),(.122,.583,.045),"timber" if j%2 else "ashwood",.006)
            block("Deckel",(x,.333+s*.317,0),(.122,.036,.693),"timber",.005)
        for z in (-.358,.358):
            block("Träger",(s*.35,.333,z),(.089,.646,.076),"ashwood",.008)
            for y in (.071,.593):
                disk("Niet",(s*.35,y,z*1.126),.023,.024,"brass",8)
        block("Band",(.224*s,.337,0),(.061,.676,.787),"gunmetal",.008)
    for y in (.068,.605):
        block("Rahmen",(0,y,.367),(.693,.093,.045),"ashwood",.009)
    block("Etikett",(0,.327,.377),(.264,.16,.034),"sail",.009)
    disk("Prägesiegel",(0,.327,.397),.056,.022,"tangerine",14)

def tank():
    lathe("Fuß",0,0,[(.014,.436),(.125,.488),(.186,.431),(.213,.394)],"gunmetal",32)
    shell("Kessel",[(y,0,0,r,r) for y,r in [(.162,.412),(.22,.493),(.34,.526),(1.028,.523),
               (1.116,.499),(1.197,.427),(1.25,.211),(1.268,.079)]],"tangerine",32,2,"y")
    for h in (.334,.917,1.043):
        lathe("Band",0,0,[(h,.522),(h+.013,.547),(h+.061,.547),(h+.073,.524)],"brass" if h>.95 else "shellblue",32)
    tube("Messingstutzen",(0,1.21,0),(0,1.412,0),.093,"brass")
    lathe("Ventil",0,0,[(1.412,.183),(1.413,.237),(1.464,.237),(1.464,.183),(1.412,.183)],"shellblue",18)
    for i in range(4):
        tube("Speiche",(0,1.439,0),(.216*cos(i*pi/2),1.439,.216*sin(i*pi/2)),.019,"brass",n=9)
    disk("Stempel",(0,.811,.519),.185,.084,"deepblue",20)
    disk("Gussauge",(0,.811,.572),.119,.038,"hotcore",20)
    for s in (-1,1):
        hose("Rohr",[(s*.52,.31,.069),(s*.672,.476,.126),(s*.623,.935,.129),(s*.29,1.211,.117)],.046,"copper")

def spool():
    tube("Achse",(0,.369,-.244),(0,.369,.244),.195,"timber",n=24)
    for s in (-1,1):
        disk("Wange",(0,.369,s*.241),.363,.062,"ashwood",24)
        disk("Nabe",(0,.369,s*.279),.1,.07,"brass",17)
        disk("Bohrung",(0,.369,s*.325),.045,.019,"night",13)
        for j in range(5):
            disk("Niet",(.284*cos(j*tau/5),.369+.284*sin(j*tau/5),s*.276),.023,.044,"filed",8)
    for i in range(9):disk("Wicklung",(0,.369,(i-4)*.046),.292,.041,"copper" if i%2 else "roofCopper",24)
    hose("Kabel",[(.18,.51,-.188),(.337,.162,-.081),(.483,.043,.126),(.423,.031,.373)],.033,"copper")

def rack():
    for s in (-1,1):
        for f in (-1,1):
            block("Steher",(s*.74,1.05,f*.305),(.071,2.1,.073),"shellblue",.014)
            block("Fuß",(s*.74,.061,f*.305),(.134,.122,.14),"brass",.014)
        tube("Diagonalstrebe",(s*.699,.172,-.331),(-s*.699,1.991,-.331),.043,"deepblue",n=6)
    for y in (.135,.879,1.528,2.03):
        block("Holzregal",(0,y,0),(1.483,.098,.618),"timber",.011)
        block("Leiste",(0,y,.32),(1.509,.055,.042),"brass",.006)
    for k in range(4):
        x=.237*k-.481
        r=.098-.013*(k%2)
        lathe("Flasche",x,.056,[(1.605,r*.9),(1.687,r),(1.819,r),(1.88,r*.61),(1.955,r*.66)],"seaglass" if k%2 else "tangerine",18)
        tube("Korken",(x,1.949,.056),(x,1.982,.056),r*.75,"cord",n=13)
        block("Banderole",(x,1.747,.056+r),(.129,.063,.018),"paper",.006)
    for k in range(3):
        block("Sack",(.453,1.026+k*.146,0),(.433,.156,.449),"sailshade" if k!=1 else "sail",.06)

def hotbarrel():
    tube("Fass",(0,.028,0),(0,.824,0),.321,"kilnLight",n=24,bevel=.028)
    for h in (.022,.243,.576,.8):
        tube("Fassband",(0,h,0),(0,h+.053,0),.346,"brass" if h<.79 else "copper",n=24,bevel=.011)
    disk("Raute",(0,.443,.321),.134,.063,"sail",6)
    disk("Raute",(0,.443,.354),.086,.034,"tangerine",6)
    tube("Spund",(-.109,.823,0),(-.109,.884,0),.067,"night",n=12)

if __name__=="__main__":
    for name,build in [("Packer",line),("Locker",locker),("Breaker",valves),("Handbook",primer),
                       ("OakChest",crate),("Settler",tank),("WireCoil",spool),("OilRack",rack),("KilnDrum",hotbarrel)]:
        if "--" in sys.argv and name not in sys.argv[sys.argv.index("--")+1:]: continue
        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.object.delete(use_global=False)
        build()
        art.finish(name)
