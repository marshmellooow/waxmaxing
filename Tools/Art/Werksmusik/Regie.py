"""Stereo print, short early reflections, a stereo hall and gentle bus control."""
import math
import re
import subprocess

import numpy as np
from scipy import signal
from scipy.ndimage import maximum_filter1d, uniform_filter1d

from Klang import SR, filtered, take, sample
from Partitur import arrange
from Instrumente import CACHE

# Faders, room sends. Lead and reply are written separately to make it
# possible to inspect the balance without a sound card or a running game.
BUS = {
    'bass': (1.04, .042), 'drums': (1.32, .20), 'guitar': (1.37, .42),
    'keys': (1.11, .47), 'pad': (1.21, .58), 'reply': (1., .62), 'lead': (.925, .49),
}
DREAM = {'ice','blue','waves','launch'}
ELECTRONIC = {'disco','drive','waves'}


def db(value):
    return float(20*np.log10(max(1.e-9, value)))


def rms(x):
    return float(np.sqrt(np.mean(np.square(x), dtype='float64')))


def hall(x, length):
    """Two decorrelated impulse responses. No circular echo across song ends."""
    n = round(SR*length)
    t = np.arange(n, dtype='f')/SR
    # Noise only models the distribution of reflections in a diffuse room.
    noise = np.random.default_rng(55114)
    out = np.zeros_like(x)
    for i in range(2):
        response = noise.standard_normal(n, dtype='f')
        response *= np.minimum(1, np.maximum(0,(t-.022)*31))*np.exp((-6.88/length)*t)
        response = filtered(response, 162, 6620)
        response *= .47/np.linalg.norm(response)
        for delay, gain in ((.014,.29),(.025,.206),(.039,-.18),(.052,.13),(.088,-.09)):
            response[round(SR*delay*(1+.147*i))] += gain
        inlet = x[:,i]*.70+x[:,1-i]*.30
        out[:,i] = signal.oaconvolve(inlet, response)[:len(x)]
    return out


def delay(x, beat):
    wet = filtered(x, 290, 4670)
    # Dotted eighths. The delayed answer stays clear of the main voice.
    for count, amount in enumerate((.157, .092, .051, .028), 1):
        n = round(beat*.75*SR*count)
        x[n:] += amount*wet[:-n, ::(-1 if count%2 else 1)]


def blocks(x, width=.01):
    size = int(SR*width)
    return x[:len(x)//size*size].reshape(-1, size, 2)


def envelope(x, width=.01):
    return np.sqrt(np.mean(blocks(x, width)**2, axis=(1,2)))


def ride(x, gains):
    # Interpolate gain on the sample grid in small chunks.
    anchors = (np.arange(len(gains))+.5)*int(SR*.01)
    for i in range(0, len(x), 2*SR):
        y = x[i:i+2*SR]
        y *= np.interp(np.arange(i,i+len(y)), anchors, gains).astype('f')[:,None]


def tape_print(x, song):
    """Gentle common speed drift on the music bed, independent of drums."""
    # Keep both channels on the same capstan. Below four cents of pitch
    # drift. A second, much smaller component follows the pinch roller.
    slow = .00043 if song.style in ('dust','puddle','ink') else .00027
    y = np.empty_like(x)
    for start in range(0,len(x),SR*2):
        k = np.arange(start,min(start+SR*2,len(x)))
        t = k/SR
        offset = slow*np.sin(2.49*t+.3) + .000137*np.sin(5.33*t) + .000014*np.sin(31.3*t)
        p = np.clip(k+SR*offset,0,len(x)-2)
        i = p.astype(np.int32)
        f = (p-i).astype('f')[:,None]
        y[k] = x[i]*(1.-f)+x[i+1]*f
    # Roll away hard transients before the print amplifier. No layer of
    # continuous hiss, vinyl clicks or environmental samples over the music.
    y = filtered(y, 48, 6270 if song.style in ('wagon','honey') else 5280, order=3)
    return y*.39 + 1.24*np.tanh(y*.53)


def pocket(events, n):
    # A kick makes a small space in the keyboard part. Compress by at most
    # 1.6 dB, with a rounded onset and release instead of a hard volume step.
    g = np.ones(n,dtype='f')
    t = np.arange(round(SR*.29),dtype='f')/SR
    for hit in events:
        if hit.voice != 'kick':
            continue
        i = max(0,round(SR*hit.start))
        p = 1.-min(.265,.294*hit.gain)*(1-np.exp(-t*158))*np.exp(-t*13)
        g[i:i+len(t)] = np.minimum(g[i:i+len(t)],p[:n-i])
    return g


def stereo(song, events, stems=None):
    n = round(song.duration()*SR)
    dry = np.zeros((n, 2), dtype='f')
    room = np.zeros_like(dry)
    stats = {}
    tape, club = song.station=='Lo-Fi', song.station=='Jazz'
    if tape:
        pump = pocket(events,n)
        instruments = np.zeros_like(dry)
    for bus, (level, send) in BUS.items():
        subset = sorted([e for e in events if e.bus == bus], key=lambda e:(e.voice,e.key,e.variant,e.velocity))
        if not subset:
            continue
        track = np.zeros_like(dry)
        for event in subset:
            x, ahead = take(event.voice, event.key, event.length, event.velocity, event.variant,
                            melodic=bus in ('lead','reply'))
            i = round((event.start-ahead)*SR)
            if i < 0:
                x = x[-i:]
                i = 0
            x = x[:len(track)-i]
            gain = event.gain*level
            pan = event.pan
            track[i:i+len(x),0] += x * (gain * math.sqrt(1.-pan))
            track[i:i+len(x),1] += x * (gain * math.sqrt(1.+pan))
        if bus == 'bass':
            track = filtered(track, 34, 2890)
            # A quiet, saturated copy keeps bass lines legible on small speakers.
            track = .79*track + .18*np.tanh(track*2)
        elif bus == 'drums':
            track = 2.5*np.tanh(track*.43)
        elif bus in ('lead','reply') and (song.style in ELECTRONIC or song.style == 'rain'):
            delay(track,60/song.bpm)
        elif bus == 'pad' and song.style in ELECTRONIC:
            wave = np.arange(n, dtype='f')*(song.bpm/60/SR)
            track *= (.72+.28*np.minimum(1., (wave%1)*3.2))[:,None]
        if tape:
            if bus in ('keys','pad','guitar'):
                track *= pump[:,None]
            if bus == 'drums':
                track = filtered(track, 34, 7850, order=3)
                track *= 1.07
                send *= .46
            if bus == 'reply':
                delay(track,60/song.bpm)
        if club and bus=='drums':
            track = filtered(track,42,12850)
            send *= .72
        if not np.isfinite(track).all():
            raise ValueError(f'Invalid samples in {song.code} / {bus}')
        stats[bus] = round(db(rms(track)),1)
        if stems:
            import soundfile as sf
            stems.mkdir(parents=True, exist_ok=True)
            sf.write(stems / (bus+'.wav'), track, SR, subtype='FLOAT')
        if tape and bus not in ('drums','bass'):
            instruments += track
        else:
            dry += track
        room += track*send
        del track
    if tape:
        dry += tape_print(instruments,song)
        del instruments, pump
    wet = hall(room, song.room)
    del room
    if tape:
        wet = filtered(wet, 208, 4670)
    dry += wet * (.97 if song.style in DREAM else .64 if club else .73)
    del wet
    # A shaped final release leaves only quiet resonance during the radio handoff.
    out = min(song.tail+.28, 2.85) if song.tail > 0 else (1.14 if song.code=='sunrise' else .72)
    fade = round(SR*out)
    dry[-fade:] *= (.5+.5*np.cos(np.linspace(0,np.pi,fade,dtype='f')))[:,None]
    dry[:760] *= np.linspace(0,1,760,dtype='f')[:,None]**2
    return dry,stats


def lufs(x):
    # EBU R128 integrated loudness with absolute and relative gating.
    result = subprocess.run(['ffmpeg','-hide_banner','-nostats','-threads','1','-f','f32le',
                             '-ar',str(SR),'-ac','2','-i','pipe:0','-filter_threads','1',
                             '-af','ebur128=framelog=verbose','-f','null','-'],
                            input=x.astype('<f4',copy=False).tobytes(),stderr=subprocess.PIPE,check=True)
    return float(re.search(rb'\bI:\s+(-?\d+\.\d+) LUFS',result.stderr)[1])


def master(x, target, tape=False):
    x = filtered(x, 29, 17300)
    # Broad, gentle presence and air above the warm upright and cello.
    # First-order shelves keep the cymbals clear at low playback levels.
    shelves = ((1120,.24),(4500,.09)) if tape else ((1720,.47),(6500,.29))
    for corner, lift in shelves:
        hi = signal.butter(1, corner, 'highpass', fs=SR, output='sos').astype('f')
        x += lift*signal.sosfilt(hi,x,axis=0)
    env = envelope(x)
    # Slow compression keeps the chorus larger than the verse without
    # making a kick or a strummed chord audibly turn down the rest of the band.
    local = np.sqrt(np.maximum(0,uniform_filter1d(env**2, 64)))
    crest = np.sqrt(np.maximum(0,uniform_filter1d(env**2, 5)))
    ref = np.quantile(local,.58)
    slow = (ref/np.maximum(ref,local))**.24
    fast = (1.78*ref/np.maximum(1.78*ref,maximum_filter1d(crest, 10)))**.68
    ride(x, slow*uniform_filter1d(fast,8))
    x *= 10**((target-lufs(x))/20)
    # Look ahead at short peaks. A soft knee only touches exceptional transients.
    peak = np.max(np.abs(blocks(x)),axis=(1,2))
    peak = maximum_filter1d(peak, 9)
    ride(x, uniform_filter1d(np.minimum(1.,.428/np.maximum(peak,.0001)),7))
    mask = np.abs(x) > .378
    x[mask] = np.sign(x[mask])*(.378+.069*np.tanh((np.abs(x[mask])-.378)/.069))
    return x


def bounce(song, folder, stems=False):
    events = arrange(song)
    folder.mkdir(exist_ok=True, parents=True)
    finale = song.code == 'sunrise'
    target = -20.55 if finale else -21.25 if song.station in ('Nachtschicht','Lo-Fi') else -20.8
    print(f'{song.code} {song.duration():.2f}s {len(events)} notes',flush=True)
    x,stats = stereo(song, events, CACHE/'Stems'/song.code if stems else None)
    sample.cache_clear()
    x = master(x, target, song.station=='Lo-Fi')
    print('  dry dB', stats, 'master', round(db(rms(x)),2),'rms',round(db(np.max(np.abs(x))),2),'peak',flush=True)
    args = ['ffmpeg','-y','-loglevel','error','-threads','1','-f','f32le',
            '-ar', str(SR),'-ac','2','-i','pipe:0','-filter_threads','1']
    if finale:
        # Keep the finale locked to the existing lift engine down to the last sample.
        args += ['-ar','32000','-c:a','pcm_s16le']
    else:
        args += ['-c:a','libvorbis','-q:a','6']
    for k,v in [('title',song.title),('artist','WaxMaxing Werksradio'),('album','Lichtspiel'),
                ('genre',song.station),('BPM',str(song.bpm))]:
        args += ['-metadata',k+'='+v]
    dst = folder/(song.code + ('.wav' if finale else '.ogg'))
    args += ['-threads','1','-fflags','+bitexact',str(dst)]
    subprocess.run(args,input=x.astype('<f4',copy=False).tobytes(),check=True)
    return dst
