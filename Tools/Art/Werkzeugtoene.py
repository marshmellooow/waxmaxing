"""Original physical foley miniatures. Render 6 tools x 6 movements to PCM for Unity."""
import math
from pathlib import Path
import uuid
import wave
import numpy as np

ROOT=Path(__file__).resolve().parents[2]
AUDIO=ROOT/'Assets/WaxMaxing/Resources/Abbau'
HZ=22050
TAU=math.pi*2
NAMES=['Handklinge','Ziehschaber','Schaufel','Zündflamme','Heißklinge','Schmelzlanze']

def render(tool,take):
    rng=np.random.default_rng(28385+101*tool+4139*take)
    length=(.226,.267,.335,.217,.279,.352)[tool]*(1,.88,1.08,.82,1.16,.94)[take]
    t=np.arange(round(HZ*length))/HZ
    # Finite strokes vary in speed and length. Every grain has a separate attack,
    # mass, release time and position along the cutting edge.
    def shape(start,decay,rise=.0014):
        s=np.maximum(0,t-start)
        return (1-np.exp(-s/rise))*np.exp(-s/decay)
    def noise(lo,hi):
        f=np.fft.rfftfreq(len(t),1/HZ)
        band=np.exp(-.5*(f/hi)**2)*(1-np.exp(-.5*(f/lo)**2))
        x=np.fft.irfft(np.fft.rfft(rng.normal(size=len(t)))*band,n=len(t))
        return x/np.std(x)
    def note(when,f,decay,dive=0,attack=.0014):
        s=np.maximum(0,t-when)
        return np.sin(TAU*f*(s+dive*.015*(1-np.exp(-s/.015))))*shape(when,decay,attack)
    def strike(at,f,weight,damp):
        return weight*(note(at,f,damp,.62,.00063)+.34*note(at,f*2.7,damp*.52,.24)+.17*note(at,f*4.86,damp*.32,.4))
    woody=noise(113,571)
    sticky=noise(214,954)
    tooth=noise(720,2153)
    gas=noise(1440,3700)
    rumble=noise(48,283)
    # A pass through wax leaves a pressure curve rather than a steady hiss.
    pressure=np.clip(.77+.21*noise(13,40)+.085*noise(87,123),.2,1.23)
    body=(182,149,91,224,137,72)[tool]*rng.uniform(.84,1.14)
    s=np.zeros_like(t)
    if tool<3 or tool==4:
        s+=strike(.001,body,(.66,.47,.86,0,.57)[tool],rng.uniform(.019,.046))
        s+=.31*sticky*shape(.002,.012,.0013)
        s+=.14*note(.003,body*3.43,.017,.24)
        pull=length*rng.uniform(.36,.62)
        start=rng.uniform(.006,.026)
        # A burst of stick-slip impulses loads and unloads the ribbon unevenly.
        stamps=(12,22,6,0,13)[tool]+int(rng.integers(-2,4))
        for j in range(stamps):
            u=(j+rng.random()*.83)/stamps
            a=start+pull*u**rng.uniform(.85,1.16)
            strength=rng.uniform(.31,1.32)*(.64+.36*math.sin(3.14*u))
            drag=(.006,.008,.014,0,.007)[tool]*rng.uniform(.66,1.47)
            f=(564,331,174,0,450)[tool]*rng.uniform(.62,1.56)
            q=shape(a,drag,rng.uniform(.00033,.0016))
            s+=strength*(q*pressure*(.38*sticky+.143*tooth+.32*woody)+.211*note(a,f,drag,.25))
        vib=TAU*(body*1.17*t+body*.83*t*t+.115*np.sin(TAU*(44+take)*t))
        s+=.14*np.sin(vib)*shape(.017,pull*.54,.008)
        # Release knocks: a brittle curl, the metal edge flick, or heavy slabs
        # hitting the scoop with two lower wooden clacks.
        exit=start+pull
        s+=strike(exit,body*rng.uniform(1.3,1.9),rng.uniform(.48,.84),.014)
        s+=.18*tooth*shape(exit+.001,.009)
        if tool==0:
            s+=.28*note(exit,424+24*take,.018,-.22)
            s+=.29*pressure*woody*shape(.014,.064,.017)
        if tool==1:
            s+=.21*sticky*shape(exit,.023)+.13*note(exit,312,.028,.23)
            s+=.31*rumble*shape(start,pull,.023)
        if tool==2:
            s+=.46*rumble*shape(.012,.068,.011)
            s+=strike(exit+.029,159+13*take,.47,.03)
            s+=strike(exit+.056,110+7*take,.31,.044)
        if tool==4:
            s+=.11*gas*shape(.02,.116,.016)+.22*sticky*shape(.07,.078,.007)
            s+=.17*note(exit,367+take*18,.027,.29)
    else:
        s+=strike(0,body,.38,.023)
        s+=.15*tooth*shape(.004,.03)
        if tool==3:
            s+=.181*gas*shape(.011,.089,.012)
            s+=.16*woody*shape(.004,.078,.014)
            s+=.26*sticky*shape(.014,.085,.014)
        else:
            s+=.41*rumble*shape(.024,.134,.027)
            s+=.25*np.sin(TAU*(body*1.23*t-.53*body*t*t))*shape(.002,.15,.014)
            s+=.21*sticky*shape(.012,.141,.029)
    if tool>=3:
        # Distinct pops from bubbles opening in the molten top layer.
        for j in range((5,8,11)[tool-3]):
            at=rng.uniform(.005,length*.78)
            f=rng.uniform(186,538)
            s+=rng.uniform(.16,.29)*note(at,f,rng.uniform(.006,.021),-.46,.0012)
            s+=.18*tooth*shape(at,.005)
    for delay,vol in ((.006,.088),(.012,.067),(.017,.044)):
        d=round(delay*HZ)
        s[d:]+=s[:-d]*vol
    s-=s.mean()
    s=np.tanh(s*.77)
    s[:17]*=np.linspace(0,1,17)
    s[-512:]*=np.linspace(1.,0.,512)**2
    goal=(.106,.108,.122,.082,.099,.108)[tool]*rng.uniform(.965,1.035)
    power=np.cumsum(np.r_[0,s*s])
    window=round(.08*HZ)
    s*=min(.44/np.max(np.abs(s)),goal/np.sqrt(max(power[window:]-power[:-window])/window))
    ratio=np.mean(np.diff(s)**2)/np.mean(s**2)
    if ratio>.33:
        s=np.convolve(s,[.13,.19,.36,.19,.13],mode="same")
    assert .045<np.max(np.abs(s))<.97 and np.mean(np.diff(s)**2)/np.mean(s**2)<.34 and abs(s[-1])<.0005
    return np.rint(s*32767).astype('<i2')

def write(path,audio):
    with wave.open(str(path),'wb') as clip:
        clip.setnchannels(1)
        clip.setsampwidth(2)
        clip.setframerate(HZ)
        clip.writeframes(audio.tobytes())

def export():
    AUDIO.mkdir(exist_ok=True)
    sounds=[]
    for tool,name in enumerate(NAMES):
        for take in range(6):
            w=render(tool,take)
            path=AUDIO/('Wachskontakt %d-%d.wav'%(tool,take))
            write(path,w)
            meta=Path(str(path)+'.meta')
            if not meta.exists():
                guid=uuid.uuid5(uuid.NAMESPACE_URL,'waxmaxing.contact.'+path.name).hex
                meta.write_text(f"""fileFormatVersion: 2
guid: {guid}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 22050
    compressionFormat: 0
    quality: 1
    conversionMode: 0
    preloadAudioData: 1
  platformSettingOverrides: {{}}
  forceToMono: 1
  normalize: 0
  loadInBackground: 0
  ambisonic: 0
  3D: 1
  userData:
  assetBundleName:
  assetBundleVariant:
""",encoding='utf-8')
            if take<3:
                sounds.extend((w,np.zeros(round(HZ*(.07 if take!=2 else .33)),dtype='<i2')))
        print(name, '6 takes OK')
    log=ROOT/'Reports/Logs/Lichtspiel-PT05a/Klang'
    log.mkdir(exist_ok=True,parents=True)
    write(log/'Materialklang.wav',np.concatenate(sounds))
if __name__=='__main__': export()
