"""Travelling wax churn & rising cache. Model space is metres from PackSeat."""
import sys
import bpy
import math
from pathlib import Path
from math import sin, cos, tau

sys.path.insert(0,str(Path(__file__).resolve().parent))
import WorkerModels as art
from WorkerModels import block, shell, rounded, hose, tube, mesh
from FoundryCrew import oval

art.OUT=art.ROOT/"Assets"/"WaxMaxing"/"Resources"/"Foundry"
art.FINISH.update({
    "tanned":("A34D29",.06,.40), "piping":("613226",.09,.39),
    "canary":("FFBD28",.13,.53),"core":("FFEA8A",.13,.61),"wing":("D4F5E9",.26,.62),
    "lemon":("F49819",.11,.36), "midnight":("2D2432",.02,.36)
})

def churn():
    # Warm leather back panel, rolled metal base; leave a narrow reveal at both sides.
    block("Padding",(0,.087,.013),(.331,.376,.094),"piping",.044)
    for s in (-1,1):
        x=s*.112
        hose("Brace",[(x,-.045,.012),(x*1.22,.13,.033),(x,.272,.05),
            (x,.298,.065),(x,.299,.142)],.022,"saddle",2)
        block("Shoulder buckle",(x,.258,.047),(.065,.037,.046),"gilt",.01)
    shell("Leather",[(y,0,-.055,w,d) for y,w,d in [
        (-.093,.138,.074),(-.088,.162,.09),(-.06,.173,.1),(.029,.181,.105),
        (.166,.177,.105),(.22,.169,.094),(.245,.175,.094),(.254,.16,.085)
        ]],"tanned",32,4,"y")
    for x in (-.11,.11):
        block("Bridle",(x,.062,-.148),(.032,.306,.026),"piping",.009)
        for k in range(2):
            block("Fastener",(x,-.05+k*.225,-.16),(.040,.034,.014),"gilt",.006)
            oval("Rivet",(x,-.05+k*.225,-.171),(.009,.009,.006),"gunmetal",12,5)
    for y,material in [(-.089,"brass"),(-.055,"lagoon"),(.228,"piping"),(.248,"gilt")]:
        shell("Cuff",[(y+h,0,-.055,w,d) for h,w,d in [
            (-.009,.168,.093),(-.006,.178,.102),(.009,.179,.103),(.012,.175,.097)
            ]],material,32,4.2,"y")
    block("Jaw",(0,.257,-.055),(.316,.011,.169),"midnight",.005)
    block("Enamel pocket",(0,.056,-.17),(.211,.19,.068),"lagoon",.033)
    block("Pocket piping",(0,.046,-.186),(.215,.154,.042),"gilt",.020)
    block("Pocket lid",(0,.052,-.19),(.204,.15,.043),"marine",.021)
    for k in range(11):
        block("Stitch",((k-5)*.015,-.007,-.211),(.008,.003,.003),"thread",.0009)
    for s in (-1,1):
        # The bee from the dispatch seal in relief.
        x=s*.043
        wing=oval("Wing",(x,.072,-.217),(.033,.021,.009),"wing",14,7)
        wing.rotation_euler[1]=s*-.60
        tube("Antenna",(s*.011,.091,-.22),(s*.03,.111,-.221),.0025,"gilt",n=8)
    oval("Bee",(0,.055,-.221),(.029,.044,.014),"canary",16,8)
    for y in (.043,.061):
        oval("Stripe",(0,y,-.224),(.029,.007,.014),"midnight",16,6)
    oval("Face",(0,.085,-.221),(.023,.016,.013),"midnight",14,6)
    for x in (-.009,.009):oval("Eye",(x,.088,-.233),(.004,.004,.004),"paper",8,5)
    # Right-hand receiver for the sight glass. A rising column lives in a separate mesh.
    gauge(-.157,-.159,.006)
    tube("Thermos",(.176,-.043,-.055),(.176,.15,-.055),.047,"verdigris",n=18,bevel=.004)
    tube("Cord",(.176,.152,-.055),(.176,.173,-.055),.041,"rubber",n=18)
    tube("Cork",(.176,.17,-.055),(.176,.198,-.055),.027,"stitch",n=12,bevel=.004)
    for y in (-.04,.10):
        tube("Thermos band",(.176,y,-.055),(.176,y+.022,-.055),.049,"brass",n=18)

def gauge(x,z,y):
    block("Sight glass",(x,y+.063,z),(.054,.235,.034),"night",.015)
    for h in (-.05,.168):
        tube("End cap",(x,h+y,z),(x,h+.022+y,z),.031,"gilt",n=16,bevel=.002)
    for i in range(6):
        block("Reading",(x-.019,y-.029+i*.039,z-.019),(.013,.005,.006),"paper",.001)

def cache():
    for k,(x,z,h,mat) in enumerate([(-.093,-.061,.082,"canary"),(0,-.03,.095,"core"),
        (.086,-.066,.054,"lemon"),(-.031,-.084,.041,"lemon"),(.036,-.104,.061,"canary")]):
        top=(x+sin(k*12.)*.018,h,z)
        tube("Cut wax",(x*.88,-.117,z),top,.038,mat,.035,n=7,bevel=.004)
        tube("Catchlight",(top[0],h-.005,z),(top[0],h+.002,z),.029,"core",.024,n=7)

def jet():
    # Keep a heel-width gap between the bottles for a moving level gauge.
    block("Rückenleder",(0,.11,.015),(.352,.462,.086),"piping",.038)
    block("Rückenplatte",(0,.112,-.032),(.386,.404,.055),"marine",.021)
    block("Sammler",(0,.272,-.1),(.264,.094,.093),"saddle",.018)
    block("Kühler",(0,.261,-.14),(.127,.096,.043),"brass",.012)
    for i in range(4):
        block("Schlitz",(0,.235+i*.018,-.163),(.09,.009,.007),"night",.002)
    gauge(0,-.139,.015)
    for s in (-1,1):
        x,z=.135*s,-.09
        hose("Ledergurt",[(x,-.043,.005),(x,.198,.033),(x*1.03,.256,.052),
            (x,.298,.059),(x*.95,.314,.11)],.021,"saddle",2)
        block("Schnalle",(x,.26,.048),(.066,.038,.045),"brass",.01)
        hose("Überströmleitung",[(x,.259,z),(x,.313,z),(s*.10,.333,z),(s*.061,.332,z),
            (s*.043,.305,z),(s*.043,.279,z)],.011,"copper",2)
        for tx in (x,s*.043):
            tube("Verschluss",(tx,.265,z),(tx,.31,z),.024,"gilt",n=8,bevel=.004)
        def spun(name,profile,coat,n=24):
            shell(name,[(h,x,z,r,r) for h,r in profile],coat,n,axis="y")
        spun("Behälter",[(-.148,.021),(-.132,.075),(-.111,.092),(-.083,.095),
             (.182,.095),(.21,.092),(.245,.078),(.264,.051),(.276,.024)],"lapis",32)
        spun("Tankdeckel",[(.202,.094),(.222,.091),(.249,.082),(.266,.063),(.277,.035),(.278,.02)],"brass")
        for y in (-.11,.175):
            tube("Spannband",(x,y,z),(x,y+.035,z),.101,"brass",n=32,bevel=.006)
            tube("Blanker Rand",(x,y+.029,z),(x,y+.034,z),.102,"gilt",n=32,bevel=.001)
            for dx in (-.048,.048):
                tube("Riegel",(x+dx,y+.016,z-.084),(x+dx,y+.016,z-.098),.007,"steel",n=6)
        tube("Hals",(x,-.148,z),(x,-.106,z),.058,"night",n=24)
        spun("Treibdüse",[(-.205,.078),(-.199,.081),(-.187,.081),(-.159,.062),(-.143,.061),(-.129,.071)],"gunmetal")
        tube("Ventilrand",(x,-.209,z),(x,-.191,z),.082,"brass",n=24,bevel=.004)
        tube("Flammring",(x,-.211,z),(x,-.205,z),.068,"rubber",n=24,bevel=.0015)
        tube("Glut",(x,-.212,z),(x,-.21,z),.049,"lemon",n=20,bevel=0)
        for j in range(10):
            a=tau*j/10
            tube("Rippe",(x+.082*cos(a),-.19,z+.082*sin(a)),
                 (x+.065*cos(a),-.154,z+.065*sin(a)),.0045,"copper",n=6,bevel=0)
        # Back-reading aneroid dial, moving needle pivot in JetpackView.
        for r,q,h,coat in [(.056,-.199,.04,"marine"),(.054,-.212,.017,"gilt"),
                           (.045,-.214,.006,"night"),(.041,-.216,.006,"paper")]:
            tube("Manometer",(x,.075,q+h),(x,.075,q),r,coat,n=28,bevel=.002)
        for j in range(11):
            a=(j-5)*.371
            u,v=sin(a),cos(a)
            tube("Teilung",(x+.028*u,.075+.028*v,-.217),(x+.037*u,.075+.037*v,-.217),
                 .00175,"signalred" if j>8 else "night",n=5,bevel=0)
        tube("Anschluss",(x,.075,-.217),(x,.075,-.226),.006,"brass",n=16)
        for j in range(3):
            block("Stufe",(x,-.008-j*.017,-.186),(.063-j*.013,.008,.004),"gilt",.001)
        tube("Flügelgelenk",(s*.211,.136,z),(s*.246,.136,z),.039,"brass",n=18,bevel=.005)
        tube("Kappe",(s*.238,.136,z-.02),(s*.238,.136,z-.039),.027,"gunmetal",n=14)

def wing():
    # Positive x panel. The runtime mirrors it and folds both sets on the same axis.
    def plate(points,z,d,coat):
        cnt=len(points)
        vertices=[(x,y,p) for p in (z-d,z) for x,y in points]
        faces=[tuple(range(cnt)),tuple(reversed(range(cnt,2*cnt)))]
        faces+=[(i,i+cnt,(i+1)%cnt+cnt,(i+1)%cnt) for i in range(cnt)]
        rounded(mesh("Feder",vertices,faces,coat),.004,2)
    for i in range(3):
        h=.026-i*.032; tip=.206-i*.035
        pt=[(-.008,h-.033),(.043,h-.044),(tip-.043,h-.022),(tip-.016,h-.005),
            (tip+.003,h+.03),(tip+.004,h+.05),(tip-.081,h+.024),(.02,h+.014)]
        plate(pt,-.008-i*.004,.015,"wing" if i%2==0 else "paper")
        if i==0:
            hose("Saum",[(.011,.033,-.027),(.096,.048,-.027),(.176,.064,-.027),(.209,.077,-.027)],.006,"gilt",2)
    tube("Achse",(0,0,.008),(0,0,-.045),.039,"gilt",n=20,bevel=.004)
    tube("Deckel",(0,0,-.045),(0,0,-.054),.027,"lagoon",n=18,bevel=.003)
    tube("Zentrum",(0,0,-.054),(0,0,-.06),.014,"brass",n=6)

def honeycomb():
    tube("Rahmen",(0,0,.007),(0,0,-.02),.085,"brass",n=6,bevel=.008)
    tube("Fassung",(0,0,-.018),(0,0,-.023),.075,"marine",n=6,bevel=.002)
    for i in range(7):
        a=i*tau/6+.5236
        x,y=(.042*cos(a),.042*sin(a)) if i<6 else (0,0)
        tube("Zelle",(x,y,-.021),(x,y,-.029),.022,"gilt",n=6,bevel=.001)
        tube("Barren",(x,y,-.028),(x,y,-.043),.019,"core" if i==6 else "lemon",n=6,bevel=.004)

if __name__=="__main__":
    for name,builder in [("WaxChurn",churn),("WaxCache",cache),("SkyTank",jet),
                         ("SkyWing",wing),("HoneyRack",honeycomb)]:
        if "--" in sys.argv and name not in sys.argv[sys.argv.index("--")+1:]: continue
        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.object.delete(use_global=False)
        builder()
        art.finish(name)
