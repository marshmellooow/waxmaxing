"""Gleispost. A backbeat, a walking shuffle and a rolling six-eight."""
from Partitur import Song, Phrase as F, Part as P

STATION = 'Gleispost'
FELDPOST = Song('Feldpost','Feldpost um acht',STATION,104,4,'funk',{
    'Stempel': F('F6 Dm7 Gm7 C9',
        'R F A c2 A F R | R D F A3 F R | R Bb A G2 D F G | R E2 G c Bb G E'),
    'Brief': F('F6 Am7 Bbmaj7 C7 Am7 D7 Gm7 C9',
        'R A G F3 R F | E2 R C E G3 | R F A Bb3 A F | E G3 R2 G A | '
        'c3 B A G2 E | F# A2 D3 R D | F2 D G3 F D | E3 R G/ A/ G E C',
        '- | R3 E, G,3 R | R4 D F3 | R4 E2 R2 | - | R3 A, C2 D R | - | R2 C4 R2'),
    'Spät': F('Dm7 Am7 Bbmaj7 C7',
        'F A d3 c A G | E2 A G2 E C2 | D F2 A Bb c2 d | e3 d c2 R2'),
    'Acht': F('F6 Dm7 Gm7 C9 F6 D7 Gm7:C7 F6',
        'R F A c2! A F R | R D F A3 F R | R Bb A G2 D F G | R E2 G c Bb G E | '
        'R F A c2 d f e | d3 A F# A2 F# | G Bb2 A G2 E F | A3 G F2 R2',
        'C2 R3 A, C2 | A,2 R3 D F2 | G,2 R3 Bb,2 R | C3 R E2 R2 | C2 R6 | D2 R2 A, C D2 | D4 C4 | F4 R4'),
    'Feierabend': F('Bbmaj7 Am7 Gm7 Fmaj7 Bbmaj7 Am7 D7 Gm7:C7',
        'D3 A G F2 D | C E2 G E3 C | D3 F Bb A G D | E3 C A,2 C2 | '
        'D F3 A Bb c2 | B A3 E2 R G | F#2 A d3 c A | G2 F D E3 R'),
    'Marke': F('Gm7 C9 F6 F6',
        'R Bb A G2 D F G | R E2 G c Bb G E | R F A c2 d c A | F2 R C F3 R'),
}, (
    P('Stempel','wurl','electric kit',.91),
    P('Brief','sax','chord electric kit',.91,'piano'),
    P('Spät','piano','organ electric kit rise',.94),
    P('Acht','sax','chord electric power',1.03,'brass'),
    P('Brief','wurl','organ electric soft',.84,'piano'),
    P('Feierabend','piano','comp upright brush',.82),
    P('Spät','sax','chord electric kit rise',.95),
    P('Acht','sax','chord organ electric power',1.05,'brass'),
    P('Marke','wurl','electric kit',.87),
),swing=.049,room=1.16)

KURBELZUG = Song('Kurbelzug','Drei Wagen talwärts',STATION,116,4,'train',{
    'Lok': F('A A D7 E7',
        'A, C# E2 F# E2 C# | A, C# E2 A2 R2 | F# A2 F# D2 E F# | E2 D B,2 G#, B,2'),
    'Wagen': F('A A6 D D7 A F#m B7 E7',
        'R C# E2 A2 F# E | C#3 B, A,2 R2 | D F# A3 B A F# | D2 R D F#2 A2 | '
        'E2 C# B, A, C#2 E | F#2 A C#3 R2 | B, D# F#2 A G# F# D# | E5 R E F#',
        '- | R3 A, C# E F#2 | - | R4 D2 A,2 | - | R5 F# E C# | - | R4 B, D E2'),
    'Brücke': F('F#m C#m7 D A/C# Bm7 F#m7 B7 E7sus:E7',
        'F#3 A c#4 | B2 G#2 E3 C# | D2 E F# A3 B | c#3 B A2 R2 | '
        'B3 A F# D2 E | F#2 C#3 R F# E | D#2 F#3 G# A B | A4 G#2 R E'),
    'Tal': F('D A E7 A D A B7:E7 A',
        'A d3! c# B A F# | E2 C# E F# E2 A | G# B3 A G# F# D | C#3 E A2 R E | '
        'A d3 c# B A F# | E F#2 A c# B A2 | F#2 D# B, D E2 C# | A,5 R3',
        'D4 F#3 R | E2 R2 C#2 R2 | B,2 D2 E4 | R4 E3 C# | D4 F#2 D2 | C#4 R4 | B,4 G#,4 | R3 A, C# E A2'),
    'Rangieren': F('A A7 D D7 A E7 A E7',
        'C# E2 G G# A2 R | E3 G A2 c#2 | d A2 F# A F#2 D | C D2 F# A3 C | '
        'C#2 E F# E2 C# B, | G#, B, D2 E F# E D | C#2 E A3 R2 | B G#2 E D2 R E'),
    'Bremse': F('D A/C# B7:E7 A6',
        'A d3 c# B A F# | E F#2 A c# B A2 | F#2 D# B, D E2 C# | A,4 R4'),
}, (
    P('Lok','piano','train upright kit',.9),
    P('Wagen','steel','organ electric kit',.93,'piano'),
    P('Tal','piano','train electric power',1.,'clarinet'),
    P('Wagen','clarinet','train upright brush',.88,'nylon'),
    P('Brücke','piano','keys strings half electric rise',.86),
    P('Tal','sax','train organ electric power',1.01,'piano'),
    P('Rangieren','wurl','train electric kit',.95),
    P('Tal','piano','train electric power strings',1.04,'clarinet'),
    P('Bremse','steel','keys electric kit',.85)
),swing=.137,room=1.32)


LUFTFRACHT = Song('Luftfracht','Wolken über Gleis drei',STATION,102,3,'sky',{
    'Nebel': F('Bb Eb/Bb Gm Fsus4:F',
        'F3 D F Bb | c3 Bb G2 | D2 G A Bb2 | c3 A2 R'),
    'Abheben': F('Bb F/A Gm7 Eb Bb/D Cm7 Eb F',
        'D F Bb c2 Bb | A3 F2 D | G2 F D2 Bb, | Eb3 R D Eb | '
        'F2 G Bb3 | G Eb3 D C | Bb,2 Eb G2 Bb | A4 R F',
        '- | F2 C3 R | - | R3 G, Bb,2 | - | C2 G,3 R | - | R3 C2 D'),
    'Himmel': F('Eb F Gm7 Bb/D Eb Bb/F F7 Bb',
        'Bb3 G Bb c | A3 F A c | d3! c Bb G | F2 D F3 | '
        'G Bb c eb2 d | d3 c Bb2 | A2 G F C Eb | D4 R2',
        'Eb3 Bb,2 Eb | F3 C2 F | G3 D3 | Bb,3 D2 F | Eb3 G3 | Bb3 F3 | C2 Eb A,3 | Bb,4 R2'),
    'Wolke': F('Gm Dm7 Eb Bb/D Cm7 Gm/Bb A7 D7',
        'D2 G Bb2 A | F2 E D2 F | G3 F Eb2 | D2 F Bb3 | '
        'c3 G Eb F | G3 D2 G | A2 G E2 C# | D5 R'),
    'Windrad': F('Eb F/Eb Dm7 Gm7 Cm7 Bb/D Eb F7',
        'G2 Bb c2 Bb | A F C F2 A | d3 A2 F | G A Bb D3 | '
        'Eb3 G2 c | Bb2 F D3 | G2 Bb eb3 | c3 A2 F'),
    'Landung': F('Eb Bb/D Cm7:F7 Bb',
        'G Bb c eb2 d | d3 c Bb2 | G Eb C A,2 C | Bb,5 R'),
}, (
    P('Nebel','piano','harp strings',.79),
    P('Abheben','clarinet','roll upright light',.90,'nylon'),
    P('Himmel','piano','strings upright kit',1.,'horn'),
    P('Wolke','horn','harp half strings',.84,'',-12),
    P('Abheben','piano','harp upright brush',.87,'clarinet'),
    P('Windrad','flute','keys strings electric kit rise',.91),
    P('Himmel','piano','strings high brassline electric power',1.04,'clarinet'),
    P('Himmel','flute','roll strings electric power',1.02,'piano'),
    P('Landung','piano','harp strings',.78),
),room=2.15)
