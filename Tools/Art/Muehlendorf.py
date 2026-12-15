"""Distant silhouettes for the settlement over the Gießhof.

Meshes are assembled once in Blender. All colours are shared through the workshop vertex shader.
The windmill sail plane is perpendicular to +Z. One unit equals one metre.
"""
import bpy
import sys
import math
import random
from math import tau,pi,sin,cos
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
import Kerzental
import WorkerModels as art
from WorkerModels import shell,mesh,tube
from FoundryModels import lathe

art.FINISH.update({
    "tinder":("613830",.03,.22),"gesso":("F6D6A1",.03,.21),
    "rosette":("C25232",.16,.33),"oxblood":("8B3729",.06,.22),
    "alabaster":("F6CA7D",.03,.28),"skyblue":("335663",.18,.34),
    "cloudsage":("8FAB70",.01,.22),"cypress":("376960",.01,.19),
    "cloudgold":("E9AD38",.03,.30),"cloudolive":("647C54",.01,.19),
    "oat":("E6BE80",.03,.24),"mineral":("428392",.025,.27)
})
def board(c,s,mat,a=0):
    part=art.block("Board",c,s,mat,0)
    part.rotation_euler[1]=-a
    return part

def bar(a,b,r,mat):
    return tube("Rod",a,b,r,mat,n=6,bevel=0)

def pane(x,y,z,wide=1,hot=False):
    for depth,w,h,s in [(0,1.31,1.66,"tinder"),(.045,1.125,1.434,"hotcore" if hot else "window")]:
        board((x,y,z+depth),(.58*w*wide,h*.712,.080),s)
    board((x,y,z+.092),(.046,1.093,.035),"tinder")
    board((x,y+.077,z+.092),(.723*wide,.07,.055),"tinder")
    board((x,y-.635,z+.056),(.91*wide,.11,.203),"gesso")

def cottage(high=False):
    h=4.954 if high else 3.654
    wall="alabaster" if high else "gesso"
    roof="skyblue" if high else "rosette"
    board((0,h/2-.62,0),(5.424,h+1.24,4.24),wall)
    board((0,-.35,0),(5.612,1.781,4.396),"brick3")
    mesh("Gable",[(-2.708,h,z) for z in (-2.12,2.12)]+[(0,h+2.436,z) for z in (-2.12,2.12)]+
        [(2.708,h,z) for z in (-2.12,2.12)],[(0,2,4),(1,3,5),(0,1,3,2),(2,3,5,4),(0,1,5,4)],wall)
    for s in (-1,1):
        a=-s*.739
        board((s*1.51,h+1.137,0),(4.34,.234,5.013),roof,a)
        board((s*1.53,h+1.079,2.51),(4.39,.205,.157),"tinder",a)
        board((s*1.512,h+1.164,2.605),(4.36,.096,.073),"oat",a)
        for k in range(5):
            x=.32+k*.615
            board((s*x,h+2.674-.91*x,0),(.143,.086,5.073),"mineral" if high else "oxblood",a)
        for z in (-2.113,.3,2.113):
            board((s*2.7,h/2,z),(.187,h+.418,.14),"tinder")
        for y in (.78,2.676,h-.046):
            board((s*2.7,y,0),(.127,.157,4.326),"tinder")
        pane(s*1.582,1.687,2.167,1.29,high and s==1)
        if high:pane(s*1.582,3.719,2.167,1.24)
        for y in (.83,1.134,1.436):
            board((s*2.72,y,1.306),(.105,.191,1.227),"skyblue")
    for x in (-2.49,-.846,.846,2.49):
        board((x,h*.5,2.154),(.116,h+.083,.135),"tinder")
    for y in (.724,2.661,h-.092):
        board((0,y,2.175),(5.57,.133,.16),"tinder")
    board((0,1.283,2.214),(1.226,2.568,.209),"skyblue" if not high else "rosette")
    board((0,2.375,2.39),(1.662,.123,.762),roof)
    pane(0,h+.686,2.152,1,True)
    board((-1.164,h+1.591,-.519),(.719,2.961,.803),"brick3")
    for y,mat in [(3.049,"gesso"),(3.267,"tinder")]:
        board((-1.164,h+y,-.519),(.841,.187,.901),mat)
    for x in (-2.31,2.31):
        for z in (2.31,3.531):board((x,.556,z),(.145,1.325,.145),"tinder")
        for y in (.461,.938):board((x,y,2.921),(.124,.127,1.39),"oat")
    board((0,.121,2.921),(4.87,.229,1.596),"timber")

def mill():
    lathe("Tower",0,0,[(3.23,-1.62),(3.23,.521),(2.99,1.07),(2.245,8.122),(2.074,9.061)],"gesso",16)
    for y,r,t,material in [(.5,3.271,.759,"brick3"),(1.34,3.023,.222,"tinder"),
                         (4.356,2.871,.246,"rosette"),(4.829,3.56,.258,"tinder"),
                         (8.71,2.342,.351,"tinder")]:
        tube("Ring",(0,y-t,0),(0,y,0),r,material,n=24,bevel=0)
    lathe("Cap",0,0,[(2.589,8.719),(2.68,8.98),(2.21,9.842),(1.027,10.891),(.16,11.629)],"rosette",16)
    for y,r in [(8.96,2.717),(9.83,2.259),(10.86,1.10)]:
        tube("Bronze",(0,y-.089,0),(0,y+.031,0),r,"gilt",n=18,bevel=0)
    bar((0,11.2,0),(0,12.58,0),.095,"tinder")
    mesh("Banner",[(0,11.76,-.07),(0,12.52,-.07),(-2.09,12.42,-.07),(-1.541,12.06,-.07),(-2.11,11.653,-.07),
        (0,11.76,.07),(0,12.52,.07),(-2.09,12.42,.07),(-1.541,12.06,.07),(-2.11,11.653,.07)],
        [(0,1,2,3,4),(9,8,7,6,5),(0,5,6,1),(1,6,7,2),(2,7,8,3),(3,8,9,4),(4,9,5,0)],"mineral")
    for k in range(20):
        x,z=sin(k*tau/20),cos(k*tau/20)
        bar((3.45*x,4.59,3.45*z),(3.45*x,5.867,3.45*z),.062,"tinder")
        bar((2.72*x,3.556,2.72*z),(3.44*x,4.625,3.44*z),.096,"tinder")
        if k%4==0:
            bar((2.73*x,4.007,2.73*z),(2.217*x,8.749,2.217*z),.113,"timber")
    # Open rail instead of a solid cylinder around the viewing platform.
    for k in range(20):
        a=k*tau/20;b=(k+1)*tau/20
        bar((3.463*sin(a),5.805,3.463*cos(a)),(3.463*sin(b),5.805,3.463*cos(b)),.052,"brass")
    board((0,1.72,3.011),(1.48,3.44,.197),"tinder")
    for x in (-1.24,1.24):pane(x,6.27,2.214,1.13)
    for x in (-1.65,1.65):pane(x,2.87,2.453,1.17,True)
    tube("Axle",(0,8.517,2.11),(0,8.517,4.219),.349,"brass",n=14)

def sails():
    for k in range(4):
        a=k*pi*.5
        def p(x,y,z):return (x*cos(a)-y*sin(a),y*cos(a)+x*sin(a),z)
        bar(p(0,0,0),p(0,6.856,0),.128,"tinder")
        bar(p(.995,1.8,0),p(1.501,6.623,0),.058,"timber")
        for j in range(8):
            y=1.866+.68*j;w=.993+.07*j
            bar(p(-.14,y,0),p(w+.147,y,0),.053,"timber")
            if j<7:
                board(p(.501*w,y+.326,.013),(w,.62,.045),"sail" if j not in (0,5) else "tangerine",a)
        bar(p(0,.15,-.009),p(.977,1.816,.033),.063,"timber")
    for r,z,mat in [(.69,.17,"deepblue"),(.502,.254,"brass"),(.324,.38,"rosette"),(.19,.46,"hotcore")]:
        tube("Hub",(0,0,-.167),(0,0,z),r,mat,n=20)

def grove():
    rng=random.Random(3015)
    for k in range(13):
        x,z=rng.uniform(-4.89,4.89),rng.uniform(-1.75,1.75)
        h=rng.uniform(3.2,7.3)
        bar((x,-1.9,z),(x,h*.78,z),.147,"tinder")
        m=rng.choice(["cypress","cloudolive","cypress","skyblue"])
        layers=[(.23,.266),(.39,.228),(.576,.173),(.737,.122)]
        for y,r in layers:
            tube("Frond",(x,y*h,z),(x,(y+.334)*h,z),h*r,m,.014,n=6,bevel=0)

if __name__=="__main__":
    for name,builder in [("Milkman",cottage),("GableHouse",lambda:cottage(True)),("Windmill",mill),("Sails",sails),("SpruceGrove",grove)]:
        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.object.delete(use_global=False)
        builder()
        art.finish(name)
