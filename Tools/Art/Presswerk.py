"""Blender 4.3. Kerzental press parts, recovery case and stamped foundry tokens.
All dimensions are metres, Y up. Parts have their local origin at the live hinge or axle.
"""
from pathlib import Path
from math import sin,cos,tau,pi
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parent))
import Kerzental
import WorkerModels as art
from WorkerModels import block, shell, mesh, rounded, hose, tube, oval
from FoundryModels import lathe, disk

def spindle(name,x,z,y,h,r,mat,sides=20,bevel=.001):
    tube(name,(x,y,z),(x,y+h,z),r,mat,n=sides,bevel=bevel)

def row(r,n,phase=0):
    for i in range(n):
        a=(i+phase)*tau/n
        yield r*sin(a),r*cos(a),a

def seal(x,y,z,r):
    # A two-colour die-struck hive and its wings, readable in profile.
    spindle("Innenfeld",x,z,y,.005,r*.83,"marine",6)
    spindle("Bernstein",x,z,y+.005,.004,r*.42,"gilt",6)
    for s in (-1,1):
        p=(x+s*r*.47,y+.009,z+r*.16)
        o=block("Flügel",p,(r*.26,.004,r*.53),"paper",.0015)
        o.rotation_euler.z=s*.48
    for v in (-.115,.115):
        block("Streifen",(x,y+.010,z+r*v),(r*.54,.003,r*.093),"shellac",.001)

def medal():
    lathe("Dukat",0,0,[(-.003,.075),(.0,.087),(.013,.087),(.018,.081),(.017,.07)],"gilt",24)
    spindle("Prägering",0,0,.017,.003,.073,"copper",24)
    spindle("Rand",0,0,.019,.002,.066,"gilt",24)
    seal(0,.021,0,.072)
    for x,z,a in row(.077,12):
        spindle("Randperle",x,z,.016,.004,.0033,"paper",6,0)
    for x,z,a in row(.087,24):
        tube("Kerbe",(x,.001,z),(x,.012,z),.002,"copper",n=5,bevel=0)

def rosette():
    spindle("Träger",0,0,-.013,.026,.097,"copper",12)
    for x,z,a in row(.093,12,.5):
        o=block("Lichtstrahl",(x,.007,z),(.031,.017,.066),"gilt",.006)
        o.rotation_euler.z=-a
    spindle("Prägung",0,0,.012,.014,.091,"brass",24)
    spindle("Gravur",0,0,.022,.005,.081,"poppy",24)
    seal(0,.028,0,.088)
    for x,z,a in row(.079,12):
        spindle("Nieten",x,z,.024,.009,.005,"hotcore",7,.0008)

def case():
    block("Gusskörper",(0,-.012,0),(.446,.177,.282),"marine",.029)
    block("Schlagleiste",(0,-.099,0),(.444,.025,.278),"brass",.012)
    block("Emaillierte Füllung",(0,-.010,0),(.451,.112,.288),"verdigris",.018)
    block("Einfassung",(0,.063,0),(.462,.023,.303),"brass",.011)
    block("Futter",(0,.075,0),(.419,.006,.26),"velvet",.003)
    for s in (-1,1):
        x=s*.155
        block("Riemen",(x,-.013,0),(.047,.16,.303),"saddle",.008)
        for d in (-1,1):
            block("Stich",(x+.016*d,-.013,.152),(.003,.149,.003),"stitch",.001)
            for y in (-.064,.035):
                disk("Niete",(x,y,d*.154),.008,.008,"gilt",8)
            tube("Angel",(s*.122,.069,-.145),(s*.188,.069,-.145),.012,"brass",n=12)
        hose("Handgriff",[(s*.219,.032,-.061),(s*.252,.033,-.061),
             (s*.252,.027,.059),(s*.217,.026,.059)],.008,"brass",1)
    block("Schließe",(0,.005,.153),(.089,.099,.022),"gilt",.011)
    block("Schloss",(0,.005,.165),(.071,.077,.012),"night",.005)
    disk("Sperre",(0,.009,.171),.025,.009,"copper",8)
    disk("Schlüssel",(0,.012,.178),.009,.006,"rubber",8)
    block("Schlüsselbart",(0,.001,.18),(.009,.019,.005),"rubber",.001)

def lid():
    block("Kassettenrand",(0,.088,0),(.464,.026,.306),"gilt",.012)
    block("Deckel",(0,.107,0),(.451,.049,.289),"lagoon",.023)
    block("Kanteneinlage",(0,.129,0),(.396,.006,.23),"brass",.003)
    block("Deckelplatte",(0,.132,0),(.377,.006,.215),"marine",.003)
    for s in (-1,1):
        block("Riemen",(s*.155,.109,0),(.046,.063,.297),"saddle",.009)
        for d in (-1,1):
            block("Saum",(s*.155+d*.014,.14,0),(.002,.003,.27),"stitch",.001)
            spindle("Niete",s*.155,d*.109,.139,.006,.009,"gilt",8)
            block("Ecke",(s*.209,.101,.118*d),(.039,.063,.044),"brass",.009)
    spindle("Rosette",0,0,.134,.011,.094,"gilt",12)
    seal(0,.146,0,.093)
    block("Siegelwachs",(0,.077,.148),(.077,.037,.025),"poppy",.009)
    spindle("Stempel unten",0,0,.069,.009,.079,"copper",12)
    spindle("Futter",0,0,.064,.006,.06,"velvet",6)

def flask():
    lathe("Kapsel",0,0,[(-.13,.043),(-.118,.066),(-.1,.07),(.052,.07),(.079,.059),(.093,.029),(.12,.029)],"signalred",24)
    for y,m in [(-.127,"brass"),(-.055,"copper"),(.042,"gilt"),(.1,"brass")]:
        spindle("Schutzring",0,0,y,.013,.073 if y<.1 else .043,m,18,.003)
    spindle("Deckel",0,0,.109,.029,.041,"gunmetal",12)
    spindle("Knauf",0,0,.133,.008,.036,"gilt",12)
    spindle("Papierband",0,0,-.045,.088,.071,"paper",24)
    for a in range(3):
        angle=tau*a/3
        v=(sin(angle),cos(angle))
        tube("Wärmesiegel",(v[0]*.059,0,v[1]*.059),(v[0]*.076,0,v[1]*.076),.038,"copper",n=6)
        tube("Wachsfenster",(v[0]*.076,0,v[1]*.076),(v[0]*.08,0,v[1]*.08),.024,"hotcore",n=6)
    hose("Klemme",[(-.024,.121,0),(-.064,.14,0),(0,.177,0),(.064,.14,0),(.024,.121,0)],.006,"brass",1)

def foot():
    lathe("Dichtungsring",0,0,[(.003,.325),(.008,.376),(.018,.381),(.039,.377),(.047,.34)],"rubber",40)
    lathe("Kessel",0,0,[(.041,.336),(.053,.354),(.072,.35),(.111,.323),(.132,.297),(.147,.201)],"marine",40)
    for y,r,t,m in [(.018,.383,.009,"copper"),(.054,.359,.013,"gilt"),(.072,.352,.014,"verdigris"),
                    (.119,.318,.008,"brass"),(.13,.239,.014,"steel")]:
        spindle("Kesselband",0,0,y,t,r,m,36,.002)
    for x,z,a in row(.314,18,.5):
        if z>.247 and abs(x)<.1: continue
        spindle("Kesselbolzen",x,z,.108,.023,.014,"gunmetal",6)
        spindle("Sechskant",x,z,.131,.006,.008,"brass",6,0)
    for x,z,a in row(.354,24,.5):
        o=block("Kühlkanal",(x,.078,z),(.047,.015,.013),"night",.005)
        o.rotation_euler.z=-a
    # Gauge with tick marks and separate moving pointer.
    spindle("Manometer",0,.254,.123,.039,.079,"brass",24,.005)
    spindle("Gummifassung",0,.254,.16,.006,.069,"night",24)
    spindle("Zifferblatt",0,.254,.166,.003,.063,"paper",28)
    for i in range(-5,6):
        a=i*.243
        x,z=sin(a)*.049,cos(a)*.049
        tube("Skalenstrich",(x,.171,z+.254),(x*(.67 if i%5==0 else .8),.171,z*(.67 if i%5==0 else .8)+.254),
             .0021,"poppy" if i>2 else "marine",n=6,bevel=0)
    spindle("Achse",0,.254,.169,.012,.011,"copper",12)

def clamp():
    block("Schwinge",(0,-.015,.057),(.062,.04,.14),"brass",.008)
    block("Inlay",(0,.004,.059),(.045,.012,.118),"orange",.004)
    tube("Bolzen",(-.046,0,0),(.046,0,0),.018,"gunmetal",n=10)
    block("Anpressfuß",(0,-.04,.111),(.097,.066,.059),"rubber",.009)
    block("Auflage",(0,-.008,.114),(.091,.027,.049),"brass",.006)
    for s in (-1,1):
        spindle("Sechskant",s*.023,.113,.005,.009,.009,"gunmetal",6)

def cooler():
    spindle("Kühlkern",0,0,0,.122,.043,"gunmetal",18)
    for i in range(4):
        spindle("Kühlrippe",0,0,.014+.023*i,.009,.06,"copper",18,.002)
    spindle("Anschluss",0,0,.103,.015,.043,"brass",10)
    spindle("Ventil",0,0,.114,.018,.028,"verdigris",8)
    spindle("Ventilkopf",0,0,.131,.01,.021,"steel",6)

def motor():
    block("Sockel",(0,.018,0),(.308,.036,.276),"rubber",.016)
    block("Druckguss",(0,.064,0),(.314,.081,.271),"verdigris",.021)
    block("Flansch",(0,.089,0),(.334,.022,.283),"brass",.01)
    block("Dampfkessel",(0,.163,-.017),(.315,.156,.237),"signalred",.041)
    for s in (-1,1):
        x=s*.091
        block("Messingband",(x,.171,-.015),(.023,.16,.25),"brass",.01)
        for j in range(3):
            block("Schlitz",(x+.03*s,.141+.026*j,.102),(.026,.010,.008),"night",.003)
        hose("Bypass",[(s*.132,.164,.021),(s*.186,.168,.034),(s*.179,.066,.072),(s*.136,.063,.072)],.013,"copper",1)
        for d in (-1,1):
            spindle("Schraube",s*.138,d*.103,.094,.023,.013,"gunmetal",6)
    block("Füllstand",(0,.244,0),(.146,.016,.074),"deepblue",.007)
    for j in range(5):
        block("Schauglas",((j-2)*.026,.255,0),(.019,.011,.049),"charge"+str(j),.005)
    tube("Schwungradwelle",(0,.149,-.159),(0,.149,.14),.033,"gunmetal",n=16)
    disk("Messingschild",(0,.158,-.139),.079,.024,"brass",20)
    disk("Etikett",(0,.158,-.154),.06,.009,"marine",12)
    disk("Kern",(0,.158,-.16),.042,.011,"gilt",6)
    for s in (-1,1):
        spindle("Ablass",s*.126,-.061,.217,.04,.023,"gunmetal",12)
        spindle("Kappe",s*.126,-.061,.251,.014,.022,"brass",10)

def wheel():
    # A flywheel in the X/Y plane. The six spaces between the spokes are open.
    for i in range(30):
        a=i*tau/30
        b=(i+1)*tau/30
        tube("Radkranz",(.083*sin(a),.083*cos(a),0),(.083*sin(b),.083*cos(b),0),.012,
             "copper" if i%5==0 else "gilt",n=8,bevel=0)
    for x,y,a in row(.08,6):
        tube("Speiche",(0,0,0),(x,y,0),.008,"brass",n=8,bevel=0)
    disk("Nabe",(0,0,0),.03,.035,"lagoon",14)
    disk("Bolzen",(0,0,.021),.018,.016,"gilt",6)
    disk("Handhabe",(.08,0,.013),.012,.025,"night",12)

def jack():
    # Telescoping brass sleeve. Vertical scale is the measured local depth.
    for y,h,r,col in ((-.43,.45,.029,"marine"),(-.77,.47,.022,"brass"),(-1,.29,.017,"steel"),
                      (-.45,.052,.034,"copper"),(-.11,.04,.031,"gilt"),(-.79,.052,.025,"gunmetal")):
        spindle("Federbein",0,0,y,h,r,col,10)

def shoe():
    for y,h,r,col in ((-.035,.066,.062,"gunmetal"),(.021,.019,.058,"gilt"),(.034,.04,.031,"copper")):
        spindle("Stützschuh",0,0,y,h,r,col,10)

def screw():
    spindle("Kolben",0,0,-.979,1,.072,"steel",18)
    for y,h,r,col in ((-.31,.317,.113,"marine"),(-.35,.067,.129,"brass"),(-.071,.055,.134,"night"),
                      (-.92,.045,.099,"shellblue"),(-.994,.055,.087,"apricot")):
        spindle("Manschette",0,0,y,h,r,col,16)
    for side in (-1,1):
        points=[]
        for i in range(49):
            a=tau*i/16
            points.append((side*.083*cos(a),-.325-i*.0124,side*.083*sin(a)))
        hose("Förderschnecke",points,.016,"copper" if side==1 else "gilt",1)

def plunger():
    for y,h,r,col in ((-.045,.074,.134,"heat"),(.011,.068,.144,"gunmetal"),(.061,.026,.148,"brass"),
                      (.086,.023,.123,"marine"),(.09,.044,.094,"copper")):
        spindle("Stempel",0,0,y,h,r,col,24)
    for x,z,a in row(.14,12):
        block("Schabkante",(x,.019,z),(.042,.072,.036),"steel",.008).rotation_euler.z=-a

if __name__=="__main__":
    for key,build in [("PressSkirt",foot),("PressHead",motor),("PressValve",wheel),("PressArm",clamp),
                      ("PressSink",cooler),("SurveyCase",case),("SurveyLid",lid),("MintCoin",medal),
                      ("GrandSeal",rosette),("HeatVial",flask),("PressJack",jack),("PressShoe",shoe),
                      ("PressScrew",screw),("PressPlunger",plunger)]:
        if "--" in sys.argv and key not in sys.argv[sys.argv.index("--")+1:]: continue
        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.object.delete(use_global=False)
        build()
        art.finish(key)
