"""Trade-specific cuts, hair, glasswork and accessories for the eight playable wicks.
All measures are in the unscaled tailoring space used by FoundryCrew. The whole
look, including the hand-shaped braids and watch chain, is skinned in one pass.
"""
from math import sin, cos, tau, pi, copysign
from mathutils import Vector
import WorkerModels as art
from WorkerModels import block, finger, tube
from Schnittmuster import oval, body_shell, plate, cloth_patch, wax_mark

MODELS=("Operator","OperatorF","OperatorTeo","OperatorNia","OperatorBosse",
        "OperatorSvea","OperatorIvo","OperatorEnna")
SHOULDERS=(.238,.212,.226,.221,.265,.217,.227,.206)
CHINS=(1.36,1.32,1.345,1.317,1.383,1.353,1.37,1.306)
# Different silhouettes, including the taper of the jaw and the cut of each coat.
JAW=(1.,1.,.88,1.08,1.073,.928,.903,1.025)
BROW=(1.,1.,1.26,.94,1.34,.86,1.10,1.17)
EYES=(("tawny","hazel"),("iris","aqua"),("ocean","ice"),("ochre","saffron"),
      ("malachite","fern"),("ocean","lagoon"),("orchid","lilac"),("topaz","saffron"))
SMILES=(.050,.045,.041,.054,.047,.048,.042,.049)
BIB=("canvas","canvas","waistcoat","beeswax","forge","coffee","inkblue","indigo")
SCARF=("scarlet","workred","indigo","saffron","burnt","berry","leaf","grape")

art.FINISH.update({
    "ice":("87DCF9",.06,.5),"ocean":("205778",.06,.55),
    "malachite":("26775A",.04,.42),"fern":("7ACC74",.04,.48),
    "ochre":("AD511F",.05,.48),"saffron":("FFB734",.07,.42),
    "lagoon":("4CE5CF",.05,.52),"orchid":("5A3D78",.04,.42),
    "lilac":("BF91E6",.04,.52),"topaz":("8F3E2C",.04,.42),
    "inkblue":("243948",.16,.41),"waistcoat":("2D4861",.05,.36),
    "beeswax":("F6D28A",.02,.37),"forge":("694038",.04,.36),"coffee":("51372E",.05,.36),
    "indigo":("373A61",.05,.38),"grape":("B6507F",.03,.31),"berry":("BB3639",.04,.31),
    "leaf":("3E8474",.02,.36),"fir":("195957",.27,.55),"ivory":("FFF2C9",.03,.34),
    "copperwire":("D77D41",.63,.65),"burnt":("8D3E22",.12,.33),
    "honey":("FFD05A",.34,.55),"petal":("FFEABB",.06,.49),"velvet":("4A2D3C",.02,.38),
    "gilding":("FFD47B",.63,.67),"waxebony":("392D31",.04,.37),"shading":("402820",.04,.31),
    "shellpink":("FE876A",.085,.45),"lake":("4ED8D1",.07,.49),"moon":("FFDB95",.27,.58)})
art.DETAIL_GROUPS[1].update(("coffee","forge"))
art.DETAIL_GROUPS[3].update(("waistcoat","beeswax","indigo","leaf","berry","grape"))

def line(name,points,r,mat,smooth=2):
    rail=art.hose(name,points,r,mat,1)
    rail.data.resolution_u=smooth
    return rail

def ring(name,x,y,z,w,h,thickness,mat,count=24):
    line(name,[(x+w*cos(j*tau/count),y+h*sin(j*tau/count),z) for j in range(count+1)],thickness,mat,1)

def dot(name,x,y,z,r,mat,flatten=.45):
    return oval(name,(x,y,z),(r,r,flatten*r),mat,12,6)

def star(x,y,z,r,mat="gilding",points=4):
    def at(j):
        a=j*pi/points
        size=r*(.37 if j%2 else 1)
        return x+sin(a)*size,y+cos(a)*size,z
    plate("Punched star",[at(i) for i in range(2*points)],.0019,mat,.00055)

def seal(x,y,z,r,mat):
    dot("Pressed seal",x,y,z,r,mat,.25)
    ring("Gilded bead",x,y,z+r*.157,r*.9,r*.9,.0025,"gilding")
    wax_mark(x,y,z+r*.31,r*.72,"gilding")

def shape(profile,k):
    return [(y,w*(1+(JAW[k]-1)*max(0,1-y/.17)),d) for y,w,d in profile]

def tailoring(contour,k):
    widths=(1.,1.,.923,1.058,1.088,1.035,.922,.955)
    depths=(1.,1.,.954,1.035,1.077,.98,.90,1.00)
    def ease(y):
        return min(1.,max(0,(y-.76)*6),max(0,(1.275-y)*9))
    return [(y,w*(1+(widths[k]-1)*ease(y)),d*(1+(depths[k]-1)*ease(y))) for y,w,d in contour]

def glasses(h,k):
    round_eye=k==2
    mid=.066 if round_eye else .068
    brass="copperwire" if round_eye else "fir"
    for s in (-1,1):
        def rim(phi):
            u,v=cos(phi),sin(phi)
            def corner(x):return x if round_eye else copysign(abs(x)**.56,x)
            x=mid+(.055 if round_eye else .058)*corner(u)
            return s*x,h+.176+(.0485 if round_eye else .042)*corner(v),.169-(x-mid)*.263
        line("Watchmaker rim" if round_eye else "Surveyor frame",[rim(tau*j/40) for j in range(41)],
             .004 if round_eye else .0061,brass)
        line("Polished facet",[rim(tau*j/40) for j in range(5,16)],.0046 if round_eye else .0067,
             "gilding" if round_eye else "leaf")
        line("Hinged temples",[rim(.135),(s*.149,h+.182,.126),(s*.184,h+.180,.065),
             (s*.19,h+.171,.004),(s*.184,h+.158,-.017)],.0046,brass)
        block("Hinge",(s*(mid+.055),h+.179,.154),(.016,.012,.012),"rivets",.003)
        dot("Set screw",s*(mid+.055),h+.179,.161,.003,"ivory")
    line("Arched bridge",[(-.014,h+.184,.183),(0,h+.191,.19),(.014,h+.184,.183)],.0047,"gilding")

def beard(h,k):
    # A two-part curled handlebar and a close-cut tuft on Teo. Bosse's beard
    # grows from the sideburns, passes under the grin and forks at the chin.
    big=k==4
    for s in (-1,1):
        if big:
            path=[(.001,.117,.148,.014),(.021,.116,.153,.016),(.044,.114,.151,.018),
                  (.062,.107,.144,.019),(.082,.096,.135,.018),(.097,.081,.128,.014),(.101,.069,.119,.003)]
        else:
            path=[(.002,.113,.156,.009),(.021,.113,.157,.012),(.041,.111,.152,.013),
                  (.066,.108,.146,.011),(.087,.113,.137,.009),(.095,.126,.132,.007),
                  (.088,.135,.136,.005),(.079,.132,.14,.003),(.079,.127,.141,.001)]
        def roll(i):
            x,y,z,r=i
            return ((s*x,h+y,z),r,r*.76)
        lock("Whisker",list(map(roll,path)),"mane",(0,0,1))
        line("Lustre on moustache",[(s*x,h+y+.22*r,z+.943*r) for x,y,z,r in path[1:-1]],.0015,"hairlight")
    if big:
        body_shell("Beard undercut",[(h+y,0,z,w,d) for y,z,w,d in [
            (-.033,.112,.026,.023),(-.012,.094,.084,.049),(.029,.069,.137,.089),
            (.045,.069,.145,.084),(.063,.06,.133,.071)]],"shading",24)
        for j in range(-5,6):
            a=j/5; v=abs(a)
            x=.155*a
            top=.055+.116*v**2
            end=-.046+.115*v*v+.009*cos(j*2.8)
            z=.139-.089*v**2
            lock("Combed beard",[
                ((x*.947,h+top,z-.022),.025,.023),((x,h+top-.016,z),.03,.027),
                ((x*.95,h+end+.045,z+.009),.033,.025),((x*.857,h+end+.016,z+.014),.018,.018),
                ((x*.755,h+end,z+.011),.004,.003)],"mane" if j%4 else "hairlight",(1,0,0))
            if j%2:
                line("Beard accent",[(x*.99,h+top-.019,z+.025),(x*.945,h+end+.043,z+.034),
                     (x*.871,h+end+.024,z+.033)],.0018,"hairlight")
    else:
        for i in (-1,0,1):
            lock("Split goatee", [((.016*i,h+.046,.11),.014,.016),
                    ((.013*i,h+.029,.122),.015,.015),((.008*i,h+.014,.119),.010,.012),
                    ((.006*i,h+.003,.13),.002,.003)],"mane" if i else "hairlight",(1,0,0))

def expression(actor,surface):
    k=actor.style;h=actor.chin
    if k in (2,6):glasses(h,k)
    if k in (2,4):beard(h,k)
    if k in (1,5,7):
        for s in (-1,1):
            x=s*.185
            dot("Earlobe fitting",x,h+.131,.008,.008,"gilding",1.)
            if k==1:
                seal(x,h+.115,.011,.012,"fir")
            elif k==5:
                for j in range(3):
                    a=.156+j*.011
                    line("Brass ear cuff",[(s*.185,h+a,.007),(s*.196,h+a,-.009),
                         (s*.191,h+a,-.029)],.0033,"gilding")
                star(x,h+.114,.009,.012)
            else:
                ring("Lunar hoop",x,h+.109,.008,.016,.024,.003,"gilding")
                star(x,h+.095,.012,.010,"moon")
        if k==7:
            for x,y,r in ((-.103,.121,.010),(-.12,.129,.006),(-.118,.113,.0045)):
                star(x,h+y,surface(x,h+y)+.006,r,"moon")

def lock(name,path,mat,across=(0,0,1),samples=3):
    """Catmull-Rom centreline with a transported elliptical cross-section.
    Restrict radii to their neighbours to avoid an extra bulge at a curl tip.
    """
    rings=[(*point,rx,ry) for point,rx,ry in path]
    smooth=[]
    for i in range(len(rings)-1):
        a,b,c,d=rings[max(i-1,0)],rings[i],rings[i+1],rings[min(i+2,len(rings)-1)]
        for j in range(samples):
            t=j/samples
            def spline(a,b,c,d):
                return .5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*(b-c)+d-a)*t**3)
            row=[spline(*col) for col in zip(a,b,c,d)]
            for k in (3,4): row[k]=max(min(b[k],c[k]),min(max(b[k],c[k]),row[k]))
            smooth.append(row)
    smooth.append(rings[-1])
    vertices=[];faces=[];section=Vector(across); sides=12
    for i,pt in enumerate(smooth):
        tangent=(Vector(smooth[min(len(smooth)-1,i+1)][:3])-Vector(smooth[max(0,i-1)][:3])).normalized()
        normal=tangent.cross(section).normalized()
        if normal.length_squared<.5: normal=tangent.orthogonal().normalized()
        section=normal.cross(tangent).normalized()
        for j in range(sides):
            a=tau*j/sides
            vertices.append(tuple(Vector(pt[:3])+section*(pt[3]*cos(a))+normal*(pt[4]*sin(a))))
            if i:
                n=i*sides+j;m=i*sides+(j+1)%sides
                faces.append((n-sides,m-sides,m,n))
    faces.extend((tuple(range(sides)),tuple(range(len(vertices)-sides,len(vertices)))))
    return art.mesh(name,vertices,faces,mat,True)

def locks(actor,width):
    k=actor.style;h=actor.chin
    # Tapered, overlapping locks. Sweep each one round the nape, picking out
    # the edge of a few strands. The crown and hats use the original envelope.
    curl=(.035,-.044,.022,-.032,-.018,.036,.034,-.042)[k]
    for j in range(10):
        a=pi+(j-4.5)*.229
        x=(width-.011)*sin(a)
        z=-.009+.147*cos(a)
        y=(.105,.06,.148,.073,.154,.103,.08,.063)[k]+.019*sin(j*1.52+.3*k)
        curlx=curl*cos(a)
        curlz=-curl*sin(a)
        strand=[((x*.92,h+.274,z*.91),.041,.031),((x,h+.208,z),.046,.041),
                ((x+curlx*.62,h+y+.036,z+curlz*.62-.006),.044,.036),
                ((x*.997+curlx,h+y+.010,z+curlz),.029,.025),
                ((x*.947+curlx*1.22,h+y,z*.945+curlz*1.19),.008,.009)]
        lock("Swept wax at nape",strand,"mane" if (j+k)%4 else "hairlight",(1,0,0))
    if k==4:
        # A close cropped ridge. Leave room around the central flame.
        for j in range(-2,3):
            xx=j*.028
            lock("Pomade", [((xx,h+.268,.122),.019,.015),((xx,h+.293,.139),.024,.021),
                   ((xx-.006,h+.322,.135),.021,.020),((xx-.015,h+.335,.098),.015,.013),
                   ((xx-.025,h+.32,.082),.004,.003)],"hairlight" if not j else "mane",(1,0,0))
    elif k==6:
        for j in range(9):
            a=(j-4)*.322
            x=.178*sin(a);z=.151*cos(a)
            y=h+.261+.014*sin(j*1.77)
            rad=.038+.007*sin(j*2.5)
            oval("Whipped curl",(x,y,z),(rad*1.21,rad,rad*.923),"mane",16,10)
            spiral=[]
            for n in range(18):
                t=n*.357
                r=rad*(.8-.036*n)
                spiral.append((x+r*cos(t)*cos(a)+rad*.864*sin(a),y+r*sin(t),
                               z-r*cos(t)*sin(a)+rad*.864*cos(a)))
            line("Cast spiral",spiral,.0037,"hairlight")
    else:
        side=1 if k in (1,3,5) else -1
        for j in range(4):
            q=(j+.26*k)
            points=[]
            fall=(.041,.052,.025,.048,.041,.045,.02,.061)[k]
            for t,rx,ry in [(0,.010,.008),(.15,.024,.016),(.43,.025,.018),
                            (.71,.019,.016),(.911,.011,.010),(1,.002,.0017)]:
                x=side*(-.144+j*.054+(.117+.014*sin(q))*t+.014*sin(pi*t))
                y=h+.288+.007*j+.006*cos(j*2.26)-fall*t*t+.004*sin(pi*t)
                z=.140-.036*(x/.165)**2+.017*sin(t*pi)+.001*j
                points.append(((x,y,z),rx,ry))
            lock("Side part",points,"hairlight" if j==(k+1)%3 else "mane",(0,1,0))
    if k==3:
        # Two heavy plaits finish above the shoulder. The fore sections cross
        # on alternating sides and are held by polished, octagonal clips.
        for s in (-1,1):
            for branch in (-1,1):
                braid=[]
                for j in range(26):
                    t=j/25
                    a=t*tau*2.24
                    r=.019-.008*t
                    x=s*(.157+.034*sin(t*2.24)+branch*r*cos(a))
                    y=h+.221-.210*t
                    z=-.060+.164*t*t+branch*r*sin(a)
                    braid.append(((x,y,z),r*1.24,r*1.31))
                finger("Interlaced wax braid",braid,"mane" if branch==1 else "hairlight",(0,0,1))
            end=s*.184
            tube("Brass hair cuff",(end,h+.004,.115),(end,h+.023,.096),.024,"gilding",.027,12,.003)
            lock("Plait tassel", [((end,h+.015,.104),.016,.016),((end,h+.001,.123),.021,.022),
                  ((s*.184,h-.016,.137),.017,.015),((s*.19,h-.027,.151),.002,.003)],"mane",(1,0,0))
        for j in range(8):
            a=tau*j/8
            x=-.157+.021*cos(a)
            petal=oval("Apple blossom",(x,h+.214+.021*sin(a),.093+.01*cos(a)),(.011,.022,.010),"petal",12,6)
            petal.rotation_euler.y=pi/2-a
        dot("Pollen",-.157,h+.214,.101,.017,"hatgold",.8)
    if k==5:
        for j in (-1,0,1):
            x=.029*j
            lock("High ponytail", [((x,h+.237,-.123),.038,.033),
                   ((x,h+.263,-.17),.041,.043),((x+.017,h+.273,-.209),.053,.052),
                   ((x+.039,h+.242,-.252),.051,.045),((x+.052,h+.177,-.282),.049,.045),
                   ((x+.037,h+.113,-.286),.042,.040),((x+.006,h+.063,-.266),.036,.032),
                   ((x-.021,h+.057,-.236),.017,.019),((x-.044,h+.072,-.23),.004,.003)],
                   "hairlight" if j==0 else "mane",(1,0,0))
        tube("Clasp on ponytail",(0,h+.241,-.158),(.011,h+.261,-.192),.071,"coffee",.069,24,.005)
        tube("Clasp inlay",(.006,h+.252,-.177),(.009,h+.256,-.183),.072,"gilding",n=22)
    if k==7:
        for s in (-1,1):
            x=.169*s
            oval("Double coiled bun",(x,h+.234,-.113),(.074,.073,.071),"mane",24,12)
            line("Twist of wax",[(x+.072*s*(1-(.89-.021*j)**2)**.5,
                 h+.234+.073*sin(j*.285)*(.89-.021*j),-.113+.071*cos(j*.285)*(.89-.021*j))
                 for j in range(36)],.0052,"hairlight")
            ring("Claret ribbon",x,h+.235,-.073,.064,.061,.006,"grape")
            star(x*1.193,h+.202,-.054,.020,"moon",5)
    if k==0:
        # A lock hooked round the ear and engraved stoker's clip.
        line("Temple clip",[(.184,h+.229,.065),(.189,h+.225,.05),(.191,h+.219,.017)],.0046,"copperwire")

def sleeve_patch(k,side,start,end,radius,stations):
    """Wrap a raised leather trade patch around the actual jacket profile.
    One shoulder is angled towards the wearer’s front, the other towards
    their pack. Both remain part of the skinned upper-arm section.
    """
    top=Vector(start)
    shaft=Vector(end)-top
    down=shaft.normalized()
    cross=down.cross(Vector((0,0,1))).normalized()
    rear=down.cross(cross).normalized()
    size=radius*.487
    def at(x,y,h):
        t=.324-y*size/shaft.length
        theta=side*(.56+.456*x)
        for a,b in zip(stations,stations[1:]):
            if a[0]<=t<=b[0]:
                f=(t-a[0])/(b[0]-a[0])
                u=a[1]+(b[1]-a[1])*f+h
                v=a[2]+(b[2]-a[2])*f+h
                return tuple(top+shaft*t-side*cross*(u*cos(theta))+rear*(v*sin(theta)))
        raise ValueError("Shoulder seam outside sleeve profile")

    def stamp(name,outline,mat,rise,origin=(0,0),rings=2,base=None):
        # Concentric loops keep wide marks from cutting across the curved cloth.
        n=len(outline)
        vertices=[at(*origin,rise)]
        faces=[]
        for j in range(1,rings+1):
            t=j/rings
            for x,y in outline:
                vertices.append(at(origin[0]+(x-origin[0])*t,origin[1]+(y-origin[1])*t,rise))
            for i in range(n):
                a=1+(j-1)*n+i
                b=1+(j-1)*n+(i+1)%n
                faces.append((0,a,b) if j==1 else (a-n,a,b,b-n))
        bottom=len(vertices)
        vertices.extend(at(x,y,rise-.0019 if base is None else base) for x,y in outline)
        for i in range(n):
            a=bottom+i; b=bottom+(i+1)%n
            faces.append((a-n,a,b,b-n))
        faces.append(tuple(range(bottom,bottom+n)))
        return art.mesh(name,vertices,faces,mat,True)

    def disc(x,y,r,mat,h,n=12,name="Enamel dot"):
        stamp(name,[(x+r*sin(tau*i/n),y+r*cos(tau*i/n)) for i in range(n)],
              mat,h,(x,y),4 if r>.6 else 2,-.003 if r==1 else None)

    def mark(path,centre=(0,0),mat="ivory",height=.008):
        stamp("Embroidered trade mark",path,mat,height,centre)

    # Rolled edge, warm metallic binding and one enamel inset.
    ground=("workred","indigo","waistcoat","coffee","velvet","bottlecoat","fir","grape")
    disc(0,0,1,"webbing",.0028,28,"Turned edge on trade patch")
    disc(0,0,.917,"gilding",.00425,28,"Bound rim on trade patch")
    disc(0,0,.824,ground[k],.0058,28,"Enamel field on trade patch")
    if k==0:
        # A kiln flame with a smaller honey-coloured core.
        mark([(-.48,-.16),(-.39,.35),(-.217,.164),(.005,.71),(.40,.16),(.5,-.19),
              (.36,-.46),(.01,-.62),(-.32,-.5)],(0,-.17),"honey")
        mark([(-.21,-.35),(.02,.085),(.23,-.33),(.14,-.5),(-.12,-.5)],(0,-.3),"ivory",.0096)
    elif k==1:
        mark([(0,.71),(.426,.02),(.456,-.27),(.29,-.51),(0,-.60),(-.29,-.51),
              (-.456,-.27),(-.426,.02)],(0,-.12),"lake")
        disc(-.185,-.197,.115,"ivory",.0095)
    elif k==2:
        disc(0,0,.61,"ivory",.0078,24)
        mark([(-.073,.448),(.073,.448),(.073,.045),(.382,-.13),
              (.305,-.252),(-.073,-.055)],(0,0),"inkblue",.0095)
        disc(0,0,.106,"copperwire",.011)
    elif k==3:
        for x,y in [(0,.313),(-.297,-.2),(.297,-.2)]:
            disc(x,y,.294,"honey",.0077,6,"Honeycomb cell")
            disc(x,y,.145,"burnt",.0093,6)
    elif k==4:
        mark([(-.64,.32),(.61,.32),(.61,.002),(.23,-.063),(-.31,-.063),
              (-.5,.034)],(0,.15),"ivory")
        mark([(-.25,-.049),(.25,-.049),(.14,-.33),(-.14,-.33)],(0,-.17),"ivory",.0078)
        mark([(-.16,-.293),(.16,-.293),(.40,-.475),(-.40,-.475)],(0,-.39),"ivory",.0081)
        disc(.08,.51,.092,"honey",.008)
    elif k==5:
        for s in (-1,1):
            mark([(s*.10,.11),(s*.672,.28),(s*.575,.02),(s*.25,-.16)],
                 (s*.4,.074),"honey")
        disc(0,0,.337,"ivory",.0094)
        disc(0,0,.177,"workred",.011)
    elif k==6:
        disc(0,0,.609,"hatgold",.0078,23,"Compass ring")
        disc(0,0,.49,"fir",.0093,22)
        mark([(-.211,.113),(.335,.604),(.211,-.113)],(.11,.20),"ivory",.0108)
        mark([(.211,-.113),(-.335,-.604),(-.211,.113)],(-.11,-.20),"shellpink",.0108)
    else:
        mark([(0,.69),(.18,.18),(.64,0),(.18,-.18),(0,-.69),
              (-.18,-.18),(-.64,0),(-.18,.18)],(0,0),"moon")
        disc(-.413,.414,.094,"ivory",.0078)
        disc(.413,-.414,.094,"lake",.0078)

def outfit(actor,front,back):
    k=actor.style
    f=actor.female
    # Embroidered maker's badge on the upper back, visible in the chase view.
    y=1.148-.026*f
    z=back(0,y)-.012
    for s in (-1,1):
        line("Welt on the back yoke",[(s*x,t-.026*f,back(s*x,t-.026*f)-.011)
               for t,x in [(.992,.031),(1.048,.081),(1.127,.14),(1.195,.17),(1.217,.153)]],
               .0025,"piping")
    # The inset is circular and follows the jacket. Build a reverse-facing
    # drop as well so the emblem reads from the player's usual viewpoint.
    ring("Copper back seal",0,y,z,.041,.041,.004,"copperwire")
    dot("Stamped leather",0,y,z+.004,.039,"webbing",.32)
    wax_mark(0,y,z-.009,.030,"piping")
    # Bound button holes and blanket stitching along the top of each pocket.
    if f:
        for j in range(-5,6):
            x=.017*j
            line("Pocket stitch",[(x,.922,front(x,.922)+.026),(x+.009,.922,front(x+.009,.922)+.026)],.00125,"ivory")
    elif k not in (2,4):
        for j in range(6):
            x=.063+.018*j
            line("Pocket stitch",[(x,.958,front(x,.958)+.015),(x+.009,.958,front(x+.009,.958)+.015)],.00125,"piping")
    if k==0:
        # Worn copper scale and a short chain to a flint striker.
        x=.124;y=1.034
        z=front(x,y)+.012
        ring("Kiln dial",x,y,z,.035,.035,.0045,"copperwire")
        dot("Porcelain bezel",x,y,z,.033,"ivory",.14)
        line("Pointer",[(x-.005,y-.004,z+.008),(x+.018,y+.017,z+.008)],.003,"workred",1)
        dot("Pivot",x,y,z+.008,.005,"rivets")
        for j in range(7):
            a=(.12+j*.132)*pi
            dot("Temperature mark",x+.025*cos(a),y+.025*sin(a),z+.006,.0028,"coffee")
        for j in range(3):
            x=.082+.024*j
            line("Pocket tab",[(x,.943,front(x,.943)+.017),(x,.974,front(x,.974)+.018)],.002,"copperwire")
    if k==1:
        # A mould maker's row of three copper sample casts pokes out of the apron.
        for j in (-1,0,1):
            x=.047*j
            y=.958+.01*cos(4*j)
            z=front(x,y)+.019
            tube("Wax tint stick",(x,.925,z),(x,y,z),.012,("leaf","workred","saffron")[j+1],n=14)
            tube("Brass swatch neck",(x,y-.008,z),(x,y-.003,z),.013,"rivets",n=14)
        for s in (-1,1):
            line("Apron dart",[(s*.066,1.053,front(s*.066,1.053)+.014),
                 (s*.084,1.081,front(s*.084,1.081)+.014),(s*.106,1.103,front(s*.106,1.103)+.014)],.002,"piping")
    if k==2:
        # Two shaped waistcoat fronts with piping, a pocket watch and chain.
        cloth_patch("Cotton shirt",[(.89,-.035,.035),(1.126,-.094,.094),
                    (1.198,-.11,.11),(1.252,-.084,.084)],front,.012,"ivory")
        for side in (-1,1):
            x=side*.035
            oval("Dickey bow",(x,1.204,front(x,1.204)+.028),(.034,.024,.016),"indigo",14,7)
        dot("Bow tie knot",0,1.204,front(0,1.204)+.026,.018,"copperwire")
        for i in range(3):
            y=1.08+i*.039
            dot("Mother of pearl",0,y,front(0,y)+.015,.007,"gilding")
        for s in (-1,1):
            sections=[(.866,.010,.115),(.915,.008,.156),(1.005,.014,.165),
                      (1.116,.063,.151),(1.184,.097,.142),(1.226,.115,.132)]
            cloth_patch("Cutaway waistcoat",[(t,min(l*s,r*s),max(l*s,r*s)) for t,l,r in sections],front,.020,"waistcoat")
            line("Vest piping",[(l*s,t,front(l*s,t)+.024) for t,l,_ in sections],.004,"gilding")
            for j in range(3):
                x=.044*s;y=.922+j*.048
                dot("Coat button",x,y,front(x,y)+.026,.009,"gilding")
        x=.114;y=1.024;z=front(x,y)+.035
        tube("Watch rim",(x,y,z-.018),(x,y,z),.04,"gilding",n=24,bevel=.004)
        dot("Enamel clock face",x,y,z,.035,"ivory",.103)
        for j in range(12):
            a=tau*j/12
            dot("Hour index",x+.029*cos(a),y+.029*sin(a),z+.004,.0024,"inkblue")
        line("Hands",[(x-.014,y+.008,z+.005),(x,y,z+.005),(x+.010,y+.019,z+.005)],.0021,"inkblue",1)
        line("Chain",[(x,y-.04,z),(x-.039,y-.056,z+.013),(.016,.966,front(.016,.966)+.04),
             (-.123,1.032,front(-.123,1.032)+.032)],.0027,"copperwire")
    if k==3:
        # Honeycomb quilting and a pair of white wings.
        for j in range(-2,3):
            for row in (0,1):
                x=j*.0333;y=1.035+(abs(j)%2)*.019+.039*row
                def cell(a):
                    xx=x+.02*cos(a);yy=y+.02*sin(a)
                    return xx,yy,front(xx,yy)+.015
                line("Honeycomb",[cell(i*pi/3) for i in range(7)],.0022,"hatgold",1)
        z=front(0,1.097)+.023
        for s in (-1,1):
            wing=oval("Bumble wing",(s*.019,1.112,z),(.014,.028,.007),"ivory",12,6)
            wing.rotation_euler.y=s*.78
        oval("Little bumble",(0,1.092,z+.009),(.017,.024,.009),"coffee",16,7)
        for j in (0,1):
            y=1.081+j*.015
            line("Bumble stripe",[(-.015,y,z+.014),(0,y,z+.019),(.015,y,z+.014)],.0039,"hatgold")
    if k==4:
        for s in (-1,1):
            cloth_patch("Backstay",[(y,s*x-.018,s*x+.018) for y,x in
                [(1.161,.12),(1.205,.133),(1.258,.127),(1.284,.093)]],front,.023,"coffee")
        bib=[(.713,-.112,.112),(.741,-.184,.184),(.849,-.198,.198),(.976,-.187,.187),
             (1.091,-.154,.154),(1.190,-.145,.145)]
        cloth_patch("Smith's apron",bib,front,.025,"forge")
        for s in (-1,1):
            line("Bent copper seam",[(s*x,t,front(s*x,t)+.028) for t,_,x in bib],.0042,"copperwire")
            for y in (.831,.892,.953,1.15):
                x=s*(.166 if y<1.014 else .115)
                dot("Hammered head",x,y,front(x,y)+.029,.009,"gilding")
        for j in range(3):
            y=.829+j*.052
            cloth_patch("Rolled apron fold",[(y,-.139,.139),(y+.029,-.141,.141)],front,.032,"coffee")
        for j in (-1,0,1):
            x=.04*j
            line("Sparks",[(x,1.077,front(x,1.077)+.031),(x*1.52,1.136-.01*abs(j),front(x*1.52,1.136)+.031)],.0042,"gilding")
        seal(0,1.058,front(0,1.058)+.03,.044,"coffee")
    if k==5:
        # Shearling collar flares over a winged pin.
        for j in range(22):
            a=tau*j/22
            oval("Collar fleece",(.14*sin(a),actor.chin-.062-.019*cos(a),.128*cos(a)),
                 (.036,.028+.004*sin(3*j),.036),"ivory",12,7)
        y=1.083
        for s in (-1,1):
            for j in range(3):
                x=(.104-j*.017)*s;t=y+.024-j*.017
                line("Flight pin",[(.018*s,t-.010,front(.018*s,t-.010)+.021),
                       (x*.74,t,front(x*.74,t)+.021),(x,t+.011,front(x,t+.011)+.021)],.0052,"gilding")
        seal(0,y,front(0,y)+.027,.031,"berry")
        star(.087,.852,front(.087,.852)+.027,.021,"gilding",5)
    if k==6:
        x=-.117;y=1.117;z=front(x,y)+.028
        tube("Compass case",(x,y,z-.029),(x,y,z),.045,"fir",n=24,bevel=.004)
        ring("Compass lip",x,y,z,.043,.043,.004,"gilding")
        star(x,y,z+.004,.038,"ivory",8)
        line("North",[(x,y,z+.007),(x+.014,y+.026,z+.007)],.0037,"berry")
        dot("Pivot",x,y,z+.008,.005,"rivets")
        for j in range(2):
            x=.094+.047*j
            z=front(x,.983)+.006
            tube("Map roll",(x,.973,z),(x+.004,1.051+j*.034,z),.017,"ivory",n=14,bevel=.001)
            tube("Tie",(x+.001,.992,z),(x+.002,1.003,z),.018,"leaf",n=14)
        for j in range(8):
            x=.01+.018*j;y=1.008+.026*j
            line("Graduation",[(x-.025,y,front(x-.025,y)+.017),
                 (x-(.007 if j%2 else .014),y-.009,front(x-.008,y-.01)+.018)],.0018,"piping",1)
    if k==7:
        for i in range(15):
            x=.103*sin(i*7.31)
            y=1.045+.076*cos(i*4.63)
            r=.004+.011*(.5+.5*sin(i*2.35))
            mat=("lake","shellpink","grape","saffron")[i%4]
            dot("Enamel drop",x,y,front(x,y)+.015,r,mat,.34)
        for j in range(3):
            x=-.045+j*.027;y=.981+.031*cos(j*2.5)
            z=front(x,.966)+.018
            tube("Brush handle",(x,.923,z),(x,y,z),.007,"piping",n=10)
            tube("Ferrule",(x,y-.006,z),(x,y+.011,z),.008,"rivets",n=10)
            tube("Dipped bristles",(x,y+.011,z),(x+.004,y+.034,z),.008,("grape","lake","shellpink")[j],.002,n=10)
        star(.025,1.084,front(.025,1.084)+.023,.040,"moon",5)
