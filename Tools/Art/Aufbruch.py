"""An old observation platform and retracting hangar for the last shift."""
from pathlib import Path
import math,sys,bpy
from math import sin,cos,tau
sys.path.insert(0,str(Path(__file__).resolve().parent))
import Kerzental
import WorkerModels as art
from WorkerModels import block, shell, mesh, rounded, hose, tube
from FoundryModels import disk

def observation():
    # The front of the gallery points towards -Z.
    block("Gangway",(0,-.126,-.67),(2.866,.229,3.892),"deepblue",.045)
    block("Tread plate",(0,.071,1.08),(2.7,.161,1.16),"shellblue",.035)
    for x in (-1.354,1.354):
        block("Rail",(x,-.01,-.39),(.072,.083,3.26),"gilt",.01)
        for z in (.52,1.65):
            tube("Bent post",(x,.05,z),(x,.769,z),.049,"bottlecoat",n=12)
            tube("Collar",(x,.123,z),(x,.23,z),.069,"brass",n=12)
            tube("Glass",(x,.765,z),(x,.908,z),.061,"hotcore",n=12)
            tube("Cap",(x,.908,z),(x,.951,z),.072,"brass",n=12)
        for h in (.38,.72):
            tube("Handrail",(x,h,.49),(x,h,1.67),.038,"copper",n=12)
    z=1.926
    block("Gantry",(0,1.43,z),(2.821,3.18,.19),"shellblue",.048)
    block("Key plate",(0,1.472,z-.093),(2.51,2.658,.065),"deepblue",.066)
    for s in (-1,1):
        block("Beam",(s*1.263,1.52,z-.117),(.127,3.022,.155),"seaglass",.031)
        block("Lamp",(s*1.265,1.62,z-.219),(.042,2.24,.058),"hotcore",.016)
        for y in (.402,2.122,2.56,2.882):
            block("Crown",(s*1.263,y,z-.157),(.158,.054,.21),"brass",.008)
        for k in range(7):
            block("Rib",(s*.657,.317+.24*k,z-.176),(1.046,.034,.048),"shellblue",.007)
    for k in range(20):
        x=(k-9.5)*.11
        block("Screen",(x,2.21,1.731),(.066,1.19,.078),"bottlecoat",.012)
    for y in (1.715,2.787):
        block("Transom",(0,y,1.695),(2.806,.058,.115),"brass",.01)
    # A hand-laid sunburst medallion. The bright centre sits above the tallest wick.
    for i in range(21):
        a=i*tau/21
        tube("Ray",(.27*sin(a),2.37+.27*cos(a),1.635),
            ((.485 if i%2 else .408)*sin(a),2.37+(.485 if i%2 else .408)*cos(a),1.635),.016,"gilt",.007,n=8)
    for r,depth,mat in [(.352,1.666,"brass"),(.324,1.633,"shellblue"),(.26,1.594,"gilt"),(.22,1.568,"hotcore")]:
        tube("Emblem",(0,2.37,depth),(0,2.37,depth-.037),r,mat,n=40,bevel=.004)
    for x in (-1.42,1.42):
        hose("Pipe",[(x,-.08,-1.45),(x,.6,-1.45),(x,.72,-1.29),(x,.72,.56)],.045,"brass")
        for z in (-1.3,-.67,-.04,.59):
            tube("Pin",(x,-.052,z),(x,.74,z),.028,"shellblue",n=10)
    for i in range(6):
        block("Trim",(0,-.002,-.5-.311*i),(2.69,.019,.027),"tempered",.004)

def gantry():
    # An open-topped shaft. Four aluminium rails and the warm vertical marker strips slide
    # up during ignition. One mesh for all fixed launch machinery.
    block("Plinth",(0,-.084,0),(8.44,.15,6.54),"deepblue",.055)
    for radius,mat,y in [(2.941,"brass",-.011),(2.872,"shellblue",-.008),(2.322,"seaglass",-.005),
                         (2.254,"deepblue",-.002),(1.543,"gunmetal",.002),(1.465,"shellblue",.005)]:
        tube("Disc",(0,y,0),(0,y+.024,0),radius,mat,n=64,bevel=.005)
    for i in range(48):
        a=i*tau/48
        p=(cos(a)*2.59,.027,sin(a)*2.59)
        s=block("Pad",(p[0],p[1],p[2]),(.322,.029,.134),"gilt" if i%3==0 else "tempered",.006)
        s.rotation_euler[2]=-a
    for i in (-1,1):
        for j in (-1,1):
            x=i*3.94;z=j*3.032
            block("Pylon",(x,6.329,z),(.315,13.43,.351),"shellblue",.038)
            for k in range(7):
                y=.404+1.828*k
                block("Contact",(x,y,z),(.389,.184,.441),"brass",.035)
                tube("Clearance",(x*.957,y+.212,z*.94),(x*.957,y+1.528,z*.94),.045,
                    "hotcore" if k%2==0 else "glass",n=8)
                xx=x-i*(.44+k%2*.157)
                tube("V brace",(x,y+.17,z),(xx,y+.92,z),.05,"gunmetal",n=8)
                tube("V brace",(xx,y+.92,z),(x,y+1.6,z),.05,"gunmetal",n=8)
            block("Crown",(x,13.115,z),(.432,.278,.462),"gilt",.032)
            tube("Bulb",(x,13.19,z),(x,13.464,z),.133,"hotcore",.068,n=14)
    # Thin slotted metal lines the lower bay, with repeated support ledges higher up.
    for side in (-1,1):
        for widthwise in (True,False):
            def wall(label,d,y,offset,w,h,t,mat,r=.016):
                position=(offset,y,(3.194+d)*side) if widthwise else ((4.132+d)*side,y,offset)
                shape=(w,h,t) if widthwise else (t,h,w)
                return rounded(block(label,position,shape,mat,0),r,1)
            span=8.38 if widthwise else 6.504
            wall("Foundation",.009,1.31,0,span,2.72,.123,"night")
            wall("Inner wall",.029,7.633,0,span,10.392,.119,"deepblue",0)
            for level in range(3):
                y=4.106+level*3.415
                for k in range(6):
                    x=(k-2.5)*span/6
                    wall("Column",-.031,y,x,span/6-.064,3.257,.092,"kilnBlue" if k%2 else "shellblue",.023)
                    wall("Recess",-.095,y,x,span/6-.284,2.914,.051,"night",.018)
                    wall("Light",-.118,y,x,.073,1.972,.043,"glass" if k%3 else "hotcore",.011)
                    for j in (-1,1):
                        wall("Flank",-.129,y+1.174*j,x,.521,.098,.062,"brass",.009)
            for a in (-1,1):
                wall("Lift rail",-.103,7.578,span*.331*a,.14,10.142,.166,"tempered")
                wall("Lift line",-.192,7.578,span*.331*a,.072,10.142,.037,"gilt")
            for k in range(14):
                x=(k-6.5)*span/14.
                wall("Plate",-.065,1.293,x,span/14-.019,2.536,.092,"shellblue" if k%2 else "bottlecoat")
                wall("Lane",-.114,1.96,x,.188,.095,.044,"hotcore" if k%3==1 else "brass")
                for l in range(3):
                    wall("Vent",-.116,.61+l*.122,x,.271,.068,.035,"deepblue",0)
            for y in (.21,1.664,2.55,5.67,9.19,12.58):
                wall("Band",-.097,y,0,span,.132,.122,"copper")
                wall("Lip",-.164,y,0,span,.047,.048,"gilt",.008)

if __name__=="__main__":
    for name,builder in [("Observation",observation),("Departure",gantry)]:
        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.object.delete(use_global=False)
        builder()
        art.finish(name)
