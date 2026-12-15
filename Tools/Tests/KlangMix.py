"""Silent mix regression, plus an optional quiet WAV for listening outside the game.

This deliberately mixes the source assets in memory. It does not open audio hardware,
touch the Windows mixer, read a real profile or capture the user's music.
"""
import argparse
from functools import lru_cache
import wave
from pathlib import Path
import numpy as np
from KlangChecks import RES, samples, db

RATE=32000


@lru_cache(maxsize=96)
def read(name):
    if name.startswith('radio/'):
        f=RES/'Werksradio'/(name[6:]+'.ogg')
    elif name.startswith('Wachskontakt '):
        f=RES/'Abbau'/(name+'.wav')
    else:
        f=RES/'Werkklang'/(name+'.wav')
    rate,x=samples(f)
    if rate!=RATE:
        t=np.arange(round(RATE*len(x)/rate))*rate/RATE
        x=np.interp(t,np.arange(len(x)),x[:,0])[:,None]
    return x.astype(np.float32,copy=False)


class Mix:
    def __init__(self,length):
        self.x=np.zeros((round(RATE*length),2),dtype=np.float32)

    def put(self,at,name,level,pan=0,length=None,fade=.045,skip=0):
        i=round(at*RATE)
        sound=read(name)
        n=min(len(self.x)-i,len(sound) if length is None else round(length*RATE))
        if n<1:return
        start=round(skip*RATE)
        if start+n>len(sound): sound=np.tile(sound,((start+n)//len(sound)+1,1))
        p=level*np.sqrt(np.array([[1-pan,1+pan]],dtype=np.float32))
        insert=sound[start:start+n]*p
        if length is not None:
            size=min(n//2,round(fade*RATE))
            curve=np.sin(np.linspace(0,np.pi/2,size))**2
            insert[:size]*=curve[:,None]
            insert[-size:]*=curve[::-1,None]
        self.x[i:i+n]+=insert

    def stats(self,label):
        peak=abs(self.x).max()
        n=RATE//20
        rms=np.sqrt(np.mean(self.x[:len(self.x)//n*n].reshape(-1,n,2)**2,axis=(1,2)))
        print(label,'peak',db(peak),'max 50 ms',db(rms.max()),'dBFS')
        return peak


def stress(maximum=False):
    # Four neighbouring tools at eight contacts/s. Accumulate nearby voices
    # without distance rolloff and add benefits, footfalls and active machinery.
    x=Mix(14)
    put=x.put
    fx,hint,music,machine,nature=(1,1,1,1,1) if maximum else (.8,.62,.35,.7,.6)
    put(0,'radio/Feldpost',music,length=14,skip=25)
    put(0,'machine',.198*machine,length=14)
    put(0,'factory',.184*machine,length=14)
    put(0,'dunes',.17*nature,length=14)
    put(0,'runner',.44*machine,length=14)
    put(0,'wing',.183*nature,length=14)
    for i in range(90):
        t=1+i*.125
        put(t,'Wachskontakt %d-%d'%(i//15,i%6),(.59 if i==0 else .449)*fx)
        # Three staggered remote operators, subject to the 68 ms group limit.
        for j in range(1,4):
            when=t+.033*j
            if (i*3+j-1)%2==0:
                put(when,'Wachskontakt %d-%d'%((i//15+j)%6,(i+j)%6),.243*fx,(j-2)*.55)
        if i%3==0:put(t,'soft'+str(i%4),.6*fx)
        if i%4==0:put(t,'fault'+str((i//4)%4),.79*fx)
        if i%2==0:put(t,'piston'+str((i//2)%4),.35*machine)
        if i%6==0:put(t,'bloom',.75*hint)
        if i%13==0:put(t,'mint'+str((i//13)%3),.48*hint)
        if i%19==0:put(t,'pour',.71*fx)
    for name in ('order','upgrade','study'):put(4.5,name,.92*hint)
    put(4.5,'aufstieg',.83*hint)
    put(8.6,'fundsignal',.83*hint)
    put(6,'fan',.83*fx)
    put(8,'sunburst',.83*fx)
    assert x.stats('Four operators, '+('all sliders 100%' if maximum else 'default mix'))<.99


def preview(filename):
    x=Mix(30)
    p=x.put
    p(0,'factory',.079,length=30,fade=.6)
    # 00.0 Menu, latch, satchel. 03.3 Three passes and one wide peel.
    for j in range(3):
        p(.38+.45*j,'hover'+(str(j) if j else ''),.13)
        p(.56+.45*j,'button'+(str(j) if j else ''),.43)
    p(1.91,'die',.48)
    p(2.57,'full',.47)
    p(3.21,'gear',.48)
    p(3.26,'dunes',.14,length=7.65,fade=.63)
    for tool in range(6):
        at=3.72+tool*1.04
        for j in range(4):
            p(at+.169*j,'Wachskontakt %d-%d'%(tool,(j+tool)%6),.42 if not j else .34,.16*tool-.4)
        if tool==2:p(at+.24,'fault1',.47,-.25)
        if tool>=4:p(at+.2,'honey'+str(tool-4),.35)
    p(10,'fan',.61)
    p(10.24,'bloom',.42,.34)
    # 11.1 Furnace, coins, mould, casting die, purchase.
    p(10.93,'machine',.167,length=7.05,fade=.39)
    p(11.25,'pour',.6,-.19)
    p(12.38,'mint0',.38)
    p(13.13,'ritzen',.63);p(13.35,'ritzen1',.49)
    p(13.72,'wachsstrom',.42,length=1.48,fade=.136)
    p(14.67,'mulde',.52)
    p(15.42,'ausheben',.5)
    p(16.57,'upgrade',.58)
    # 18.0 Ride, press, call and response, find and music.
    p(17.91,'traction',.245,length=3.76,fade=.62)
    p(18.47,'shaving',.29,length=2.59,fade=.42)
    for i in range(8):p(18.74+.23*i,'piston'+str(i%4),.197,.48-.12*i)
    p(21.86,'transmit',.61,-.27);p(22.36,'reply',.48,.5)
    p(22.96,'find',.59)
    p(23.62,'selector',.41)
    p(23.74,'radio/Bernstein',.4,length=6.13,fade=.62,skip=19.25)
    p(25.28,'order',.48)
    p(27.29,'aufstieg',.49)
    x.x*=.14/max(.14,abs(x.x).max())
    assert x.stats('Optional WAV')<=.141
    filename.parent.mkdir(parents=True,exist_ok=True)
    with wave.open(str(filename),'wb') as out:
        out.setnchannels(2);out.setframerate(RATE);out.setsampwidth(2)
        out.writeframes(np.rint(x.x*32767).astype('<i2').tobytes())


if __name__=='__main__':
    cli=argparse.ArgumentParser()
    cli.add_argument('--preview',type=Path)
    args=cli.parse_args()
    stress()
    stress(True)
    if args.preview:preview(args.preview)
