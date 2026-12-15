"""Build the Gießhof, its cooling-water tower and the eroded rock formations in Blender."""
import math
import random
import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
import FoundryModels as foundry
import WorkerModels as art
from FoundryModels import disk, gauge, lathe
from WorkerModels import block, tube, shell, mesh, hose, rounded

art.FINISH.update({
    "kilnBlue": ("28686A", .36, .52), "kilnLight": ("357A76", .34, .56),
    "oxide": ("794A38", .16, .29), "kilnBrick": ("B86E48", .03, .20),
    "kilnBrickLight": ("CB8759", .03, .23), "kilnBrickDark": ("9D5940", .04, .20),
    "goldwax": ("F2B34E", .02, .46), "goldwax2": ("DA913D", .02, .43),
    "roofCopper": ("A6654A", .32, .39), "sandFoot": ("B48361", .015, .14),
    "silt": ("C59870", .02, .20), "shale": ("9D6854", .01, .18),
    "ochreRock": ("C27E59", .02, .20), "roseRock": ("AC6D52", .01, .16),
    "lightRock": ("DCAD7F", .03, .19), "rimRock": ("D09B72", .02, .19),
    "lowSage": ("798270", .01, .26), "sageFace": ("9A9C76", .01, .26),
    "dry": ("C3A777", .01, .20), "glassBlue": ("79A19B", .10, .60)
})


def wedge(label, start, end, profile, finish):
    """An individual curved casting or firebrick, including its exposed end faces."""
    verts = [(math.sin(a)*r, y, math.cos(a)*r)
             for a in (start, (start+end)/2, end) for r,y in profile]
    n=len(profile)
    faces=[tuple(range(n)),tuple(range(2*n,3*n))]
    faces.extend((k*n+j, k*n+(j+1)%n, (k+1)*n+(j+1)%n, (k+1)*n+j)
                 for k in range(2) for j in range(n))
    return mesh(label,verts,faces,finish)


def kiln():
    for x in (-.61,.61):
        for z in (-.5,.5):
            block("Cast shoe",(x,.085,z),(.37,.17,.34),"night",.035)
            block("Bronze foundation plate",(x,.17,z),(.29,.028,.27),"oxide",.009)
    lathe("Casting base",0,0,[(.10,.71),(.14,.83),(.22,.82),(.26,.74)],"gunmetal")
    lathe("Refractory backing",0,0,[(.22,.735),(.77,.732)],"lining")
    finishes=("kilnBrick","kilnBrickLight","kilnBrick","kilnBrickDark","kilnBrick")
    for row in range(3):
        for j in range(16):
            start=(j+.5*(row%2))*math.tau/16
            y=.234+.158*row
            wedge("Fired refractory block",start+.009,start+math.tau/16-.009,
                  ((.718,y),(.744,y),(.759,y+.012),(.759,y+.133),(.744,y+.145),(.718,y+.145)),
                  finishes[(row*7+j*3)%len(finishes)])
    lathe("Smelter girth flange",0,0,[(.695,.75),(.722,.81),(.762,.81),(.79,.75)],"gunmetal")
    lathe("Witness line",0,0,[(.734,.818),(.748,.818)],"brass")
    lathe("Pressure vessel",0,0,[(.75,.694),(.87,.79),(1.18,.798),(1.44,.712)],"night")
    for j in range(12):
        a=(j-.5)*math.tau/12; b=a+math.tau/12
        wedge("Pressed enamel belly",a+.008,b-.008,
              ((.697,.768),(.716,.778),(.805,.868),(.827,1.10),(.817,1.196),
               (.754,1.368),(.737,1.429),(.713,1.429),(.697,1.318)),
              "kilnBlue" if j%4 else "kilnLight")
        x,z=math.sin(a),math.cos(a)
        for y,r in ((.84,.796),(1.28,.797)):
            tube("Cap screw",(x*(r-.012),y,z*(r-.012)),(x*(r+.027),y,z*(r+.027)),.026,
                 "brass" if j%3 else "copper",n=6,bevel=0)
    lathe("Spun copper spill rim",0,0,[(1.37,.736),(1.397,.79),(1.426,.804),(1.438,.847),
             (1.474,.854),(1.504,.834),(1.522,.798),(1.522,.712),(1.494,.696)],"copper")
    lathe("Fired inner lip",0,0,[(1.49,.696),(1.521,.696),(1.521,.656)],"lining")
    lathe("Hot bath",0,0,[(1.50,.659),(1.521,.659)],"heat")
    # Real fire, liquid, splashes and flywheel are animated in Unity in these clear apertures.
    disk("Hinged grate surround",(0,.50,.735),.339,.163,"night")
    disk("Copper door",(0,.50,.808),.304,.087,"oxide")
    disk("Lathed bezel",(0,.50,.853),.267,.050,"brass")
    disk("Fire window",(0,.50,.868),.245,.025,"ember")
    for j in range(-2,3):
        y=.5+j*.083; w=math.sqrt(.225**2-(j*.083)**2)
        block("Grate bar",(0,y,.899),(2*w,.034,.045),"gunmetal",.007)
    for y in (.365,.625):
        tube("Hinge barrel",(-.281,y-.038,.817),(-.281,y+.038,.817),.032,"brass",n=10)
    tube("Door clasp",(.262,.50,.812),(.393,.50,.845),.026,"brass",n=8)
    tube("Lever grip",(.384,.449,.852),(.384,.562,.852),.026,"night",n=12)
    block("Sightglass backing",(.48,1.055,.674),(.085,.774,.026),"night",.011)
    for y in (.695,1.416):
        block("Sightglass ferrule",(.48,y,.698),(.093,.045,.042),"brass",.007)
    for i in range(6):
        block("Gauge graduation",(.548,.780+i*.101,.665),(.037 if i%2 else .057,.009,.014),"paper",.001)
    hose("Manometer siphon",[(-.583,1.02,.40),(-.82,1.04,.54),(-.844,1.22,.59),(-.79,1.34,.57)],.038,"copper")
    gauge(-.79,1.495,.57,.168)
    lathe("Flue neck",.47,-.55,[(1.18,.221),(1.28,.237),(1.36,.19),(1.52,.19)],"gunmetal")
    hose("Hammered exhaust elbow",[(.47,1.38,-.55),(.47,1.79,-.55),(.47,2.035,-.55),
              (.47,2.335,-.67),(.47,2.478,-.99),(.47,2.493,-1.41),(.47,2.493,-2.49)],.152,"gunmetal",3)
    for z,r,mat in ((-1.39,.179,"copper"),(-1.48,.176,"oxide"),(-2.41,.227,"night")):
        tube("Flanged exhaust joint",(.47,2.493,z-.026),(.47,2.493,z+.026),r,mat,n=24)
    for y in (1.56,1.94):
        lathe("Stove band",.47,-.55,[(y,.161),(y+.043,.168)],"brass",24)
    hose("Draw-off pipe",[(.64,.43,-.32),(1.02,.44,-.32),(1.13,.57,-.45),(1.13,.61,-.88),
                          (1.13,.61,-1.36)],.064,"copper")
    tube("Wheel journal",(.70,.68,.10),(.87,.68,.10),.070,"gunmetal",n=16)


def tower():
    for x in (-1.62,1.62):
        for z in (-1.62,1.62):
            block("Pile shoe",(x,.22,z),(.71,.46,.71),"limestone",.042)
            tube("Tapered steel leg",(x,.41,z),(x*.70,6.04,z*.70),.113,"night",r2=.092,n=8)
    for side in (-1,1):
        for lower,upper,lo,hi in ((.66,2.93,1.60,1.43),(3.01,5.67,1.43,1.15)):
            tube("Sway brace",(-lo,lower,side*lo),(hi,upper,side*hi),.049,"turquoise",n=6,bevel=0)
            tube("Sway brace",(lo,lower,side*lo),(-hi,upper,side*hi),.049,"lagoon",n=6,bevel=0)
            tube("Sway brace",(side*lo,lower,-lo),(side*hi,upper,hi),.049,"lagoon",n=6,bevel=0)
            tube("Landing stringer",(-hi,upper,side*hi),(hi,upper,side*hi),.069,"night",n=8,bevel=0)
    hose("Cooling water downpipe",[(.34,.04,.23),(.34,.4,.23),(.34,.66,.23),(.34,5.5,.23),(.10,6.01,0)],.153,"copper")
    lathe("Tank bowl",0,0,[(5.27,.49),(5.41,.75),(5.94,1.80),(6.2,2.06),(6.38,2.10),(8.94,2.10)],"lagoon")
    lathe("Weathered service gallery",0,0,[(6.16,2.07),(6.19,2.41),(6.28,2.41),(6.31,2.09)],"gunmetal")
    for j in range(16):
        a=j*math.tau/16;b=(j+1)*math.tau/16
        x,z=math.cos(a),math.sin(a)
        tube("Safety stanchion",(x*2.37,6.26,z*2.37),(x*2.37,6.86,z*2.37),.026,"night",n=6,bevel=0)
        for y in (6.58,6.85):
            tube("Gallery rail",(x*2.37,y,z*2.37),(math.cos(b)*2.37,y,math.sin(b)*2.37),.022,"brass",n=6,bevel=0)
        for y in (7.23,8.61):
            tube("Tank rivet",(x*2.093,y,z*2.093),(x*2.13,y,z*2.13),.043,"copper",n=7,bevel=0)
    for y in (6.95,7.30,8.50,8.88):
        lathe("Tank hoop",0,0,[(y,2.106),(y+.052,2.127)],"brass" if y<7 or y>8.8 else "oxide")
    lathe("Flared eaves",0,0,[(8.89,2.109),(8.97,2.286),(9.05,2.275)],"oxide")
    lathe("Copper pitched roof",0,0,[(9.015,2.277),(9.26,1.76),(10.21,.35),(10.32,.13)],"roofCopper",24)
    for i in range(12):
        a=i*math.tau/12;c,s=math.cos(a),math.sin(a)
        tube("Folded roof seam",(2.27*c,9.043,2.27*s),(.32*c,10.23,.32*s),.022,"copper",n=7,bevel=0)
    lathe("Roof finial",0,0,[(10.21,.17),(10.39,.18),(10.55,.065),(10.78,.025)],"brass",12)
    for x in (-.23,.23):
        tube("Access ladder",(x,.26,1.89),(x,6.31,1.89),.037,"steel",n=8)
    for i in range(19):
        tube("Rung",(-.24,.48+i*.309,1.89),(.24,.48+i*.309,1.89),.025,"gunmetal",n=8,bevel=0)


def cart():
    for x in (-.61,.61):
        tube("Axle",(x,.212,-.484),(x,.212,.484),.048,"night",n=10)
        for s in (-1,1):
            tube("Rail wheel",(x,.217,s*.418),(x,.217,s*.483),.164,"gunmetal",n=18)
            tube("Wheel flange",(x,.217,s*.399),(x,.217,s*.425),.187,"night",n=18)
            tube("Brass wheel bearing",(x,.217,s*.485),(x,.217,s*.511),.047,"brass",n=10)
    block("Riveted underframe",(0,.38,0),(1.83,.18,.88),"night",.044)
    for i in range(6):
        block("Bed plank",(-.793+i*.317,.504,0),(.311,.084,1.05),"timber",.012)
    for s in (-1,1):
        block("Painted toe board",(0,.59,s*.505),(1.94,.163,.056),"lagoon",.012)
        for x in (-.70,.0,.70):
            tube("Bed rivet",(x,.595,s*.527),(x,.595,s*.546),.025,"brass",n=8,bevel=0)
        tube("Buffer",(s*.93,.417,0),(s*1.09,.417,0),.088,"copper",n=10)
    for x,z,y,yaw,mat in [(-.48,-.21,.56,-4,"goldwax2"),(.34,-.20,.56,3,"goldwax"),
                          (-.44,.20,.56,1,"goldwax"),(.41,.196,.56,-7,"goldwax2"),
                          (-.06,-.04,.836,6,"goldwax")]:
        a=shell("Stacked wax casting",[(0,0,0,.351,.160),(.034,0,0,.379,.182),
                (.216,.007,-.005,.345,.168),(.27,-.013,.002,.294,.126)],mat,sides=16,power=4.2,axis="y",hard=True)
        a.location=art.p(x,y,z);a.rotation_euler.z=math.radians(yaw)
    for z in (-.34,.34):
        tube("Push handle upright",(-.81,.51,z),(-.99,.98,z),.035,"lagoon",n=10)
    tube("Oiled wood grip",(-.99,.98,-.347),(-.99,.98,.347),.046,"timber",n=12)


def sawbay():
    # Four metres of sawtooth factory roof. A high, shallow northlight faces the work yard.
    outline=[(-2,4.19),(-2,4.38),(-1.40,6.08),(2,4.64),(2,4.19)]
    verts=[(x,y,z) for z in (-5.2,.0) for x,y in outline]; n=len(outline)
    mesh("Brick northlight gable",verts,[tuple(range(n)),tuple(range(n,2*n))]+
         [(j,(j+1)%n,n+(j+1)%n,n+j) for j in range(n)],"brick3")
    verts=[(-1.50,6.13,.12),(2.15,4.63,.12),(2.15,4.63,-5.33),(-1.50,6.13,-5.33)]
    mesh("Jacketed shed roof",verts+[ (x,y-.085,z) for x,y,z in verts ],
         [(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],"lagoon")
    for z in (.09,-1.24,-2.57,-3.90,-5.20):
        tube("Standing seam",(-1.46,6.15,z),(2.1,4.68,z),.032,"turquoise",n=6,bevel=0)
    for i in range(5):
        z=-.09-i*1.025
        v=[(-1.971,4.53,z),(-1.481,5.958,z),(-1.481,5.958,z-.916),(-1.971,4.53,z-.916)]
        mesh("Clerestory glass",v+[(x-.023,y,z) for x,y,z in v],[(0,1,2,3),(4,5,6,7),
            (0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],"glassBlue")
    v=[(-1.76,4.62,.01),(-1.37,5.85,.01),(1.36,4.62,.01)]
    mesh("Gable glazing",v+[(x,y,.045) for x,y,_ in v],[(0,1,2),(3,4,5),(0,1,4,3),(1,2,5,4),(2,0,3,5)],"glassBlue")
    for x in (-1.13,-.55,.03,.61):
        h=5.77-(x+1.15)*.44
        tube("Northlight mullion",(x,4.61,.068),(x,h,.068),.032,"night",n=6,bevel=0)


def outcrop(seed, pillars):
    rng=random.Random(seed)

    def formation(x,z,rx,rz,height,tilt,cap):
        n=rng.randrange(10,15)
        corners=[(i+rng.uniform(-.19,.19))*math.tau/n for i in range(n)]
        indent=[rng.uniform(.76,1.14) for i in range(n)]
        crowns=[rng.uniform(-.12,.04) for i in range(n)]
        layers=[(-.33,1.84,"sandFoot"),(.07,1.47,"silt"),(.24,.96,"roseRock"),
                (.37,.86,"ochreRock"),(.50,.72,"roseRock"),(.535,.75,"ochreRock"),
                (.58,.67,"rimRock"),(.76,.57,"ochreRock"),(.785,.59,"roseRock"),
                (.90,.48,"ochreRock"),(.975,.42,"rimRock"),(1,.28,cap)]
        verts=[]; faces=[]; pigments=[]
        for row,(h,r,material) in enumerate(layers):
            for i,a in enumerate(corners):
                k=r*indent[i]*(1+rng.uniform(-.056,.056))
                crest=crowns[i]*(.28+.72*max(0,h))
                wobble=.051*math.sin(a+.7*h)+.025*math.cos(a*2+1.8*h)
                verts.append((x+math.cos(a)*k*rx+tilt*h,height*(h+crest+wobble),z+math.sin(a)*k*rz+.55*h))
                if row:
                    start=(row-1)*n; j=(i+1)%n
                    faces.append((start+i,start+j,start+j+n,start+i+n))
                    pigments.append("roseRock" if i%7==3 and row>2 else material)
        faces.extend([tuple(range(n)),tuple(range(len(verts)-n,len(verts)))])
        pigments.extend(["sandFoot",cap])
        polychrome("Weathered fin",verts,faces,pigments)

    for x,z,rx,rz,h,lean in pillars:
        formation(x,z,rx,rz,h,lean,"rimRock")
    for i in range(7):
        a=rng.random()*math.tau;d=rng.uniform(4.4,9.5)
        x=math.cos(a)*d;z=math.sin(a)*d*.65
        r=rng.uniform(.6,1.9)
        shell("Fallen capstone",[(-1.4,0,0,r,r*.63),(.09,-.04,.08,r*1.13,r*.76),
              (.30+r*.24,r*.09,.02,r*.71,r*.45)],"silt" if i%3 else "roseRock",
              sides=7,power=2,axis="y",hard=True).location=art.p(x,0,z)


def polychrome(name,verts,faces,pigments):
    slots=list(dict.fromkeys(pigments))
    rock=mesh(name,verts,faces,slots[0])
    for mat in slots[1:]: art.setup(rock,name,mat)
    for face,finish in zip(rock.data.polygons,pigments):
        face.material_index=slots.index(finish)
    return rock


def debris(name,x,y,z,r,rng):
    n=rng.randrange(5,8);verts=[];faces=[];inks=[]
    stretch=rng.uniform(.48,.82); slope=rng.uniform(-.29,.29)
    angles=[(i+rng.uniform(-.17,.17))*math.tau/n for i in range(n)]
    rad=[rng.uniform(.77,1.14) for _ in range(n)]
    for k,(h,width) in enumerate([(-1.9,.94),(.04,1),(.29,.84),(.68,.48)]):
        for i,a in enumerate(angles):
            dx=math.cos(a)*rad[i]*width;dz=math.sin(a)*rad[i]*width
            verts.append((x+r*(dx+.16*k),y+r*(h+slope*dx+.12*math.sin(2*a)),z+r*stretch*dz))
            if not k: continue
            j=(i+1)%n;b=(k-1)*n
            faces.append((b+i,b+j,b+j+n,b+i+n))
            inks.append(("sandFoot","ochreRock","rimRock")[(i//3+k)%3])
    faces.extend([tuple(range(n)),tuple(range(3*n,4*n))]);inks.extend(["sandFoot","silt"])
    polychrome(name,verts,faces,inks)


def scarp():
    rng=random.Random(8403);n=21
    crest=[.10,.13,.21,.26,.29,.40,.41,.45,.64,.70,.74,.73,.68,.64,.53,.54,.40,.31,.21,.15,.08]
    offset=[rng.uniform(-1.8,1.8) for i in range(n)]
    fault=[rng.uniform(-.12,.095) for i in range(n)]
    xx=[(i-(n-1)/2)*2.55+rng.uniform(-.54,.54) for i in range(n)]
    stations=[(-.36,8.50,"sandFoot"),(.02,7.75,"silt"),(.13,4.95,"sandFoot"),(.25,2.50,"roseRock"),
              (.37,1.42,"ochreRock"),(.40,1.56,"silt"),(.48,1.04,"roseRock"),(.69,.38,"ochreRock"),
              (.76,.58,"rimRock"),(.97,-.89,"ochreRock"),(1,-1.47,"rimRock")]
    verts=[];faces=[];inks=[]
    for row,(h,push,mat) in enumerate(stations):
        for i,x in enumerate(xx):
            height=crest[i]*19
            y=height*h+height*fault[i]*math.sin(h*2.5+i*.21)
            z=push+offset[i]+1.48*math.sin(i*.84)+rng.uniform(-.38,.38)
            verts.append((x+.65*math.sin(i*.44+h*2),y,z))
            if not row or not i: continue
            b=(row-1)*n+i-1
            faces.extend([(b,b+1,b+n+1),(b,b+n+1,b+n)])
            facecolor="roseRock" if i in (5,12,16) and row>3 else mat
            inks.extend([facecolor,facecolor if i%7!=2 or row<3 else "ochreRock"])
    back=len(verts)
    for i,x in enumerate(xx): verts.append((x,crest[i]*17.4,-6.70+offset[i]*.7))
    for i,x in enumerate(xx): verts.append((x,-3.4,-9.20+offset[i]*.5))
    for i in range(n-1):
        cap=(len(stations)-1)*n+i
        faces.extend([(cap,cap+1,back+i+1,back+i),(back+i,back+i+1,back+n+i+1,back+n+i),
                      (i,i+1,back+n+i+1,back+n+i)])
        inks.extend(["rimRock","roseRock","sandFoot"])
    e0=tuple(j*n for j in range(len(stations)))+(back,back+n)
    e1=tuple(j*n+n-1 for j in range(len(stations)))+(back+n-1,back+2*n-1)
    faces.extend([e0,e1]);inks.extend(["silt","silt"])
    polychrome("Broken escarpment",verts,faces,inks)
    for j in range(24):
        x=rng.uniform(-26,23);z=rng.uniform(3.2,11.8)
        debris("Scree block",x,.02,z,rng.uniform(.5,2.35),rng)


def boulders():
    rng=random.Random(661)
    for x,z,r in ((0,0,1.10),(-.74,.36,.51),(.76,-.58,.86),(1.64,.42,.38),(-1.66,-.21,.34),(.28,1.11,.22)):
        debris("Worn talus",x,-.015,z,r,rng)


def scrub():
    rng=random.Random(33)
    for bx,bz,k in ((0,0,1),(.48,.15,.6),(-.20,.42,.38)):
        for i in range(13):
            a=i*2.4+rng.uniform(-.12,.12);dx,dz=math.cos(a),math.sin(a)
            r=k*rng.uniform(.23,.63);tip=k*rng.uniform(.28,.83)
            w=k*rng.uniform(.034,.071)
            v=[(bx,.012,bz),(bx+dx*r*.50-dz*w,k*.17,bz+dz*r*.50+dx*w),
               (bx+dx*r*.48,k*.26,bz+dz*r*.48),(bx+dx*r,tip,bz+dz*r),
               (bx+dx*r*.50+dz*w,k*.17,bz+dz*r*.50-dx*w)]
            mesh("Folded plant leaf",v,[(0,1,2),(1,3,2),(2,3,4),(0,2,4),(0,4,1),(4,3,1)],
                 "dry" if i%6==0 else "sageFace" if i%3==0 else "lowSage")


def guard():
    # One four-metre bay. The next bay supplies the post at the far end.
    block("Stone sill",(0,.082,0),(4,.164,.20),"limestone",0)
    for x in (-1.88,.12):
        block("Anchor plate",(x,.18,0),(.207,.041,.188),"gunmetal",0)
        block("Pressed safety upright",(x,.57,0),(.076,.80,.088),"lagoon",0)
        block("Cream post cap",(x,.96,0),(.095,.064,.105),"brass",0)
    tube("Lower bar",(-2,.51,0),(2,.51,0),.029,"gunmetal",n=8,bevel=0)
    tube("Tubular handrail",(-2,.966,0),(2,.966,0),.043,"brass",n=10,bevel=0)


if __name__=="__main__":
    builders=[("BasinKiln",kiln),("CoolingTower",tower),("IngotCart",cart),("NorthlightHall",sawbay),
              ("RimMesa",lambda: outcrop(209,[(0,0,8.9,4.3,8.6,.9),(-6.0,1,4.7,3.4,4.2,-.2),
                                               (7.2,.9,4,3,5.8,.25)])),
              ("TwinStacks",lambda: outcrop(91,[(-2.9,0,2.55,2.5,14.9,1.0),(2.65,-1.4,1.9,1.95,13,-.30),
                                                (-4.75,.11,1.29,1.27,6.41,-.42),(1.49,.48,.84,1.13,5,.32)])),
              ("CanyonScarp",scarp),("CanyonTalus",boulders),("BasinSage",scrub),("BasinRail",guard)]
    for name,build in builders:
        if "--" in sys.argv and name not in sys.argv[sys.argv.index("--")+1:]: continue
        bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete(use_global=False)
        build(); art.finish(name)
