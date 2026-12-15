"""WaxMaxing original foley and acoustic cues. Python 3 + NumPy, no samples.

Every take has its own seed. Material, impact and release are separate layers.
The mix is levelled by the loudest 80 ms, so a long tail never makes the attack
louder. Render loops on a circle, not by fading out at each repetition.
"""
from pathlib import Path
import math
import uuid
import wave
import numpy as np

OUT=Path(__file__).resolve().parents[2]/'Assets/WaxMaxing/Resources/Werkklang'
SR=32000
T=2*math.pi
rng=np.random.default_rng(98641)


def time(sec):
    return np.arange(round(sec*SR))/SR


def rms(x):
    return max(1.e-9,np.sqrt(np.mean(x*x)))


def band(n,lo,hi,random):
    f=np.fft.rfftfreq(n,1/SR)
    z=np.fft.rfft(random.standard_normal(n))
    z*=(1-np.exp(-(f/lo)**2))*np.exp(-.6*(f/hi)**2)
    a=np.fft.irfft(z,n=n)
    return a/rms(a)


def air(t,lo=80,hi=2400):
    return band(len(t),lo,hi,rng)


def env(t,hit,length,attack=.002):
    a=np.maximum(0,t-hit)
    return -np.expm1(-a/attack)*np.exp(-a/length)


def thump(t,hit,f,ring=.042):
    a=np.maximum(0,t-hit)
    phase=T*f*(a+.010*(1-np.exp(-66*a)))
    return (np.sin(phase)+.23*np.sin(phase*1.72))*env(t,hit,ring,.002)


def gong(t,f,hit,decay,gain=1,shine=.33):
    # Muted double course for the finale. Faster loss in the top partials.
    a=np.maximum(0,t-hit)
    phase=T*f*(a+.00012*np.sin(27*a))
    return gain*env(t,hit,decay,.018)*(.51*np.sin(phase)+.46*np.sin(phase*1.003)
        +shine*np.exp(-6*a)*(.9*np.sin(2.001*phase)+.48*np.sin(3.008*phase)))


def level(w,target,peak,loop=False):
    w=w-w.mean(axis=0)
    if not loop:
        for edge,n in ((w,round(.0011*SR)),(w[::-1],min(len(w)//4,round(.031*SR)))):
            edge[:n].T[:]*=np.sin(np.linspace(0,np.pi/2,n))**2
    n=min(len(w),round(.08*SR))
    p=w*w
    if w.ndim==2: p=p.mean(axis=1)
    s=np.cumsum(np.r_[0,p])
    top=np.sqrt((s[n:]-s[:-n]).max()/n)
    scale=min(target/max(top,1.e-8),peak/np.max(abs(w)))
    return w*scale


def publish(name,w,target=.11,loop=False,peak=.48):
    stereo=w.ndim>1
    # Roll away inaudible rumble and soften the fatigue band. The filter
    # is periodic for loops, padded for one-shots to prevent pre-echo.
    pad=0 if loop else SR//16
    x=np.pad(w,((pad,pad),(0,0)) if stereo else (pad,pad))
    f=np.fft.rfftfreq(len(x),1/SR)
    eq=(1-np.exp(-(f/35)**2))*(1-.28*np.exp(-.5*((f-3040)/1220)**2))/(1+(f/8600)**6)
    x=np.fft.irfft(np.fft.rfft(x,axis=0)*(eq[:,None] if stereo else eq),n=len(x),axis=0)[pad:pad+len(w)]
    x=np.tanh(.53*x/max(.01,np.percentile(abs(x),99.8)))
    x=level(x,target,peak,loop)
    assert np.isfinite(x).all() and rms(x)>.002, name
    OUT.mkdir(exist_ok=True)
    path=OUT/(name+'.wav')
    with wave.open(str(path),'wb') as out:
        out.setnchannels(2 if stereo else 1); out.setframerate(SR); out.setsampwidth(2)
        out.writeframes(np.rint(x*32767).astype('<i2').tobytes())
    meta=Path(str(path)+'.meta')
    if not meta.exists():
        guid=uuid.uuid5(uuid.NAMESPACE_URL,'waxmaxing.sound.'+name).hex
        meta.write_text(f"""fileFormatVersion: 2
guid: {guid}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: {1 if loop else 0}
    sampleRateSetting: 0
    sampleRateOverride: {SR}
    compressionFormat: {1 if loop else 0}
    quality: 0.83
    conversionMode: 0
    preloadAudioData: 1
  platformSettingOverrides: {{}}
  forceToMono: 0
  normalize: 0
  loadInBackground: 0
  ambisonic: 0
  3D: 0
  userData:
  assetBundleName:
  assetBundleVariant:
""",encoding='utf8')


def seed(name):
    return np.random.default_rng(uuid.uuid5(uuid.NAMESPACE_URL,'waxmaxing.foley.'+name).int)


class Sound:
    def __init__(self,name,seconds):
        self.name=name
        self.r=seed(name)
        self.x=np.zeros(round(seconds*SR))
        self.jitter=self.r.uniform(.93,1.08)

    def layer(self,at,duration,signal,gain):
        i=round(at*SR)
        n=min(len(self.x)-i,round(duration*SR))
        if n>1:
            t=np.arange(n)/SR
            self.x[i:i+n]+=gain*signal(t)*np.minimum(1,(n-1-np.arange(n))/(.003*SR))

    def rub(self,at,decay,gain,lo=160,hi=1560,rise=.003):
        # Slow moving pressure and a faster uneven friction envelope.
        def sound(t):
            r=self.r
            edge=.84+.14*np.sin(T*r.uniform(11,28)*t)+.19*band(len(t),25,82,r)
            return env(t,0,decay,rise)*edge*band(len(t),lo,hi,r)
        self.layer(at,6*decay+rise,sound,gain)

    def tap(self,at,hz,decay,gain,hard=.35):
        # Small, non-harmonic damped modes of a struck object, plus its contact patch.
        f=hz*self.jitter*self.r.uniform(.93,1.075)
        def sound(t):
            bend=.0055*(1-np.exp(-t/.008))
            angle=T*f*(t+bend)
            modes=[(1,1,1),(1.72,.51,.73),(2.81,.42,.55),(4.33,.44*hard,.4),(6.1,.24*hard,.29)]
            return sum(a*np.sin(angle*m*self.r.uniform(.965,1.035))*env(t,0,decay*d,.0016)
                       for m,a,d in modes)
        self.layer(at,6*decay,sound,gain)
        self.rub(at,.006+.10*decay,gain*(.24+.45*hard),220,750+2600*hard,.0012)

    def drops(self,at,spread,count,gain,pitch=310):
        # Different cavity sizes close at different speeds in a viscous stream.
        for j in range(count):
            u=(j+self.r.random())/count
            hz=pitch*self.r.uniform(.56,1.51)
            d=self.r.uniform(.008,.025)
            hit=at+spread*u
            def bubble(t):
                return np.sin(T*hz*(t+.0047*np.expm1(-80*t)+5.2*t*t))*env(t,0,d,.002)
            self.layer(hit,6*d,bubble,gain*self.r.uniform(.45,1.2))
            self.rub(hit,.012,gain*.32,240,1720)

    def chips(self,at,spread,count,gain,wood=290):
        for j in range(count):
            u=(j+self.r.random())/count
            self.tap(at+u*spread,wood*self.r.uniform(.59,1.58),
                     self.r.uniform(.005,.017),gain*self.r.uniform(.32,.97)*(1-.32*u),self.r.uniform(.2,.8))

    def string(self,at,midi,gain,damp=.24):
        # Two softly plucked strings, lossy bridge, tiny pitch drift as tension relaxes.
        hz=440*2**((midi-69)/12)
        point=self.r.uniform(.16,.29)
        def pluck(t):
            x=0
            for ratio in (.9978,1.002):
                phase=T*hz*ratio*(t+.00024*(1-np.exp(-20*t))+.00006*np.sin(28*t))
                for n in range(1,10):
                    strength=np.sin(math.pi*n*point)*n**(-1.06)
                    x+=strength*np.sin(n*(1+.000106*n*n)*phase)*np.exp(-t*(.74+.28*n)/damp)
            return x*(1-np.exp(-t/.007))
        self.layer(at,damp*6,pluck,gain*.57)
        self.rub(at,.025,.14*gain,220,2100,.005)
        self.tap(at+.001,116,.032,gain*.24,.12)

    def strum(self,at,notes,gain=1,damp=.27,spread=.024):
        for j,midi in enumerate(notes):
            self.string(at+j*spread+self.r.uniform(0,.009),midi,gain/(1+.18*j),damp)

    def save(self,target=.09,space=.08,wide=False,peak=.48):
        # First reflections from the counter, back wall and ceiling. No
        # delay is long enough to read as a second notification.
        def wall(factor):
            tone=self.x.copy()
            for a,k in ((.0064,1),(.012,.65),(.021,.53),(.031,.37),(.047,.23),(.066,.14)):
                d=round(SR*a*factor)
                tone[d:]+=space*k*self.x[:-d]
            return tone
        wet=np.stack((wall(.88),wall(1.13)),axis=1) if wide else wall(1)
        publish(self.name,wet,target,peak=peak)


def takes(base,count,seconds):
    for i in range(count):
        yield Sound(base+(str(i) if i else ''),seconds)


def interface():
    # Felt, paper, leather and the wax seal on a wooden switch. Hover has no note.
    for s in takes('hover',3,.105):
        s.rub(.001,.017,1,420,2230,.009)
        s.rub(.026,.013,.45,190,1030,.009)
        s.save(.041,.02,peak=.18)
    for s in takes('button',4,.175):
        s.tap(.002,146,.023,.82,.22)
        s.rub(.006,.013,.32,380,1770)
        s.tap(s.r.uniform(.026,.042),244,.013,.29,.45)
        s.save(.072,.055,peak=.29)
    for s in takes('die',3,.31):
        s.rub(0,.044,.4,180,1180,.015)
        s.tap(.034,96,.046,1,.15)
        s.tap(.057,216,.026,.55,.37)
        s.chips(.09,.064,3,.18)
        s.save(.091)
    for name in ('gear','selector','camera','ratchet0','ratchet1'):
        count=3 if name=='gear' else 1
        for s in takes(name,count,.30 if name=='gear' else .17):
            if name=='camera':
                s.tap(.003,281,.012,.65,.58)
                s.rub(.012,.026,.32,327,2360)
                s.tap(.086,152,.016,.9,.42)
                s.tap(.109,223,.011,.44,.54)
            elif name=='gear':
                s.rub(.001,.049,.52,110,1830,.022)
                s.chips(.066,.032,5,.25)
                s.tap(.082,158,.028,.75,.49)
            else:
                s.tap(.001,182 if name!='ratchet0' else 284,.012,.8,.44)
                s.tap(.017,272,.007,.32,.56)
            s.save(.076 if count>1 else .056,.045,peak=.30)
    for name in ('full','hard'):
        for s in takes(name,3,.37):
            if name=='full':
                # A satchel stretching and the strap taking tension.
                s.rub(0,.059,.76,94,824,.019)
                s.chips(.028,.046,5,.18,171)
                s.tap(.083,103,.043,.9,.08)
                s.rub(.09,.045,.36,440,1680)
            else:
                # The blade skids off unsoftened wax.
                s.tap(.003,156,.025,.77,.42)
                s.rub(.002,.032,.6,230,1770,.012)
                s.chips(.028,.055,6,.24,380)
            s.save(.077,peak=.31)
    for name,hz in [('sample',165),('transmit',123),('reply',189),('beacon',153)]:
        for s in takes(name,3 if name=='sample' else 1,.68):
            s.tap(.003,hz,.035,.92,.17)
            s.rub(.015,.046,.33,141,1186,.019)
            s.tap(.047,hz*1.14,.028,.23)
            if name=='beacon':
                s.tap(.116,hz*.92,.038,.61,.21)
            if name=='reply':
                s.drops(.022,.095,3,.24,203)
                s.rub(.06,.099,.18,110,530,.047)
            s.save(.104 if name in ('reply','transmit') else .078,.23,peak=.4)
    for s in takes('count',3,.24):
        s.tap(.001,142,.031,1,.21)
        s.rub(.007,.03,.35,230,1807)
        s.save(.096)
    s=Sound('race',.79)
    s.tap(.001,89,.09,1,.55)
    s.chips(.037,.15,9,.23)
    s.rub(0,.105,.55,115,890,.049)
    s.rub(.067,.093,.26,475,2810,.061)
    s.save(.128,.15,True)


def workshop():
    for i in range(4):
        for floor in ('deck','soft'):
            s=Sound(floor+str(i),.37)
            solid=floor=='deck'
            s.tap(.001,108 if solid else 79,.039 if solid else .029,.9,.17 if solid else .05)
            s.rub(.002,.034,.54,74,777 if solid else 525)
            step=s.r.uniform(.048,.075)
            s.tap(step,141 if solid else 102,.028,.41,.19)
            s.chips(.012,step,6,.15,221)
            s.rub(step,.034,.19 if solid else .37,180,1350,.013)
            if not solid: s.drops(step,.052,3,.13,167)
            s.save(.073 if solid else .071,.085 if solid else .032,peak=.31)
        s=Sound('piston'+str(i),.36)
        s.rub(.002,.047,.45,240,1260,.018)
        s.tap(.039,87,.059,.94,.18)
        s.tap(.058,159,.027,.41,.36)
        s.chips(.073,.092,6,.18,280)
        s.save(.085)
        s=Sound('fault'+str(i),.61)
        s.tap(.001,108,.04,.67,.4)
        s.chips(0,.085,14,.36,351)
        s.chips(.064,.142,7,.32,162)
        s.rub(.01,.064,.35,73,841,.014)
        s.rub(.025,.034,.17,860,3372)
        s.save(.102,.15)
        s=Sound('honey'+str(i),.38)
        s.rub(.001,.057,.3,110,732,.015)
        s.drops(.005,.135,9,.41,254)
        s.rub(.048,.052,.13,665,2600,.025)
        s.save(.076,.03)
    s=Sound('land',.52)
    s.tap(0,68,.073,1,.08)
    s.rub(.001,.064,.67,45,638)
    s.chips(.009,.17,9,.26,207)
    s.rub(.05,.042,.27,132,1420,.023)
    s.save(.111)
    for name in ('curl','spool','peel','lathe','ritzen','wickTear'):
        long=name in ('peel','wickTear')
        for s in takes(name,3 if name in ('ritzen','lathe','peel') else 1,1.22 if long else .36):
            d=.49 if long else .058 if name in ('lathe','ritzen') else .151
            s.rub(0,d*.48,.6,203,1610 if name!='ritzen' else 2240,.012)
            s.rub(.009,d*.49,.56,89,697,.019)
            s.chips(.004,d,int(120*d)+2,.27,324)
            if long:
                for j in range(5):
                    s.rub(.09*j,.033,.24,330+30*j,1890,.007)
                s.tap(d,124,.05,.95,.25)
                s.drops(d,.13,6,.26,203)
            elif name!='ritzen':
                s.tap(d*.88,148,.025,.54,.27)
                if name=='spool': s.tap(d+.052,105,.029,.44)
            s.save(.097 if long else .056 if name in ('lathe','ritzen') else .073)
    for s in takes('wickStrike',3,.57):
        s.chips(.003,.051,7,.43,401)
        s.rub(0,.029,.63,412,2730)
        s.rub(.039,.108,.54,97,628,.024)
        s.rub(.057,.092,.23,580,3140,.04)
        s.save(.086)
    for s in takes('mulde',3,.36):
        s.drops(0,.12,7,.65,254)
        s.rub(.002,.041,.44,92,740,.01)
        s.tap(.057,129,.039,.41,.1)
        s.save(.079)
    for name in ('pour','pressunload','register0','register1'):
        s=Sound(name,.83 if name.startswith('register') else 1.18)
        if name.startswith('register'):
            s.tap(.004,119,.042,.72)
            s.chips(.018,.28,19,.49,400 if name=='register0' else 272)
            s.rub(.047,.105,.26,525,2450,.023)
            s.tap(.242,165,.031,.27)
        else:
            s.rub(.002,.19,.54,89,667,.055)
            s.rub(.205,.154,.24,1311,3482,.081)
            s.drops(.008,.44,27,.56,273)
            s.tap(.064,94,.071,.84,.16)
            s.chips(.109,.13,10,.27,301)
            if name=='pressunload': s.drops(.395,.214,9,.31)
        s.save(.106 if name=='pour' else .093,.14)
    for i in range(3):
        s=Sound('mint'+str(i),.36)
        s.tap(.003,174,.022,.7,.54)
        s.chips(.012,.087,7,.43,423)
        s.rub(.008,.025,.17,850,2766)
        s.tap(.082,229,.02,.28,.75)
        s.save(.079,.094,peak=.33)
    for name in ('presslock','pressfold','pressfull'):
        s=Sound(name,.78)
        s.rub(.001,.111,.48,135,1050,.026)
        s.chips(.027,.109,7,.26)
        s.tap(.081,113,.049,1,.29)
        if name!='pressfull':
            s.tap(.175,162 if name=='presslock' else 87,.049,.74,.37)
            s.rub(.155,.094,.3,141,1450,.024)
        else: s.drops(.064,.12,7,.29)
        s.save(.085,.14)
    s=Sound('reels',2.41)
    for i in range(3):
        end=1.18+i*.49
        for t in (1-np.linspace(1,.03,14+i*5)**.59)*end:
            s.tap(t,194+i*68,.009,.18,.43)
        s.tap(end,104+i*34,.028,.73,.45)
        s.rub(end,.029,.21,218,1226)
    s.save(.081)
    for name in ('klingenguss','ausheben','upgrade'):
        s=Sound(name,1.82 if name=='klingenguss' else 1.13)
        hit={'upgrade':.36,'ausheben':.245,'klingenguss':1.26}[name]
        s.rub(.002,.33*hit,.39,163,1103,.13*hit)
        s.tap(.003,126,.042,.56,.14)
        if name=='klingenguss':
            s.rub(.205,.335,.37,251,1104,.135)
            s.rub(.243,.25,.135,1366,4142,.12)
            s.drops(.236,.705,32,.34,211)
        else: s.chips(.001,hit,8,.28)
        s.tap(hit,87,.074,1,.31)
        s.tap(hit+.023,178,.051,.47,.47)
        s.chips(hit+.022,.094,6,.19,405)
        s.rub(hit+.036,.096,.23,402,2168,.034)
        if name=='upgrade': s.strum(hit+.048,[45,52,59,64],.47,.177,.015)
        else: s.string(hit+.08,49,.24,.135)
        s.save(.12,.17,True)


def rewards():
    # Keep regular scoring physical. Save pitched, overlapping string chords
    # for real milestones and the longer, scored endings.
    for name in ('ready','bloom','chord','chain','tick','find'):
        for s in takes(name,3,.74 if name!='find' else 1.07):
            if name in ('bloom','chord','find'):
                s.drops(.001,.12,7,.35,254)
                s.rub(.003,.051,.48,178,1432,.014)
                s.tap(.004,143,.033,.69,.15)
                s.chips(.018,.091,6,.17,509)
                if name!='bloom':
                    s.strum(.064,[48,55,62,64],.47,.176,.014)
                if name=='find':
                    s.tap(.107,92,.065,.51,.15)
                    s.chips(.144,.185,11,.16,347)
                    s.rub(.131,.114,.23,420,2360,.044)
            elif name=='chain':
                s.tap(.001,146,.023,.8,.29)
                s.chips(.004,.072,6,.21,272)
                s.rub(.009,.051,.39,134,1241)
            elif name=='ready':
                s.rub(.009,.064,.42,95,796,.018)
                s.tap(.022,135,.04,.68,.26)
                s.chips(.039,.145,7,.29)
                s.drops(.071,.107,4,.28,272)
            else:
                s.rub(.003,.034,.45,210,1570,.009)
                s.chips(.016,.054,3,.26)
            s.save(.108 if name=='find' else .066 if name in ('tick','chain') else .084,.106)
    for name in ('fan','updraft','boost','sunburst','goldrush','post'):
        dur=dict(fan=.86,updraft=1.11,boost=1.15,sunburst=1.42,goldrush=1.67,post=1.54)[name]
        for s in takes(name,3 if name=='fan' else 1,dur):
            s.rub(.002,.134,.57,69,506,.045)
            s.rub(.021,.083,.32,446,2402,.054)
            s.tap(.039,73,.079,.81,.19)
            if name in ('fan','sunburst'):
                s.chips(.022,.18,21,.29,280)
                s.drops(.048,.15,9,.21,344)
                s.rub(.061,.098,.38,129,811,.026)
            if name in ('post','boost'):
                s.tap(.009,136,.04,.74,.36)
                s.rub(.16,.211,.43,113,1342,.127)
                s.rub(.217,.189,.19,792,2690,.12)
                if name=='post':
                    for i in range(13):
                        s.tap(.047+.038*i-.0012*i*i,236,.012,.22,.46)
                else: s.drops(.04,.31,19,.32,220)
            if name=='updraft':
                s.rub(.104,.173,.44,223,1161,.077)
                for i in range(6):
                    s.rub(.072*i+.03,.041,.19,581,2523,.021)
            if name in ('goldrush','sunburst'):
                s.rub(.139,.21,.23,158,1294,.062)
                s.chips(.105,.32,18,.19,363)
                s.strum(.151,[41,48,57,60,67],.68,.275,.032)
                if name=='goldrush':
                    s.tap(.307,83,.093,.65,.16)
                    s.strum(.401,[48,55,57,64],.37,.218,.019)
            s.save(.113 if name!='fan' else .097,.15,True)
    for name in ('order','study','medal','cup','festival'):
        s=Sound(name,dict(order=1.26,study=1.69,medal=2.28,cup=3.45,festival=5.0)[name])
        s.rub(.004,.114,.41,132,1107,.06)
        s.tap(.032,88,.062,.76,.14)
        s.chips(.061,.083,6,.2)
        if name=='order':
            s.tap(.093,144,.034,.54,.23)
            s.strum(.121,[48,55,59,64],.66,.25,.016)
        if name=='study':
            s.rub(.124,.114,.174,426,2201,.021)
            s.strum(.063,[43,50,57,62],.64,.286,.018)
            s.strum(.281,[48,52,55,64],.52,.25,.026)
        if name in ('medal','cup','festival'):
            s.rub(.151,.244,.22,309,2469,.084)
            s.strum(.067,[45,52,57,60],.73,.27,.021)
            s.strum(.404,[41,48,57,62],.61,.242,.036)
            s.tap(.677,87,.118,.41,.13)
            s.strum(.708,[48,55,60,64,69],.78,.372,.012)
        if name in ('cup','festival'):
            s.rub(.72,.496,.14,160,1691,.096)
            for i,chord in enumerate(((45,52,60,64),(43,50,59,62),(41,53,57,60),(36,48,55,64))):
                hit=1.034+.31*i
                s.strum(hit,chord,.61,.323,.016)
                s.tap(hit-.023,83,.073,.38,.16)
                s.rub(hit+.14,.042,.15,590,3255,.013)
            if name=='festival':
                s.rub(1.11,.963,.136,252,1746,.334)
                for i in range(5):
                    s.drops(.47+.652*i,.4,12,.18,322)
                    s.chips(.81+.523*i,.213,11,.19)
                s.strum(2.55,[41,48,53,57,64],.46,.57,.047)
                s.strum(3.21,[36,43,52,57,62,67],.75,.39,.031)
        s.save(.114,.23,True)


def milestones():
    # A stamped seal and a picked rising phrase. The glints in the badge
    # land on the two upper notes. Keep the low acoustic body under both.
    s=Sound('aufstieg',2.52)
    s.rub(.003,.128,.31,98,1201,.057)
    s.tap(.065,91,.084,.78,.23)
    s.chips(.09,.18,12,.157,266)
    s.strum(.075,[38,45,54],.68,.37,.025)
    for hit,key,gain in ((.198,57,.49),(.337,62,.56),(.532,66,.54),(.763,69,.48)):
        s.string(hit,key,gain,.26)
        s.string(hit+.013,key-12,gain*.79,.35)
        s.tap(hit-.007,103,.063,.20,.29)
    s.strum(.744,[43,50,59,62],.64,.42,.032)
    s.rub(.511,.344,.19,234,2030,.12)
    s.drops(.814,.289,9,.087,349)
    s.save(.108,.20,True,.405)
    # A quieter, shorter answer from under the wax.
    s=Sound('fundsignal',1.96)
    s.rub(.005,.204,.248,74,845,.073)
    s.tap(.037,72,.084,.715,.24)
    s.strum(.074,[38,45,52,57],.66,.35,.048)
    s.tap(.379,119,.082,.32,.16)
    s.strum(.421,[43,50,59,62],.48,.341,.025)
    s.chips(.454,.242,12,.125,161)
    s.save(.094,.235,True,.384)


def people():
    # Wordless responses. The vowels start and end at the original jaw poses.
    vowels=((322,1250,2480),(390,2120,2920),(690,1490,2620),(501,961,2360),(276,1875,2820))
    for name,pitch,phrases in [
        ("leni",202,[(.04,.17,0,.92,1.15),(.206,.142,1,1.23,1.18),(.396,.30,2,1.27,1.04)]),
        ("lenipost",199,[(.04,.12,4,1.11,1.19),(.201,.165,2,1.06,1.08),(.413,.31,1,1.15,1.36)]),
        ("bruno",119,[(.055,.245,3,.9,1.12),(.39,.326,0,1.16,.85)]),
        ("brunowerk",127,[(.044,.261,0,.96,1.08),(.386,.304,2,1.08,1.34)])]:
        s=Sound(name,.92)
        t=time(.92)
        breath=band(len(t),697,2559,s.r)
        for at,d,vowel,fi,fo in phrases:
            a=t-at
            u=np.clip(a/d,0,1)
            gate=(np.sin(math.pi*u)**.83)*(1+.08*np.sin(T*6.3*a))
            f=pitch*(fi+(fo-fi)*u+.031*np.sin(T*5.2*a)+.014*band(len(t),15,71,s.r))
            phase=T*np.cumsum(f)/SR
            note=np.zeros_like(t)
            for h in range(1,28):
                level=.24/h**1.18
                for band_hz,width,gain in zip(vowels[vowel],(134,177,273),(.47,.22,.092)):
                    center=band_hz*(.94+.08*np.sin(np.pi*u)+.025*u)
                    level=level+gain*np.exp(-.5*((h*f-center)/width)**2)/h**.49
                note+=level*np.sin(h*phase+np.pi*.069*h**1.42)
            s.x+=gate*(note+.043*breath)
            s.rub(max(0,at-.029),.025,.062,383,1840,.011)
        s.save(.079,.12)
    # Pilots have a personal foley signature instead of a four-note ringtone.
    for name in ('melli','fips','rosi','luma'):
        s=Sound(name,.96)
        if name=='melli':
            s.drops(.009,.17,8,.35,268)
            for i in range(6): s.rub(.049*i,.027,.41-.037*i,217,1192,.008)
        elif name=='fips':
            for j in range(3):
                s.rub(.069*j,.034,.48,413,2112,.007)
                s.chips(.059*j,.046,4,.22,360)
            s.tap(.201,152,.028,.66)
        elif name=='rosi':
            s.rub(.021,.066,.31,112,844)
            s.tap(.001,103,.063,.76,.17)
            s.tap(.123,141,.044,.51,.28)
            s.drops(.101,.158,5,.31,219)
        else:
            s.rub(.004,.149,.27,317,1874,.078)
            s.rub(.032,.096,.34,85,661,.027)
            s.drops(.114,.187,6,.27,390)
        s.save(.083,.168)


def loops():
    for name,length in (('dunes',18),('factory',12),('cavern',16),('glide',5),('jet',4),
                        ('wing',5),('runner',6),('machine',6),('traction',5),('shaving',5),
                        ('wachsstrom',5),('metallstrom',5)):
        r=seed(name)
        t=time(length)
        def noise(lo,hi):
            return band(len(t),lo,hi,r)
        def wave(hz,phase=0):
            return np.sin(T*(round(hz*length)*t/length+phase))
        def pulse(hz,phase=0):
            return .5+.5*wave(hz,phase)
        def drift(hz):
            return .62+.23*wave(hz,.2)+.11*wave(hz*2.7,.3)+.04*wave(4*hz)
        def circular(x,mini,offset):
            start=round(offset*SR)%len(x)
            first=min(len(x)-start,len(mini.x))
            x[start:start+first]+=mini.x[:first]
            x[:len(mini.x)-first]+=mini.x[first:]
        def spread(x,side):
            return np.stack((x+side,.97*x-.75*side),axis=1)
        if name=='dunes':
            # Broad moving gusts and loose grains carried across the stereo field.
            x=noise(62,382)*drift(.124)+.38*noise(319,1448)*drift(.216)
            side=.38*noise(176,1642)*drift(.33)
            for i in range(19):
                gust=Sound(name+str(i),1.04)
                gust.chips(.001,r.uniform(.22,.74),11,r.uniform(.18,.37),301)
                gust.rub(.048,.146,.36,325,1843,.081)
                p=r.uniform(0,length)
                circular(x,gust,p)
                gust.x*=r.uniform(-.72,.72)
                circular(side,gust,p+.0034)
            x=spread(x,side)
        elif name=='factory':
            x=noise(58,309)*drift(.13)+.31*noise(229,1158)*drift(.27)
            x+=.24*wave(62,.12*wave(.63))+.12*wave(101,.20*wave(.5))
            for i in range(27):
                piece=Sound(name+str(i),.87)
                piece.tap(.012,r.uniform(90,171),.041,r.uniform(.34,.79))
                piece.rub(.026,.12,.18,289,1490,.041)
                circular(x,piece,r.uniform(0,length))
            x=spread(x,.23*noise(144,877)*drift(.34))
        elif name=='cavern':
            x=.48*noise(51,214)*drift(.18)+.117*noise(130,851)*drift(.27)
            for i in range(12):
                pool=Sound(name+str(i),.74)
                pool.drops(.007,.16,3,.34,216)
                pool.rub(.043,.129,.072,240,1332,.087)
                circular(x,pool,r.uniform(0,length))
            x=spread(.8*x+.32*np.roll(x,int(.102*SR)),.2*np.roll(x,int(.131*SR))+.09*noise(142,676))
        elif name=='glide':
            x=.76*noise(95,647)*drift(1.7)
            x+=.41*noise(637,2524)*drift(3.4)+.14*noise(1560,3461)*drift(5.2)
            x=spread(x,.17*noise(167,1253))
        elif name=='jet':
            x=(.62*noise(52,359)+.43*noise(221,1269)+.17*noise(1130,3571))*(.8+.28*pulse(11,.11*wave(.77)))
            x=spread(x,.21*noise(81,966)*drift(1.23))
        elif name=='wing':
            wing=pulse(32,.12*wave(4.41)+.082*wave(8.06))
            x=(.29*noise(121,846)+.15*noise(656,1513))*(.31+.8*wing)*drift(2.4)
            x+=.064*wave(134,.28*wave(6.6)+.14*wave(3.4))*drift(2.3)
        elif name in ('runner','machine','traction','shaving'):
            hub={'runner':(69,6.1),'machine':(63,3.8),'traction':(78,7.8),'shaving':(107,16.3)}
            rpm,drive=hub[name]
            rate=drive/rpm
            phase=.23*wave(.77)+.12*wave(2.1)+.09*wave(.38)
            cam=pulse(drive,phase*rate)
            x=.31*wave(rpm,phase)*(.74+.26*cam)+.109*wave(rpm*2,2*phase)
            x+=.048*wave(rpm*3.1,phase*3.1)+.51*noise(50,283)*(.74+.26*cam)
            x+=noise(205,752)*(.16+.27*cam**3)
            x+=noise(658,1868)*(.063+.056*pulse(drive*1.5))
            if name=='machine':
                x+=.21*noise(183,1397)*drift(.9)
                for i in range(17):
                    pop=Sound(name+str(i),.66)
                    pop.drops(.008,.163,4,.28,175)
                    circular(x,pop,r.uniform(0,length))
            if name=='shaving':
                x+=.38*noise(359,1789)*drift(4.7)
                for i in range(120):
                    chip=Sound(name+str(i),.11)
                    chip.tap(.002,r.uniform(161,453),.011,r.uniform(.22,.52))
                    circular(x,chip,r.uniform(0,length))
        else:
            wax=name=='wachsstrom'
            x=.59*noise(69,371)*drift(1.31)+.39*noise(321,1389)*drift(2)
            x+=noise(1574,3529)*(.064 if wax else .22)*drift(3)
            for i in range(73 if wax else 48):
                bubble=Sound(name+str(i),.37)
                bubble.drops(.006,r.uniform(.057,.164),3,r.uniform(.32,.68),207 if wax else 325)
                circular(x,bubble,r.uniform(0,length))
        publish(name,x,.112 if name in ('machine','traction','shaving') else .083,True,.435)


if __name__=='__main__':
    interface()
    workshop()
    rewards()
    milestones()
    people()
    loops()
    print('Rendered original workshop foley and seamless loops at',SR,'Hz')
