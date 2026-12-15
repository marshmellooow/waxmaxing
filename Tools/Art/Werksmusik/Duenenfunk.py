"""Dünenfunk. The first four bars of Bernstein are the valley's signature."""
from Partitur import Song, Phrase as F, Part as P

STATION = 'Dünenfunk'
THEME = 'F# A d3! c# B A | F#2 E D3 F# A | B2 d2 A G2 F# | E3 F# E2 R A'
BERNSTEIN = Song('Bernstein', 'Bernstein am Fenster', STATION, 96, 4, 'gold', {
    'Fenster': F('Dadd9 Bm7 G A7sus:A', THEME),
    'Früh': F('D A/C# Bm7 G D/F# Em7 G A7sus:A7',
        'R F# A2 A2 F# E | E2 C#3 R D E | F#3 E D2 B,2 | D4 R2 D E | '
        'F#2 R A A2 d2 | B3 A G E2 D | B, D G2 F# E2 D | E5 R E F#',
        '- | R5 E, A,2 | - | R3 B, D2 B,2 | - | - | - | R4 C#2 B, A,'),
    'Aufwind': F('Bm7 F#m7 G A7sus:A',
        'B3 A F# D2 E | F#2 A3 R A B | d2 B2 G2 D2 | E2 D2 C#2 R A'),
    'Licht': F('Dadd9 Bm7 G A7sus:A D/F# G Em7:A7 D',
        THEME + ' | F# A d3 e f#2 | e d B3 A G2 | E G B2 A2 F# E | D5 R3',
        '- | R4 A2 B2 | - | R4 A2 C#2 | D2 F#2 A4 | B4 G4 | - | R3 F# A d3'),
    'Fluss': F('Bm F#m7 Em7 D/A:A Bm G Em7 A7sus:A7',
        'D3 F# B4 | A2 F#2 C#4 | B,2 D E G3 F# | E2 D2 C#3 A, | '
        'B, D F#2 B2 d2 | B4 A G2 D | E2 G2 A B3 | d3 B A3 R',
        'R4 F#3 E | C#3 E F#4 | - | R5 E F# A | - | G2 F#2 D4 | - | E2 D2 C#2 R2'),
    'Heimweg': F('G A7sus:A Dadd9 D',
        'B2 d2 A G2 F# | E3 G F# E2 A, | D F# A3 F# E2 | D7 R'),
}, (
    P('Fenster','piano','pick half upright',.91),
    P('Früh','nylon','keys upright light',.84,'piano'),
    P('Aufwind','piano','strum electric hands strings rise',.93),
    P('Licht','piano','strum electric kit strings',1.,'flute'),
    P('Früh','clarinet','pick upright brush',.87,'piano'),
    P('Fluss','piano','roll half strings',.79,'clarinet'),
    P('Aufwind','flute','pick keys electric kit rise',.94),
    P('Licht','piano','strum electric power strings high',1.04,'violin'),
    P('Heimweg','nylon','roll strings',.84),
), swing=.034,room=1.69)


SANDWALZER = Song('Sandwalzer','Walzer auf dem Dach',STATION,104,3,'waltz',{
    'Stufen': F('Em B7 Em D7',
        'E2 G2 B2 | F#3 G F# D# | E2 R B, E G | F#4 R2'),
    'Dach': F('G D/F# Em Bm7 C G/B Am7 D7',
        'D G B3 A | F#2 D3 E | G2 B e2 d | B4 R2 | '
        'c3 B A G | D2 G B3 | A3 G F# E | D3 F# A2',
        '- | R3 B, D2 | - | R3 D F# A | - | - | C2 E2 C2 | R4 C2'),
    'Wind': F('G D/F# Em B7 C G/D D7 G',
        'D G B3 A | F#2 D3 E | G2 B e2 d | f#3 e d# B | '
        'e2 d c2 B | d2 B G3 | A2 F# E D F# | G5 R'),
    'Drehung': F('C G/B Am D7 C G/B A7 D7',
        'e3 d c B | d4 B2 | c2 A E2 F# | A3 G F# D | '
        'E G c2 B A | G2 B d3 | c#3 e c# B | A4 R D',
        'C2 E G3 | B3 A G D | E4 R2 | D4 R2 | - | - | A,2 E G3 | F#3 E D2'),
    'Dunkel': F('Em Em/D C B7 Em Am/C B7 Em',
        'B,2 E2 F#2 | G4 B2 | A G E2 D C | B,4 R2 | '
        'G2 F# E3 | E C A,2 B, C | D#2 F# A2 F# | E5 R',
        '- | D2 E G3 | C2 E2 G2 | F#3 E D#2 | - | - | - | R3 B, E G'),
    'Glanz': F('G D7 G6 G',
        'D G B d3 | c2 A F#2 D | B G D2 B,2 | G,5 R'),
}, (
    P('Stufen','piano','harp',.71),
    P('Dach','clarinet','waltz upright',.87,'piano'),
    P('Wind','piano','waltz upright brush',.92),
    P('Drehung','flute','keys strings upright brush',1.,'clarinet'),
    P('Dunkel','cello','harp half',.77,'piano',-12),
    P('Dach','piano','waltz upright hands',.87,'clarinet'),
    P('Drehung','clarinet','keys strings upright brush',.96,'nylon'),
    P('Wind','piano','waltz upright brush strings high',1.04),
    P('Glanz','piano','harp strings',.83)
),swing=.009,room=1.98)

ALLEE = Song('Allee','Unter den goldnen Bäumen',STATION,82,4,'bossa',{
    'Tor': F('Cmaj7 Am7 Dm9 G7sus:G7',
        'R2 G A B2 G E | C3 B, C2 E2 | F2 A2 E2 D2 | C3 D B,2 R2'),
    'Schatten': F('C6 Am7 Dm7 G7 Em7 A7 Dm7 G7',
        'R G E3 D C2 | B, C2 E3 R E | F3 A A2 C2 | B,2 D3 E F2 | '
        'G3 R B G2 E | C#3 E A2 G2 | F2 E F3 A2 | G3 F D2 R G',
        '- | R4 A,2 C2 | - | R3 B, D G2 R | - | - | A, C D3 R3 | R3 G, B, D F2'),
    'Sonne': F('Fmaj7 Fm6 C/E A7 Dm7 G7 Cmaj7 C7',
        'A3 G c3 A | Ab2 F D3 R F | G E2 C3 E G | A3 G E C#2 A, | '
        'D F3 A c2 B | A2 G2 D3 F | E3 G B4 | Bb3 G R3 E',
        'F2 A2 G4 | F4 R4 | - | R4 A,2 C#2 | F4 E4 | - | C2 E3 D E G | C4 R4'),
    'Wolke': F('Am7 D9 Gmaj7 Em7 Am7 D7 Dm7 G7',
        'C2 E2 B3 A | F# E2 D3 R C | B, D3 A2 G F# | G4 R2 G F# | '
        'E2 C B, A,2 C E | F#3 A c3 A | A F2 E F3 C | B,2 D4 R2'),
    'Blatt': F('Dm7 G7 C C6',
        'A2 F2 E D2 C | B, D4 G E D | C3 E G3 A | B2 G E C4'),
}, (
    P('Tor','nylon','comp half',.80),
    P('Schatten','nylon','jazz upright brush',.87,'piano'),
    P('Sonne','flute','bossa upright brush',.98,'rhodes'),
    P('Wolke','piano','finger upright hands',.87),
    P('Schatten','sax','bossa upright brush',.89,'rhodes'),
    P('Sonne','piano','bossa upright brush strings',1.,'flute'),
    P('Blatt','nylon','keys strings',.77)
),swing=.022,room=1.43)
