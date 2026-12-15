"""Rollwerk for the travelling thermal collectors. Y up, forward Z, axles along X."""
from pathlib import Path
from math import sin,cos,tau,pi
import sys
import bpy
sys.path.insert(0,str(Path(__file__).resolve().parent))
import Kerzental
import WorkerModels as art
from WorkerModels import block, tube, mesh, hose
from FoundryModels import disk

def axle(x1,x2,r,c,y=0,z=0,n=20):
    tube("Achse",(x1,y,z),(x2,y,z),r,c,n=n,bevel=.002)

def cradle():
    block("Kiel",(0,.11,-.04),(.58,.107,.52),"gunmetal",.024)
    block("Lack",(0,.15,-.04),(.605,.071,.51),"marine",.015)
    axle(-.395,.395,.039,"brass",.135,-.238)
    axle(-.395,.395,.032,"brass",.135,.119)
    block("Rahmen",(0,.195,-.04),(.65,.021,.53),"gilt",.01)
    block("Fördermaul",(0,.228,.275),(.594,.055,.176),"steel",.01)
    for s in (-1,1):
        block("Seitenteil",(s*.338,.153,.015),(.064,.12,.87),"shellblue",.023)
        block("Kotflügel",(s*.36,.269,-.06),(.173,.062,.676),"tangerine",.028)
        block("Zierband",(s*.361,.3,-.068),(.031,.004,.58),"honeycream",.002)
        for k in range(3):
            block("Lüfter",(s*.402,.306,-.285+.048*k),(.048,.011,.025),"marine",.004)
        tube("Lager",(s*.272,.118,.415),(s*.392,.118,.415),.062,"copper",n=18)
        tube("Feststellmutter",(s*.376,.118,.415),(s*.406,.118,.415),.036,"gilt",n=6)
        for z,col in ((.288,"hotcore"),(-.395,"poppy")):
            block("Fassung",(s*.355,.228,z),(.096,.071,.04),"brass",.013)
            block("Positionslicht",(s*.355,.23,z+.012*(1 if z>0 else -1)),(.072,.048,.045),col,.01)
        hose("Haltebügel",[(s*.20,.162,-.29),(s*.20,.235,-.401),(s*.25,.321,-.396),
                            (s*.291,.317,-.159)],.013,"brass",1)
    block("Schürze",(0,.092,-.356),(.626,.139,.058),"copper",.01)
    block("Emaille",(0,.095,-.387),(.569,.094,.012),"marine",.007)
    for i in range(-4,5):
        bar=block("Reflektor",(i*.06,.095,-.398),(.024,.075,.008),"honeycream" if i%2 else "tangerine",.003)
        bar.rotation_euler.y=pi*.14
    block("Walzschutz",(0,.265,.368),(.687,.057,.14),"tangerine",.022)
    block("Vorderkante",(0,.255,.438),(.682,.025,.02),"honeycream",.008)

def wheel():
    axle(-.065,.065,.114,"rubber")
    for k in range(12):
        a=k*tau/12
        o=block("Laufprofil",(0,.117*cos(a),.117*sin(a)),(.132,.028,.034),"gunmetal",.005)
        o.rotation_euler.x=a
    for s in (-1,1):
        axle(s*.06,s*.069,.095,"brass")
        axle(s*.067,s*.073,.08,"verdigris")
        axle(s*.072,s*.078,.045,"gilt",n=8)
        axle(s*.076,s*.082,.026,"steel",n=6)
        for k in range(6):
            a=k*tau/6
            axle(s*.071,s*.078,.008,"paper",.062*cos(a),.062*sin(a),6)

def drum():
    axle(-.305,.305,.077,"shellblue",n=24)
    for x in (-.292,-.125,0,.125,.292):
        axle(x-.011,x+.011,.095,"brass",n=24)
    # Continuous beveled double helix conveys the shavings to the centre.
    for s in (-1,1):
        for flank in (0,pi):
            vs=[]; fs=[]
            for j in range(29):
                t=j/28
                a=t*1.52*tau+flank
                x=s*(.014+.259*t)
                for dx,r in ((-.014,.069),(-.009,.12),(.01,.12),(.017,.069)):
                    vs.append((x+dx,r*cos(a),r*sin(a)))
                if not j:continue
                for l in range(4):
                    k=(j-1)*4
                    f=(k+l,k+(l+1)%4,k+4+(l+1)%4,k+4+l)
                    fs.append(f if s>0 else f[::-1])
            mesh("Förderwendel",vs,fs,"gilt" if flank==0 else "steel",True)

for key,make in (("RunnerBed",cradle),("RunnerWheel",wheel),("RunnerDrum",drum)):
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    make()
    art.finish(key)
