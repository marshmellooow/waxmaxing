"""Render the complete PT05c score, or just named titles. Never plays audio."""
import argparse
import os
from pathlib import Path
import shutil
import sys

for name in ('OPENBLAS_NUM_THREADS','MKL_NUM_THREADS','OMP_NUM_THREADS'):
    os.environ[name] = '1'
sys.path.insert(0, str(Path(__file__).resolve().with_name('Werksmusik')))

from Instrumente import RADIO, CACHE
from Programm import SCORES
from Regie import bounce


def render(names=(), *, stage_only=False, stems=False):
    tracks = {song.code: song for song in SCORES}
    missing = set(names)-set(tracks)
    if missing:
        raise ValueError(f'Unknown titles: {sorted(missing)}')
    folder = CACHE / 'Bounce'
    done = []
    for key in names or tracks:
        done.append(bounce(tracks[key], folder, stems))
    # Do not change any Unity asset until the whole selection has rendered.
    if not stage_only:
        for printed in done:
            target = RADIO if printed.suffix == '.ogg' else RADIO.parent/'Werkklang'
            shutil.copyfile(printed, target / printed.name)


if __name__ == '__main__':
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('titles',nargs='*',help='e.g. Bernstein Sandwalzer Eilschicht sunrise')
    cli.add_argument('--stage-only',action='store_true',help='Write only to Library/WaxStudio/Bounce')
    cli.add_argument('--stems',action='store_true',help='Keep dry subgroups under Library/WaxStudio/Stems')
    a = cli.parse_args()
    render(a.titles,stage_only=a.stage_only,stems=a.stems)
