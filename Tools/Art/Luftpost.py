"""Photo gondola on a brass-riveted mailship. Blender 4.3, axes in game space."""
from pathlib import Path
import math, sys, bpy
from math import cos,sin,pi,tau
sys.path.insert(0,str(Path(__file__).resolve().parent))
import Kerzental
import WorkerModels as art
from WorkerModels import block, shell, mesh, rounded, hose, tube, oval
from FoundryModels import lathe, disk
from Presswerk import row,seal,spindle

art.FINISH.update({
    "oak":("A55B35",.02,.37),"grain":("CC8750",.02,.31),"ropeLight":("EFBC78",.01,.22),
    "padding":("A63826",.04,.28),"maize":("FFC54A",.11,.38),"inkBlue":("163043",.33,.58)
})

def cab():
    block("Gondel",(0,-.214,0),(6,.337,2.38),"shellblue",.112)
    for i in range(-5,6):
        z=i*.208
        block("Schiffsplanke",(0,-.029,z),(5.946,.058,.203),"oak" if i%2 else "cedar",.009)
        for side in (-1,1):
            x=side*2.813
            spindle("Plankennagel",x,z,-.006,.007,.024,"brass",8)
            for k in range(2):
                block("Maserung",(side*(.83+((i*3+k*2)%7)*.208),-.001,z+(k-.5)*.084),
                      (.86+.77*sin(1.7*i+k),.0025,.004),"grain",0)
    for x in (-2.851,-2.059,-1.074,0,1.074,2.059,2.851):
        lathe("Relingstütze",x,-1.067,[(.008,.07),(.071,.077),(.103,.061),(.13,.035),
              (.63,.029),(.669,.051),(.712,.051)],"brass",10)
        spindle("Bronze",x,-1.067,.12,.12,.044,"deepblue",10)
        spindle("Band",x,-1.067,.25,.016,.045,"gilt",10)
    for y,r,m in ((.215,.034,"brass"),(.404,.031,"castgold"),(.688,.052,"brass"),(.741,.079,"shellblue")):
        tube("Reling",(-3.04,y,-1.067),(3.04,y,-1.067),r,m,n=12)
    for old,new in zip((-2.851,-2.059,-1.074,0,1.074,2.059),(-2.059,-1.074,0,1.074,2.059,2.851)):
        for i in range(8):
            f=i/8
            def point(u):
                return (old+(new-old)*u,.68-.157*sin(u*pi),-.993)
            tube("Girlande",point(f),point(f+.125),.012,"saddle",n=6)
        for j in range(1,4):
            u,v,w=point(j/4)
            oval("Lämpchen",(u,v-.055,w),(.032,.057,.032),"hotcore")
            spindle("Fassung",u,w,v-.028,.036,.027,"brass",8)
    for side in (-1,1):
        x=side*2.69
        for z in (-.81,.96):
            for y,h,r,c in ((0,.17,.106,"brass"),(.16,.88,.081,"marine"),(.286,.034,.09,"gilt"),(.872,.067,.088,"brass")):
                spindle("Poller",x,z,y,h,r,c,12)
        for y in (.22,.399,.742):
            tube("Reling",(x,y,-1.09),(x,y,1.19),.051,"brass",n=10)
        tube("Takelung",(x,.8,-.81),(x*.917,3.98,-.842),.031,"cord",n=9)
        tube("Kabel",(x+.055,.8,-.81),(x*.917+.055,3.98,-.842),.018,"ropeLight",n=8)
        for y in (.95,1.035,1.11,2.16,2.24,2.32):
            spindle("Schlag",x*(1-(y-.8)*.026)+.023,-.81-(y-.8)*.01,y,.069,.07,"brass",10,.004)
        # Winged insignia and a pair of fluted green-and-brass gas lamps.
        x=side*2.37
        spindle("Sockel",x,-.857,0,.853,.067,"castgold",12)
        for y,h,r,c in ((0,.12,.138,"deepblue"),(.455,.092,.084,"brass"),(.679,.086,.102,"gilt"),
                        (.868,.139,.166,"lagoon"),(1.0,.049,.203,"brass"),(1.047,.344,.16,"hotcore"),(1.38,.05,.201,"brass")):
            spindle("Lampenfuß",x,-.857,y,h,r,c,12,.006)
        for u,w,a in row(.163,6):
            spindle("Gittersteg",x+u,w-.857,1.039,.351,.012,"inkBlue",6)
        lathe("Haube",x,-.857,[(1.419,.202),(1.485,.163),(1.598,.065),(1.619,.011)],"shellblue",12)
        oval("Spitze",(x,1.62,-.857),(.047,.062,.047),"brass")
        disk("Wappen",(x,.554,-.764),.161,.041,"shellblue",10)
        disk("Wabe",(x,.554,-.736),.108,.029,"gilt",6)
        for j in range(3):
            tube("Schwinge",(x+side*.092,.611-j*.046,-.741),(x+side*(.307-j*.055),.68-j*.051,-.741),.02,"gilt",.01,8)

def pennant():
    for k in range(22):
        def sky(f):
            return ((f-.5)*5.31,3.22-.38*math.sin(pi*f),-.88)
        tube("Tau",sky(k/22),sky((k+1)/22),.017,"cord",n=8)
        x,y,z=sky((k+.5)/22)
        p=[(x-.101,y,z),(x+.101,y,z),(x,y-.191,.07+z)]
        mesh("Wimpel",p,[(0,1,2),(2,1,0)],("maize","padding","sail","lagoon")[k%4])
        disk("Knopf",(x,y,z+.016),.021,.014,"brass",8)
        if k%4==0:
            disk("Wabe",(x,y-.049,z+.031),.031,.006,"padding",6)

if __name__=="__main__":
    for key,make in (("MailDeck",cab),("MailBunting",pennant)):
        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.object.delete(use_global=False)
        make()
        art.finish(key)
