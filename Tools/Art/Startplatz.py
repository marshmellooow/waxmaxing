"""Blender 4.3. Static pump house for the WaxMaxing launch site.
Game axes in metres. The dial faces the flight deck (-Z). The two level
columns, the needle, the sign, and the retracting feed are fitted at runtime.
"""
from pathlib import Path
import sys
import bpy

sys.path.insert(0,str(Path(__file__).resolve().parent))
import Kerzental  # shared enamel and metal palette
import WorkerModels as art
from WorkerModels import block, tube, hose, shell
from FoundryModels import lathe, disk
from math import sin, cos, pi, tau


def cap(x,y,z,r,paint="brass"):
    tube("Hex cap",(x,y,z),(x,y,z-.025),r,paint,n=6,bevel=.003)


def valve(x,y,z,r):
    # Cast handwheel, with a square spindle.
    disk("Boss",(x,y,z+.077),r*.63,.15,"gunmetal",18)
    disk("Seal",(x,y,z-.014),r*.38,.073,"gilt",16)
    for k in range(5):
        a=tau*k/5
        tube("Wheel spoke",(x,y,z-.06),(x+r*.94*sin(a),y+r*.94*cos(a),z-.084),
             r*.098,"tangerine",n=8,bevel=0)
    for k in range(16):
        a=tau*k/16
        b=tau*(k+1)/16
        tube("Wheel rim",(x+r*cos(a),y+r*sin(a),z-.084),(x+r*cos(b),y+r*sin(b),z-.084),
             r*.137,"signalred",n=8,bevel=0)
    cap(x,y,z-.074,r*.19,"brass")


def tank(s):
    x=1.54*s
    # Inset base, rolled shoulders, raised brass belly seams and bolted lid.
    lathe("Iron shoe",x,0,[(.11,.717),(.17,.757),(.25,.732),(.34,.565)],"gunmetal",32)
    shell("Jacket",[(y,x,0,r,r) for y,r in [
        (.26,.474),(.31,.546),(.425,.637),(.54,.656),(.68,.656),(1.85,.656),
        (2.03,.651),(2.14,.596),(2.23,.498),(2.289,.371),(2.313,.236)]],
        "kilnLight",32,axis="y")
    for y,r,w,mat in [(.29,.588,.074,"copper"),(.478,.675,.108,"brass"),(.584,.677,.022,"gilt"),
                      (1.84,.677,.028,"gilt"),(1.896,.683,.109,"brass"),(2.045,.653,.03,"copper")]:
        lathe("Belly seam",x,0,[(y,r-.024),(y+.009,r),(y+w-.006,r),(y+w,r-.013)],mat)
    for k in range(12):
        a=k*tau/12
        for y in (.531,1.951):
            tube("Rivet",(x+.678*sin(a),y,.678*cos(a)),(x+.702*sin(a),y,.702*cos(a)),.03,"night",n=6,bevel=0)
    # A ribbed sight glass with pressure ticks. Its golden meniscus moves with excavation.
    block("Window frame",(x,1.224,-.634),(.56,1.155,.17),"marine",.072)
    block("Copper seal",(x,1.224,-.72),(.43,1.082,.071),"gilt",.034)
    block("Sight glass",(x,1.224,-.76),(.343,1.005,.035),"night",.018)
    for i in range(9):
        block("Division",(x+.115*s,.797+.108*i,-.782),(.09 if i%4==0 else .046,.012,.014),
              "sail",0)
    for y in (.736,1.71):
        for dx in (-.232,.232):
            cap(x+dx,y,-.713,.021)
    for dx in (-.48,.48):
        tube("Bell guard",(x+dx,.51,-.491),(x+dx,1.918,-.491),.034,"copper",n=12)
        for y in (.605,1.823):
            tube("Guard collar",(x+dx,y-.067,-.491),(x+dx,y+.067,-.491),.06,"gilt",n=10)
    lathe("Head flange",x,0,[(2.24,.232),(2.276,.301),(2.36,.301),(2.4,.221)],"brass",24)
    tube("Nut",(x,2.4,0),(x,2.493,0),.165,"gunmetal",n=8)
    hose("Return bend",[(x,2.4,0),(x,2.64,0),(x-.192*s,2.786,0),(.72*s,2.786,0),(.38*s,2.63,0)],.084,"copper",1)
    for dx in (1.07,1.24):
        tube("Union",((dx-.033)*s,2.786,0),((dx+.033)*s,2.786,0),.121,"brass",n=10)
    # Pipe loops and isolators. A pair of warm stripes marks the feed side.
    xx=2.651*s
    hose("Steam pipe",[(x+.55*s,1.753,0),(xx-.24*s,1.753,0),(xx,1.54,0),
         (xx,.684,0),(xx-.226*s,.44,0),(x+.514*s,.44,0)],.102,"copper",2)
    for y in (.707,1.474):
        tube("Seal",(xx,y-.068,0),(xx,y+.068,0),.155,"gunmetal",n=10)
        tube("Gilded clamp",(xx,y-.028,0),(xx,y+.028,0),.16,"gilt",n=10)
    tube("Valve spindle",(xx,1.121,0),(xx,1.121,-.419),.126,"lagoon",n=12)
    valve(xx,1.121,-.493,.235)
    for dx in (-.31,.31):
        hose("Supply pipe",[(x+dx,.48,-.41),(x+dx,.255,-.628),(x+dx,.236,-1.03),
             (x+dx,.147,-1.232),(x+dx,.038,-1.266)],.061,"brass",1)


def console():
    block("Instrument box",(0,1.32,.004),(1.36,2.36,1.026),"deepblue",.13)
    for s in (-1,1):
        block("Border",(.574*s,1.263,-.521),(.086,1.964,.095),"brass",.028)
        for j in range(3):
            cap(.577*s,.42+j*.795,-.57,.026)
        tube("Upper post",(.431*s,1.93,-.214),(.431*s,2.76,-.214),.068,"copper",n=12)
    # The cream manometer is read from the gangway.
    for r,z,d,mat in [(.506,-.514,.212,"lagoon"),(.46,-.628,.076,"brass"),
                      (.418,-.672,.038,"night"),(.393,-.69,.019,"paper")]:
        disk("Pressure dial",(0,1.501,z),r,d,mat,40)
    for k in range(21):
        a=(k/20-.5)*pi*1.52
        r=.253 if k%5==0 else .293
        tube("Scale",(r*sin(a),1.501+r*cos(a),-.713),(.35*sin(a),1.501+.35*cos(a),-.713),
             .017 if k%5==0 else .009,"verdigris" if k>=17 else "night",n=6,bevel=0)
    cap(0,1.501,-.766,.054,"copper")
    for i in range(6):
        block("Intake", (0,.396+i*.091,-.523),(.744,.037,.081),"tempered",.012)
    block("Billboard moulding",(0,2.518,-.485),(2.192,.735,.138),"brass",.063)
    block("Enamel",(0,2.518,-.566),(2.115,.665,.088),"deepblue",.041)
    for x in (-.97,.97):
        for y in (2.274,2.76):
            cap(x,y,-.61,.026)


def manifold():
    # Plate is anchored below the original floor. Only the lower deck is shaded when the shaft opens.
    block("Foundations",(0,-.071,0),(6.015,.263,2.55),"night",.041)
    block("Rim",(0,.068,0),(5.937,.077,2.47),"brass",.034)
    block("Walk plate",(0,.128,0),(5.89,.081,2.375),"marine",.032)
    for s in (-1,1):
        tank(s)
        for i in range(7):
            x=s*(.25+i*.387)
            block("Tread",(x,.169,-1.035),(.224,.018,.159),"tempered",.006)
        for x in (2.831,):
            for z in (-1.09,1):
                tube("Stud",(s*x,.114,z),(s*x,.28,z),.081,"gunmetal",n=8)
                tube("Marker lamp",(s*x,.271,z),(s*x,.395,z),.066,"hotcore",n=12)
                tube("Cap",(s*x,.395,z),(s*x,.428,z),.075,"brass",n=8)
        # One protected duct per tank runs to a breakaway coupling at the flight deck.
        x=1.54*s
        block("Channel",(x,.04,-2.253),(.58,.14,2.032),"gunmetal",.026)
        for dx in (-.202,.202):
            tube("Armored pipe",(x+dx,.125,-1.134),(x+dx,.125,-3.244),.064,"copper",n=14)
        for i in range(5):
            z=-1.447-.348*i
            block("Lug",(x,.15,z),(.595,.124,.079),"brass",.013)
            block("Glass window",(x,.127,z-.175),(.179,.058,.222),"hotcore",.016)
        block("Coupling",(x,.198,-3.29),(.781,.432,.437),"deepblue",.06)
        for r,z,d,mat in [(.168,-3.511,.056,"brass"),(.131,-3.562,.063,"turquoise"),(.09,-3.607,.034,"night")]:
            disk("Snap lock",(x,.22,z),r,d,mat,18)
    console()


if __name__=="__main__":
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    manifold()
    art.finish("LaunchTanks")
