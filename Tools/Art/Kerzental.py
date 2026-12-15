"""Original scenery, airship and moving cargo for the Kerzental. Invoke in Blender 4.3.
All dimensions are metres in Unity axes. The origin of each moving part is its axle.
"""
from pathlib import Path
import math
import random
import sys
import bpy

sys.path.insert(0,str(Path(__file__).resolve().parent))
import DuneFoundry
import WorkerModels as art
from WorkerModels import block, shell, mesh, rounded, hose, tube, oval
from FoundryModels import lathe, disk
from math import sin, cos, pi, tau

art.FINISH.update({
    "tangerine":("DF5A35",.16,.41), "poppy":("B83821",.11,.36),
    "sail":("FFF2C8",.02,.37), "sailshade":("D5AA75",.04,.26),
    "candle":("F39B3E",.05,.45),"apricot":("FACA6C",.06,.53),
    "honeycream":("FFF1B6",.05,.54),"castgold":("E67725",.06,.37),
    "hotcore":("FFEB90",.015,.82), "cord":("633B31",.09,.22),
    "wick":("362538",.04,.2), "shellblue":("16505C",.4,.51),
    "deepblue":("123644",.36,.63),"seaglass":("45A799",.21,.56),
    "firblue":("193E48",.02,.22),"pine":("28564F",.01,.22),
    "firjade":("357466",.01,.24),"firlight":("639370",.01,.25),
    "auburn":("763F2A",.015,.2),"cedar":("BA643B",.02,.27),
    "bluebell":("9B79BA",.03,.27), "rudbeckia":("FFA837",.01,.22),
    "bee":("F9A129",.02,.23),"velvet":("482831",.03,.24),
    "smoke":("124454",.54,.8),"lemon":("FFDC4C",.15,.42)
})

def joined(name,rings,colour,smooth=True):
    size=len(rings[0])
    faces=[]
    for j in range(len(rings)-1):
        for i in range(size):
            k=j*size+i
            n=j*size+(i+1)%size
            faces.append((k,n,n+size,k+size))
    faces.extend((tuple(reversed(range(size))),tuple(range((len(rings)-1)*size,len(rings)*size))))
    return mesh(name,[p for loop in rings for p in loop],faces,colour,smooth)

def poured(x,y,z,height,r,salt,wick=False):
    rng=random.Random(salt)
    N=64 if wick else 28
    ph=rng.random()*tau
    drips=[]
    for j in range(13 if wick else 8):
        drips.append((j*tau/(13 if wick else 8)+ph,rng.uniform(.31,2.1),rng.uniform(.056,.136)))
    def point(a,pct,radial,melt=0,buckle=0):
        m=sum(d*math.exp(-((math.remainder(a-b,tau)/w)**2)) for b,d,w in drips)
        irregular=.026*cos(3*a+ph)+.041*sin(2*a+ph)+.016*cos(8*a)
        curve=radial*r*(1+irregular)
        yy=height*pct+buckle*r*(.047*cos(a*3+1.6)+.036*sin(a*5)-.07*cos(a-ph))-melt*r*m
        return (x+curve*cos(a),y+yy,z+curve*sin(a))
    def form(label,mat,profile):
        rings=[[point(tau*i/N,*p) for i in range(N)] for p in profile]
        joined(label,rings,mat)
    form("Fluted wax", "candle" if wick else "castgold",[
        (-.16,1.22),(.014,1.16),(.055,1.06),(.153,.987),(.437,1.014),(.75,.982),
        (.935,.995,0,.7),(.96,.979,0,1),(.98,.915,0,1),(.965,.71,0,.25)])
    form("Molten rim","apricot" if wick else "candle",[
        (.815,.84,.13),(.887,.997,.62,1),(.894,1.038,.62,1),
        (.91,1.062,.61,1),(.924,1.047,.54,1),(.978,1.031,.16,1),
        (1,1.022,0,1),(1.014,.969,0,.92),(1.011,.823,0,.82),
        (.982,.65,0,.51),(.977,.40,0,.12),(.976,.01)])
    form("Ivory lip","honeycream" if wick else "apricot",[
        (.937,.94,.18,1),(.958,1.042,.19,1),(.966,1.055,.16,1),
        (.995,1.051,.045,1),(1.014,1.012,0,1),(1.024,.969,0,1),
        (1.021,.858,0,.92),(1,.73,0,.5),(.989,.63,0,.27),(.984,.04)])
    for a,d,w in drips:
        scale=r*w
        # Round-ended trails emerging from the rim.
        end=(.899*height-r*d*.59)
        h=height*.973-end
        k=.94 if d>.6 else .82
        x0,_,z0=point(a,.88,1.024)
        shell("Cooled drip",[(y+end+h*t,x0+.10*scale*cos(a)*q,z0+.1*scale*sin(a)*q,
                  scale*q*k,scale*q*k) for t,q in [(-.057,.16),(-.048,.67),(0,1.08),(.092,1.09),
                  (.26,.77),(.47,.68),(.70,.72),(.91,.97),(1,.53)]],
              "apricot" if wick else "candle",10,2,"y")
    if not wick:return
    top=y+height
    lathe("Bright pool",x,z,[(top-.46,1.67),(top-.104,1.57),(top-.082,1.40),(top-.076,.24)],"hotcore",40)
    for j in range(3):
        path=[]
        for i in range(11):
            a=tau*j/3+i*.795
            path.append((x+.114*cos(a)+.0027*i*i,top-.24+.153*i,z+.114*sin(a)+.009*i))
        hose("Plaited wick",path,.088,"wick" if j else "cord",1)
    oval("Ember",(x+.27,top+1.28,z+.09),(.22,.269,.22),"heat")

def taper(): poured(0,0,0,12,2.46,624,True)
def flows():
    for k,item in enumerate([(0,0,0,5.6,2.53),(-2.87,0,-.8,3.8,1.76),(2.92,-.27,.14,4.1,1.52),
                   (1.3,-.48,1.62,2.04,1.76),(-1.92,-.21,1.5,2.7,.96),(-3.64,-.26,1,1.77,.97)]):
        poured(*item,2269+k)

def wing(name,verts,direction,width,mat):
    n=len(verts)
    upper=[tuple(p[i]+direction[i]*width for i in range(3)) for p in verts]
    lower=[tuple(p[i]-direction[i]*width for i in range(3)) for p in verts]
    sides=[(j,(j+1)%n,n+(j+1)%n,n+j) for j in range(n)]
    return rounded(mesh(name,lower+upper,sides+[tuple(range(n)),tuple(reversed(range(n,n*2)))],mat),min(.067,width*.58),2)

def mailship():
    # Hydrogen cells in an inflated envelope. Taut circumferential bands and ropes
    # are independent of the actual orange and cream sailcloth panels.
    stations=[(-8.96,.14),(-8.5,.67),(-7.6,1.19),(-6.3,1.73),(-4.9,2.24),
              (-3.17,2.72),(-1.38,3.015),(.42,3.14),(2.09,3.10),(3.66,2.925),
              (5.16,2.54),(6.37,2.016),(7.22,1.36),(7.66,.745),(7.83,.21)]
    N=12
    verts=[]; faces=[]; materials=[]
    def sail(x,r,a,s=1):return (x,r*cos(a)*s+.1,r*sin(a)*s)
    for k in range(N):
        first=len(verts)
        for x,r in stations:
            for j in range(7):
                a=tau*(k+j/6-.5)/N
                verts.append(sail(x,r,a,1+.018*sin(j*pi/6)))
        for t in range(len(stations)-1):
            for j in range(6):
                a=first+t*7+j;b=a+1
                faces.append((a,b,b+7,a+7))
                materials.append(2 if t<1 or t==13 else k%2)
    balloon=mesh("Seidenhülle",verts,faces,"sail",True)
    art.setup(balloon,"Seidenhülle","tangerine")
    art.setup(balloon,"Seidenhülle","poppy")
    for f,m in zip(balloon.data.polygons,materials):f.material_index=m
    for k in range(N):
        hose("Verschnürung",[sail(x,r,(k+.5)*tau/N,1.007) for x,r in stations],.029,"sailshade",0)
    for j in [2,5,8,11,13]:
        x,r=stations[j]
        slope=(stations[j+1][1]-stations[j-1][1])/(stations[j+1][0]-stations[j-1][0])
        shell("Zugband",[(x+d,0,.1,r+d*slope+.061,r+d*slope+.061) for d in (-.045,.045)],
              "brass" if j in (2,13) else "cord",40,axis="x")
    tube("Nasenring",(7.63,.1,0),(7.936,.10,0),.81,"shellblue",.31,32,.02)
    for direction in [-1,1]:
        p=[(-8.1,.10+.4*direction,0),(-9.67,.1+3.46*direction,0),(-8.4,.1+3.58*direction,0),
           (-5.35,.1+1.9*direction,0),(-5.3,.1+1.2*direction,0)]
        wing("Seitenruder",p,(0,0,1),.115,"shellblue")
        wing("Höhenruder",[(x,z+.1,y-.1) for x,y,z in p],(0,1,0),.118,"shellblue")
        for q in (p,[(x,z+.1,y-.1) for x,y,z in p]):
            for a,b in zip(q[:3],q[1:4]):tube("Umlauf",a,b,.081,"brass",n=8,bevel=0)
        for side in (-1,1):
            disk("Schiffssiegel",(-8.43,.10+2.62*direction,.137*side),.399,.047,"sail",22)
            disk("Kern",(-8.43,.10+2.62*direction,.17*side),.229,.063,"poppy",22)
    tube("Spitze",(7.78,.10,0),(8.405,.1,0),.48,"brass",.076,20,.02)
    tube("Heck",(-9.29,.10,0),(-8.63,.1,0),.12,"brass",.63,20,.024)
    # Bronze undercarriage with sky-blue pilot house and warm little portholes.
    for side in (-1,1):
        for x in (-3.17,2.09):
            for q in (-.86,.89):
                tube("Verstrebung",(x,-1.34,side*(2.25 if x<0 else 2.73)),
                     (x*.47+.62+q,-3.984,side*1.04),.038,"cord",n=7,bevel=0)
            tube("Querzug",(x,-2.16,side*.73),(x*.54+.64,-4.285,side*.71),.079,"brass",n=9,bevel=0)
        tube("Hülle",(5.5,-1.42,side*.95),(2.74,-4.22,side*.88),.035,"cord",n=7,bevel=0)
        tube("Hülle",(-6.2,-1.21,side*.66),(-1.9,-4.22,side*.74),.035,"cord",n=7,bevel=0)
        tube("Motorausleger",(-.94,-4.581,side*.95),(-1.225,-4.57,side*2.35),.105,"gunmetal",n=11)
        tube("Motorgehäuse",(-1.98,-4.57,side*2.35),(-.39,-4.57,side*2.35),.365,"poppy",.246,16,.059)
        for x in (-1.98,-1.86,-1.71,-1.58):
            tube("Kühlrippe",(x,-4.57,side*2.35),(x+.065,-4.57,side*2.35),.414,"brass",n=16,bevel=.012)
    shell("Kiel",[(-5.66,.36,0,1.18,.365),(-5.5,.445,0,2.08,.738),(-5.142,.629,0,2.63,1.034),
          (-4.906,.712,0,2.685,1.142),(-4.081,.69,0,2.616,1.068),(-3.91,.619,0,2.129,.84)],
          "shellblue",24,3.8,"y")
    for y,r,t in [(-5.42,2.163,.849),(-4.941,2.776,1.185),(-4.02,2.81,1.184)]:
        shell("Scheuerleiste",[(y+d,.712,0,r,t) for d in (-.082,.082)],"brass",26,3.85,"y")
    for side in (-1,1):
        for i in range(7):
            x=.72+.64*(i-3)
            z=side*(1.106-.105*((i-3)/3)**4)
            block("Bullauge",(x,-4.482,z),(.56,.54,.097),"deepblue",.085)
            block("Fensterglas",(x,-4.482,z+side*.052),(.443,.416,.081),"hotcore",.073)
    block("Brücke",(3.335,-4.485,0),(.14,.591,1.33),"hotcore",.066)
    for z in (-.55,0,.55):block("Rahmen",(3.43,-4.481,z),(.055,.784,.074),"shellblue",.018)
    tube("Korb",(-2.01,-4.5,0),(-2.67,-4.5,0),.37,"copper",.24,16,.061)
    lathe("Signal",.611,0,[(-6.12,.149),(-6.03,.319),(-5.79,.325),(-5.68,.243),(-5.59,.316)],"hotcore",12)

def propeller():
    tube("Schwungrad",(-.272,0,0),(.05,0,0),.184,"brass",.239,16,.048)
    for i in range(3):
        a=tau*i/3
        def radial(h,r):return (.01,h*cos(a)-r*sin(a),h*sin(a)+r*cos(a))
        wing("Rotor",[radial(.104,-.041),radial(.48,-.17),radial(1.11,-.16),radial(1.19,.049),
            radial(.691,.197),radial(.218,.11)],(1,0,0),.044,"ashwood")
        tube("Spitze",radial(1.07,-.154),radial(1.07,.069),.063,"sail",n=9,bevel=.01)

def tower():
    # Cable saddle at y=11.8. Planted feet follow the actual terrain height.
    for s in (-1,1):
        for q in (-1,1):
            x,z=s*1.45,q*1.14
            block("Betonschuh",(x,0,z),(.78,1.6,.847),"limestone",.11)
            tube("Mast",(x,.34,z),(.58*s,11.44,q*.492),.208,"shellblue",.124,8,.014)
            for i in range(4):
                t=i/4;u=(i+1)/4
                a=(s*(1.445-.864*t),.481+10.7*t,q*(1.13-.64*t))
                b=(-s*(1.445-.864*u),.481+10.7*u,q*(1.13-.64*u))
                c=(s*(1.445-.864*u),.481+10.7*u,-q*(1.13-.64*u))
                tube("Kreuz",a,b,.067,"seaglass",n=6,bevel=0)
                tube("Kreuz",a,c,.067,"seaglass",n=6,bevel=0)
    for i in range(5):
        h=.568+2.67*i
        block("Umlauf",(0,h,0),(3.451-i*.328,.21,2.801-i*.324),"brass" if i%2==0 else "deepblue",.035)
    for i in range(25):
        x=1.606-i*.0347; z=.27 if i%2 else .25
        tube("Sprosse",(x,.92+i*.412,-z),(x,.92+i*.412,z),.033,"edge",n=7,bevel=0)
    for s in (-1,1):
        tube("Leiter",(1.62,.46,s*.311),(.735,11.28,s*.311),.06,"gunmetal",n=7,bevel=0)
    block("Sattel",(0,11.255,0),(4.1,.41,1.72),"tangerine",.09)
    for s in (-1,1):
        for q in (-1,1):
            tube("Seilscheibe",(s*1.27,11.483,q*.62),(s*1.565,11.483,q*.62),.321,"night",n=18,bevel=.02)
            tube("Scheibe",(s*1.5,11.483,q*.62),(s*1.618,11.483,q*.62),.243,"brass",n=18,bevel=.021)
        block("Träger",(s*.77,11.921,0),(.13,1.172,.152),"deepblue")
    block("Regendach",(0,12.499,0),(4.8,.18,2.439),"poppy",.078)
    block("First",(0,12.632,0),(4.04,.218,1.827),"tangerine",.079)
    lathe("Kennlicht",0,0,[(12.739,.19),(13.18,.225),(13.35,.051)],"hotcore",10)

def skip():
    for s in (-1,1):
        for j in (-1,1):
            if s==1: tube("Laufrolle",(-.124,.059,j*.292),(.124,.059,j*.292),.164,"brass",n=14,bevel=.015)
            tube("Gehänge",(s*.05,-.651,j*.156),(s*.598,-1.34,j*.647),.055,"night",n=7,bevel=0)
        block("Schiene",(s*.126,-.057,0),(.086,.203,.979),"tangerine",.03)
        tube("Haken",(s*.121,.018,0),(s*.041,-.714,0),.074,"shellblue",n=8,bevel=0)
        for k in (-1,0,1):block("Sprosse",(s*.586,-1.605,.411*k),(.067,.578,.092),"poppy",.022)
    shell("Kübel",[(-2.01,0,0,.365,.547),(-1.949,0,0,.423,.617),(-1.517,0,0,.61,.787),
        (-1.24,0,0,.64,.79),(-1.209,0,0,.607,.72),(-1.46,0,0,.524,.614)],"tangerine",16,4.2,"y")
    for h,w,d in [(-2,.448,.576),(-1.244,.693,.857),(-1.71,.591,.719)]:
        shell("Leiste",[(h+y,0,0,w,d) for y in (-.053,.053)],"brass" if h>-1.6 else "deepblue",16,4.2,"y")
    for x,z,h in [(-.262,.339,-1.103),(.216,.331,-1.153),(.174,-.372,-1.214),(-.231,-.32,-1.18),(0,-.013,-.931)]:
        o=block("Gepresstes Wachs",(x,h,z),(.447,.322,.629),"apricot" if abs(x)>.19 else "honeycream",.066)
        o.rotation_euler[2]=x*1.77
    disk("Vereinsplakette",(0,-1.496,.793),.228,.038,"shellblue",16)
    disk("Kern",(0,-1.496,.821),.145,.021,"hotcore",12)

def fir():
    rng=random.Random(4371)
    for x,z,s in [(0,0,1),(-1.22,.42,.67),(.77,-.49,.42)]:
        tube("Honigkiefer",(x,-.55,z),(x+.09*s,5.1*s,z),.181*s,"auburn",.048*s,n=8,bevel=0)
        for j in range(6):
            w=(1.34-.18*j)*s
            h=(.739+.811*j)*s
            rings=[]
            for base,k in [(0,.33),(.13,.96),(.423,.767),(1.54,.063)]:
                ring=[]
                for b in range(14):
                    a=b*tau/14+j*.787
                    r=w*k*(1.15 if b%2 else .72)*rng.uniform(.886,1.12)
                    ring.append((x+cos(a)*r+.032*j*s,h+s*base*(1.35-j*.086)+s*(b%2)*(-.16 if k>.9 else -.055),z+r*sin(a)))
                rings.append(ring)
            joined("Zweigring",rings,["firblue","pine","pine","firjade","firjade","firlight"][j],False)

def asters():
    rng=random.Random(77618)
    for j in range(26):
        a=j*2.39
        d=.144*(j**.49)
        y=rng.uniform(.25,.68)*(.78+.29*sin(j))
        x,z=cos(a)*d,sin(a)*d
        s=.033+rng.random()*.057
        direction=(cos(a),sin(a))
        side=(-sin(a),cos(a))
        if j%3:
            rings=[]
            for t,q in [(-.12,.14),(.32,1),(.67,.715),(1,.05)]:
                cx=x+cos(a)*t*t*.257;cz=z+sin(a)*t*t*.257
                rings.append([(cx+s*q*(j*side[0]+k*direction[0]*.37),t*y,cz+s*q*(j*side[1]+k*direction[1]*.37))
                              for j,k in [(1,0),(0,1),(-1,0),(0,-1)]])
            joined("Rosmarin",rings,("pine","firjade","firlight")[j%3],False)
        else:
            tube("Stängel",(x,-.08,z),(x,y,z),.016,"pine",.012,5,0)
            shell("Blütenkelch",[(y+k,x,z,q*s,q*s) for k,q in [(-.065,.27),(-.014,1.09),(.062,1.16),(.01,.47)]],
                "rudbeckia" if j%2 else "bluebell",7,axis="y")
            tube("Mitte",(x,y,z),(x,y+.035,z),.048,"hotcore",n=6,bevel=0)

def bee():
    # A hand-sized courier with goggles and a wax seal in a leather satchel.
    shell("Hummel",[(-.187,0,0,.025,.022),(-.132,0,.008,.083,.086),(-.062,0,0,.112,.116),
        (.011,0,.007,.117,.119),(.073,0,.014,.089,.092)],"bee",18)
    for z,r,r2 in [(-.150,.073,.093),(-.09,.111,.117),(-.025,.122,.121)]:
        tube("Bänder",(0,.007,z),(0,.007,z+.029),r,"velvet",r2,18,.003)
    oval("Gesicht",(0,.016,.093),(.114,.112,.097),"bee")
    for s in (-1,1):
        for k in (-1,0,1):
            leg=[(s*.066,-.042,k*.055),(s*.101,-.071,k*.063),(s*.073,-.121,k*.069-.018)]
            hose("Füße",leg,.011,"velvet",0)
        oval("Bäckchen",(s*.076,-.023,.154),(.026,.013,.013),"tangerine")
        x=s*.05
        disk("Brille",(x,.047,.174),.059,.038,"cord",16)
        disk("Messingreif",(x,.047,.192),.054,.031,"brass",18)
        oval("Glas",(x,.046,.202),(.042,.041,.018),"smoke")
        oval("Lichtpunkt",(x-.009,.061,.219),(.011,.013,.0046),"sail")
        hose("Fühler",[(x,.104,.09),(s*.067,.149,.124),(s*.093,.152,.151)],.006,"velvet",0)
        oval("Fühlerspitze",(s*.093,.152,.151),(.015,.016,.014),"lemon")
        block("Posttasche",(s*.11,-.021,-.078),(.053,.081,.083),"saddle",.018)
        block("Patte",(s*.128,-.005,-.078),(.029,.039,.083),"leather",.009)
        tube("Knopf",(s*.138,-.012,-.078),(s*.151,-.012,-.078),.012,"brass",n=9)
    hose("Lächeln",[(-.031,-.023,.179),(0,-.033,.182),(.031,-.023,.179)],.005,"velvet",0)
    block("Nasenbügel",(0,.048,.193),(.041,.025,.03),"brass",.006)

def bee_wing():
    for a,h,w in [(.17,.173,.059),(-.68,.112,.044)]:
        def curve(t,b):
            return (h*t*cos(a)-w*b*sin(a),.018*sin(t*2.2),h*t*sin(a)+w*b*cos(a))
        shape=[curve(t,b) for t,b in [(-.013,.028),(.27,.56),(.65,1),(.92,.9),(1.1,.37),(1.12,-.26),
                     (.98,-.84),(.76,-1),(.47,-.81),(.25,-.45)]]
        wing("Seide",shape,(0,1,0),.006,"sail")
        hose("Flügelader",[curve(.05,.07),curve(.651,.71),curve(.998,.604)],.003,"sailshade",0)

if __name__=="__main__":
    builders=[("TallowPinnacle",taper),("WaxBluff",flows),("ParcelShip",mailship),("ParcelRotor",propeller),
              ("CableSaddle",tower),("CableSkip",skip),("HoneyPine",fir),("ApronFlowers",asters),
              ("CourierBee",bee),("SilkWing",bee_wing)]
    for name,build in builders:
        if "--" in sys.argv and name not in sys.argv[sys.argv.index("--")+1:]: continue
        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.object.delete(use_global=False)
        build()
        art.finish(name)
