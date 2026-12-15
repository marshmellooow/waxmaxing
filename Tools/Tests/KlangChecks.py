"""Digital checks for WaxMaxing's sound bank. Never opens an output device."""
import argparse
import csv
from pathlib import Path
import subprocess
import wave
import numpy as np

ROOT = Path(__file__).resolve().parents[2]
RES = ROOT / 'Assets/WaxMaxing/Resources'
LOOPS = {'machine','traction','shaving','cavern','glide','jet','factory','wing','dunes','runner','metallstrom','wachsstrom'}


def samples(path):
    if path.suffix=='.ogg':
        data = subprocess.run(['ffmpeg','-nostdin','-v','error','-threads','1','-i',str(path),'-f','f32le',
                               '-ar','32000','-ac','2','pipe:1'], check=True, stdout=subprocess.PIPE).stdout
        return 32000,np.frombuffer(data,dtype='<f4').reshape(-1,2)
    with wave.open(str(path),'rb') as f:
        assert f.getsampwidth()==2, path
        return f.getframerate(), np.frombuffer(f.readframes(f.getnframes()),dtype='<i2').reshape(-1,f.getnchannels())/32768.


def db(value):
    return round(20*np.log10(max(1.e-7,value)),2)


def analyse(path):
    rate,x=samples(path)
    assert np.isfinite(x).all()
    width=rate//20
    # Maximum 50 ms RMS, every 10 ms. Tails and leading silence cannot hide a loud strike.
    p=np.cumsum(np.r_[0,np.mean(x*x,axis=1)],dtype=np.float64)
    loud=db(np.sqrt(max((p[width::width//5]-p[:-width:width//5])/width)))
    y=x.mean(axis=1)
    # Narrow band energy: high, steady single tones in short effects often
    # resemble a desktop alert. Measure the strongest 50 ms frame above 300 Hz.
    frames=np.lib.stride_tricks.sliding_window_view(y,width)[::width//2 if path.suffix=='.wav' else rate//2]
    bins=np.fft.rfftfreq(width,1/rate)
    power=abs(np.fft.rfft(frames*np.hanning(width),axis=1))**2
    energy=power.sum(axis=1)
    active=energy>energy.max()*.08
    spikes=power[:,(bins>=300)&(bins<3400)].max(axis=1)/np.maximum(energy,1e-10)
    step=np.sqrt(np.mean(np.diff(x,axis=0)**2))
    edge=np.max(abs(x[0]-x[-1]))/max(step,1e-8)
    return dict(name=path.stem,folder=path.parent.name,seconds=round(len(x)/rate,4),hz=rate,channels=x.shape[1],
                peak=db(np.max(abs(x))),rms=db(np.sqrt(np.mean(x*x))),max50=loud,
                tone=round(100*np.mean(spikes[active]),1),air=round(100*power[:,bins>4000].sum()/energy.sum(),2),
                seam=round(edge,2),dc=round(abs(x.mean(axis=0)).max(),6))


def run():
    cli=argparse.ArgumentParser()
    cli.add_argument('--root',type=Path,default=RES)
    cli.add_argument('--out',type=Path,required=True)
    cli.add_argument('--sfx-only',action='store_true')
    cli.add_argument('--baseline',action='store_true')
    a=cli.parse_args()
    files=sorted((a.root/'Werkklang').glob('*.wav'))+sorted((a.root/'Abbau').glob('*.wav'))
    if not a.sfx_only:
        files+=sorted((a.root/'Werksradio').glob('*.ogg'))
    rows=[analyse(f) for f in files]
    a.out.parent.mkdir(parents=True,exist_ok=True)
    with a.out.open('w',encoding='utf-8',newline='') as out:
        c=csv.DictWriter(out,fieldnames=list(rows[0]))
        c.writeheader()
        c.writerows(rows)
    for folder in ('Werkklang','Abbau','Werksradio'):
        group=[r for r in rows if r['folder']==folder]
        if not group: continue
        print(folder,len(group),'peak max',max(r['peak'] for r in group),'max50 median',round(np.median([r['max50'] for r in group]),1),
              'highest tone shares',', '.join(r['name']+' '+str(r['tone'])+'%' for r in sorted(group,key=lambda r:-r['tone'])[:7]))
    if a.baseline: return
    expected={'Wachskontakt %d-%d'%(i,j) for i in range(6) for j in range(6)}
    assert {r['name'] for r in rows if r['folder']=='Abbau'}==expected
    assert len([r for r in rows if r['folder']=='Werkklang'])>=141
    if not a.sfx_only:
        assert len([r for r in rows if r['folder']=='Werksradio'])==25
    guids=set()
    for f,row in zip(files,rows):
        meta=Path(str(f)+'.meta').read_text(encoding='utf-8-sig')
        guid=next(line[6:].strip() for line in meta.splitlines() if line.startswith('guid: '))
        assert guid not in guids and len(guid)==32, f
        guids.add(guid)
        assert -46<row['max50']<-13 and -45<row['peak']<-5, row
        assert row['dc']<.001, row
        # Guard against the previous two-note warnings, high-pitched mouse
        # feedback and continuous coin notifications returning on re-export.
        if row['name'].rstrip('0123456789') in {
            'chain','hard','full','mint','sample','ready','bloom','hover','button','count','tick','order','race',
            'chord','find','study','aufstieg','fundsignal','melli','fips','rosi','luma','upgrade','mulde','gear','selector','boost'}:
            assert row['tone']<16, row
        if row['name'] in LOOPS:
            assert row['seam']<3, row
        elif f.suffix=='.wav':
            x=samples(f)[1]
            assert abs(x[0]).max()<.0001 and abs(x[-1]).max()<.0001, row
        else:
            assert row['channels']==2 and row['seconds']>=80, row
    print('PASS',len(files),'silent file checks')


if __name__=='__main__':
    run()
