"""Small offline sampler and band-limited synths. Audio leaves here only as arrays."""
from functools import lru_cache
import io
import re
import zipfile

import numpy as np
from scipy import signal
from scipy.ndimage import uniform_filter1d
import soundfile as sf

from Instrumente import RAW

SR = 44100
TAU = np.pi * 2
PITCH = {'C': 0, 'D': 2, 'E': 4, 'F': 5, 'G': 7, 'A': 9, 'B': 11}
MAKERS = {'felt': 'piano', 'arch': 'nylon-guitar', 'piano': 'piano', 'nylon': 'nylon-guitar', 'steel': 'steel-guitar'}
ORCHESTRA = {'vibes', 'marimba', 'tenor', 'trumpet', 'trombone', 'walk', 'violin', 'cello', 'upright', 'horn', 'clarinet', 'flute', 'muted', 'harp', 'sax', 'electric'}
WINDS = {'tenor', 'trumpet', 'trombone', 'clarinet', 'sax', 'horn', 'muted', 'flute'}
SUSTAINS = WINDS | {'violin', 'cello'}
SYNTH = {'rhodes', 'wurl', 'drawbar', 'velvet', 'reed', 'brass', 'glass', 'poly', 'sub', 'pulse', 'mono'}
# Low cut, top rolloff, note-off tail, level compensation. Kit levels use a
# shorter window than sustained instruments. Tunings retain small natural offsets.
TONE = {
    'felt': (75, 3390, .35, 1.03), 'arch': (94, 3460, .145, .96),
    'vibes': (91, 6950, .41, .92), 'marimba': (132, 5740, .29, .98),
    'tenor': (91, 7300, .112, .79), 'trumpet': (168, 6680, .11, .645),
    'trombone': (98, 5650, .115, .77), 'walk': (34, 4150, .141, 1.19),
    'sweep': (730, 6910, .068, .71), 'edge': (148, 8600, .125, .91), 'cross': (130, 7300, .10, .81),
    'pedal': (560, 11300, .042, .71), 'ride': (960, 14100, .28, .82),
    'piano': (43, 11900, .32, 1.), 'nylon': (72, 9700, .155, 1.05), 'steel': (105, 11700, .16, .91),
    'violin': (150, 8800, .42, .78), 'cello': (62, 6800, .36, .86), 'horn': (70, 6200, .32, .94),
    'clarinet': (108, 7900, .145, .84), 'flute': (170, 9500, .17, .81),
    'sax': (118, 7600, .145, .77), 'muted': (208, 5700, .13, .70),
    'harp': (76, 9900, .56, .96), 'electric': (35, 2450, .094, 1.12), 'upright': (39, 3200, .174, 1.22),
    'kick': (38, 5300, .10, 1.14), 'snare': (111, 13000, .18, .86), 'stick': (127, 10200, .12, .91),
    'hat': (720, 14000, .032, .67), 'openhat': (690, 12800, .074, .66),
    'tom': (64, 9000, .14, .98), 'shaker': (620, 13500, .055, .65), 'clap': (254, 11800, .175, .84),
    'cajon': (48, 10100, .14, 1.03), 'tamb': (520, 11300, .18, .60), 'cymbal': (390, 14200, .40, .65),
    'rhodes': (65, 8600, .195, .93), 'wurl': (89, 7200, .13, .92), 'drawbar': (90, 6200, .17, .85),
    'velvet': (115, 6800, .63, .82), 'reed': (130, 7600, .20, .84), 'brass': (95, 7700, .20, .80),
    'glass': (172, 9410, .32, .88), 'poly': (120, 7650, .29, .83),
    'sub': (29, 2900, .101, 1.20), 'pulse': (32, 4400, .071, 1.17), 'mono': (134, 7400, .15, .81)
}
KIT = TONE.keys() - SYNTH - MAKERS.keys() - ORCHESTRA


def pc(name):
    return PITCH[name[0].upper()] + name.count('#') - name[1:].count('b')


def hz(midi):
    return 440 * 2 ** ((midi-69)/12)


def filtered(x, low, high, order=2):
    # Filter both edges even for mono sources. Remove handling noise and DC
    # before envelope detection, particularly on the drum overheads.
    sos = signal.butter(order, (low, high), btype='bandpass', fs=SR, output='sos')
    return signal.sosfilt(sos.astype('f'), x, axis=0)


@lru_cache(None)
def meta_archive(voice):
    archive = 'meta-' + MAKERS[voice]
    z = zipfile.ZipFile(RAW / (archive + '.zip'))
    mapping = z.read(archive + '/' + archive + '.sfz').decode()
    keys = {}
    for key, name in re.findall(r'key=(\d+) sample=(\S+)', mapping):
        layer = int(re.search(r'_Vel(\d+)', name)[1])
        # The first region for each layer is Meta's first-position fingering.
        keys.setdefault((int(key), layer), archive + '/ogg/' + name)
    return z, keys


@lru_cache(None)
def bank(voice):
    if voice == 'walk':
        return bank('upright')
    if voice == 'sweep':
        return bank('shaker')
    files = sorted((RAW / voice).glob('*.wav'))
    if not files:
        raise FileNotFoundError(f'{voice}: run Instrumente.py once before bouncing music')
    if voice in KIT:
        return dict(enumerate(files))
    roots = {}
    for p in files:
        note, octave = re.search(r'(?:^|_)([A-Ga-g][#b]?)(\d)_', p.name).groups()
        key = 12 * (int(octave) + {'electric': 0, 'harp': 1}.get(voice, 2)) + pc(note)
        if (voice, key) in {('upright', 28), ('clarinet', 90)}:
            continue
        roots[key] = p
    return roots


def read_take(voice, key, layer):
    if voice in MAKERS:
        z, mapping = meta_archive(voice)
        path = io.BytesIO(z.read(mapping[key, layer]))
        root = key
    else:
        takes = bank(voice)
        root = min(takes, key=lambda a: abs(a-key))
        path = takes[root]
        if voice in ORCHESTRA and abs(root-key) > 6:
            raise ValueError(f'Outside sampled range: {voice} {key}')
    with sf.SoundFile(path) as f:
        rate = f.samplerate
        # The central pickup is used for the dry sound. All instruments are
        # seated together in one stereo acoustic space in the mix.
        x = f.read(int(rate * (6.4 if voice not in KIT or voice == 'cymbal' else 2.45)),
                   dtype='float32', always_2d=True)
    mid = x.mean(axis=1)
    if np.mean(mid**2) < .24 * np.mean(x**2):
        mid = x[:, np.argmax(np.mean(x**2, axis=0))]
    if rate != SR:
        mid = signal.resample_poly(mid, SR, rate)
    if voice in KIT:
        return mid
    cents = {('electric', 28): 19, ('upright', 45): 10, ('upright', 38): 9,
             ('upright', 36): 8, ('upright', 59): -9}.get((voice, root), -7 if voice == 'harp' else 0)
    if voice == 'walk':
        # The pizzicato attack is slightly sharp in some positions. Tune for
        # the first half-second, the usable length of a walking quarter note.
        cents = {30:-12,31:-18,36:-5,38:6,42:-16,44:-37,45:34,56:-6,59:-11}.get(root, 0)
    if voice in ('nylon','arch') and root >= 62:
        cents = -27 if root == 74 and layer == 2 else -9
    elif voice == 'steel':
        cents = 11 if (root, layer) in ((55,1),(60,2)) else 4
    ratio = 2 ** ((key - root - .01*cents)/12)
    if ratio == 1:
        return mid
    # Cubic interpolation only within one sampled zone, after band-limiting.
    if ratio > 1:
        mid = signal.sosfilt(signal.butter(5, .95/ratio, output='sos').astype('f'), mid)
    t = np.arange(0, len(mid)-3, ratio)
    i = t.astype(np.int32)
    a = (t-i).astype('f')
    p0, p1, p2, p3 = (mid[i+j] for j in range(4))
    return p1 + .5*a*((p2-p0) + a*((2*p0-5*p1+4*p2-p3) + a*(3*(p1-p2)+p3-p0)))


def synthesise(voice, key, layer):
    duration = 2 if voice in ('sub', 'pulse') else 5.3
    t = np.arange(round(duration * SR), dtype='f')/SR
    freq = hz(key)
    phase = (TAU * freq) * t
    intensity = layer / 3.
    if voice in ('rhodes', 'wurl'):
        # The tine and tone bar ring for different lengths. Only a hard
        # strike brings the upper, slightly inharmonic partials forward.
        bite = np.exp(-t*8) * intensity
        p = phase + (.54*bite + .105)*np.sin(2.0027*phase)
        body = np.sin(p) + .21*np.sin(2.*phase+.3) + .09*np.sin(3.005*phase)
        bell = bite*(.25*np.sin(5.016*phase)+.12*np.sin(7.31*phase))
        if voice == 'wurl':
            body = np.tanh(body*1.67+.26*np.sin(phase*4)) * np.exp(-t*.55)
        return (body + bell) * (1.-np.exp(-t*370)) * np.exp(-t*.71) * (.92+.08*np.sin(t*TAU*4.4))
    if voice == 'drawbar':
        p = phase + .34*np.sin(TAU*5.2*t)
        x = .55*np.sin(.5*p)+np.sin(p)+.37*np.sin(1.5*p)+.40*np.sin(2*p)+.11*np.sin(3*p)
        return np.tanh(x) * (1.-np.exp(-t*105)) * (.88+.12*np.sin(t*TAU*5.2))
    if voice in ('sub', 'pulse'):
        # A plucked low-pass envelope on each bass attack.
        p = phase + .55*(1.-np.exp(-64*t))
        x = np.sin(p) + .39*np.sin(2*p)
        y = sum(np.sin(n*p+.11*n)/n for n in range(3, 15))
        x += y*(.14+np.exp(-t*11)*(1.26 if voice == 'pulse' else .51))
        return np.tanh(x*1.45)*(1.-np.exp(-t*360)) * np.exp(-t*(1.2 if voice == 'pulse' else .4))
    slow = voice == 'velvet'
    lead = voice in ('mono', 'reed')
    glide = .012 if lead else .002
    carrier = phase - TAU*freq*glide*.044*(1-np.exp(-t/.044))
    vibrato = (.0035 if lead else .0012) * np.sin(t*TAU*5.15) * (1-np.exp(-t*5))
    carrier += vibrato * freq/5.15
    stereo_scale = .0032 if slow else .0019
    x = np.zeros_like(t)
    for detune, volume, offset in [(-1., .48, .57), (.13, 1., .13), (1., .45, .90)]:
        p = carrier * (1+detune*stereo_scale) + offset
        bright, warm = np.zeros_like(t), np.zeros_like(t)
        for h in range(1, min(22, int(14500/freq))+1):
            partial = np.sin(p*h)
            if voice in ('reed', 'mono'):
                partial *= (1. if h%2 else .28) if voice == 'reed' else np.sin(np.pi*.39*h)
            bright += partial / h
            warm += partial / h**(1.55 if lead else 1.77)
        sweep = np.exp(-t * (1.25 if slow else 4.7)) * intensity
        x += volume*(warm + (bright-warm)*(.17+.85*sweep))
    a, d = {'velvet': (4.1,.13), 'reed': (67., .19), 'brass': (27., .96), 'glass': (119., 2.4),
            'poly': (72., 1.25), 'mono': (91., .29)}[voice]
    return np.tanh(x*.88)*(1-np.exp(-t*a))*np.exp(-t*d)


def brush_pass(key):
    # Sustain the grain of a brushed head with overlapping slices of a
    # recorded shaker stroke. Every sweep has a directional accent.
    x = read_take('shaker',key,1)
    x = filtered(x, 1030, 8730)
    width = min(len(x)//3,round(.041*SR))
    y = np.zeros(round(SR*1.35),dtype='f')
    window = np.hanning(width).astype('f')
    hot = int(np.argmax(uniform_filter1d(x*x,width)))
    for i,at in enumerate(range(0,len(y)-width,width//3)):
        cut = max(0,min(hot+((i*3989)%(width*2))-width-width//2,len(x)-width))
        grain = x[cut:cut+width]
        y[at:at+width] += window*(grain if i%2 else grain[::-1])
    power = np.sqrt(np.maximum(0,uniform_filter1d(y*y,round(.036*SR))))
    return y / np.maximum(power,.29*power.max())


@lru_cache(maxsize=138)
def sample(voice, key, layer):
    if voice in SYNTH:
        x = synthesise(voice, key, layer)
    elif voice == 'sweep':
        x = brush_pass(key)
    else:
        x = read_take(voice, key, layer)
    low, high, _, level = TONE[voice]
    x = filtered(x.astype('f'), low, high)
    special = voice == 'cymbal' and key == 0
    # Keep the bow/air transient, dropping only prepended studio silence.
    frame = max(1, int(SR*.005))
    env = np.sqrt(np.mean(x[:len(x)//frame*frame].reshape(-1,frame)**2, axis=1))
    onset = max(0, np.argmax(env > .078*env.max())-1)
    if not special and voice not in SYNTH:
        x = x[frame*onset:]
        env = env[onset:]
    is_drum = voice in KIT
    size = 8 if is_drum else 25
    loudness = np.sqrt(uniform_filter1d(env*env, size, mode='constant').clip(0))
    ref = max(loudness) if is_drum else max(loudness[:240])*.74 + max(loudness)*.26
    if not ref > 0:
        raise ValueError(f'Empty take {voice} {key}')
    x *= level/ref
    if voice == 'trombone':
        # The source player swells over several beats. Short ensemble
        # accents need the already vibrating air column behind the attack.
        target = np.argmax(uniform_filter1d(env, 15)[:380] > .63*max(env[:380]))
        x = x[max(0,target-11)*frame:]
        pre = .043
    elif voice in SUSTAINS:
        # Put the perceptual centre of a bowed attack on the beat.
        pre = min(np.argmax(env[:210] > .50*max(env[:210]))*.005, .125)
    else:
        pre = 0 if voice in SYNTH else min(.012, np.argmax(env > .29*max(env))*.005)
    return x, pre


def take(voice, key, length, velocity, variant, melodic=False):
    if voice in KIT:
        key = variant % len(bank(voice))
    if voice in MAKERS:
        limits = {'felt': (.59,), 'arch': (.69,), 'piano': (.39, .76, .985), 'nylon': (.63, .93), 'steel': (.59, .93)}
        layer = 1+sum(velocity > v for v in limits[voice])
    elif voice in SYNTH:
        layer = 2 if velocity < .73 else 3
    else:
        layer = 1
    x, pre = sample(voice, key, layer)
    tail = TONE[voice][2]
    bowed = melodic and voice in ('violin','cello')
    if bowed:
        # Long section chords swell in from the recorded bow attack. A solo
        # line changes pitch on an already moving bow. Enter on the sustained
        # part of the take so fast notes don't disappear into its slow attack.
        n = SR//100
        frames = x[:n*130].reshape(-1,n)
        energy = uniform_filter1d(np.mean(frames**2,axis=1),9)
        body = max(95 if voice=='violin' else 12,int(np.argmax(energy > .36*max(energy))))
        x = x[max(0,body-10)*n:]
        pre = .091
        tail = min(.225, .094+.145*length)
    # Tongue phrase entrances. Join slurred notes closer to the body of
    # the reed or brass, so a quick line does not re-attack on each eighth.
    slur = melodic and voice in WINDS and variant < 0
    if slur:
        start = round((pre + .052)*SR)
        x, pre = x[start:], .019
        tail = min(tail,.049)
    n = min(len(x), max(round((pre+length+tail)*SR), 100))
    y = x[:n].copy()
    edge = min(n//3, round(SR*(.087 if bowed else .027 if slur else .006 if voice in SUSTAINS else .001)))
    if voice == 'trombone' and not slur:
        edge = min(n//3, round(.067*SR))
    if bowed:
        y *= .85
    y[:edge] *= np.linspace(0, 1, edge, dtype='f')**2
    end = min(n-edge-1, round(tail*SR))
    y[-end:] *= .5+.5*np.cos(np.linspace(0, np.pi, end, dtype='f'))
    if voice == 'sweep':
        phase = np.linspace(0,1,n,dtype='f')
        if variant % 2:
            phase = 1.-phase
        y *= np.maximum(0,np.sin(np.pi*phase))**.64 * (1.-.52*phase)
    if voice == 'vibes':
        # A slow motor on the resonators. The offset follows the bar length.
        t = np.arange(n,dtype='f')/SR
        y *= .965 + .035*np.cos(t*TAU*3.65 + key*.3)
    if voice in SUSTAINS and length > .40:
        # Phrase the held tone towards its midpoint and breathe out.
        y *= np.interp(np.arange(n), [0, n*.21, n*.57, n], [.80,.95,1.05,.68]).astype('f')
    return y, pre
