"""Paint the continuous distant ridgeline and high desert clouds for the wax basin."""
from pathlib import Path
import math
import numpy as np
from PIL import Image


def rise(lo,hi,q):
    t=np.clip((q-lo)/(hi-lo),0,1)
    return t*t*(3-2*t)


def paint():
    width,height=3072,768
    az=np.arange(width,dtype=np.float32)[None,:]/width
    elevation=(.82-(np.arange(height,dtype=np.float32)[:,None]/(height-1))*.92)
    rng=np.random.default_rng(15109)
    def noise(nx,ny):
        lattice=rng.uniform(-1,1,(ny+1,nx)).astype('f')
        xf=az*nx; xi=xf.astype(int); dx=rise(0,1,xf-xi)
        yf=np.arange(height,dtype='f')[:,None]*(ny-.001)/height; yi=yf.astype(int); dy=rise(0,1,yf-yi)
        top=lattice[yi,xi]*(1-dx)+lattice[yi,(xi+1)%nx]*dx
        low=lattice[yi+1,xi]*(1-dx)+lattice[yi+1,(xi+1)%nx]*dx
        return top*(1-dy)+low*dy
    large=noise(58,29); medium=noise(196,75); fine=noise(481,153)
    def tint(a,b,f):
        return np.asarray(a)+(np.asarray(b)-np.asarray(a))*np.asarray(f)[...,None]
    def blend(canvas,color,weight):
        w=np.asarray(weight,dtype='f')[...,None]
        return canvas*(1-w)+color*w
    def wrap(a,center):
        return (a-center+.5)%1-.5
    sun=rise(-.8,1,np.cos((az-.42)*math.tau))
    horizon=tint((190,177,151),(248,208,151),sun)
    high=tint((55,87,100),(101,147,150),sun)
    sky=tint(horizon,high,rise(-.025,.48,elevation))
    sky+=((1.8*large+1.4*medium+.65*fine)*(1+elevation))[...,None]
    # Each cloud bank rises from its wind-sheared base in several uneven cauliflower lobes.
    groups=[(.99,.19,.070,.12),(.16,.29,.073,.071),(.32,.115,.033,.039),
            (.465,.235,.090,.18),(.58,.36,.023,.038),(.71,.225,.063,.108),(.858,.095,.034,.047)]
    for cx,base,spread,h in groups:
        distance=wrap(az,cx)
        cap=np.zeros((height,width),dtype='f'); sunlit=np.zeros_like(cap)
        for i in range(15):
            t=(i-7)/7
            ox=t*spread; rx=spread*rng.uniform(.13,.34)
            prominence=max(0,1-abs(t)**1.25)
            ry=h*(rng.uniform(.23,.46)+.48*prominence)
            cy=base+(.14+rng.uniform(-.14,.14))*ry+.24*h*prominence
            sx=(distance-ox)/rx; sy=(elevation-cy)/ry
            bump=1-sx*sx-sy*sy
            c=rise(-.09,.13,bump+.16*large+.08*medium+.04*fine)
            light=np.clip(.27+.58*sy-.25*sx+.09*large+.08*medium,0,1)
            sunlit=np.where(c>cap*.90,np.maximum(sunlit,light*c),sunlit)
            cap=np.maximum(cap,c)
        slant=.017*np.sin(distance*42)+.015*large
        foot=rise(base-h*.39+slant,base-h*.04+slant+.007*medium,elevation)
        body=tint((187,175,149),(251,219,161),np.clip(sunlit+.13*sun,0,1))
        sky=blend(sky,body,cap*foot*(.71+.22*sun))
    # Distant rim and foothills meet the three-dimensional scree slopes below.
    # The angular outline has a few resistant ledges, interrupted by long passes.
    for layer,(offset,low,high,colors) in enumerate([
        (.04,.032,.119,((157,147,145),(199,164,134))),
        (.32,.009,.088,((142,123,119),(188,144,112))),
        (.68,-.018,.061,((137,113,102),(173,132,103)))
    ]):
        ridge=low+(high-low)*(.47+.20*np.cos((az+offset)*math.tau*3)+.17*np.sin((az-offset)*math.tau*7)
                  +.13*np.cos((az+.17*offset)*math.tau*13)+.07*np.sin((az+.11)*math.tau*27))
        ridge+=.006*np.maximum(0,np.cos((az+offset)*math.tau*10))**.35
        base=tint(colors[0],colors[1],sun)
        facet=np.clip((ridge-elevation)*29,0,1)
        spacing=np.mod(az*47+offset,1.0)
        ledge=rise(.73,1,spacing-facet*.24)*np.clip(1-7*(ridge-elevation),0,1)
        ink=base+(8.2*ledge-4.2*facet+3.1*large+1.25*medium)[...,None]
        sky=blend(sky,ink,rise(-.0013,.0004,ridge-elevation))
    grain=rng.normal(0,1.05,(height,width)).astype('f')
    return Image.fromarray(np.uint8(np.clip(sky+grain[...,None],0,255)),"RGB")


if __name__=="__main__":
    target=Path(__file__).resolve().parents[2]/"Assets/WaxMaxing/Resources/Foundry/BasinSky.jpg"
    paint().save(target,quality=94,optimize=True,subsampling=0)
