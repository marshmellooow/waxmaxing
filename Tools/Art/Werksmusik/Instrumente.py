"""Fetch only the CC0 instrument takes used by the offline session. No audio device."""
import hashlib
import http.client
import json
from pathlib import Path
import re
import subprocess
import time
from urllib.parse import quote

ROOT = Path(__file__).resolve().parents[3]
CACHE = ROOT / 'Library/WaxStudio'
RAW = CACHE / 'raw'
RADIO = ROOT / 'Assets/WaxMaxing/Resources/Werksradio'
META = {
    'piano': '6a021b55cb2dcb0c4a2909cf8350d466b723e56eae44d1e5d9f41b31d6639b58',
    'nylon-guitar': '2ff8f6296cfdb1a98f67116c5091a4f9f01c0c46ac538dd1c5756acc8b76889b',
    'steel-guitar': 'a06baf193497ba36f20ccb67018e9f106155ad5e4f81d8a672530498038f68ed',
}
# Pinned upstream git trees. Sample names are never executed or unpacked.
LIBRARIES = {
    'vsco': ('sgossner/VSCO-2-CE', '440300901dfe9275fd84e0b7763af1f8443ae62e'),
    'vcsl': ('sgossner/VCSL', 'c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e'),
    'growlybass': ('sfzinstruments/karoryfer.growlybass', '4f483268fc66b5a6d5781d421c0d11b8d08d3fc6'),
    'gogodze-phu-vol-ii': ('sfzinstruments/karoryfer.gogodze-phu-vol-ii', '69a0274cdc39c99c3098cde1bc3789690de86d62'),
}
# Instrument, directory and filename. One note per sampled region plus alternate
# strokes for the kit. No phrases, backing tracks, drum loops or game effects.
TAKES = {
    'vsco': {
        'violin': r'Violin Section/susVib/.+_v1',
        'cello': r'Cello Section/susvib/.+_v1_1',
        'upright': r'Solo Contrabass/Pizz/.+_v1_rr1',
        'horn': r'F Horn/sus/.+_v2_1',
        'clarinet': r'Clarinet/susLong/.+_v2_rr1_sum',
        'flute': r'Flute/susvib/.+_v1_1',
        'trumpet': r'Trumpet/susvib/.+_v1_rr1',
        'trombone': r'Tenor Trombone/vib/.+_v1_1',
        'muted': r'Trumpet/harmonM-sus/.+_v1_rr1',
        'harp': r'Harp/KSHarp_[A-G][2345]_mf',
    },
    'vcsl': {
        'ride': r'Suspended Cymbal 2/susCymb2_hit_(bell_p1|stick_pp1|stick_mp1)',
        'cross': r'Snare Drum, Modern 3/Snare4_Xstick_v2_rr[12]_Mid',
        'vibes': r'Vibraphone/Soft Mallets/Vibes_soft_[A-G][2345]_v1_rr[12]_Main',
        'marimba': r'Marimba/Marimba_hit_Outrigger_[A-G][2345]_soft_01',
        'tenor': r'Tenor Saxophone/Non-Vibrato/.+_[A-G]#?[234]_vl2_rr1',
        'sax': r'Tenor Saxophone/Vibrato/.+_[A-G]#?[234]_var\d',
        'shaker': r'Shaker, Small/Mid_ShakerHighFaster_(Up|Down)_rr[12]',
        'clap': r'Claps/Clap_rr[12]',
        'cajon': r'Cajon/Cajon_hit[12]_mp_rr[12]',
        'tamb': r'Tambourine 1/Tamb1_Hit_v[23]_rr1_Mid',
        'cymbal': r'Suspended Cymbal 1/susCymb1_(hit_mp1|cresc_1\.5s|hit_stick_pp1)',
    },
    'growlybass': {
        'electric': r'sustain/(db2|e2|gb2|a2|c3|eb3|gb3|a3|c4|eb4)_p_rr1',
    },
    'gogodze-phu-vol-ii': {
        'kick': r'kick_mic/ks_vl[35]_rr[12]',
        'snare': r'front_mic/sc_vl[35]_rr[12]',
        'edge': r'front_mic/se_vl[12]_rr[123]',
        'pedal': r'oh_mic/hf_vl[12]_rr[12]',
        'stick': r'front_mic/ss_vl[23]_rr[12]',
        'hat': r'oh_mic/hc_vl[23]_rr[123]',
        'openhat': r'oh_mic/ho_vl[23]_rr[12]',
        'tom': r'front_mic/t[hml]_vl3_rr[12]',
    },
}


def download(url, dest):
    subprocess.run(['curl', '-fsSL', '--retry', '2', '--max-time', '180', '-o', str(dest), url], check=True)


def entries(fetch=False):
    for name, (repo, rev) in LIBRARIES.items():
        path = RAW / (name + '.json')
        if fetch and not path.exists():
            download(f'https://api.github.com/repos/{repo}/git/trees/{rev}?recursive=1', path)
        index = json.loads(path.read_bytes())
        if index['sha'] != rev or index['truncated']:
            raise ValueError(f'Unexpected revision of {name}')
        for voice, pattern in TAKES[name].items():
            matches = [it for it in index['tree'] if re.search(pattern + r'\.wav$', it['path'])]
            if not matches:
                raise ValueError('Missing region ' + voice)
            for item in matches:
                filename = Path(item['path']).name
                if not re.fullmatch(r'[\w.#-]+\.wav', filename):
                    raise ValueError(filename)
                url = f'/{repo}/{rev}/' + quote(item['path'])
                yield voice, RAW / voice / filename, url, item['sha'], item['size']


def verify(data, expected):
    return data[:4] == b'RIFF' and hashlib.sha1(f'blob {len(data)}\0'.encode() + data).hexdigest() == expected


def prepare():
    RAW.mkdir(parents=True, exist_ok=True)
    for kit, sha in META.items():
        target = RAW / f'meta-{kit}.zip'
        if not target.is_file() or hashlib.sha256(target.read_bytes()).hexdigest() != sha:
            download(f'https://github.com/facebookincubator/Meta-open-sound/releases/download/'
                     f'meta-{kit}-v1.0.0/meta-open-sound-meta-{kit}-ogg.zip', target)
            if hashlib.sha256(target.read_bytes()).hexdigest() != sha:
                raise ValueError(target)
    files = list(entries(True))
    print(len(files), 'individual takes,', sum(x[-1] for x in files) // 10**6, 'MB', flush=True)
    conn = http.client.HTTPSConnection('raw.githubusercontent.com', timeout=45)
    try:
        for i, (voice, target, url, sha, size) in enumerate(files):
            if target.is_file() and verify(target.read_bytes(), sha):
                continue
            target.parent.mkdir(exist_ok=True)
            for attempt in range(3):
                try:
                    conn.request('GET', url)
                    response = conn.getresponse()
                    data = response.read(size + 1)
                    if response.status != 200 or not verify(data, sha):
                        raise IOError(f'{response.status} for {url}')
                    target.write_bytes(data)
                    break
                except (OSError, http.client.HTTPException):
                    conn.close()
                    if attempt == 2:
                        raise
                    time.sleep(2)
            if i % 12 == 0:
                print(i+1, voice, flush=True)
    finally:
        conn.close()
    print('All CC0 recordings present & verified.')


if __name__ == '__main__':
    prepare()
