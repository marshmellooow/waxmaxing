"""Small ensembles for the two evening stations.

The keyboard part follows a voice-led chart. Quarter notes on bass outline
each change, reserving pickups for the *following* chord. The different
pockets below are written for the twelve arrangements, in quarter beats.
"""
from functools import lru_cache
import math

from Klang import WINDS
from Partitur import at_or_above


def phrase_winds(events, bpm):
    prev = {}
    for e in events:
        if e.bus not in ('lead','reply'):
            continue
        p = prev.get(e.bus)
        if p and p.voice == e.voice and e.voice in WINDS:
            gap = e.start - p.start
            if (0 < abs(e.key-p.key) <= 5 and gap <= 60/bpm*.82 and
                    gap - p.length < .091 and p.variant == 0):
                # Alternating tongued/slurred pairs. Keep a little overlap
                # as the second finger goes down, then lift for a fresh attack.
                p.length = gap-.014
                e.variant = -1
                e.gain *= .93
        prev[e.bus] = e


@lru_cache(None)
def options(c):
    # Omit the fifth in colour chords and let the bassist supply the root.
    # A sixth and a ninth stay together, as do an altered dominant's guide tones.
    degrees = list(c.intervals)
    if len(degrees) >= 5:
        degrees.remove(0)
    if len(degrees) >= 5:
        degrees.remove(7)
    if len(degrees) == 3:
        degrees.append(12)
    start = tuple(sorted(c.root+d for d in degrees))
    # Four close parts in a single hand, with inversions above middle C
    # available for the brighter responses.
    pool = sorted({n+12*octave for n in start for octave in range(2,7) if 46 <= n+12*octave <= 75})
    size = len(set(x%12 for x in start))
    voicings = [tuple(pool[i:i+size]) for i in range(len(pool)-size+1)]
    if not voicings:
        raise ValueError(c.symbol)
    return voicings


def movement(p, q):
    # Penalise crossing a register more than a one-semitone resolution.
    return sum(abs(a-b)+.34*(a-b)**2 for a,b in zip(p,q)) + 1.4*abs(p[-1]-q[-1])


def prepare_changes(song):
    """Minimum total hand movement over the whole score, including reprises."""
    centre = 57 if song.station == 'Lo-Fi' else 58
    layers = []
    for part in song.parts:
        for bar in song.phrases[part.phrase].bars():
            for c in bar:
                costs = {}
                for hand in options(c):
                    price = .63*abs(sum(hand)/len(hand)-centre)
                    price += 1.3*max(0,hand[-1]-67) + .89*max(0,50-hand[0])
                    prev = None
                    if layers:
                        best,prev = min((score + movement(p,hand), p)
                                        for p,(score,_) in layers[-1].items())
                        price += best
                    costs[hand] = (price,prev)
                layers.append(costs)
    key = min(layers[-1], key=lambda x:layers[-1][x][0])
    path = []
    for layer in reversed(layers):
        path.append(key)
        key = layer[key][1]
    return iter(reversed(path))


def close_note(pc, at, lo=30, hi=53):
    return min(range(at_or_above(pc,lo),hi+1,12),key=lambda n:abs(n-at))


def bass(b, at, size, c, after, style):
    walk = style in ('four','two','clave')
    root = c.bass(30 if walk else 28)
    fifth = close_note(c.root+c.intervals[2],root+4)
    third = close_note(c.root+c.intervals[1],root+3)
    goal = after.bass(30 if walk else 28)
    step = goal+1 if goal < root or goal == 30 else goal-1
    reach = close_note(c.root-2,goal+2)
    if c.low != c.root:
        fifth = close_note(c.root,root+4)
    # Choose the line by position in the phrase, not by rolling a die.
    pick = (b.index + b.section*2) % 4
    if b.end:
        notes = [(0, root, size*.67)]
    elif 'stops' in b.band and b.index%4 < 3:
        notes = [(0,root,.47)]
    elif style == 'four':
        # Skip a chromatic approach when it would coincide with the current
        # root. The passing tone prepares the next chord even at half bars.
        if step == root:
            step = goal+1 if goal >= 31 else third
        if size == 2:
            line = (root,step if pick in (1,3) else third if pick==0 else fifth)
        elif size == 3:
            line = ((root,third,fifth), (root,fifth,step), (root,third,step), (root,reach,step))[pick]
        else:
            line = ((root, third, fifth, step), (root,fifth,third,step),
                    (root, close_note(c.root+2,root+2), third,fifth),
                    (root, fifth, reach, step))[pick]
        notes = [(float(i),key,(.87,.77,.89,.71)[i]) for i,key in enumerate(line) if i<size]
        if b.last and size==4 and not b.end and b.style in ('dance','bricks','rush'):
            notes[-1:] = [(3.,step,.36),(3.5,goal,.29)]
    elif style == 'two':
        notes = [(0,root,1.39),(2,fifth,1.29)] if size != 3 else [(0,root,1.64),(2,fifth,.64)]
        if b.last and size==4:
            notes[-1:] = [(2,fifth,.76),(3,step,.69)]
    elif style == 'clave':
        notes = [(0,root,1.32),(1.5,root,.33),(2,fifth,1.33),(3.5,fifth if pick!=3 else step,.33)]
    else:
        groove = {
            'dust': ((0,root,1.57),(1.75,fifth,.19),(2.5,root,.83),(3.5,third,.36)),
            'wagon': ((0,root,.69),(.75,root+12,.20),(1.5,fifth,.52),(2.5,root,.57),(3.25,third,.44)),
            'puddle': ((0,root,2.1),(2.75,fifth,.90)),
            'honey': ((0,root,1.13),(1.5,third,.31),(2,fifth,1.16),(3.5,fifth,.26)),
            'ink': ((0,root,1.26),(1.5,root+12,.33),(2.25,fifth,.78),(3.5,third,.37)),
            'loft': ((0,root,1.84),(2,fifth,.65)),
        }
        notes = groove[b.style]
        if pick==1 and size==4:
            notes = [(0,root,1.17),(1.5,fifth,.35),(2,root+12,.42),(2.75,root,.97)]
        if pick==3 and size>=3:
            notes = [(0,root,1.65),(size-1,third,.36),(size-.5,step,.33)]
        if 'rest' in b.band:
            notes = [(0,root,size*.76)]
    voice = 'walk' if walk else 'sub' if style=='floor' else 'electric'
    for i,(t,n,d) in enumerate(notes):
        if t>=size:
            continue
        level = (.66 if walk else .58) * (1 if t==0 else .90 if t%1==0 else .75)
        b.add('bass',voice,n,at+t,min(d,size-t-.01),level,vel=.71 if t==0 else .57,
              lag=-.004 if walk else .017)


CHORDS = {
    # at, sounding length, accent
    'dust': (((0,1.64,1),(2.5,.95,.79)), ((0,1.33,.95),(1.75,.41,.69),(2.75,.94,.87))),
    'wagon': (((0,.65,.95),(.75,.35,.64),(1.5,.62,.9),(2.75,.58,.82)), ((.5,.81,.94),(2,1.13,1),(3.5,.25,.6))),
    'puddle': (((0,2.49,.95),(3.25,.42,.53)), ((0,1.93,.89),(2.5,1.14,.68))),
    'honey': (((0,.71,1),(.75,.48,.71),(1.5,.62,.91),(2.5,.47,.77),(3,.56,.84)), ((.5,.31,.89),(1,.64,.76),(2,.63,.94),(2.75,.38,.77),(3.5,.33,.94))),
    'ink': (((0,1.36,.98),(1.5,.31,.59),(2.25,.73,.92)), ((0,.91,.93),(1.75,.48,.66),(2.5,1.01,.85))),
    'loft': (((0,1.38,1.),(1.75,.89,.68)), ((0,.86,.93),(1.5,.66,.85),(2.5,.35,.71))),
    'dance': (((0,.58,.92),(1.5,.68,.77),(3,.61,.89)), ((.5,.65,.87),(2,.37,1.),(2.5,.45,.75)), ((1,.46,.88),(2.5,.76,1.)), ((0,.85,.82),(1.5,.55,1.),(3.5,.28,.7))),
    'rio': (((0,.68,.94),(1.5,.49,.82),(2.5,.41,.72),(3,.61,.93)), ((.5,.44,.84),(1,.54,.73),(2,.45,.95),(3.5,.29,.87))),
    'bricks': (((0,.57,1.),(2.5,.74,.87)), ((.5,.41,.79),(1.5,.42,.81),(2,.88,1.)), ((1,.65,.83),(3,.54,.93)), ((0,.44,.95),(1.5,.39,.87),(3,.43,.98),(3.5,.32,.71))),
    'three': (((0,.79,1.),(1.5,.65,.84)), ((1,.39,.9),(2,.51,.73)), ((.5,.54,.77),(1.5,.79,1.)), ((0,1.47,.9),(2.5,.26,.68))),
    'candle': (((0,1.76,1.),(2.5,.86,.68)), ((0,2.24,.92),(3.5,.32,.67))),
    'rush': (((1,.56,.84),(2.5,.69,.97)), ((0,.65,.78),(1.5,.55,.91),(3,.53,1.)), ((.5,.39,.9),(2,.62,.84)), ((0,.71,.91),(2.5,.48,.82),(3.5,.34,.69))),
}

PIANIST = {'bench':'felt', 'couch':'rhodes','chops':'wurl','trio':'piano','rail':'arch','nylon':'nylon'}
BASS = {'round','floor','two','four','clave'}


def play_changes(b, at, size, c, shape, mode):
    guitar = mode in ('rail','nylon')
    player = PIANIST[mode]
    bus = 'guitar' if guitar else 'keys'
    pan = -.39 if guitar else .31 if b.part.solo not in ('piano','felt') else -.14
    empty = not (b.band & BASS)
    pencil = b.song.station=='Lo-Fi'
    strength = .22 if guitar else .247 if pencil else .235
    if b.band & {'rail','nylon'} and b.band & {'bench','couch','trio','chops'}:
        strength *= .77
    if empty and not guitar:
        b.add('keys',player,c.bass(38),at,size*.63,.49,-.19,.47)
    if b.end:
        hits = [(0,size*.74,.96)]
    elif 'stops' in b.band and b.index%4 < 3:
        hits = [(0,.49,1.08)]
    elif 'rest' in b.band:
        hits = [(0,size*.78,.93)]
    elif 'spell' in b.band:
        keys = [shape[0]-12] + list(shape) + [shape[0]+12,shape[1]+12]
        if guitar and keys[0] < 40:
            keys[0] += 12
        run = (0,2,3,1,4,2,1,3) if not b.index%2 else (0,1,3,4,2,1,5,4)
        for j,k in enumerate(run):
            offset = j*.5
            if offset>=size:
                break
            b.add(bus,player,keys[k],at+offset,min(.96,size-offset+.06),strength*(1.72 if k==0 else 1.28 if j%2==0 else .97),
                  pan+(k-2)*.054,.48, .007)
        return
    elif size<=2:
        hits = [(0,1.26,.97)] if pencil or b.style=='candle' else [(.5 if b.index%2 and at==0 else 0,.72,.95)]
    elif guitar and b.style in ('bricks','dance','rush'):
        hits = [(t,.43,.98 if t%2 else .81) for t in range(int(size))]
    elif b.style=='rio' and not guitar and 'nylon' in b.band:
        hits = [(.75,.59,.79),(2,1.02,.91)] if not b.index%2 else [(0,1.6,.89),(2.5,.55,.77)]
    else:
        chart = CHORDS[b.style]
        hits = chart[(b.index+b.section//2)%len(chart)]
    for t,d,w in hits:
        if t>=size:
            continue
        if at==t==0 and b.first and b.style=='rush':
            w *= 1.08
        start = b.time(at+t)
        finish = b.time(at+min(t+d,size))
        # Keep the pianist below a low saxophone line. Leave out a colour
        # if the melody is already holding the neighbouring note.
        hold = [e.key for e in b.events[-70:] if e.bus=='lead' and
                min(finish,e.start+e.length)-max(start,e.start)>.27*b.beat]
        grip = shape[-3:] if guitar else shape
        for j,key in enumerate(grip):
            if any(abs(v-key)==1 for v in hold):
                continue
            weight = .85 if key in hold else 1.04 if j==len(grip)-1 else .94
            lag = (.012*j if guitar else .007*j) + (.009 if pencil else -.008)
            if 'rest' in b.band or b.end:
                lag += j*.012
            b.add(bus,player,key,at+t,min(d,size-t+.019),strength*w*weight,
                  pan+.042*(j-1),(.48 if pencil else .58)*w,lag)


def bed(b,at,size,c,shape):
    color = 'velvet' if 'warm' in b.band else 'strings' if 'bow' in b.band else None
    if not color:
        return
    start, end = b.time(at), b.time(at+size)
    held = [e.key for e in b.events[-70:] if e.bus=='lead' and
            min(end,e.start+e.length)-max(start,e.start)>.32*b.beat]
    if color=='velvet':
        for j,n in enumerate(shape):
            if any(abs(n-h)==1 for h in held):
                continue
            b.add('pad',color,n,at,size*.89,.104,(-.49,.5,-.32,.29)[j],.49,j*.009)
    if color=='strings':
        b.add('pad','cello',c.bass(41),at,size*.87,.176,.33,.52)
        for j,key in enumerate(shape[-2:]):
            pitch = key+12 if key<55 else key
            if any(abs(pitch-h)==1 for h in held):
                continue
            b.add('pad','violin',pitch,at,size*.91,.103,(-.49,.12)[j],.51,.018*j)


def beat(b, play):
    """Kick placement and backbeat differ on each tape. Sixteenths are late."""
    variant = b.variation
    if b.end:
        play('kick',0,.56,.58)
        return
    step = (b.index+b.section*2)%4
    patterns = {
        'dust': ((0,1.5,2.25),(0,.75,2.5),(0,1.75,2.25,3.5),(0,1.5,2.75)),
        'wagon': ((0,.75,2,2.75),(0,1.5,2.25),(0,.75,1.75,2.5),(0,1.5,2.5,3.75)),
        'puddle': ((0,2.5),(0,1.75,2.5),(0,2.25),(0,1.5,2.5)),
        'honey': ((0,1.5,2),(0,2,3.5),(0,1.5,2.5),(0,1.5,2,3.5)),
        'ink': ((0,1.75,2.5),(0,2.25,3.5),(0,.75,2.5),(0,1.5,2.75)),
        'loft': ((0,2.25),(0,1.5),(0,1.75),(0,.75,2.5))
    }
    sparse = 'light' in b.band or b.style=='puddle'
    for i,t in enumerate(patterns[b.style][step]):
        if b.last and t>2.5:
            continue
        play('kick',t,(1.02 if not i else .74)*(.81 if sparse else 1),.68,alt=(i+step)%2,lag=.004)
    for i,t in enumerate((1.5,) if b.m==3 else (1,3)):
        if b.last and i and 'stop' in b.band:
            continue
        p = .022 if b.style in ('puddle','dust','ink') else .013
        play('edge' if sparse else 'snare',t,.48 if sparse else .52,.48,-.10,(i+step)%2,p)
        play('cross' if sparse or b.style=='honey' else 'stick',t,.34 if sparse else .25,.33,.13,i%2,p+.005)
    if step==2 and b.m==4:
        play('edge',2.75,.15,.24,-.12,variant,.021)
    if step==3 and not sparse:
        play('edge',b.m-.5,.173,.31,.06,2,.014)
    for j in range(2*b.m):
        if sparse and j%4==3 or b.last and j>=2*b.m-1:
            continue
        t = .5*j
        if b.style in ('honey','loft'):
            play('shaker',t,.119 if j%2 else .086,.26,.38,(j%2)*2+(j//2+variant)%2,-.015)
        elif j==2*b.m-1 and step==1:
            play('openhat',t,.102,.32,.38,variant%2)
        else:
            play('hat',t,(.134,.063,.099,.085)[j%4],.26,.36,(j+variant)%3,-.011)
        if b.style in ('dust','wagon','ink') and (j+step*2)%8==4 and not sparse:
            play('hat',t+.25,.055,.15,.27,variant%3,-.01)


def traps(b, mode):
    """A right-hand cymbal pattern, closed foot, feathered bass drum and answers."""
    def play(voice,t,gain,dur,pan=0.,alt=0,lag=0.):
        if t<b.m:
            b.add('drums',voice,0,t,dur,gain,pan,.59,lag,alt)
    if mode=='beat':
        beat(b,play)
        return
    if b.end:
        if mode=='ride':
            play('ride',0,.175,2.2,.34,1)
            play('kick',0,.41,.69)
        return
    v = b.variation
    if mode=='ticks':
        for j in range(2*b.m):
            if b.last and j>=2*b.m-2:
                break
            play('shaker',j*.5,.087 if j%2 else .054,.29,.26,(j+v)%4)
        return
    if 'stops' in b.band and b.index%4<3:
        play('kick',0,.58,.67)
        play('ride',0,.154,.74,.36,1)
        return
    if mode=='rio':
        for i,t in enumerate((0,1.5,2,3.5)):
            play('kick',t,.5 if i%2==0 else .29,.61,alt=i%2)
        for j in range(8):
            play('shaker',j*.5,(.108,.071,.089,.056)[j%4],.38,.35,((j+v)%4),-.017)
        for j,t in enumerate((0,1.5,3.) if not b.index%2 else (1,2.5)):
            play('cross',t,.43 if j==0 else .37,.45,-.18,(v+j)%2,.01)
        return
    walking = mode=='ride'
    # Quarter notes and the skip beat. Choke the pedal against two and
    # four. The tip is quieter than the bell on an approach to a solo.
    for i in range(b.m):
        if i%2 and b.m==4 or i==1 and b.m==3:
            play('pedal',i,.29 if walking else .178,.33,-.32,(v+i//2)%3,-.011)
        if i in (0,2) and (b.m==4 or i==0):
            play('kick',i,.345 if walking else .28,.54,alt=v%2)
        if walking:
            accent = 1. if i%2 else .79
            play('ride',i,.115*accent,1.86,.39,0 if i==0 and b.first else 2, -.008)
            play('hat',i,.081*accent,.20,.31,(i+v)%3,-.011)
            if i%2 and (not b.last or i<b.m-1):
                play('ride',i+.5,.076,.69,.34,1 if v==2 else 2,-.006)
                play('hat',i+.5,.054,.21,.32,(v+i+1)%3,-.005)
        else:
            # Crossing motions of a soft brush on the head, lifted at the bar line.
            play('sweep',i,.095 if i%2 else .077,.97,-.17,i%2,.012)
            if i%2:
                play('edge',i,.32,.41,-.09,(i+v)%3,.018)
    answers = ((1.5,),(2.5,3.),(.5,2.),(1.,3.5))[v]
    for j,t in enumerate(answers):
        if not walking and j or t>=b.m or b.last and t>=b.m-1:
            continue
        play('edge',t,.24 if walking else .167,.51,-.14,(v+j)%5,.017)
    if b.last and walking:
        for i,t in enumerate((b.m-1.5,b.m-1,b.m-.5)):
            play('snare' if i==1 else 'edge',t,(.24,.32,.21)[i],.44,-.13+i*.08,(v+i)%2,.007)
        play('kick',b.m-.5,.29,.48,alt=1)


def accompany(b, shapes):
    parts = b.part.band.split()
    rhythm = {'beat','ride','sweep','rio','ticks'}
    cues = {'warm','bow','rest','spell','light','stop','stops'}
    unknown = b.band - rhythm - cues - BASS - PIANIST.keys()
    if unknown:
        raise ValueError(f'{b.song.code}: missing part {unknown}')
    for mode in parts:
        if mode in rhythm:
            traps(b,mode)
    for at,size,c,after in b.changes():
        shape = next(shapes)
        for mode in parts:
            if mode in PIANIST:
                play_changes(b,at,size,c,shape,mode)
            elif mode in BASS:
                bass(b,at,size,c,after,mode)
        bed(b,at,size,c,shape)
