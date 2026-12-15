"""Offline checks for the PT05c score. No playback device, user prefs or game required."""
import argparse
import csv
from hashlib import sha256
from pathlib import Path
import re
import subprocess
import sys
import numpy as np
import soundfile as sf

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT / 'Tools/Art/Werksmusik'))
from Instrumente import RADIO
from Klang import SR
from Partitur import arrange
from Programm import (RADIO_SET, SCORES, STATIONS, BERNSTEIN, EILSCHICHT, SUNRISE,
                      CATALOG, catalog, running_orders, BAND, EIGHT, MORNING)
from Regie import rms, db


def check_phrase(song):
    events = arrange(song)
    solos = []
    for i, note in enumerate(events):
        if note.bus != 'lead':
            continue
        solos.append(note.key)
        # Allow passing tones and extended chords. A literal adjacent key
        # grinding against the top line for most of a beat is worth reviewing.
        for other in events[max(0,i-60):i+60]:
            if other.bus in ('lead','bass','drums') or abs(note.key-other.key)!=1:
                continue
            overlap = min(note.start+note.length,other.start+other.length)-max(note.start,other.start)
            if overlap*song.bpm/60 > .57:
                raise ValueError(f'{song.code} {note.start:.2f}s: {note.voice} {note.key}, {other.voice} {other.key}')
    if song in RADIO_SET:
        assert len(song.phrases)>=4 and len(set(solos))>=9, song.code
        # There must be a returning, recognisable melodic phrase, and the
        # orchestration or lead must change on its return.
        assert any(p.phrase==q.phrase and (p.solo,p.band)!=(q.solo,q.band)
                   for i,p in enumerate(song.parts) for q in song.parts[i+1:]),song.code
    return tuple(solos)


def measure(path):
    probe = subprocess.run(['ffmpeg','-hide_banner','-nostats','-nostdin','-threads','1','-i',str(path),
                            '-filter_threads','1','-af','ebur128=framelog=verbose:peak=true','-f','null','-'],
                           stderr=subprocess.PIPE,check=True)
    data = probe.stderr.decode(errors='replace')
    loud = float(re.search(r'\bI:\s+(-?\d+\.\d+) LUFS',data)[1])
    true_peak = float(re.search(r'Peak:\s+(-?\d+\.\d+) dBFS',data)[1])
    return loud,true_peak


def meter(song, path, intro, release):
    x, rate = sf.read(path, dtype='float32',always_2d=True)
    assert rate==(32000 if song is SUNRISE else SR), path
    assert x.shape==(round(song.duration()*rate),2), (path, x.shape)
    assert np.isfinite(x).all() and np.max(np.abs(x.mean(axis=0)))<.001, path
    loud,peak = measure(path)
    assert -21.7<=loud<=-20.1 and peak< -5., (path,loud,peak)
    mono = x.mean(axis=1)
    loss = db(rms(mono))-db(rms(x))
    assert -1.6<loss<-.002, (path,loss)
    # First note, and the quiet final release both survive the conversion.
    assert db(rms(x[:rate//2]))> -45, path
    assert db(rms(x[-rate//25:]))< -52, path
    width = rate//4
    chunks = x[:len(x)//width*width].reshape(-1,width,2)
    quarters = np.sqrt(np.mean(chunks**2,axis=(1,2)))
    quiet = db(np.quantile(quarters,.10))
    strong = db(np.quantile(quarters,.90))
    if song in RADIO_SET:
        intro[song.code] = x[:round(1.91*SR)].copy()
        release[song.code] = x[-round(1.91*SR):].copy()
        assert 3.0<strong-quiet<22, (path,strong-quiet)
        assert np.min(np.convolve(quarters[1:-8]**2,np.ones(6)/6,'valid')) > 1e-6, path
    return dict(track=song.code,station=song.station,title=song.title,bpm=song.bpm,
                seconds=round(len(x)/rate,4),rate=rate,LUFS=loud,dBTP=peak,monoLoss=round(loss,2),
                spread=round(strong-quiet,2),sha256=sha256(path.read_bytes()).hexdigest())


def handoffs(intro,release):
    lists = running_orders()
    assert [len(row) for row in lists]==[3,3,3,3,6,6,21,24]
    for cycle in lists[-2:]:
        assert len(set(s.code for s in cycle))==len(cycle)
        entrances = [i for i,s in enumerate(cycle) if s in (BAND, EIGHT, BERNSTEIN)]
        assert len(entrances)==3
        assert min(b-a for a,b in zip(entrances,entrances[1:]+[len(cycle)]))>=6
        assert all(a.station!=b.station for a,b in zip(cycle,cycle[1:]+cycle[:1]))
    pairs = {(a.code,b.code) for order in lists for a,b in zip(order,order[1:]+order[:1])}
    assert len(pairs)==51
    n = round(SR*1.91)
    t = np.clip(np.arange(n)/(SR*1.44),0.,1.)
    angle = (1-(1-t)**3)*np.pi/2
    new,old = np.sin(angle)[:,None],np.cos(angle)[:,None]
    assert np.allclose(old*old+new*new,1)
    maximum = -100.
    for a,b in sorted(pairs):
        previous,coming = release[a]*old, intro[b]*new
        mix = previous+coming
        # By the time the new melody is established only reverb may remain.
        assert db(rms(previous[int(.34*SR):])) < -40, (a,b)
        assert db(rms(coming[:int(.57*SR)])) > -44, (a,b)
        maximum = max(maximum,db(np.abs(mix).max()))
    assert maximum < -5.0
    print(len(pairs),'station transitions, highest mixed sample',round(maximum,2),'dBFS')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out',type=Path,required=True)
    parser.add_argument('--stamp',action='store_true',help='Update the checked build manifest after a full successful print')
    args = parser.parse_args()
    assert CATALOG.read_text(encoding='utf-8-sig')==catalog(), 'Regenerate Werksprogramm.cs from Programm.py'
    assert STATIONS[3][0].station=='Kanal 108'
    receiver=(ROOT/'Assets/WaxMaxing/Play/WorkshopReceiver.cs').read_text(encoding='utf-8-sig')
    assert 'ReleaseSeconds=1.91f,BlendSeconds=1.44f' in receiver
    assert {p.stem for p in RADIO.glob('*.ogg')}=={s.code for s in SCORES if s is not SUNRISE}
    assert abs(EILSCHICHT.duration()-90)<1.e-6 and abs(SUNRISE.duration()-9.78)<1.e-6
    assert abs(next(t for p,t in EILSCHICHT.timing() if p.phrase=='Sprung')-30)<1.e-6
    intro,release,melody,rows = {},{},{},[]
    for song in SCORES:
        melody[song.code] = check_phrase(song)
        if song is SUNRISE:
            path = RADIO.parent/'Werkklang/sunrise.wav'
        else:
            if song is EILSCHICHT:
                assert '"Werksradio/Eilschicht"' in receiver
            path = RADIO/(song.code+'.ogg')
            assert 'loadType: 2' in Path(str(path)+'.meta').read_text()
        rows.append(meter(song,path,intro,release))
        print(song.code,rows[-1]['LUFS'],'LUFS',rows[-1]['dBTP'],'dBTP', flush=True)
    assert len({melody[s.code][:16] for s in RADIO_SET})==24
    motif = melody[BERNSTEIN.code][:7]
    assert BAND.bpm < BERNSTEIN.bpm < EIGHT.bpm
    for theme in (BAND,EIGHT):
        tune = melody[theme.code]
        assert tune[:7]==motif and sum(tune[i:i+7]==motif for i in range(len(tune)))>=2
    reprise = melody[MORNING.code]
    assert any(reprise[i:i+7]==motif for i in range(len(reprise)))
    sprint = melody[EILSCHICHT.code]
    assert sum(sprint[i:i+7]==motif for i in range(len(sprint)))>=2
    assert melody[SUNRISE.code][:7]==motif
    handoffs(intro,release)
    args.out.parent.mkdir(parents=True,exist_ok=True)
    with args.out.open('w',encoding='utf-8-sig',newline='') as f:
        writer=csv.DictWriter(f,fieldnames=rows[0])
        writer.writeheader()
        writer.writerows(rows)
    if args.stamp:
        manifest = ROOT / 'Tools/Art/Werksmusik/Drucke.sha256'
        files = ['Werkklang/sunrise.wav' if row['track']=='sunrise' else 'Werksradio/'+row['track']+'.ogg'
                 for row in rows]
        manifest.write_text(''.join(f"{r['sha256']}  {f}\n" for r,f in zip(rows,files)),
                            encoding='utf-8',newline='\n')
    print('PASS',len(rows),'scores. Radio only',round(sum(r['seconds'] for r in rows[:-2]),2),'seconds.')


if __name__=='__main__':
    main()
