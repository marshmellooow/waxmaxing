"""A walnut radio and its brake-caster service trolley for the WaxMaxing foundry."""
import sys
from pathlib import Path

import bpy

sys.path.insert(0,str(Path(__file__).resolve().parent))
from FoundryModels import art,block,tube,disk,hose

art.FINISH.update({"walnut":("724632",.02,.42),"veneer":("9E6945",.03,.48),
                   "felt":("36403B",.01,.22),"aerial":("BBB4A1",.52,.51)})
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)

# Narrow steel trolley: raised timber top, a lower brace and four independent casters.
for x in (-.57,.57):
    for z in (-.22,.22):
        tube("Steel wheel",(x-.036,.075,z),(x+.036,.075,z),.068,"felt",n=14)
        block("Caster fork",(x,.146,z),(.105,.070,.074),"gunmetal",.012)
        block("Pressed trolley leg",(x,.494,z),(.058,.670,.058),"lagoon",.012)
    block("Frame cross brace",(x,.286,0),(.040,.048,.458),"turquoise")
block("Rear stretcher",(0,.294,-.22),(1.16,.052,.048),"lagoon")
block("Apron",(0,.803,0),(1.25,.102,.59),"lagoon",.035)
block("Oiled beech worktop",(0,.87,0),(1.36,.073,.65),"veneer",.024)
for x in (-.448,.448):
    block("Radio rubber foot",(x,.937,0),(.12,.068,.292),"felt",.014)
block("Curved walnut cabinet",(0,1.225,-.016),(1.23,.548,.442),"walnut",.055)
block("Brass face reveal",(0,1.225,.181),(1.195,.52,.063),"brass",.029)
block("Rounded enamel fascia",(0,1.225,.204),(1.172,.501,.036),"lagoon",.021)
for x in (-.44,.44):
    block("Handle socket",(x,1.511,-.023),(.082,.036,.102),"brass",.012)
hose("Stitched carrying handle",[(-.44,1.509,-.023),(-.424,1.574,-.023),(-.362,1.603,-.023),
                                 (.362,1.603,-.023),(.424,1.574,-.023),(.44,1.509,-.023)],.028,"lining")
tube("Telescopic aerial socket",(.48,1.479,-.153),(.488,1.556,-.166),.029,"brass",n=12)
tube("Lower aerial",(.488,1.556,-.166),(.544,1.814,-.223),.012,"aerial",r2=.009,n=10)
tube("Upper aerial",(.544,1.814,-.223),(.592,2.04,-.27),.007,"aerial",r2=.005,n=10)
for x in (-.50,.50):
    disk("Knurled mechanical knob",(x,1.075,.235),.045,.046,"brass",24)
    disk("Bakelite knob face",(x,1.075,.257),.034,.009,"lining",20)
    block("Index mark",(x,1.092,.264),(.005,.021,.004),"paper",.001)
for x in (.32,.19,.06,-.07):
    block("Rear heat vent",(x,1.29,-.239),(.036,.224,.006),"felt",.003)
art.finish("Werksradio")
