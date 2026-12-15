"""Original WaxMaxing shift crew. Run with Blender -b -t 2 -P Tools/Art/FoundryCrew.py.

The same one-material meshes drive the locker-room preview, remote workers and finale.
Optional --proof DIRECTORY produces front, back, three-quarter and portrait fittings per mesh.
"""
import math
import sys
from pathlib import Path
import bpy
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parent))
import WorkerModels as art
from WorkerModels import block, mesh, rounded, hose, tube, shell, p

TAU=2*math.pi
art.FINISH.update({
    "fieldcoat":("458286",.04,.38),"coatyoke":("58969A",.04,.36),"coatshadow":("305E64",.03,.32),
    "skinbase":("CC906A",.01,.27),"skinshade":("B87D60",.01,.28),"rosy":("CA806C",.01,.27),
    "mane":("563923",.04,.33),"hairlight":("70503C",.04,.35),
    "canvas":("B58956",.03,.27),"webbing":("6C4C36",.03,.42),"piping":("E8C58A",.09,.42),
    "hatgold":("E5A037",.29,.49),"hatlight":("F7C669",.25,.51),"rivets":("E0AC60",.71,.58),
    "boot":("735548",.03,.38),"tread":("3A3A38",.03,.29),"soleedge":("AF8462",.03,.36),
    "trouser":("43575C",.02,.25),"trouserpanel":("52686B",.02,.28),
    "eyecream":("FFF2D5",.00,.34),"eyering":("34232C",.01,.30),"iris":("2C998D",.05,.48),
    "tawny":("B26533",.04,.46),"aqua":("5AC4A0",.04,.53),"hazel":("E9A549",.04,.51),
    "wickspark":("FF9834",.015,.82),"flamecore":("FFEC78",.015,.82),"tongue":("BC5541",.01,.34),
    "darkscarf":("8B2E32",.02,.37),"scarlet":("DD5331",.04,.34),"coated":("30555D",.46,.63),
    "pupil":("231D21",.01,.39),"glint":("FFF8D7",.05,.41),"lipline":("875644",.02,.28),
    "workred":("A84D3D",.02,.34),"safetylens":("68888C",.37,.73),
    "strap":("3F4A46",.03,.37),"nameplate":("E7C393",.10,.36)})
# Alpha on the joined mesh selects the swatch. RGB carries the painted seams and contour shading.
DYES={name:(v,v,v,a) for name,v,a in [
    ("fieldcoat",.82,.2),("coatyoke",1.,.2),("coatshadow",.63,.2),
    ("skinbase",1.,.4),("skinshade",.79,.4),
    ("mane",.76,.6),("hairlight",1.,.6)]}
DYES["rosy"]=(1.,.786,.735,.4)
DYES["lipline"]=(.59,.36,.38,.4)
DYES["shading"]=(.5,.51,.51,.6)

from Schnittmuster import oval, body_shell, front_depth, cloth_patch, plate, capsule, wax_mark
import Kerzencrew as studio

class Crew:
    def __init__(self,female,style=None):
        self.female=female
        self.staff=style is None
        self.style=int(female) if self.staff else style
        self.name=studio.MODELS[self.style]
        self.chin=studio.CHINS[self.style]
        self.shoulder=studio.SHOULDERS[self.style]
        self.hip=.230 if female else .212
        self.bones={}
        self.bone("Pelvis",None,(0,.77,0),(0,.99,0))
        self.bone("Chest","Pelvis",(0,.99,0),(0,self.chin-.035,0))
        self.bone("Head","Chest",(0,self.chin-.04,0),(0,self.chin+.30,0))
        for s,side in [(-1,"Left"),(1,"Right")]:
            K=(s*.116,.459,.037); A=(s*.111,.144,-.006)
            S=(s*self.shoulder,1.205 if female else 1.232,0)
            E=(s*(self.shoulder+.087),.968 if female else .983,.024 if s<0 else .063)
            # Match both forearm lengths. The right is flexed in the working
            # pose, then rotates down for the unarmed stance in the studio.
            wrist_y=.888 if female else .903
            W=(s*(self.shoulder+.114),(.799 if female else .814) if s<0 else wrist_y,
               .067 if s<0 else .217)
            self.bone("Thigh"+side,"Pelvis",(s*.113,.784,0),K)
            self.bone("Shin"+side,"Thigh"+side,K,A)
            self.bone("Foot"+side,"Shin"+side,A,(A[0],.065,.143))
            self.bone("UpperArm"+side,"Chest",S,E)
            self.bone("Forearm"+side,"UpperArm"+side,E,W)
    def bone(self,name,parent,head,tail):
        self.bones[name]=(parent,head,tail)
    def tag(self,bone,draw,*params):
        before=set(bpy.context.scene.objects);draw(*params)
        for obj in set(bpy.context.scene.objects)-before:
            if "influence" not in obj:obj["influence"]=bone
    def draw(self):
        self.tag("Torso",self.jacket)
        self.tag("Pelvis",self.belt)
        self.tag("Head",self.face)
        self.tag("Head",self.hair_and_hat)
        for s,label in [(-1,"Left"),(1,"Right")]:
            self.tag("Leg"+label,self.leg,s)
            self.tag("Foot"+label,self.boot,s)
            _,S,E=self.bones["UpperArm"+label]
            _,_,W=self.bones["Forearm"+label]
            self.tag("UpperArm"+label,self.sleeve,s,S,E)
            self.tag("Forearm"+label,self.forearm,s,E,W)
    def jacket(self):
        f=self.female
        collar_y=self.chin-.055
        # The bell-shaped caster's smock flares over the hips; the stoker wears a
        # broad barrel coat that gathers into a narrower, ribbed waist.
        if f:
            contour=[(.681,.175,.137),(.700,.225,.161),(.751,.242,.173),(.827,.244,.178),
                     (.927,.210,.155),(1.004,.194,.151),(1.085,.211,.169),
                     (1.157,.224,.165),(1.212,.209,.143),(1.248,.160,.114),
                     (collar_y,.112,.100)]
        else:
            contour=[(.720,.172,.137),(.736,.213,.159),(.784,.238,.179),(.877,.261,.191),
                     (.989,.271,.199),(1.102,.267,.186),(1.188,.255,.172),
                     (1.240,.234,.155),(1.277,.177,.125),(collar_y,.112,.100)]
        contour=studio.tailoring(contour,self.style)
        rows=[(y,0,-.005,w,d) for y,w,d in contour]
        scarf=studio.SCARF[self.style]
        body_shell("Quilted foundry work coat",rows,"fieldcoat",24,2.38)
        front=lambda x,y:front_depth(rows,x,y,2.38)
        back=lambda x,y:-.010-front(x,y)
        hem=contour[0][0]
        body_shell("Folded hem",[(hem-.009,0,-.005,contour[0][1]-.004,contour[0][2]),
                   (hem+.001,0,-.005,contour[0][1]+.006,contour[0][2]+.002),
                   (contour[1][0],0,-.005,contour[1][1]+.002,contour[1][2]+.002)],
                   "coatshadow",24,2.38)
        self.collar(collar_y)
        # A broad V yoke remains recognisable on a partner walking away.
        for side in (-1,1):
            rear=[(.978,.005,.030),(1.048,.019,.081),(1.127,.059,.140),
                  (1.195,.110,.171),(1.227,.113,.141)]
            rear=[(y-.026*f,min(side*l,side*r),max(side*l,side*r)) for y,l,r in rear]
            cloth_patch("Wick-shaped back yoke",rear,back,-.008,"coatyoke")
        if f:
            apron=[(.690,-.080,.082),(.706,-.150,.152),(.752,-.188,.190),
                   (.815,-.183,.188),(.940,-.147,.151),(1.051,-.131,.135),
                   (1.120,-.140,.144),(1.176,-.116,.123)]
            cloth_patch("Cast-house leather apron",apron,front,.011,studio.BIB[self.style])
            for idx,side in [(1,-1),(2,1)]:
                hose("Apron rolled edge",[(row[idx],row[0],front(row[idx],row[0])+.014)
                     for row in apron],.004,"webbing",1)
                strap=[(1.155,.109),(1.182,.129),(1.218,.135),(1.244,.104)]
                cloth_patch("Bib suspender",[(y,side*x-.014,side*x+.014) for y,x in strap],
                            front,.017,"webbing")
                x=side*.116
                oval("Cast bronze bib stud",(x,1.167,front(x,1.167)+.022),(.012,.012,.005),"rivets")
            pocket=[(.801,-.015,.026),(.823,-.071,.074),(.861,-.092,.096),(.929,-.091,.100)]
            cloth_patch("Bellows pocket",pocket,front,.020,"webbing")
            cloth_patch("Welt on bellows pocket",[(.912,-.096,.103),(.938,-.094,.103)],front,.025,"soleedge")
            if self.style==1:wax_mark(.007,1.079,front(.007,1.079)+.018,.046,"piping")
            # A tied kerchief softens the transition into the short wax neck.
            neck=collar_y+.001
            hose("Soft kerchief roll",[(-.118,neck+.005,.040),(-.097,neck-.015,.084),
                 (-.030,neck-.026,.118),(.051,neck-.023,.117),(.101,neck-.006,.081),
                 (.112,neck+.006,.031)],.019,scarf,2)
            oval("Kerchief knot",(-.094,neck-.025,.105),(.030,.027,.023),scarf,14,8)
            cloth_patch("Tucked kerchief tail",[(1.139,-.159,-.146),(1.160,-.162,-.124),
                        (1.202,-.133,-.092),(1.240,-.104,-.083)],front,.025,scarf)
        else:
            if self.style not in (2,4):
                # One diagonal shoulder strap crosses the block of dyed twill.
                strap=[(.785,-.229,-.173),(.820,-.200,-.136),(.874,-.155,-.090),(.993,-.068,.010),
                       (1.108,.008,.088),(1.205,.069,.145),(1.259,.102,.164),(1.281,.104,.144)]
                cloth_patch("Oilskin cross-body strap",strap,front,.012,"webbing")
                for row_idx in (1,2):
                    hose("Rolled strap edge",[(row[row_idx],row[0],front(row[row_idx],row[0])+.014)
                         for row in strap],.0035,"soleedge",1)
                for y,x in [(1.100,.045),(1.126,.063)]:
                    hose("Brass strap slide",[(x+d,y-d*.55,front(x+d,y-d*.55)+.018)
                         for d in (-.039,0,.039)],.006,"rivets",1)
                # The unmistakable wax seal is stitched straight on the coat.
                x=-.135;y=1.145
                cloth_patch("Caster's chest patch",[(y-.045,x-.020,x+.020),(y-.023,x-.043,x+.043),
                            (y+.038,x-.041,x+.041)],front,.009,"coatshadow")
                wax_mark(x,y+.002,front(x,y)+.019,.032,"piping")
            # A double fold of cotton and a copper clasp add a warm accent around the face.
            for sy,r,m in [(1.295,.025,"darkscarf"),(1.321,.026,scarf)]:
                hose("Kerchief",[(.142*math.sin(t),sy+.007*math.sin(2*t)-.018*math.cos(t),
                      .139*math.cos(t)) for t in (TAU*(j+.026)/28+math.pi for j in range(30))],r,m,2)
            oval("Knotted scarf",(.101,1.279,.104),(.034,.031,.029),scarf)
            cloth_patch("Neckcloth tail",[(1.139,.122,.147),(1.151,.101,.156),(1.198,.099,.151),
                        (1.234,.089,.129),(1.278,.081,.107)],front,.026,scarf)
            for y in (.924,.963,1.083,1.155,1.201):
                x=-.009
                oval("Embossed brass button",(x,y,front(x,y)+.005),(.008,.009,.005),"rivets",12,6)
            cloth_patch("Double placket",[(.82,-.019,.004),(1.003,-.019,.004),(1.123,-.019,.004),
                         (1.198,-.019,.004),(1.252,-.019,.004)],front,.004,"coatshadow")
            if self.style not in (2,4):
                pocket=[(.835,.079,.161),(.866,.046,.183),(.934,.048,.182),(.969,.048,.177)]
                cloth_patch("Field pocket",pocket,front,.009,"coatyoke")
                cloth_patch("Pocket flap",[(.930,.055,.174),(.966,.044,.18),(.978,.046,.178)],front,.014,"coatshadow")
                oval("Pocket clasp",(.110,.943,front(.110,.943)+.017),(.007,.007,.006),"rivets",12,6)
        # A soft folded collar hides the neck-to-chest seam at extreme turns.
        high=self.chin-.012
        body_shell("Cowl underfold",[(high-.050,0,.002,.121,.1),
                   (high-.016,0,0,.107,.099),(high-.010,0,0,.109,.096),
                   (high-.002,0,0,.102,.091),(high+.003,0,0,.096,.088)],"coatshadow",24)
        if not self.staff:studio.outfit(self,front,back)
        # Back ranks, shoulder reinforcements, and a visible brass buckle sit on the
        # torso weights. They deform with the jacket during a long sweeping gesture.
        for side in (-1,1):
            dy=-.034 if f else 0
            x=.16 if f else .18
            for k,cloth in enumerate(("coatyoke","piping")):
                w=.014 if k else .056
                y=1.179+dy+.049*k
                band=[(y,side*x-.035,side*x+.029),(y+w,side*(x-.019)-.038,side*(x-.019)+.032)]
                cloth_patch("Shoulder board",band,front,.011+.002*k,cloth)
            for j in range(2):
                xc=side*(.078+j*.042)
                tube("Back pintle",(xc,1.181+dy,back(xc,1.181+dy)-.017),
                    (xc,1.181+dy,back(xc,1.181+dy)+.005),.007,"rivets",n=8)
        for s in (-1,1):
            for k in range(5):
                a=s*(.040+k*.018)
                y=.772 if f else .765
                lift=.013 if f else .003
                tube("Hemstitch",(a,y,front(a,y)+lift),(a+s*.009,y,front(a+s*.009,y)+lift),
                    .0017,"piping",n=6,bevel=0)

    def collar(self,y):
        for dy,w,d,mat in [(-.014,.135,.115,"coatshadow"),(.010,.142,.118,"coatyoke")]:
            body_shell("Rolled furnace collar",[(y+dy-.023,0,.002,w-.013,d-.008),
                       (y+dy-.013,0,.002,w,d),(y+dy+.008,0,.002,w,d),
                       (y+dy+.016,0,.002,w-.009,d-.007)],mat,24)
        body_shell("Wax at the neckline",[(y+.010,0,0,.096,.083),(self.chin+.038,0,0,.095,.082)],"skinbase",20)

    def belt(self):
        f=self.female
        # A single large side pouch has a readable silhouette and leaves the other hip free.
        x=.208 if f else -.218
        y=.823 if f else .814
        z=.075 if f else .113
        block("Leather sample satchel",(x,y,z),(.128,.152,.106),"webbing",.025)
        block("Flap of sample satchel",(x,y+.038,z+.037),(.133,.065,.044),"soleedge",.016)
        oval("Turn lock",(x,y+.022,z+.065),(.012,.011,.005),"rivets",12,6)
        for side in (-1,1):
            block("Stitched piping",(x+side*.051,y-.021,z+.051),(.006,.078,.008),"thread",.002)
            for i in range(3):
                oval("Bag rivet",(x+side*.046,y-.058+i*.050,z+.057),(.005,.005,.004),"rivets",10,5)
        for k in range(2):
            xx=(-.168-.034*k) if f else (.178+.034*k)
            z=.158-.021*k
            block("Tool loop",(xx,y+.019,z),(.028,.073,.047),"webbing",.009)
            tube("Graphite marker",(xx,y+.016,z+.014),(xx,y+.119+.041*k,z+.012),.009,
                "hatgold" if k else "workred",n=7)
            tube("Sharpened wood",(xx,y+.119+.041*k,z+.012),(xx,y+.139+.041*k,z+.012),
                .009,"piping",.002,n=7)
        if not f:
            # Two wax sampling sticks in an open side loop break the outline above the flask.
            for dx,tip,mat in [(-.028,.138,"waxcream"),(.003,.120,"hatgold")]:
                a=(x+dx,y+.035,z);b=(x+dx-.012,y+tip,z+.012)
                tube("Short wax assay stick",a,b,.012,mat,n=12)
                tube("Rolled paper band",(a[0]-.008,y+.093,z+.008),(a[0]-.009,y+.104,z+.009),
                     .0125,"webbing",n=12,bevel=0)

    def leg(self,s):
        x=s*.112
        rings=[(.186,x,-.007,.071,.074),(.224,x,-.004,.079,.084),(.251,x,-.004,.075,.078),
               (.276,x,-.004,.088,.086),(.326,x,.002,.091,.092),(.396,x,.012,.077,.081),
               (.446,x,.025,.077,.088),(.477,x,.023,.091,.098),(.539,x,.006,.097,.100),
               (.644,x,-.003,.103,.112),(.725,x,-.004,.107,.116),(.810,x*.94,0,.104,.120)]
        body_shell("Baggy heatproof trousers",rings,"trouser",20,2.32)
        front=lambda a,b:front_depth(rings,a,b,2.32)
        knee=[(.396,x-.019,x+.019),(.412,x-.052,x+.052),(.454,x-.065,x+.065),
              (.501,x-.062,x+.062),(.523,x-.042,x+.042)]
        cloth_patch("Padded knee",knee,front,.006,"trouserpanel")
        for y in (.439,.468):
            hose("Pleat in knee pad",[(x+dx,y+abs(dx)*.16,front(x+dx,y+abs(dx)*.16)+.008)
                 for dx in (-.042,0,.043)],.003,"denim",1)
        if (s>0)==self.female:
            block("Pleated side pocket",(x+s*.083,.611,.004),(.048,.116,.107),"trouserpanel",.015)

    def boot(self,s):
        x=s*.110
        # Wide, squat boot toes; the sole stays at the floor probes used by WorkerStride.
        body_shell("Heavy split sole",[(.009,x,.045,.088,.136),(.021,x,.046,.100,.143),
                   (.051,x,.047,.099,.141)],"tread",24,3.15)
        body_shell("Boot welt",[(.044,x,.048,.101,.142),(.060,x,.046,.098,.139)],"soleedge",24,3.08)
        upper=[(.057,x,.044,.094,.135),(.080,x,.049,.097,.137),(.106,x,.052,.095,.133),
               (.131,x,.055,.092,.121),(.159,x,.032,.082,.107),(.182,x,.003,.075,.083),
               (.207,x,-.004,.077,.081),(.236,x,-.005,.074,.078)]
        body_shell("Bulb-toed waxworkers' boot",upper,"boot",22,2.66)
        front=lambda a,b:front_depth(upper,a,b,2.66)
        cloth_patch("Bumper stitched onto boot",[(.076,x-.071,x+.071),(.084,x-.081,x+.081),
                    (.106,x-.080,x+.080),(.128,x-.058,x+.058)],front,.003,"soleedge")
        body_shell("Rolled boot top",[(.205,x,-.004,.075,.082),(.211,x,-.004,.085,.089),
                   (.234,x,-.004,.085,.089),(.243,x,-.004,.077,.081)],"webbing",20,2.4)
        # Tensioned laces cross a fitted tongue. Place the eyelets on the
        # actual instep profile rather than outside its silhouette.
        cloth_patch("Boot tongue",[(y,x-.041,x+.041) for y in (.129,.159,.182,.210)],front,.004,"webbing")
        for i in (-1,1):
            for y in (.141,.162,.184):
                xx=x+i*.039
                oval("Brass eyelet",(xx,y,front(xx,y)+.006),(.008,.006,.005),"rivets",10,5)
            for y in (.141,.162):
                points=[]
                for j in range(6):
                    a=x+i*(.039-.078*j/5);b=y+.021*j/5
                    points.append((a,b,front(a,b)+.009+.002*i))
                studio.line("Bootlace",points,.0037,"piping")
        for d in (-.05,-.03,-.01,.01,.03,.05):
            a=x+d
            studio.line("Toe stitch",[(a,.105,front(a,.105)+.004),(a+.009,.105,front(a+.009,.105)+.004)],
                        .00135,"piping")
        block("Pull tab",(x,.218,-.091),(.039,.071,.016),"webbing",.006)
        for i in range(4):
            block("Rubber tread bar",(x,.012,-.059+.064*i),(.163,.017,.024),"tread",.0035)

    def sleeve(self,s,S,E):
        r=.095 if self.female else .109
        panels=[(-.20,r*.52,r*.52),(-.08,r*.84,r*.83),
                (.14,r*1.03,r),(.34,r*1.07,r*1.04),(.56,r*.96,r*.98),(.82,r*.80,r*.85),
                (.97,r*.82,r*.82),(1.13,r*.56,r*.61)]
        capsule("Round work sleeve",S,E,panels,"fieldcoat",18)
        if not self.staff:studio.sleeve_patch(self.style,s,S,E,r,panels)
        for top,bottom,mat in [(.65,.76,"coatyoke"),(.74,.80,"piping")]:
            capsule("Bound sleeve stripe",S,E,[(top,r*.92,r*.92),(bottom,r*.89,r*.91)],mat,18)

    def forearm(self,s,E,W):
        A=Vector(E);B=Vector(W);d=(B-A).normalized()
        r=.066 if self.female else .073
        capsule("Smock forearm",A,B,[(-.26,r*.75,r*.76),(-.04,r*1.08,r),
                (.22,r*1.14,r*1.06),(.50,r,r*.94),(.82,r*.80,r*.80),(1,r*.63,r*.63)],
                "coatyoke",16)
        capsule("Ribbed wool gauntlet",A,B,[(.57,r*.97,r*.98),(.63,r*1.02,r*1.02),
                (.80,r*.88,r*.87),(.975,r*.72,r*.70),(1.04,r*.58,r*.56)],"binding",22)
        for t in (.63,.69,.75,.81):
            w=r*(1.015-(t-.63)*.69)
            capsule("Purl row",A,B,[(t,w,w),(t+.026,w+.001,w+.001)],"denim",20)
        capsule("Embossed leather gauntlet",A,B,[(.82,r*.93,r*.94),(.85,r*.93,r*.94),
                (1.005,r*.76,r*.755),(1.045,r*.71,r*.68)],"webbing",22)
        for t,width in [(.85,.935),(1.00,.78)]:
            capsule("Gold bound wrist",A,B,[(t,r*width,r*width),(t+.016,r*width,r*width)],"thread",22)
        C=A.lerp(B,.921)
        right=Vector((s,0,0))
        tube("Drop rivet",C+right*r*.78,C+right*r*.93,.014,"rivets",.013,n=12)
        tube("Enamel centre",C+right*r*.93,C+right*r*.95,.008,"bottlecoat",n=10,bevel=0)
        # Glove meshes are attached to the wrist sockets. This arm carries
        # neither a permanently clenched fist nor a hidden second hand.

    def face(self):
        female=self.female
        h=self.chin
        # The foundry pour sets the chin and cheeks; the crown is cast separately in tinted wax.
        profile=[(.000,.058 if female else .072,.074),(.015,.089 if female else .107,.104),
                 (.044,.121 if female else .139,.126),(.080,.147 if female else .163,.142),
                 (.111,.167 if female else .178,.153),(.136,.174 if female else .183,.156),
                 (.155,.172 if female else .182,.150),(.181,.168 if female else .179,.147),
                 (.204,.172 if female else .182,.148),(.247,.177 if female else .186,.149),
                 (.285,.174 if female else .183,.142),(.303,.156 if female else .164,.133),(.314,.115,.107)]
        k=self.style
        rings=[(h+y,0,-.008,w,d) for y,w,d in studio.shape(profile,k)]
        body_shell("Hand-poured wax face",rings,"skinbase",56,2.26)
        body_shell("Wax neck",[(h-.080,0,-.004,.074,.068),(h-.025,0,-.006,.082,.073),
                               (h+.031,0,-.005,.082,.080)],"skinbase",20)
        def surface(x,y):
            return front_depth(rings,x,y,2.26)

        # Painted areas follow the cheek curvature even at the edge of the wide face.
        def inlay(name,x,y,width,top,bottom,mat,lift=.0017):
            stations=[]
            for j in range(19):
                u=-.999+1.998*j/18
                xx=x+u*width
                for yy in (y+bottom(u),y+top(u)):
                    stations.append((xx,yy,surface(xx,yy)+lift))
            back=[(xx,yy,zz-.003) for xx,yy,zz in stations]
            faces=[]
            for i in range(0,len(stations)-2,2):
                faces.append((i,i+2,i+3,i+1))
                faces.append(tuple(len(stations)+v for v in (i+1,i+3,i+2,i)))
            border=list(range(0,len(stations),2))+list(range(len(stations)-1,0,-2))
            for a,b in zip(border,border[1:]+border[:1]):
                faces.append((b,a,a+len(stations),b+len(stations)))
            patch=mesh(name,stations+back,faces,mat,True)
            for face in patch.data.polygons:
                # The thin wall is cut square. Blending its normals into the painted field
                # makes freckles, blush and teeth look like little blisters in a portrait.
                face.use_smooth=max(face.vertices)<len(stations)
            return patch

        for sign in (-1,1):
            cheek_x=sign*(.107 if female else .114)
            cheek_y=h+.125+sign*.001
            inlay("Blush fused into cheek",cheek_x,cheek_y,.036 if female else .031,
                  lambda u:.016*math.sqrt(1-u*u),lambda u:-.013*math.sqrt(1-u*u),"rosy",.0012)
            marks=((-.024,.001,.0020),(-.012,.006,.0033),(.003,.000,.0029),(.014,.007,.0019))
            if k in (3,6): marks+=((-.031,.009,.0023),(-.015,-.004,.0024),(.007,-.005,.0019))
            if k in (2,4,5):marks=marks[1:3]
            for dx,dy,r in marks:
                x=cheek_x+sign*dx; y=cheek_y+dy
                oval("Cinnamon speck",(x,y,surface(x,y)+.0023),(r,r*.83,.0018),"lipline",10,5)

        # One short wax drip forms the nose. Its upper bridge grows directly out of the cheeks.
        w=(.021 if female else .026)*(.90 if k in (2,5,6) else 1.11 if k==4 else 1.)
        body_shell("Soft wax drip nose",[(h+y,cx,z,rx,rz) for y,cx,z,rx,rz in
                   [(.119,.002,.144,.009,.009),(.123,.001,.151,w*.73,.013),
                    (.133,0,.155,w,.017),(.142,0,.151,w*.92,.017),
                    (.151,0,.147,w*.67,.013),(.171,-.001,.137,.007,.008)]],"skinbase",24)

        mouth_y=h+(.085 if female else .084)
        mouth_w=studio.SMILES[k]
        def smile(u):
            return (.010 if female else .012)*u*u+(-.005,.003,.001,.005,-.001,-.006,.003,-.002)[k]*u
        def upper(u):
            return smile(u)+(.004 if female else .0045)*(1-u*u)
        def lower(u):
            return smile(u)-(.012,.012,.008,.016,.009,.011,.013,.014)[k]*(1-u*u)
        inlay("Fired sugar smile",0,mouth_y,mouth_w,upper,lower,"eyering",.0026)
        # A thin, uneven crescent of ivory gives the grin a readable edge in the full-body view.
        def tooth_top(v):
            u=(v*.79-.05)
            return upper(u)-.0016
        def tooth_bottom(v):
            return tooth_top(v)-(.001+(.004 if female else .006)*(1-v*v))*(1-v**8)
        inlay("Ivory crescent",-.05*mouth_w,mouth_y,.79*mouth_w,tooth_top,tooth_bottom,"eyecream",.0038)
        for side in (-1,1):
            x=side*mouth_w
            y=mouth_y+smile(side)
            oval("Smile dimple",(x,y,surface(x,y)+.0015),(.004,.0028,.0022),"lipline",12,5)

        for sign,side in ((-1,"Left"),(1,"Right")):
            cx=sign*(.064 if female else .068)
            cy=h+(.176 if female else .178)
            cz=.090 if female else .0885
            radius=.060
            joint="Eye"+side
            self.bone(joint,"Head",(cx,cy,cz),(cx,cy,cz+.035))
            lid_joint="Lid"+side
            self.bone(lid_joint,"Head",(cx,cy,cz),(cx,cy+.031,cz))
            oval("Ivory glass eye",(cx,cy,cz),(radius,)*3,"eyecream",32,18)

            # A spherical iris and its enamel highlights turn about the same centre as the glass.
            def paint_eye(name,dx,dy,rx,ry,lift,mat):
                def spot(x,y):
                    return (cx+x,cy+y,cz+math.sqrt(max(.00001,(radius+lift)**2-x*x-y*y)))
                points=[spot(dx,dy)]
                n=24
                for k in (.5,1.0):
                    for j in range(n):
                        phi=TAU*j/n
                        points.append(spot(dx+k*rx*math.cos(phi),dy+k*ry*math.sin(phi)))
                faces=[(0,j+1,(j+1)%n+1) for j in range(n)]
                faces.extend((j+1,j+1+n,(j+1)%n+1+n,(j+1)%n+1) for j in range(n))
                points.append((cx+dx,cy+dy,cz))
                faces.extend((2*n+1,(j+1)%n+n+1,j+n+1) for j in range(n))
                eye=mesh(name,points,faces,mat,True)
                eye["influence"]=joint
            paint_eye("Iris enamel border",sign*.005,.002,.0262,.029,.00065,"eyering")
            paint_eye("Bottle-glass iris",sign*.005,.002,.0226,.0267,.00115,studio.EYES[self.style][0])
            paint_eye("Radiant limbus",sign*.005,-.004,.0201,.0177,.00136,studio.EYES[self.style][1])
            paint_eye("Deep pupil",sign*.005,.003,.0169,.0227,.00183,"pupil")
            paint_eye("Glass catchlight",sign*.005-.008,.012,.0071,.0071,.00256,"glint")
            paint_eye("Reflected pin light",sign*.005+.009,-.010,.0032,.0032,.00267,"glint")
            for j in range(7):
                a=(j-3)*.365
                paint_eye("Iris facet",sign*.005+.0191*math.sin(a),.002-.024*math.cos(a),
                          .00115,.00145,.00162,studio.EYES[self.style][1])

            # Real lids wrap around the sphere. The upper fold is heavier on the foreman's lowered eye.
            heavy=(sign<0) if not female else (sign>0)
            upper_angle=(.49 if heavy else .54) if female else (.462 if heavy else .49)
            for top in (True,False):
                pts=[];faces=[];edge=[]
                cols=56
                for j in range(cols):
                    a=-math.pi+TAU*j/cols
                    front=max(0,math.cos(a))
                    cut=(upper_angle if top else -.612)*front
                    cut+=sign*.051*math.sin(a)*front
                    for k in range(8):
                        b=cut+((math.pi*.5 if top else -math.pi*.5)-cut)*k/8
                        r=radius+(.0032 if top else .00065)
                        pts.append((cx+r*math.cos(b)*math.sin(a),cy+r*math.sin(b),
                                    cz+r*math.cos(b)*math.cos(a)))
                    if -.89<a<.89:edge.append(pts[-8])
                pole=len(pts)
                pts.append((cx,cy+(r if top else -r),cz))
                for j in range(cols):
                    a=j*8;next_a=((j+1)%cols)*8
                    for k in range(7):
                        faces.append((a+k,a+k+1,next_a+k+1,next_a+k))
                    faces.append((a+7,pole,next_a+7))
                if not top: continue
                lid=mesh("Upper wax lid",pts,faces,"skinbase",True)
                shellmod=lid.modifiers.new("Lid thickness","SOLIDIFY");shellmod.thickness=.0022
                if top:
                    lid["influence"]=lid_joint
                    lash=hose("Raised upper lash" if female else "Upper lid outline",edge,.0031 if female else .0023,
                              "eyering",1)
                    lash["influence"]=lid_joint
                    if female:
                        for index in (2,4):
                            x,y,z=edge[index if sign<0 else -index-1]
                            tip=art.finger("Curved lash",[((x,y,z),.0026,.0021),
                                ((x+sign*.004,y+.001,z+.003),.0021,.0019),
                                ((x+sign*.009,y+.004,z+.005),.00055,.0006)],"eyering",(0,1,0))
                            tip["influence"]=lid_joint
            eyebrow_y=cy+(.046 if heavy else .052)
            eyebrow_width=.042
            def brow_curve(u):
                return (.009 if self.style!=4 else .005)*(1-u*u)-(.006 if heavy else .003)*sign*u+(.006 if self.style==5 else 0)*sign*u
            inlay("Tilted expressive brow",cx,eyebrow_y,eyebrow_width,
                  lambda u:brow_curve(u)+(.006 if female else .010)*studio.BROW[self.style]*(1-u*u),
                  lambda u:brow_curve(u)-(.004 if female else .006)*studio.BROW[self.style]*(1-u*u),"mane",.004)
        if not self.staff:studio.expression(self,surface)

    def hair_and_hat(self):
        h=self.chin; female=self.female
        # The coloured top coat runs over the uncoloured candle in soft, asymmetrical lobes.
        # Its centre is an open pool with a wick; the rear stays legible when the crew walks away.
        width=.184 if female else .196
        depth=.153 if female else .154
        def wave(angle,center,spread):
            delta=math.atan2(math.sin(angle-center),math.cos(angle-center))
            return math.exp(-.5*(delta/spread)**2)
        def crown(angle):
            return .310+.014*math.sin(angle+.25)+.005*math.sin(3*angle)
        def hairline(angle):
            front=math.cos(angle)
            if female:
                return (.226+.051*front+.028*math.sin(angle+.40)
                        -.076*wave(angle,-1.08,.21)-.037*wave(angle,.95,.18)
                        -.025*wave(angle,-2.62,.24)-.037*wave(angle,-.36,.42))
            return (.245+.041*front-.051*wave(angle,.97,.16)-.035*wave(angle,-1.49,.18)
                    -.017*wave(angle,-.35,.20)-.035*wave(angle,2.55,.27))
        def top_point(angle,level):
            top=crown(angle);bottom=hairline(angle)
            spill=(.077*wave(angle,-.98 if female else .88,.12)+.037*wave(angle,1.58 if female else -.56,.16)
                  +.059*wave(angle,2.80 if female else -2.40,.17)+.009*(1+math.sin(3*angle)))
            seam=max(bottom+.013,top-.009-spill)
            radii=(.94,1.012,1.027,1.024,1.006,1.034,1.043,.965,.846,.64,.39,.15)
            heights=(bottom+.004,bottom,bottom+.007,bottom+(seam-bottom)*.46,seam+.001,
                     seam-.0015,seam+.004,top+.001,top+.015,top+.018,.316,.311)
            k=radii[level]
            sx=math.copysign(abs(math.sin(angle))**.81,math.sin(angle))
            sz=math.copysign(abs(math.cos(angle))**.81,math.cos(angle))
            return (width*sx*k,h+heights[level],-.009+depth*sz*k)
        n=96
        verts=[top_point(TAU*j/n,k) for k in range(12) for j in range(n)]
        faces=[(k*n+j,k*n+(j+1)%n,(k+1)*n+(j+1)%n,(k+1)*n+j)
               for k in range(11) for j in range(n)]
        faces.extend([tuple(reversed(range(n))),tuple(range(11*n,12*n))])
        cap=mesh("Coloured wax flowing over crown",verts,faces,"mane",True)
        art.setup(cap,cap.name,"hairlight")
        art.setup(cap,cap.name,"waxcream")
        for face in cap.data.polygons:
            level=min(face.vertices)//n
            if level>=4:face.material_index=2
            elif level==1:face.material_index=1
        for sign in (-1,1):
            x=sign*(.169 if female else .178)
            oval("Rounded wax ear",(x,h+.153,-.016),(.025,.037,.031),"skinbase",18,10)
            oval("Wax ear fold",(x+sign*.009,h+.156,.000),(.015,.019,.018),"rosy",14,8)
            if female and sign>0 and self.staff:
                oval("Pourer's brass stud",(x+.010,h+.132,.000),(.007,.009,.008),"rivets",12,6)
            # Side locks and an undercut run behind the ears. No floating hair planes.
            lockx=.169 if female else .182
            for j in range(3):
                z=.053-.032*j
                studio.lock("Temple lock", [((sign*(lockx-.009),h+.292,z),.023,.022),
                           ((sign*(lockx+.001),h+.246,z-.003),.027,.023),
                           ((sign*(lockx+.004),h+.212,z-.006),.020,.018),
                           ((sign*(lockx-.002),h+.184+j*.009,z-.008),.014,.012),
                           ((sign*(lockx-.009),h+.165+j*.01,z-.012),.002,.002)],"mane" if j else "hairlight")
        studio.locks(self,width)
        if self.style==1:
            # One coiled, ribbon-tied side bun sweeps back like a curled shaving of candle wax.
            oval("Rolled side bun",(.139,h+.208,-.111),(.062,.065,.060),"mane",24,12)
            line=[]
            for j in range(31):
                theta=TAU*j/24
                rr=.047*(1-j/40)
                line.append((.181+.010*j/30,h+.211+rr*math.sin(theta),-.111+rr*math.cos(theta)))
            hose("Swirl in rolled wax",line,.0048,"hairlight",2)
            band=[(.116,h+.172,-.139),(.112,h+.186,-.154),(.120,h+.211,-.157),(.140,h+.231,-.158)]
            hose("Bun tie",band,.0052,"piping",2)
            # A cotton tie continues onto the hair and finishes in two short, visible tails.
            sash=[];quads=[]
            for j in range(n):
                angle=TAU*j/n
                low=top_point(angle,2);high=top_point(angle,3)
                for t in (0,.86):
                    sash.append((low[0]*1.011,low[1]*(1-t)+high[1]*t,low[2]*1.013))
                k=2*j;other=2*((j+1)%n)
                quads.append((k,k+1,other+1,other))
            ribbon=mesh("Ribbon wound around the plume",sash,quads,"workred",True)
            backing=ribbon.modifiers.new("Ribbon thickness","SOLIDIFY");backing.thickness=.001
            oval("Tied side knot",(.185,h+.224,-.075),(.021,.016,.018),"workred",16,8)
            for y,z in ((.043,-.021),(-.019,-.041)):
                studio.lock("Knotted ribbon end",[((.186,h+.224,-.075),.010,.007),
                           ((.199,h+.224+y*.39,-.075+z*.55),.014,.008),
                           ((.206,h+.224+y*.78,-.075+z*.87),.013,.006),
                           ((.208,h+.224+y,-.075+z),.007,.003)],"workred",(0,1,0))
        elif self.style==0:
            # The swept temple lock grows out of the side, exposing the pale pool and wick up top.
            studio.lock("Cast sidecurl",[((.158,h+.282,.089),.024,.016),((.171,h+.263,.078),.026,.018),
                       ((.182,h+.246,.066),.024,.018),((.186,h+.230,.055),.016,.014),
                       ((.182,h+.213,.050),.007,.007),((.178,h+.207,.051),.002,.003)],"hairlight")
        x=.026 if female else -.015
        z=-.008
        body_shell("Puddle around the wick",[(h+.303,x,z,.025,.023),(h+.309,x,z,.032,.030),
                   (h+.315,x,z,.028,.027),(h+.317,x,z,.015,.016)],"waxcream",20)
        wick=[]
        for i in range(17):
            t=i/16
            wick.append((x+.005*t,h+.309+.045*t,z+.002*t))
        hose("Charred wick core",wick,.0062,"pupil",2)
        for phase in (0,math.pi):
            strand=[(xx+.0042*math.cos(phase+i*.69),yy,zz+.0042*math.sin(phase+i*.69))
                    for i,(xx,yy,zz) in enumerate(wick)]
            hose("Braided cotton thread",strand,.0022,"webbing",1)
        # A pear-shaped flame rather than a spike. The offset tip indicates the crew's facing in silhouette.
        flame=[(.348,.007,.006),(.355,.021,.015),(.370,.027,.020),
               (.387,.023,.018),(.402,.015,.013),(.417,.010,.008),(.436,.0014,.0013)]
        drift=-1 if female else 1
        self.bone("Flame","Head",(x+drift*.006,h+.348,z),(x+drift*.006,h+.421,z))
        body_shell("Wick flame",[(h+y,x+drift*(.006+.026*((y-.340)/.096)**2),z,rx,rz)
                                 for y,rx,rz in flame],"wickspark",20)["influence"]="Flame"
        body_shell("Hot yellow flame heart",[(h+y,x+drift*dx,z+dz,rx,rz) for y,dx,dz,rx,rz in
                   [(.350,.004,.008,.003,.003),(.357,.003,.010,.013,.008),
                    (.369,.004,.014,.015,.008),(.382,.009,.015,.010,.007),(.396,.014,.013,.001,.002)]],
                   "flamecore",16)["influence"]="Flame"
    def prepare_weights(self,parts):
        for obj in parts:
            key=obj["influence"]
            def bind(name,index,weight):
                if weight<=.00001:return
                group=obj.vertex_groups.get(name) or obj.vertex_groups.new(name=name)
                group.add([index],weight,"REPLACE")
            if key=="Torso" or key.startswith("Leg"):
                for v in obj.data.vertices:
                    h=(obj.matrix_world@v.co).z
                    if key=="Torso":
                        chest_y=self.bones["Chest"][1][1]
                        chest=max(0,min(1,.5+(h-chest_y)/.23))
                        bind("Pelvis",v.index,1-chest);bind("Chest",v.index,chest)
                    else:
                        side=key[3:];_,hip_joint,knee_joint=self.bones["Thigh"+side]
                        shin=max(0,min(1,.5+(knee_joint[1]-h)/.106))
                        hip=max(0,min(.72,(h-hip_joint[1]+.043)/.10))
                        bind("Shin"+side,v.index,shin);bind("Thigh"+side,v.index,1-shin-hip);bind("Pelvis",v.index,hip)
            else:
                group=obj.vertex_groups.new(name=key)
                group.add(list(range(len(obj.data.vertices))),1,"REPLACE")
    def attach(self,model):
        # Keep the heavy boots at their authored size, shorten the legs and enlarge the
        # wax casting above the collar. Eyes, lids and their pivots scale together.
        def silhouette(point):
            x,depth,h=point
            shortened=.21*max(0,min(h-.16,.62))
            crown=max(0,min(1,(h-self.chin+.040)/.040))
            scale=1+.235*crown
            return Vector((x*scale,depth*scale,h-shortened+.291*max(0,h-self.chin)))
        for vertex in model.data.vertices:vertex.co=silhouette(vertex.co)
        model.data.update()
        data=bpy.data.armatures.new(self.name+" Bones")
        rig=bpy.data.objects.new("OperatorRig",data); bpy.context.collection.objects.link(rig)
        bpy.context.view_layer.objects.active=rig;rig.select_set(True);bpy.ops.object.mode_set(mode="EDIT")
        for name,(parent,a,b) in self.bones.items():
            bone=data.edit_bones.new(name);bone.head=silhouette(p(*a));bone.tail=silhouette(p(*b))
            if parent:bone.parent=data.edit_bones[parent]
        bpy.ops.object.mode_set(mode="OBJECT")
        wrist=self.bones["ForearmRight"][2]
        socket=(wrist[0]-.043,wrist[1]+.010,wrist[2]+.086)
        for label,point in [("ToolSeat",socket),("RightWrist",wrist),
                            ("LeftWrist",self.bones["ForearmLeft"][2]),
                            ("HatSeat",(0,self.chin+.288,0)),("PackSeat",(0,.94,-.23))]:
            seat=bpy.data.objects.new(label,None); bpy.context.collection.objects.link(seat)
            seat.location=silhouette(p(*point));seat.select_set(True)
        model.parent=rig
        mod=model.modifiers.new("Foundry operator skin","ARMATURE");mod.object=rig
        if len(model.vertex_groups)!=len(self.bones):raise ValueError("Unbound joints")
        if any(abs(sum(w.weight for w in vertex.groups)-1)>.002 for vertex in model.data.vertices):raise ValueError("Unnormalized skin")
        model.data.calc_loop_triangles()
        print(self.name,"triangles",len(model.data.loop_triangles),"joints",len(model.vertex_groups),flush=True)

def proof(directory,crew):
    # Workbench's material pass previews the same style and silhouette on a flat background.
    scene=bpy.context.scene
    scene.render.engine="BLENDER_WORKBENCH"
    scene.display.shading.light="STUDIO"; scene.display.shading.color_type="VERTEX"
    scene.display.shading.show_cavity=False;scene.display.shading.show_shadows=False
    scene.display.shading.background_type="WORLD"; scene.world.color=(.08,.12,.13)
    scene.view_settings.view_transform="Standard"
    obj=next(o for o in scene.objects if o.type=="MESH")
    attr=obj.data.color_attributes.active_color
    art_colors=[art.swatch(x) for x in ("438887","CE9572","68432C")]
    for item in attr.data:
        r,g,b,a=item.color
        tint=next((art_colors[i] for i in range(3) if abs(a-(i+1)*.2)<.045),(1,1,1))
        item.color=(r*tint[0],g*tint[1],b*tint[2],1)
    camera=bpy.data.cameras.new("Dress fitting");camera.type="ORTHO";camera.ortho_scale=1.96
    co=bpy.data.objects.new("Dress fitting",camera);scene.collection.objects.link(co);scene.camera=co
    scene.render.resolution_x=480;scene.render.resolution_y=560;scene.render.resolution_percentage=100
    for side,angle in [("Front",.12),("Dreiviertel",.62),("Ruecken",2.99),("Gesicht",.21)]:
        close=side=="Gesicht";target=Vector((0,0,crew.chin+.13 if close else .9)); camera.ortho_scale=.52 if close else 1.96
        co.location=target+Vector((math.sin(angle)*3,math.cos(angle)*3,.14))
        co.rotation_euler=(target-co.location).to_track_quat("-Z","Y").to_euler()
        scene.render.filepath=str(directory/(crew.name+"-"+side+".png"));bpy.ops.render.render(write_still=True)

if __name__=="__main__":
    proof_dir=Path(sys.argv[sys.argv.index("--proof")+1]) if "--proof" in sys.argv else None
    if proof_dir:proof_dir.mkdir(parents=True,exist_ok=True)
    indices=range(len(studio.MODELS))
    if "--only" in sys.argv: indices=[int(i) for i in sys.argv[sys.argv.index("--only")+1].split(",")]
    for k in indices:
        bpy.ops.object.select_all(action="SELECT");bpy.ops.object.delete(use_global=False)
        crew=Crew(bool(k&1),k);crew.draw();art.finish(crew.name,crew,DYES)
        if proof_dir:proof(proof_dir,crew)
