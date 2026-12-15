"""Hand-poured workbench samples. Blender 4.3, background mode."""
from math import cos, sin, tau, exp, atan2
from pathlib import Path
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parent))
import WorkerModels as art
from WorkerModels import hose, mesh, tube
from Schnittmuster import oval, body_shell, plate

art.OUT=art.ROOT/"Assets/WaxMaxing/Resources/Foundry"
art.FINISH.update({
    "creamcast":("FFDA8C",.018,.448),"seafoam":("42AA9E",.025,.49),
    "persimmon":("E86742",.019,.48),"pool":("FFD276",.027,.60),
    "ebony":("2B1914",.016,.225),"ember":("FF7421",.015,.82),
    "mintwax":("9BDFB8",.02,.448),"rosewax":("FFAE76",.02,.49),
    "shellwax":("FFF2BC",.018,.43),"clay":("532D27",.041,.28),
    "blacked":("143D47",.22,.44),"goldband":("EAA24C",.61,.66)})

def oval_tray():
    body_shell("Hand-spun tray",[(.001,0,0,.131,.091),(.002,0,0,.138,.093),
        (.011,0,0,.150,.107),(.017,0,0,.151,.108),(.016,0,0,.145,.102),
        (.008,0,0,.137,.093)],"blacked",48,2.52)
    body_shell("Brass gallery",[(.013,0,0,.151,.108),(.016,0,0,.152,.109),
        (.019,0,0,.151,.108),(.018,0,0,.146,.103),(.014,0,0,.145,.102),
        (.012,0,0,.15,.107)],"goldband",48,2.52)
    # The lowest ring on a closed profile is capped. Sink an oval leather
    # liner into the lip of the tray to catch the three pools of wax.
    body_shell("Pad",[(.015,0,0,.144,.101),(.0184,0,0,.145,.102)],"clay",48,2.52)
    for i in range(-4,5):
        x=i*.025
        z=.108*max(0,1-abs(x/.151)**2.52)**(1/2.52)
        oval("Pin",(x,.010,z),(.0024,.0024,.0024),"goldband",8,5)

def candle(index,x,z,r,h,base,shell):
    tube("Pillar",(x,.018,z),(x,h-.017,z),r,base,n=36,bevel=.004)
    oval("Weld",(x,.021,z),(r+.008,.005,r+.006),base,24,7)
    for i in range(2):
        y=.032+.009*i
        tube("Gilding",(x,y,z),(x,y+.003,z),r+.00055,"goldband",n=36,bevel=.0005)
    # Softly scalloped rim with a differently spaced drip pattern per candle.
    count=72
    coords=[];faces=[]
    def radial(a,j):
        q=a+index*2.35
        top=h+.0035*sin(q*3.0)+.0023*sin(q*5.0+.9)
        def lobe(center,width):
            d=atan2(sin(q-center),cos(q-center))
            return exp(-.5*(d/width)**2)
        spill=.043*lobe(-.32,.128)+.022*lobe(1.11,.16)+.025*lobe(-2.2,.26)+.032*lobe(2.93,.18)
        low=h-.024-spill
        heights=(low+.006,low+.001,low,low+.003,top-.009,top-.003,
                 top,top-.0006,top-.004,h-.009,h-.011)
        radii=(.94,.974,1.015,1.044,1.05,1.017,.937,.843,.709,.55,.013)
        return x+r*radii[j]*sin(a),heights[j],z+r*radii[j]*cos(a)
    for j in range(11):
        for i in range(count):
            coords.append(radial(tau*i/count,j))
            if j:
                a=j*count+i;b=j*count+(i+1)%count
                faces.append((a-count,b-count,b,a))
    faces.extend((tuple(range(count)),tuple(range(len(coords)-count,len(coords)))))
    mesh("Drips",coords,faces,shell,True)
    oval("Melt pool",(x,h-.01,z),(r*.59,.0038,r*.59),"pool",24,8)
    hose("Waxed braid",[(x,h-.011,z),(x+.002,h,z),(x+.005,h+.007,z+.002)],.0026,"ebony",2)
    oval("Coal",(x+.005,h+.007,z+.002),(.0029,.0038,.0029),"ember",10,6)
    if index==0:
        y=h*.53
        oval("Stamp",(x,y,z+r),(.025,.025,.003),"goldband",24,10)
        oval("Field",(x,y,z+r+.002),(.021,.021,.003),"blacked",24,10)
        plate("Droplet",[(x+dx,y+dy,z+r+.0055) for dx,dy in [(0,.016),(.008,.002),(.009,-.005),
              (.007,-.009),(0,-.013),(-.007,-.009),(-.009,-.005),(-.008,.002)]],.002,"goldband",.0007)

if __name__=="__main__":
    bpy.ops.object.select_all(action="SELECT");bpy.ops.object.delete(use_global=False)
    oval_tray()
    candle(0,0,-.017,.048,.215,"creamcast","shellwax")
    candle(1,-.089,.018,.036,.128,"seafoam","mintwax")
    candle(2,.087,.027,.039,.159,"persimmon","rosewax")
    art.finish("BenchLights")
