"""Check the downloadable game album, the quiet MP3 collection and the sampler without playback."""
from pathlib import Path
import csv
import hashlib
import json
import re
import subprocess
from zipfile import ZipFile

ROOT = Path(__file__).resolve().parents[2]
REPORT = ROOT / 'Reports/Lichtspiel-PT05c'
COVER = ROOT / 'Assets/WaxMaxing/Resources/Werksradio/Spaetschicht.png'
CREDITS = ROOT / 'Dokumentation/Lizenzen/Musik.txt'


def mp3(path):
    info = json.loads(subprocess.check_output([
        'ffprobe','-v','error','-show_entries',
        'stream=codec_name,width,height,sample_rate,channels:format=duration:format_tags=title,artist,genre,track,album',
        '-of','json',str(path)]))
    audio,art = info['streams']
    assert audio['codec_name']=='mp3' and audio['sample_rate']=='44100' and audio['channels']==2, path
    assert art['codec_name']=='mjpeg' and art['width']==art['height']>=500, path
    # Decode the entire stream and measure true peak, including the MP3 synthesis filter.
    log = subprocess.run(['ffmpeg','-nostdin','-hide_banner','-nostats','-xerror','-threads','1',
                          '-i',str(path),'-map','0:a:0','-filter_threads','1',
                          '-af','ebur128=framelog=verbose:peak=true','-f','null','-'],
                         stderr=subprocess.PIPE,check=True).stderr.decode(errors='replace')
    loud = float(re.search(r'I:\s+(-?[0-9.]+) LUFS',log)[1])
    peak = float(re.search(r'Peak:\s+(-?[0-9.]+) dBFS',log)[1])
    assert -34 < loud < -29 and peak < -15, (path,loud,peak)
    print(path.name,loud,'LUFS',peak,'dBTP',flush=True)
    return info['format']['tags'], float(info['format']['duration'])


def verify_album(rows, portable):
    name, directory = ('Spaetschicht','Spätschicht/') if portable else ('Werksradio','Werksradio/')
    with ZipFile(REPORT/('WaxMaxing-'+name+'.zip')) as z:
        assert z.testzip() is None
        assert len(z.namelist()) == len(set(z.namelist())) == len(rows)+6
        assert z.read(directory+'Mitwirkende.txt') == CREDITS.read_bytes()
        assert z.read(directory+'cover.png') == COVER.read_bytes()
        order = []
        for number,r in enumerate(rows,1):
            extension = 'mp3' if portable else 'wav' if r['track']=='sunrise' else 'ogg'
            song = f"{number:02d} - {r['title']}.{extension}"
            raw = z.read(directory+song)
            if portable:
                base = {'Magnetband':'Bernstein-auf-Band','NachAcht':'Bernstein-nach-acht'}.get(r['track'],r['track'])
                path = REPORT/(base+'.mp3')
                assert raw==path.read_bytes(), path
                tag,secs = mp3(path)
                assert abs(secs-float(r['seconds']))<.10
                assert tag['title']==r['title'] and tag['album']=='Spätschicht' and tag['artist']=='WaxMaxing Werksradio'
                assert tag['genre']==r['station'] and tag['track']==f'{number:02d}/12'
            else:
                assert hashlib.sha256(raw).hexdigest()==r['sha256']
            order.append((r,song))
        for stem in ('Lo-Fi','Jazz',directory[:-1]):
            actual = z.read(directory+stem+'.m3u8').decode('utf-8-sig').splitlines()
            expected = ['#EXTM3U']
            for row,filename in order:
                if stem!=directory[:-1] and row['station']!=stem:
                    continue
                expected += [f"#EXTINF:{round(float(row['seconds']))},{row['station']} - {row['title']}",filename]
            assert actual==expected and len(actual)>1,stem
        print(name,len(rows),'titles and three playlists match',flush=True)


def main():
    with (REPORT/'Musik.csv').open(encoding='utf-8-sig') as f:
        scores = list(csv.DictReader(f))
    edition = [r for r in scores if r['station'] in ('Lo-Fi','Jazz')]
    assert (len(edition),len(scores))==(12,26)
    verify_album(scores,False)
    verify_album(edition,True)
    _,duration = mp3(REPORT/'Hoerprobe.mp3')
    assert abs(duration-75.2)<.3
    _,duration = mp3(REPORT/'Bernstein-am-Fenster.mp3')
    assert abs(duration-141.79)<.1
    print('PASS two albums, six playlists and 14 quiet MP3s')


if __name__=='__main__':
    main()
