"""Rebuild the WaxMaxing foundry models with Blender 4.3 in background mode."""
from pathlib import Path
import sys
import math
import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
import WorkerModels as art
from WorkerModels import block, tube, shell, mesh, hose

art.OUT = art.ROOT / "Assets/WaxMaxing/Resources/Foundry"
art.OUT.mkdir(parents=True, exist_ok=True)
art.FINISH.update({
    "brick": ("96604A", .02, .24), "brick2": ("AD7255", .02, .24),
    "brick3": ("875843", .02, .25), "grout": ("726256", .01, .18),
    "limestone": ("CCB994", .03, .30), "deck": ("908C78", .05, .25),
    "window": ("709596", .22, .72), "skyglass": ("A3BBB1", .17, .74),
    "reflect": ("B6C7AF", .18, .73), "timber": ("885E41", .04, .36),
    "lining": ("673B2E", .18, .38), "heat": ("FFAE40", .08, .58),
})


def lathe(name, x, z, profile, mat, sides=32):
    """A turned vertical casting with deliberately crisp changes of profile."""
    return shell(name, [(y, x, z, r, r) for y, r in profile], mat,
                 sides=sides, axis="y", hard=True)


def disk(name, pos, r, thickness, mat, n=32):
    x,y,z=pos
    return tube(name,(x,y,z-thickness/2),(x,y,z+thickness/2),r,mat,n=n,bevel=.002)


def gauge(x,y,z,r):
    disk("Bronze bezel",(x,y,z),r,.07,"brass")
    disk("Enamel dial",(x,y,z+.041),r*.86,.024,"paper")
    for i in range(13):
        a=math.radians(-215+20*i)
        v,w=math.cos(a),math.sin(a)
        tube("Scale",(x+v*r*.59,y+w*r*.59,z+.058),(x+v*r*.77,y+w*r*.77,z+.058),
             r*.024,"orange" if i>9 else "night",n=5,bevel=0)
    tube("Needle",(x-r*.10,y-r*.06,z+.066),(x+r*.44,y+r*.40,z+.066),r*.036,"orange",n=6,bevel=0)
    disk("Axle",(x,y,z+.073),r*.09,.012,"night",12)


def furnace():
    for x in (-.62,.62):
        for z in (-.46,.46):
            block("Cast foot",(x,.095,z),(.39,.19,.34),"gunmetal",.045)
    lathe("Cast plinth",0,0,[(.12,.73),(.16,.87),(.26,.87),(.32,.73)],"night")
    lathe("Lower ironwork",0,0,[(.26,.73),(.37,.77),(.69,.77),(.78,.74)],"gunmetal")
    lathe("Creamline",0,0,[(.69,.78),(.72,.805),(.755,.805)],"brass")
    lathe("Enamel cauldron",0,0,[(.74,.75),(.85,.83),(1.17,.845),(1.38,.77),(1.46,.73)],"lagoon")
    lathe("Rolled copper lip",0,0,[(1.4,.76),(1.43,.825),(1.48,.825),(1.515,.79)],"copper")
    lathe("Refractory lip",0,0,[(1.49,.75),(1.515,.72)],"lining")
    lathe("Liquid pool",0,0,[(1.514,.67),(1.521,.66)],"heat")
    for j in range(12):
        a=j*math.tau/12
        x,z=math.sin(a),math.cos(a)
        tube("Tie bolt",(.79*x,.80,.79*z),(.79*x,.985,.79*z),.032,"brass",n=6)
    disk("Fire door",(0,.50,.72),.335,.16,"night")
    disk("Fire door rim",(0,.50,.81),.295,.09,"copper")
    disk("Inspection glass",(0,.50,.86),.247,.04,"heat")
    for i in range(-2,3):
        y=.5+i*.082
        w=math.sqrt(.225**2-(i*.082)**2)
        block("Door grate",(0,y,.897),(w*2,.036,.045),"gunmetal",.009)
    for side in (-1,1):
        x=side*.76
        hose("Bail handle",[(x,1.04,.24),(x*1.22,1.17,.2),(x*1.24,1.18,-.13),(x,1.04,-.19)],.037,"brass")
    hose("Gauge manifold",[(-.63,.87,.42),(-.78,.91,.56),(-.78,1.28,.58)],.035,"copper")
    gauge(-.78,1.38,.6,.15)
    lathe("Stack socket",.55,-.55,[(1.22,.25),(1.35,.28),(1.43,.235),(1.53,.20)],"night")
    hose("Curved flue",[(.55,1.46,-.55),(.55,1.96,-.55),(.55,2.16,-.8),(.55,2.36,-1.0),(.55,3.23,-1.0)],.165,"gunmetal")
    for y in (2.55,3.08): lathe("Stove pipe band",.55,-1,[(y,.172),(y+.045,.18)],"brass")
    lathe("Chimney cap",.55,-1,[(3.18,.19),(3.24,.255),(3.29,.24)],"night")


def console():
    for x in (-.67,.67):
        for z in (-.31,.31):
            block("Iron foot",(x,.08,z),(.18,.16,.18),"gunmetal",.022)
    block("Pedestal",(0,.47,0),(1.50,.80,.81),"lagoon",.065)
    block("Drawers",(-.22,.50,.418),(.88,.59,.032),"night",.018)
    for j in range(3):
        y=.31+j*.19
        block("Enamel drawer",(-.22,y,.444),(.835,.159,.035),"turquoise",.012)
        block("Pull",(-.22,y+.028,.472),(.21,.024,.042),"brass",.009)
    for j in range(6):
        block("Louvre",(.52,.32+j*.075,.43),(.22,.025,.045),"gunmetal",.006)
    block("Workbench hardwood top",(0,.92,0),(1.84,.16,1.00),"timber",.045)
    block("Brass edge",(0,.93,.502),(1.79,.041,.024),"brass",.007)
    shell("Instrument housing",[(.99,0,-.095,.67,.24),(1.09,0,-.095,.69,.25),
          (1.47,0,-.13,.655,.205),(1.53,0,-.14,.59,.18)],"lagoon",sides=24,power=5,axis="y",hard=True)
    block("Control fascia",(0,1.299,.115),(1.20,.351,.081),"night",.035)
    block("Display bezel",(-.15,1.31,.161),(.70,.252,.025),"brass",.022)
    block("Tally display",(-.15,1.31,.178),(.65,.207,.018),"glass",.012)
    for i in range(5):
        block("Phosphor line",(-.39+i*.117,1.27+.014*i,.192),(.075,.032+.027*i,.006),"paper",.002)
    gauge(.383,1.32,.17,.112)
    for x in (-.34,-.13,.08):
        block("Stamped key",(x,1.01,.307),(.143,.04,.113),"paper",.012)
    tube("Lever",(.53,1.00,.31),(.57,1.12,.38),.012,"gunmetal")
    disk("Lever knob",(.573,1.13,.39),.045,.051,"orange",12)


def walls():
    # One four-metre brick bay; the mortar and individual brick faces form a single draw.
    block("Mortar bed",(0,2.21,-.27),(4,4.42,.46),"grout",.008)
    by_finish={m:([],[]) for m in ("brick","brick2","brick3")}
    for row in range(22):
        for col in range(-1,10):
            a=max(-1.996,-2+col*.46+(row%2)*.23+.010)
            b=min(1.996,-2+(col+1)*.46+(row%2)*.23-.008)
            y=.032+row*.196
            if b<=a: continue
            variant=("brick","brick","brick3","brick","brick2","brick")[(row*17+col*7+row//2)%6]
            v,f=by_finish[variant];i=len(v)
            v.extend([(a,y,-.029),(b,y,-.029),(b,y+.168,-.029),(a,y+.168,-.029),
                      (a+.012,y+.006,-.017),(b-.012,y+.006,-.017),(b-.012,y+.157,-.017),(a+.012,y+.157,-.017)])
            f.extend([tuple(i+k for k in face) for face in [(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(3,2,1,0)]])
    for m,(v,f) in by_finish.items():mesh("Brickwork",v,f,m)
    # Round-topped factory window, with a deep soldier arch and inset mullions.
    cx,cy,r=0,2.61,1.18
    def arch(rad,bottom,z):
        arc=[(cx+math.cos(i*math.pi/20)*rad,cy+math.sin(i*math.pi/20)*rad,z) for i in range(21)]
        return [(cx-rad,bottom,z),(cx+rad,bottom,z)]+arc
    def plate(name,outline,mat):
        n=len(outline);v=outline+[(x,y,z-.043) for x,y,z in outline]
        mesh(name,v,[tuple(range(n)),tuple(range(n,n*2))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)],mat)
    plate("Arched frame",arch(r+.12,1.06,.062),"night")
    plate("Greenhouse glass",arch(r,1.18,.089),"window")
    for i in range(13):
        a=(i+.03)*math.pi/13; b=(i+.97)*math.pi/13
        plate("Segmental arch",[(math.cos(t)*rr,cy+math.sin(t)*rr,.126) for t,rr in [(a,r+.12),(b,r+.12),(b,r+.27),(a,r+.27)]],"limestone" if i%3 else "brick2")
    for x in (-.78,-.39,0,.39,.78):
        h=cy+math.sqrt(r*r-x*x)-1.18
        block("Glazing bar",(x,1.18+h/2,.118),(.037,h,.041),"night",.004)
    for y in (1.76,2.34,2.93,3.39):
        w=r if y<=cy else math.sqrt(r*r-(y-cy)**2)
        block("Transom",(0,y,.126),(2*w,.035,.041),"night",.004)
    for x in (-1.91,1.91):
        block("Column",(x,2.16,.055),(.15,4.32,.19),"lagoon",.012)
        block("Plinth",(x,.26,.08),(.25,.52,.29),"limestone",.019)
    block("Lintel",(0,4.36,.02),(4,.19,.62),"limestone",.025)
    block("Sill",(0,1.11,.13),(2.63,.15,.31),"limestone",.019)


def truss():
    for z,y in [(-.03,4.30),(1.75,4.06),(3.50,3.82)]:
        block("Purlin",(0,y,z),(4.04,.105,.14),"night",.012)
    roof=block("Standing seam roof",(0,4.17,1.68),(4,.115,3.76),"lagoon",.018)
    roof.rotation_euler.x=math.radians(-7.8)
    for x in (-1.85,-1.23,-.61,.01,.63,1.25,1.87):
        tube("Standing seam",(x,4.485,-.16),(x,3.97,3.52),.026,"turquoise",n=6,bevel=0)
    for z in (.0,3.46):
        block("Edge beam",(0,4.20-z*.14,z),(4.04,.24,.13),"night",.015)
        block("Edge trim",(0,4.21-z*.14,z+.076),(4.04,.044,.026),"brass",.003)
    tube("Diagonal canopy stay",(-1.88,2.30,.08),(-1.88,3.71,3.21),.061,"lagoon",n=8)
    tube("Hanger",(0,4.11,1.38),(0,3.56,1.38),.017,"gunmetal")
    lathe("Pendant shade",0,1.38,[(3.38,.22),(3.41,.245),(3.53,.12),(3.57,.045)],"lagoon",20)
    lathe("Pendant lens",0,1.38,[(3.372,.185),(3.385,.21)],"paper",20)


def chimney():
    lathe("Chimney footing",0,0,[(0,1.2),(.4,1.24),(.65,1.08)],"limestone")
    lathe("Tapered stack",0,0,[(.62,1.06),(5,.82),(10,.58),(15.5,.48)],"brick2",32)
    for y in (1.1,4.7,8.2,11.7,14.8,15.4):
        r=1.06-.58*min(1,(y-.62)/14.8)
        lathe("Iron hoop",0,0,[(y,r+.05),(y+.12,r+.05)],"gunmetal")
    lathe("Cornice",0,0,[(15.36,.51),(15.51,.66),(15.7,.67),(15.79,.62)],"brick3")
    lathe("Open stack",0,0,[(15.785,.49),(15.793,.49)],"night")


def silo():
    for i in range(4):
        x,z=math.cos(i*math.pi/2+.785)*1.09,math.sin(i*math.pi/2+.785)*1.09
        block("Support foot",(x,1.08,z),(.18,2.16,.18),"gunmetal",.017)
        block("Foot pad",(x,.08,z),(.42,.16,.4),"night",.018)
    lathe("Receiver vessel",0,0,[(.65,.28),(1.8,1.17),(2.03,1.37),(5.15,1.37),(5.43,1.18),(5.64,.62),(5.73,.20)],"turquoise",32)
    for y in (2.03,3.45,5.12):
        lathe("Vessel seam",0,0,[(y,1.38),(y+.075,1.39)],"steel")
    lathe("Manhole",0,0,[(5.70,.38),(5.77,.42),(5.85,.39)],"brass")
    for x in (-.19,.19): tube("Ladder stile",(x,.24,1.46),(x,5.34,1.46),.03,"gunmetal",n=8)
    for i in range(18):
        tube("Rung",(-.2,.34+i*.28,1.46),(.2,.34+i*.28,1.46),.019,"steel",n=8,bevel=0)


if __name__=="__main__":
    for name,build in [("Melter",furnace),("Workstation",console),("WindowBay",walls),("Canopy",truss),("Stack",chimney),("Silo",silo)]:
        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.object.delete(use_global=False)
        build()
        art.finish(name)
