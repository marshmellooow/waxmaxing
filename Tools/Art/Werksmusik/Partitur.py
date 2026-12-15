"""Lead sheets, arrangement, phrasing and timing for the WaxMaxing score.

The unit after each note is an eighth note. D is middle D, d the next octave,
D, the octave below. '/' halves the duration. 'R' is a rest. A lone '-' leaves
one whole bar empty. Two changes in one bar are separated by a colon.
"""
from dataclasses import dataclass
from functools import lru_cache
import math
import re

from Klang import pc, SUSTAINS, WINDS, TONE

INTERVALS = {
    '': (0, 4, 7), 'm': (0, 3, 7), '5': (0, 7), '6': (0, 4, 7, 9), 'm6': (0, 3, 7, 9),
    '7': (0, 4, 7, 10), 'maj7': (0, 4, 7, 11), 'm7': (0, 3, 7, 10), 'dim': (0, 3, 6),
    'dim7': (0, 3, 6, 9), 'm7b5': (0, 3, 6, 10), 'sus2': (0, 2, 7), 'sus4': (0, 5, 7),
    '7sus': (0, 5, 7, 10), 'add9': (0, 4, 7, 14), 'madd9': (0, 3, 7, 14),
    '69': (0, 4, 7, 9, 14), 'm69': (0, 3, 7, 9, 14), 'm11': (0, 3, 7, 10, 14, 17),
    '9sus': (0, 5, 7, 10, 14), '13': (0, 4, 7, 10, 14, 21), '7b9': (0, 4, 7, 10, 13),
    '7#9': (0, 4, 7, 10, 15), '7#5': (0, 4, 8, 10), '7b13': (0, 4, 7, 10, 20),
    'maj7#11': (0, 4, 7, 11, 18), 'mMaj7': (0, 3, 7, 11), '7#11': (0, 4, 7, 10, 18),
    '9': (0, 4, 7, 10, 14), 'maj9': (0, 4, 7, 11, 14), 'm9': (0, 3, 7, 10, 14),
}


def at_or_above(key, floor):
    return floor + (key-floor) % 12


@dataclass(frozen=True)
class Chord:
    symbol: str
    root: int
    intervals: tuple
    low: int

    def bass(self, bottom=29):
        return at_or_above(self.low, bottom)

    def degrees(self, bottom=48):
        rt = at_or_above(self.root, bottom)
        return tuple(rt + j for j in self.intervals)

    def voicing(self, bottom=52, top=72, omit_root=False):
        # Keep close voices in a hand-sized window. On ninth chords omit
        # the fifth so that third, seventh and colour have room to speak.
        use = [i for i in self.intervals if not (len(self.intervals) > 4 and i == 7)]
        if omit_root and len(use) > 3:
            use.remove(0)
        notes = sorted(at_or_above(self.root+i, bottom) for i in use)
        if notes[-1]-notes[0] < 8 and notes[0]+12 <= top:
            notes = notes[1:]+[notes[0]+12]
        return notes


@lru_cache(None)
def chord(symbol):
    name, quality, slash = re.fullmatch(r'([A-G][b#]?)([^/]*)(?:/([A-G][b#]?))?', symbol).groups()
    return Chord(symbol, pc(name), INTERVALS[quality], pc(slash or name))


def line(notes, size):
    if not notes:
        return [()] * size
    bars = [bar.strip() for bar in notes.split('|')]
    if len(bars) != size:
        raise ValueError(f'Expected {size} bars, got {len(bars)} in {notes}')
    return [() if bar == '-' else tuple(bar.split()) for bar in bars]


def melody(tokens, meter):
    beat = 0
    for tok in tokens:
        m = re.fullmatch(r"([a-gA-GR])([b#]?)([',]*)(\d*)([/.]?)([!~]?)", tok)
        if not m:
            raise ValueError(f'Bad note {tok}')
        letter, acc, octave, length, dot, articulation = m.groups()
        dur = int(length or 1) * {'/': .25, '.': .75, '': .5}[dot]
        if letter != 'R':
            note = 60 + pc(letter+acc) + 12*(letter.islower()+octave.count("'")-octave.count(','))
            yield beat, note, dur, articulation
        beat += dur
    if tokens and beat != meter:
        raise ValueError(f'Bar {tokens} takes {beat} beats, expected {meter}')


@dataclass
class Phrase:
    changes: str
    tune: str
    answer: str = ''

    def bars(self):
        return [tuple(chord(c) for c in bar.split(':')) for bar in self.changes.split()]


@dataclass(frozen=True)
class Part:
    phrase: str
    solo: str
    band: str
    energy: float = 1.
    harmony: str = ''
    shift: int = 0


@dataclass
class Song:
    code: str
    title: str
    station: str
    bpm: int
    meter: int
    style: str
    phrases: dict
    parts: tuple
    swing: float = 0.
    room: float = 1.65
    tail: float = 1.79
    lead_gain: float = 1.

    def timing(self):
        t = 0.
        for part in self.parts:
            yield part, t
            t += len(self.phrases[part.phrase].bars()) * self.meter * 60/self.bpm

    def duration(self):
        return sum(len(self.phrases[p.phrase].bars()) for p in self.parts) * self.meter * 60/self.bpm + self.tail


@dataclass
class Event:
    bus: str
    voice: str
    key: int
    start: float
    length: float
    gain: float
    pan: float
    velocity: float
    variant: int


LEAD = {
    'vibes': .93, 'marimba': 1.08, 'tenor': .84, 'trumpet': .76, 'trombone': .87,
    'arch': .98, 'felt': .88,
    'piano': .81, 'nylon': .97, 'steel': .91, 'harp': 1.03, 'clarinet': .81, 'flute': .83,
    'horn': .88, 'cello': 1.06, 'violin': 1.09, 'sax': .79, 'muted': .82, 'rhodes': .91,
    'wurl': .91, 'reed': .78, 'mono': .81, 'brass': .91, 'glass': .99, 'drawbar': .89
}


class Bar:
    def __init__(self, song, part, index, section, chords, after, offset, events):
        self.song = song
        self.part = part
        self.index = index
        self.section = section
        self.chords = chords
        self.next = after
        self.start = offset
        self.events = events
        self.count = len(song.phrases[part.phrase].bars())
        self.first = not index
        self.last = index == self.count-1
        self.end = section == len(song.parts)-1 and self.last
        self.m = song.meter
        self.style = song.style
        self.band = set(part.band.split())
        self.beat = 60/song.bpm
        self.energy = part.energy * (1.-.044*math.cos(2*math.pi*(index+.4)/4))
        self.variation = (section + 3*index) % 4
        self.whole = self.m / len(chords)

    def changes(self):
        for i, c in enumerate(self.chords):
            yield i*self.whole, self.whole, c, self.chords[i+1] if i+1 < len(self.chords) else self.next

    def time(self, t):
        swing = self.song.swing * (1 - abs(t%1 - .5)*2)
        if self.song.station == 'Lo-Fi':
            # Ease the *sixteenths* behind the eighths on the beat tapes.
            swing += .036*(1-abs(t%0.5-.25)*4)
        return self.start + (t+swing)*self.beat

    def add(self, bus, voice, key, at, length, gain, pan=0., vel=.65, lag=0., alt=0):
        if not (voice in TONE and 0 <= key < 128 and gain > 0 and length > 0 and abs(pan) < 1):
            raise ValueError((self.song.code, self.part.phrase, voice, key, gain, length, pan))
        # Phrasing is repeatable. A player's time and touch drift together
        # through a phrase. No random pitch, note choice or melodic generator.
        feel = self.index*.92 + self.section*.72 + at*2.35 + len(voice)
        live = .5 if self.style in ('drive', 'disco', 'waves') else 1.
        lag += (.006*math.sin(feel) + .002*math.cos(key*1.72+at))*live
        gain *= 1 + .034*math.cos(feel*.787)*live
        start = self.time(at)+lag + .035
        duration = self.time(at+length)-self.time(at)
        self.events.append(Event(bus, voice, int(key), start, duration, self.energy*gain, pan,
                                 min(1., vel*(.52+.48*self.energy)), alt))

    def melody(self, notes, answering=False):
        voice = self.part.harmony if answering else self.part.solo
        for t, key, dur, accent in melody(notes, self.m):
            if not voice:
                continue
            gain = LEAD[voice] * self.song.lead_gain
            if answering:
                gain *= .54
                if voice in ('horn','trombone'):
                    key -= 12
            else:
                key += self.part.shift
            stress = (1.055 if t == 0 else .935 if t%1 else 1.)
            stress *= (.96 if dur <= .5 else 1.04 if dur >= 1.5 else 1.)
            if accent == '!':
                stress *= 1.10
            if self.end:
                stress *= .93
            # Short pickups, a little pedal on the piano and a breath before
            # the next phrase. The sounding length includes a released tail.
            length = dur * (.94 if voice in SUSTAINS else .83)
            if voice in ('piano','harp','felt'):
                length = dur*.86 + min(.24, dur*.19)
            if voice in WINDS and t+dur == self.m and self.index%2:
                length *= .83
            if accent == '~':
                length = dur*1.075
            if self.end and self.song.tail < 1.:
                length = min(length, (self.m-t)*.65)
            pan = .27 if answering else -.036
            lag = .009 + .004*math.sin(self.index*.66+t)
            if self.song.station == 'Lo-Fi':
                lag += .015 if voice in ('rhodes','wurl','felt') else .007
                if voice in ('vibes','marimba'):
                    length += .22
            elif self.song.station == 'Jazz':
                # Forward pickup, relaxed downbeat. Breath on the fourth bar.
                lag += -.013 if t%1 else .005
                if self.index%4 == 3 and t+dur == self.m and not self.end and accent != '~':
                    length *= .83
                if t%1 and voice in WINDS:
                    stress *= 1.034
            self.add('reply' if answering else 'lead', voice, key, t, length, gain*stress, pan,
                     (.64 if answering else .78)*stress, lag)


def arrange(song):
    late = song.station in ('Lo-Fi','Jazz')
    if late:
        from Abendband import accompany, prepare_changes, phrase_winds
        shapes = prepare_changes(song)
    else:
        from Band import accompany
    events, position = [], 0
    for i, part in enumerate(song.parts):
        phrase = song.phrases[part.phrase]
        changes = phrase.bars()
        lines = (line(phrase.tune, len(changes)), line(phrase.answer, len(changes)))
        following = changes[-1][-1] if i == len(song.parts)-1 else song.phrases[song.parts[i+1].phrase].bars()[0][0]
        for j, chords in enumerate(changes):
            after = changes[j+1][0] if j+1 < len(changes) else following
            bar = Bar(song, part, j, i, chords, after, position, events)
            bar.melody(lines[0][j])
            bar.melody(lines[1][j], True)
            if late:
                accompany(bar, shapes)
            else:
                accompany(bar)
            position += bar.m*bar.beat
    events.sort(key=lambda e: e.start)
    if late:
        phrase_winds(events, song.bpm)
    return events
