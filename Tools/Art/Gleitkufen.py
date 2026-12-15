"""Paired bronze runners for the gliding wax. Metres from the sole centre."""
import math
import sys
import bpy
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
import WorkerModels as art
from WorkerModels import block, shell, hose, tube
from FoundryCrew import oval

art.OUT=art.ROOT/"Assets"/"WaxMaxing"/"Resources"/"Foundry"
art.FINISH.update({
    "ice":("77F0D8",.12,.688),"carmine":("CA5232",.26,.45),"maple":("CD833D",.026,.31),
    "waxen":("FFEA94",.22,.47),"hull":("115F6D",.31,.53),"stripe":("FFC542",.52,.62)
})

def runner():
    # Bent laminate, dual steel edges, a shallow wax channel and upturned shovel tip.
    line=[(-.342,.017,.031),(-.325,.007,.055),(-.278,-.014,.078),(-.19,-.022,.088),
          (-.107,-.024,.09),(.084,-.024,.09),(.184,-.023,.095),(.258,-.015,.106),
          (.315,.006,.11),(.368,.047,.094),(.402,.086,.055),(.414,.102,.017)]
    def layer(name,y,width,d,mat):
        shell(name,[(z,0,h+y,w*width,d) for z,h,w in line],mat,sides=12,power=3.72)
    layer("Lower laminate",-.013,1,.009,"maple")
    layer("Gilt piping",-.004,1.016,.005,"stripe")
    layer("Enamel inlay",.003,.98,.006,"hull")
    for s in (-1,1):
        for k,r,mat in [(.848,.0055,"steel"),(.637,.0033,"ice")]:
            hose("Sharpened rail",[(s*w*k,h-.023,z) for z,h,w in line],r,mat,1)
        hose("Hand painted pinstripe",[(s*w*.813,h+.008,z) for z,h,w in line],.0024,"waxen",1)
        for z in (-.08,.109):
            block("Cork pad",(s*.072,-.002,z),(.054,.019,.069),"rubber",.006)
            block("Toe clamp",(s*.098,.029,z),(.022,.08,.063),"brass",.006)
            block("Twin guard",(s*.095,.068,z),(.034,.016,.06),"hull",.006)
            tube("Pin",(s*.111,.026,z),(s*.116,.026,z),.014,"gunmetal",n=8,bevel=.001)
            tube("Pin head",(s*.116,.026,z),(s*.119,.026,z),.009,"stripe",n=6,bevel=.001)
        hose("Leading chevron",[(s*.074,-.005,.228),(0,.014,.300)],.009,"carmine",2)
        hose("Track mark",[(s*.044,.021,.316),(0,.052,.361)],.006,"ice",1)
        hose("Trail mark",[(s*.042,.003,-.272),(0,-.004,-.212)],.007,"waxen",1)
    block("Suspension",(0,-.006,.039),(.175,.021,.213),"rubber",.01)
    block("Heel brace",(0,.021,-.11),(.124,.072,.022),"carmine",.009)
    block("Heel light",(0,.026,-.125),(.089,.035,.01),"ice",.003)
    for i in range(-2,3):
        block("Inlaid tile",(i*.015,.025,-.132),(.003,.031,.004),"brass",.001)
    for s in (-1,1):
        oval("Raised hood",(s*.046,.016,.169),(.046,.036,.027),"hull",12,5)
        oval("Polished accent",(s*.046,.02,.192),(.032,.024,.009),"stripe",12,5)

if __name__=="__main__":
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    runner()
    art.finish("Skate")
