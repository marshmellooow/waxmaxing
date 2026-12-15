"""Engine sound design and the synchronised musical reprise for the lift."""
from Werkklang import np, env, gong, thump, time, publish, air, rng, SR, T

t=time(9.78)
def fade(a,b):
    f=np.clip((t-a)/(b-a),0,1)
    return f*f*(3-2*f)

def pan(sound,pos):
    return np.column_stack((sound*np.sqrt(.5-.5*pos),sound*np.sqrt(.5+.5*pos)))

def sinhz(f):
    return np.sin(T*np.cumsum(np.broadcast_to(f,t.shape))/SR)

def space(stem,seconds=.73):
    # Early wall returns and a diffuse stereo tail.
    result=stem.copy()
    for i,delay in enumerate(np.linspace(.021,seconds,32)+rng.uniform(-.005,.005,32)):
        d=round(delay*SR)
        result[d:]+=stem[:-d,::1 if i%2 else -1]*.135*np.exp(-3.8*delay/seconds)
    return result

engine=pan(air(t,107,418)*.038*(1-fade(1,2.7)),0)
for i,on in enumerate((.154,.823,1.51)):
    latch=.26*thump(t,on,136-17*i,.048)+.14*air(t,216,1566)*env(t,on,.028,.003)
    engine+=pan(latch,.23*(i-1))
for on,side in [(2.068,-.56),(2.32,.56),(2.56,-.39),(2.694,.39)]:
    cable=air(t,460,3400)*env(t,on,.136,.01)*.13
    engine+=pan(cable+thump(t,on,74,.11)*.72+.21*thump(t,on+.062,131,.04),side)
# Spin up, two separate impellers followed by a low release and lift through the shaft.
spool=fade(1.81,3.8)*(1-fade(4.05,5.87))
wash=fade(2.874,3.991)*(1-fade(5.58,8.94))
rush=fade(6.11,7.36)*(1-fade(7.43,9.12))
ramp=fade(2.135,4.21)
for side in (-1,1):
    hz=(39+381*ramp+5*side)*(1+.09*np.sin(2.11*t))* (1-.32*fade(6.69,8.3))
    whirr=sinhz(hz)+.37*sinhz(1.988*hz)+.128*sinhz(hz*3.18)
    sound=spool*(.082*whirr+.08*air(t,155,2505))
    sound+=wash*(.126*air(t,219,1916)+.17*air(t,39,249)+.046*air(t,1963,8442))
    sound+=rush*(.102*air(t,179,882)+.07*sinhz(.497*hz))
    engine+=pan(sound,side*.54)
engine+=pan(.55*thump(t,3.512,46,.24)+.34*air(t,46,338)*env(t,3.556,.395,.016),0)
engine+=pan(wash*.152*sinhz(45.75+10*ramp+1.68*np.sin(t*23)),0)
engine+=pan(rush*(.32*air(t,52,365)+.084*air(t,1042,5470)),1.78*fade(6.84,8.5)-.89)
for i in range(27):
    engine+=pan(.04*gong(t,rng.uniform(670,2193),rng.uniform(3.42,4.652),.107),rng.uniform(-1,1))
publish("lift",np.tanh(space(engine)*1.32),.128)

# Use the same theme and instrument bank as the radio, preserving the
# 9.78 s stereo stem and the separate engine fader.
from WerksradioMusik import render
render(('sunrise',))
