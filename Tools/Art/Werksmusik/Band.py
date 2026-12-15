"""Seating, fingerings, grooves and instrumental parts for the lead sheets."""
from Partitur import at_or_above

# Lowest string first. 'x' mutes a string. Avoid piano clusters on guitar.
SHAPES = {
    'D': 'xx0232', 'Dadd9': 'x54230', 'D/F#': '2x0232', 'D/A': 'x00232', 'Dmaj7': 'xx0222',
    'Dsus4': 'xx0233', 'Dsus2': 'xx0230', 'D7': 'xx0212', 'D7/F#': '2x0212',
    'G': '320033', 'G/B': 'x20033', 'Gadd9': '3x0203', 'Gmaj7': '3x0002', 'G6': '320000',
    'G7': '320001', 'Gsus4': '3x0013', 'G/D': 'xx0003', 'Gm': '355333', 'Gm6':'3x2330',
    'A': 'x02220', 'A7': 'x02020', 'A/C#': 'x42220', 'A7sus': 'x02030',
    'Asus4': 'x02230', 'Asus2': 'x02200', 'Aadd9': 'x02420', 'Amaj7': 'x02120',
    'Bm': 'x24432', 'Bm7': 'x24232', 'B7': 'x21202', 'B7/D#': 'xx1202',
    'Em': '022000', 'Em7': '020033', 'E': '022100', 'E7': '020100', 'E/G#': '4x2100',
    'F#m': '244222', 'F#m7': '242222', 'F#7': '242322', 'C#m7': 'x46454', 'C#m': 'x46654',
    'C': 'x32010', 'C6': 'x32210', 'Cadd9': 'x32033', 'Cmaj7': 'x32000', 'C/E': '032010',
    'C/G': '332010', 'C7': 'x32310', 'Am': 'x02210', 'Am7': 'x02010', 'Am/C': 'x32210',
    'Am/G': '302210', 'Am9': 'x05500', 'Am6': 'x02212', 'Am/E': '002210',
    'Dm': 'xx0231', 'Dm7': 'xx0211', 'Dm9': 'x5355x', 'D9': 'x5455x',
    'F': '133211', 'F/A': 'x03211', 'Fmaj7': 'x33210', 'F6': '1x3231',
    'Fm6': '1x0111', 'Fm': '133111', 'E7/G#': '4x0100', 'G7sus': '3x0011',
    'Bdim': 'x2343x', 'Bm7b5': 'x2323x', 'Bb': 'x13331', 'Bbmaj7': 'x13231',
    'E9': '020102', 'E7sus': '020200', 'A6': 'x02222', 'D6': 'xx0202',
}
OPEN = (40, 45, 50, 55, 59, 64)


def guitar(b, at, size, c, mode):
    acoustic = 'nylon' if mode in ('finger', 'bossa', 'waltz') else 'steel'
    frets = SHAPES[c.symbol]
    tones = [key+int(f) for key,f in zip(OPEN,frets) if f != 'x']
    if any((n-c.root)%12 not in {i%12 for i in c.intervals} for n in tones):
        raise ValueError(f'Check fingering {c.symbol}')
    level = .195 if 'keys' in b.band or 'roll' in b.band else .221
    if mode == 'bossa':
        level = .235
    if mode == 'chop':
        level = .155
    pan = -.39 if mode != 'chop' else .43
    def pluck(t, key, length, weight):
        if t < size:
            b.add('guitar', acoustic, key, at+t, min(length, size-t+.08), weight*level, pan,
                  .52*weight, -.007)

    def brush(t, wt, up=False, length=1.1, count=5):
        if t >= size:
            return
        notes = tones[-count:]
        if up:
            notes = notes[::-1]
        for j,k in enumerate(notes):
            # A wrist stroke takes 26–64 ms from bass to treble.
            power = wt * (1.-.058*j)
            lag = j * (.008 if up or mode == 'chop' else .013)
            b.add('guitar', acoustic, k, at+t, min(length, size-t+.035), level*power,
                  pan+.019*j, .66*power, lag)

    if b.end:
        brush(0, .94, length=size*.72, count=6)
    elif mode in ('pick','finger'):
        # Alternate the inner strings and thumb, ring the highest note.
        pattern = (0, -3, -1, -2, 1, -2, -1, -3) if b.index%2 == 0 else (0,-2,-1,-3,1,-1,-2,-3)
        for i,k in enumerate(pattern):
            pluck(i*.5, tones[k], 1.28 if i%2 else 1.73, (1.22,.84,1.,.91,1.08,.87,.96,.78)[i])
    elif mode == 'bossa':
        for t in (0., 2.):
            pluck(t, tones[0 if t == 0 else 1], 1.55, 1.43)
        for i,t in enumerate((0,.75,1.5,2.5,3.) if b.index%2 == 0 else (.5,1.,2.,2.75,3.5)):
            brush(t, .98 if i%2 == 0 else .8, True, .65 if i%2 == 0 else .4, 3)
    elif mode == 'chop':
        for t in ((.5,1.5,2.75,3.5) if b.style == 'disco' else (.75,1.5,2.5,3.75)):
            brush(t, 1., True, .13, 3)
    elif mode == 'waltz':
        pluck(0, tones[0], 1.88, 1.43)
        brush(1, .84, length=.63, count=3)
        brush(2, .75, True, .52, 4)
        if b.index%2:
            pluck(2.5, tones[-2], .56, .86)
    elif mode == 'train':
        pluck(0, tones[0], .92, 1.5)
        brush(1., .9, length=.51, count=4)
        pluck(2, tones[1], .75, 1.37)
        brush(2.5, .61, True, .33, 2)
        brush(3, .92, length=.51, count=4)
        brush(3.5, .65, True, .38, 3)
    else:
        brush(0, .98, length=1.12)
        brush(1., .81, length=.69, count=4)
        brush(1.5, .66, True, .8, 3)
        brush(2.5, .78, True, .59, 4)
        brush(3, .81, length=.73)
        if not b.last:
            brush(3.5, .63, True, .46, 3)


def bass(b, at, size, c, after, instrument):
    bottom = 28 if instrument in ('electric','pulse','sub') else 30
    root, nxt = c.bass(bottom), after.bass(bottom)
    fifth = at_or_above(c.root+c.intervals[2], max(33,bottom))
    if fifth == root:
        fifth = at_or_above(c.root, 33)
    third = at_or_above(c.root+c.intervals[1], 35)
    approach = nxt - 1 if nxt >= root else nxt + 1
    if approach < bottom:
        approach += 12
    pitch = (root, fifth, root+12, third, approach)
    # Pitches reference the change above, the last entry approaches the next
    # downbeat only in a short fill. No continuously churning arpeggio bass.
    patterns = {
        'gold': [(0,0,1.42), (1.5,1,.41), (2,0,1.), (3,1,.76)],
        'waltz': [(0,0,1.63), (2,1,.67)],
        'bossa': [(0,0,1.35),(1.5,0,.36),(2,1,1.4),(3.5,1,.32)],
        'funk': [(0,0,.62),(.75,2,.19),(1.5,1,.39),(2.25,0,.39),(2.75,2,.21),(3.5,3,.36)],
        'train': [(0,0,.83),(1,3,.73),(2,1,.74),(3,3,.67)],
        'sky': [(0,0,1.2),(1.5,1,.91)],
        'blue': [(0,0,1.81),(2,1,1.48)],
        'ice': [(0,0,2.14)],
        'rain': [(0,0,1.34),(1.75,1,.2),(2.5,0,.87)],
        'drive': [(0,0,.37),(.5,0,.36),(1,2,.36),(1.5,0,.38),(2,1,.34),(2.5,0,.31),(3,2,.33),(3.5,0,.34)],
        'disco': [(0,0,.37),(.5,2,.36),(1.25,0,.2),(1.5,1,.35),(2,0,.44),(2.5,2,.33),(3,1,.38),(3.5,2,.31)],
        'waves': [(0,0,1.22),(1.5,2,.32),(2,1,1.27),(3.5,0,.39)],
        'race': [(0,0,.68),(1,1,.33),(1.5,0,.41),(2,0,.57),(2.75,2,.22),(3,1,.37),(3.5,2,.36)],
        'launch': [(0,0,3.8)],
    }
    pattern = patterns[b.style]
    if b.end:
        pattern = [(0,0,size*.68)]
    elif 'half' in b.band:
        pattern = [(0,0,size*.74)]
    elif b.style in ('funk','train','gold','blue','disco','race') and b.index%4 == 3:
        pattern = [note for note in pattern if note[0] < size-1]+[(size-1,1,.37),(size-.5,4,.34)]
    elif b.style == 'funk' and b.index%2:
        pattern = [(0,0,.37), (.5,1,.33), (1,2,.39), (1.75,0,.39), (2.5,1,.41), (3,0,.30), (3.75,2,.19)]
    elif b.style == 'gold' and b.index%2:
        pattern = [(0,0,1.57), (2,2,.82), (3,1,.73)]
    for t,degree,dur in pattern:
        if t < size:
            gain = (.685 if t == 0 else .57) * (1 if degree == 0 else .86)
            if instrument in ('pulse','sub'):
                gain *= .81
            b.add('bass', instrument, pitch[degree], at+t, min(dur,size-t-.015), gain, vel=.78 if t==0 else .61,
                  lag=.012 if b.style in ('funk','rain') else .002)


def keys(b, at, size, c, mode):
    voice = {'comp':'rhodes','chord':'wurl','organ':'drawbar','offbeat':'poly','harp':'harp',
             'synth':'brass','chime':'glass'}.get(mode,'piano')
    voiced = c.voicing(51 if mode not in ('organ','synth') else 56, 70, mode in ('comp','chord'))
    bottom = c.bass(38)
    level = .237 if mode == 'keys' else .196
    if not ({'electric','upright','sub','pulse'} & b.band):
        if mode not in ('offbeat','organ','chime','synth'):
            b.add('keys', voice, bottom, at, size*.71, .47, -.16, .55)
            b.add('keys', voice, at_or_above(c.root+7,bottom+3), at+.063, size*.6, .20, -.10, .45)
    if mode in ('roll','harp','chime') and not b.end:
        # A low open fifth and a broken right hand. Let adjacent strings ring.
        notes = [bottom]+voiced+[voiced[0]+12, voiced[1]+12]
        steps = (1,2,3,4,2,3,4,3) if not b.index%2 else (1,3,2,4,3,2,1,2)
        if b.style == 'ice':
            steps = (1,2,3,4,3,2) if b.index%2 == 0 else (1,3,2,4,5,4)
        if mode == 'chime':
            steps = (2,4,3,5,2,4,3,1)
        for i,k in enumerate(steps):
            if i*.5 >= size:
                break
            key = notes[k]
            level = .192 if mode == 'chime' else .30
            b.add('keys', voice, key, at+i*.5, min(size-i*.5+.09, .40 if mode == 'chime' else 1.15),
                  level*(1.09 if i%4 == 0 else .86), .24+(k-3)*.07, .51)
        return
    if b.end:
        hits = [(0, size*.7, 1.05)]
    elif mode == 'comp':
        hits = [(0,1.39,.92),(1.75,.46,.74),(2.5,.75,.91)] if b.style == 'rain' else [(0,1.36,1.),(2.5,.79,.96)]
        if b.index%2:
            hits = [(.5,.78,.9),(1.5,.41,.69),(2,1.24,.99)]
    elif mode == 'chord':
        hits = [(.5,.33,.93),(1.75,.28,.8),(2.5,.42,1.06),(3.5,.26,.81)] if b.index%2 == 0 else [(0,.75,.98),(1.5,.33,.73),(2.75,.21,.9),(3.5,.34,.81)]
    elif mode == 'offbeat':
        hits = [(.5,.38,1.),(1.5,.35,.76),(2.5,.36,.91),(3.5,.34,.81)]
    elif mode == 'synth':
        hits = [(0,.65,1.),(1.5,.35,.77),(2.75,.55,.91)]
    elif mode == 'organ':
        level = .104
        hits = [(0,size*.9,.94)]
    elif mode == 'jazz':
        hits = [(.5,.65,.88),(1.5,.55,.76),(2.5,.81,1.)] if b.index%2 else [(0,1.18,1.),(2.5,.89,.93)]
    elif mode == 'pulses':
        hits = [(t,.68,1. if t == 0 else .76) for t in range(int(size))]
    else:
        hits = [(0,size*.69,1.)] if b.m == 3 or 'half' in b.band else [(0,1.64,.92),(2,1.27,.83)]
    for t,dur,weight in hits:
        if t >= size:
            continue
        for j,k in enumerate(voiced):
            b.add('keys', voice, k, at+t, min(dur,size-t+.025), level*weight*(.92 if j < len(voiced)-1 else 1.06),
                  .15+.057*j, .58*weight, .009*j if mode != 'offbeat' else .002*j)


def sustain(b, at, size, c, mode):
    if mode == 'pad':
        for j,k in enumerate(c.voicing(51)):
            b.add('pad', 'velvet', k, at, size*.96, .144, (-.56,.54,-.27,.33)[j], .60, .013*j)
        return
    root = c.bass(39)
    held = size*(.68 if b.end and b.song.tail==0 else .97)
    if mode == 'brassline':
        for j,k in enumerate(c.voicing(46,60)[:2]):
            b.add('pad', 'horn', k, at, held, .156, -.41+j*.22, .62)
    if mode == 'strings':
        upper = c.voicing(57)
        b.add('pad', 'cello', root, at, held, .243, .31, .62)
        # The viola register moves as little as possible. Let the violins
        # climb only on the broad phrases, leaving the tune out front.
        for j,k in enumerate(upper[:2]):
            b.add('pad', 'violin', k, at, held, .155, -.51+.68*j, .61, .033*j)
        if 'high' in b.band:
            b.add('pad', 'violin', upper[-1]+12, at+.05, held*.92, .096, -.32, .66)


def drums(b, kit):
    if b.end and kit not in ('kit','power','flash'):
        return
    wide = kit in ('power','flash')
    alt = (b.index+b.section) % 2

    def hit(voice, t, gain, dur, pan=0, variant=0, lag=0):
        if t < b.m:
            b.add('drums', voice, 0, t, dur, gain, pan, .7, lag, variant)

    if kit in ('kit','power','flash') and b.first and not b.end and (b.section > 0 or b.style == 'race'):
        hit('cymbal',0,.19 if wide else .105,3.8,.44,1)
    if b.end:
        hit('kick',0,.79,.78,variant=alt+2)
        hit('cymbal',0,.17,2.4,-.23,1)
        return
    if kit in ('brush','hands','light'):
        if kit == 'hands':
            for j in range(2*b.m):
                hit('shaker',j*.5,.087 if j%2 == 0 else .058,.26,.41,(j%2)*2+(j//2+alt)%2,-.01)
            return
        if b.style == 'bossa':
            strokes = [0,1.5,2,3.5]
            slaps = [.75,1.5,2.5] if b.index%2 == 0 else [1.,2.,3.5]
        elif b.m == 3:
            strokes = [0]
            slaps = [1.,2.] if b.style == 'waltz' else [1.5]
        else:
            strokes, slaps = [0,2.5] if alt else [0,2], [1.,3.]
        for i,t in enumerate(strokes):
            hit('cajon', t, .59 if i==0 else .43, .73, -.05, (alt+i)%2)
        for i,t in enumerate(slaps):
            if kit == 'brush':
                hit('stick', t, .344 if i==0 else .308,.53,.12,alt+2,.014)
            else:
                hit('cajon', t, .36,.56,.11, 2+(i+alt)%2,.01)
        for j in range(2*b.m):
            hit('shaker', j*.5, (.097,.068,.084,.063)[j%4],.28,.42,(j%2)*2+(j//2+alt)%2,-.018)
        return

    pattern = {
        'gold': ([0,1.5,2.5], [1,3]), 'train': ([0,2],[1,3]),
        'sky': ([0,2.5],[1.5]), 'funk': ([0,.75,2.25,2.75],[1,3]),
        'rain': ([0,1.75,2.5],[1.,3.]), 'blue': ([0,2],[1.,3.]),
        'waves': ([0,1.5,2.5],[2]), 'drive': ([0,2,2.75],[1,3]),
        'disco': ([0,1,2,3],[1,3]), 'race': ([0,1.5,2,2.75],[1,3])
    }
    kicks, accents = pattern[b.style]
    if alt and b.style in ('funk','gold','drive','race'):
        kicks = [0,1.5,2] if b.style != 'funk' else [0,1.75,2.5,3.5]
    strength = .73 if kit == 'soft' else 1.05 if wide else .91
    for j,t in enumerate(kicks):
        hit('kick',t,strength*(1.12 if j==0 else .93), .76, 0, (2 if wide else 0)+(j+alt)%2)
    for i,t in enumerate(accents):
        hit('snare' if kit != 'soft' else 'stick',t,.685*strength,.69,-.052, (2 if wide else 0)+(alt+i)%2,.01)
        if kit == 'flash':
            hit('clap',t,.29,.45,.22,i%2,.024)
        if kit == 'power' and b.style in ('race','gold','train'):
            hit('tamb',t,.131,.66,.42)
    if b.style in ('train','funk','rain') and not b.last:
        hit('snare', 2.75 if alt else 1.75, .146,.28, -.17, alt,.017)

    for i in range(b.m*2):
        t = i*.5
        accent = (i%2 == 1) if b.style in ('drive','disco','waves') else i%2 == 0
        if i%2 and (b.style == 'disco' or (i+1 == b.m*2 and alt and wide)):
            hit('openhat',t,.167*strength,.28,.35,(i+alt)%2)
        else:
            hit('hat',t,(.162 if accent else .094)*strength,.27,.31,(i+alt)%3+(3 if accent else 0),-.004)
        if b.style in ('funk','race') and (i+alt)%4 == 2:
            hit('hat',t+.25,.073,.15,.31,alt)
    if not b.last or kit == 'soft':
        return
    if b.style in ('drive','waves','disco'):
        hit('snare',3.5,.32,.28,-.1,alt)
        hit('snare',3.75,.39,.19,.15,1-alt)
    elif b.style in ('gold','train','funk','race','sky'):
        for i,t in enumerate([b.m-1.5,b.m-.5,b.m-.25]):
            hit('tom', t, (.31,.39,.46)[i],.56,(-.31,-.04,.29)[i], (0,4,2)[i]+alt)


def accompany(b):
    for mode in b.part.band.split():
        if mode in ('brush','hands','light','kit','soft','power','flash'):
            drums(b, mode)
            continue
        if mode in ('high','half'):
            continue
        if mode == 'rise':
            if b.last and not b.end:
                b.add('pad', 'cymbal', 0, b.m-1.46/b.beat, 1.75/b.beat, .21, -.19, alt=0)
            continue
        for at,size,c,after in b.changes():
            if mode in ('pick','strum','finger','bossa','waltz','train','chop'):
                guitar(b, at, size, c, mode)
            elif mode in ('electric','upright','pulse','sub'):
                bass(b, at, size, c, after, mode)
            elif mode in ('keys','roll','harp','comp','chord','organ','offbeat','synth','chime','jazz','pulses'):
                keys(b, at, size, c, mode)
            elif mode in ('pad','strings','brassline'):
                sustain(b, at, size, c, mode)
            else:
                raise ValueError(f'No band part {mode}')
