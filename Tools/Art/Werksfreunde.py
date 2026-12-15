"""Kerzental's two workshop guides, with an articulated lower face and trade insignia."""
import math
from pathlib import Path
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parent))
import WorkerModels as art
from FoundryCrew import Crew, oval, DYES, block, tube, hose, body_shell, TAU

art.FINISH.update({
    "linen":("FFE6A5",.035,.3),"seal":("D94430",.11,.48),"jade":("137776",.34,.4),
    "bluelabel":("315267",.22,.33),"umber":("864328",.02,.37),"pilot":("C47B36",.33,.53),
    "stubble":("48464D",.05,.34),"waxblue":("59C4C1",.18,.57),"honeybronze":("DA7B29",.72,.54)
})
DYES["stubble"]=(.53,.54,.56,.6)

def letter(x,y,z,scale):
    def at(a,b,c=0): return (x+a*scale,y+b*scale,z+c*scale)
    block("Folded dispatch",at(0,0),(.116*scale,.079*scale,.007*scale),"linen",.002)
    hose("Waxed envelope fold",[at(-.055,.035,.005),at(0,-.004,.005),at(.055,.035,.005)],.0018*scale,"pilot",1)
    for s in (-1,1):
        hose("Franking edge",[at(s*.017,.007,.004),at(s*.054,-.034,.004)],.0013*scale,"pilot",1)
    oval("Vermilion seal",at(0,-.006,.005),(.010*scale,.011*scale,.003*scale),"seal",12,5)
    oval("Seal relief",at(0,-.004,.008),(.004*scale,.005*scale,.002*scale),"hatlight",9,4)

class Local(Crew):
    def __init__(self,female):
        super().__init__(female)
        self.name="OperatorLeni" if female else "OperatorBruno"
        h=self.chin
        self.bone("Jaw","Head",(0,h+.135,.005),(0,h+.044,.112))

    def face(self):
        super().face()
        h=self.chin
        if self.female:
            # Fine pilot's spectacles follow the curve of the cheeks.
            for s in (-1,1):
                def lens(a):
                    v=.064+.056*math.cos(a)
                    return (s*v,h+.173+.049*math.sin(a),.171-(v-.064)*.28)
                hose("Round-post rims",[lens(TAU*i/34) for i in range(35)],.0045,"honeybronze",2)
                hose("Polished rim",[lens(TAU*(i+4)/34) for i in range(10)],.0052,"gilt",2)
                hose("Temples",[(s*.119,h+.175,.155),(s*.159,h+.185,.108),
                     (s*.19,h+.182,.044),(s*.185,h+.161,-.011)],.0043,"pilot",2)
                block("Hinge",(s*.122,h+.175,.157),(.016,.01,.009),"gilt",.003)
                oval("Amber earring",(s*.195,h+.095,.034),(.013,.016,.009),"gilt",12,6)
            hose("Nose bridge",[(-.012,h+.182,.186),(0,h+.188,.19),(.012,h+.182,.186)],.004,"gilt",2)
        else:
            # Two rolled tips leave the smile and the jaw free to move.
            for s in (-1,1):
                path=[(.003,.115,.155,.011),(.021,.116,.156,.016),(.041,.114,.154,.016),
                      (.060,.112,.148,.014),(.079,.111,.139,.010),(.095,.115,.131,.008),
                      (.101,.122,.127,.006),(.097,.128,.13,.004),(.091,.126,.133,.001)]
                for (x,y,z,r),(x2,y2,z2,r2) in zip(path,path[1:]):
                    tube("Rolled moustache",(s*x,h+y,z),(s*x2,h+y2,z2),r,"mane",r2,12,0)
                for k in range(3):
                    hose("Silver hair",[(s*x,h+y+r*(.26+.26*k),z+r*.87) for x,y,z,r in path[:-2]],.0012,"hairlight",1)
                for i in range(4):
                    x=s*(.084+i*.016)
                    oval("Sideburn",(x,h+.080+i*.010,.116-i*.009),(.012,.017,.007),"stubble",10,6)
            def beard():
                for j in range(-4,5):
                    a=j/5
                    oval("Fluted chin beard",(.049*a,h+.016+.010*a*a,.100-.013*a*a),
                        (.013,.033-.012*a*a,.022),"mane" if j%2==0 else "stubble",12,6)
            self.tag("Jaw",beard)

    def jacket(self):
        super().jacket()
        if self.female:
            block("Leather letter bag",(.162,.838,.152),(.168,.160,.093),"umber",.024)
            block("Inside lining",(.162,.897,.163),(.148,.059,.069),"bluelabel",.018)
            letter(.154,.933,.193,.95)
            block("Bag flap",(.162,.865,.205),(.166,.072,.020),"jade",.012)
            block("Square clasp",(.162,.841,.217),(.034,.031,.011),"gilt",.004)
            block("Clasp cutout",(.162,.842,.223),(.018,.012,.003),"webbing",.001)
            for s in (-1,1):
                x=.162+s*.064
                oval("Copper stud",(x,.872,.217),(.006,.006,.003),"rivets",8,5)
            hose("Courier strap",[(.205,.898,.16),(.179,1.060,.127),(.160,1.179,.122),
                 (.128,1.247,.085),(.124,1.26,.035)],.012,"umber",2)
            letter(-.072,1.069,.186,.74)
            for j in range(3):
                x=-.120+j*.022
                oval("Post pin",(x,1.142,.177),(.009,.009,.005),"gilt" if j!=1 else "seal",12,6)
        else:
            x,y,z=.142,1.09,.176
            for radius,depth,mat in [(.053,.010,"webbing"),(.047,.016,"gilt"),(.041,.020,"bluelabel")]:
                tube("Round pressure clock",(x,y,z),(x,y,z+depth),radius,mat,None,30,.0014)
            for j in range(9):
                a=(j-4)*.52
                tube("Pressure marks",(x+.031*math.sin(a),y+.031*math.cos(a),z+.021),
                    (x+.037*math.sin(a),y+.037*math.cos(a),z+.021),.0014,"linen",None,6,0)
            tube("Copper pointer",(x,y,z+.023),(x+.018,y+.023,z+.023),.002,"seal",None,8,0)
            oval("Pivot",(x,y,z+.024),(.005,.005,.003),"gilt",10,5)
            hose("Braided pressure line",[(x,y-.05,z),(.140,.985,.174),(.193,.945,.15),
                  (.247,.953,.105),(.261,1.008,.064),(.251,1.056,.035)],.006,"webbing",1)
            for j in range(6):
                a=j*TAU/6
                block("Polished rivet",(-.130+j*.021,.932,.209),(.014,.014,.006),
                    "waxblue" if j%2 else "hatgold",.004)
            self.tag("UpperArmLeft",lambda:block("Foreman tab",(-.288,1.166,.021),(.045,.047,.107),"hatgold",.008))

    def prepare_weights(self,parts):
        # The lower lip follows the jaw. The curved line of teeth stays attached
        # to the skull, and the cheek blends the two influences towards the ears.
        flexible=("Hand-poured wax face","Fired sugar smile","Smile dimple")
        fixed=[]
        for obj in parts:
            if not obj.name.startswith(flexible):
                fixed.append(obj)
                continue
            head=obj.vertex_groups.new(name="Head")
            jaw=obj.vertex_groups.new(name="Jaw")
            for v in obj.data.vertices:
                x,depth,z=obj.matrix_world@v.co
                y=z-self.chin
                if obj.name.startswith("Fired sugar smile"):
                    w=.95 if v.index%2==0 else 0
                    w*=max(0,1-(abs(x)/.048)**2)
                else:
                    w=min(1,max(0,(.119-y)/.077))*min(1,max(0,(.135-abs(x))/.06))
                if w>0:jaw.add([v.index],w,"REPLACE")
                if w<1:head.add([v.index],1-w,"REPLACE")
        super().prepare_weights(fixed)

if __name__=="__main__":
    for f in (True,False):
        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.object.delete(use_global=False)
        person=Local(f)
        person.draw()
        art.finish(person.name,person,DYES)
