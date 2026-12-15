"""Kanal 108. Analog colour, live drums and three independent hooks."""
from Partitur import Song, Phrase as F, Part as P

STATION = 'Kanal 108'
SENDEMAST = Song('Sendemast','Hinter dem Sendemast',STATION,105,4,'drive',{
    'Ruf': F('F#m D A E',
        'F#2 C# F# A2 G# E | D3 F# A B2 A | C#2 E A3 C# E | B,4 R4'),
    'Leitung': F('F#m7 Dmaj7 A E F#m7 D Bm7 C#7',
        'R2 C# F# A G#2 E | F#4 R D F# A | E2 C#3 A, C# E | G#3 E B,2 R2 | '
        'C#2 A G# F# E2 C# | D F#3 A3 B | F#3 D C# B,2 D | C#4 R2 C# E#',
        'F#,2 R2 C#2 R2 | D4 R4 | - | R4 E, G#, B,2 | - | - | B,4 F#,4 | G#,2 C#4 R2'),
    'Höhe': F('D E F#m A/C# D E Bm7 C#7',
        'F#2 A B d3 c# | B2 G# E R G# A B | c#3 A F# E2 F# | A4 R2 E F# | '
        'F#2 A B d3 c# | e2 B2 G#2 E2 | D F#2 B A F#2 D | E#5 R3'),
    'Signal': F('F#m D A E F#m D Bm7 E',
        'F#2! C# F# A2 G# E | D3 F# A B2 A | C#2 E A3 C# E | B,2 E B G# E2 R | '
        'F#2 C# F# A2 c#2 | d3 c# B A2 F# | D2 F#2 A3 B | G#4 E2 R2',
        'A,2 C#4 R2 | F#2 D4 R2 | E2 C#4 R2 | E3 B, R4 | C#2 A,4 R2 | F#3 E D2 A,2 | B,6 R2 | E2 G#2 B2 R2'),
    'Strom': F('Bm7 D6 F#m7 E Bm7 D C#7 C#7',
        'B,2 D2 F#3 E | D4 B,2 A,2 | F#, C# E F# A3 E | G#4 R4 | '
        'F# D2 B, D2 F# A | B3 A F# D2 F# | E#2 G#2 c#2 B2 | G#5 R3'),
    'Ausklang': F('D E F#m7 F#m',
        'F#2 A B d3 c# | B2 G#2 E2 C# E | F#3 A C#3 E | F#6 R2'),
}, (
    P('Ruf','mono','pad half sub',.87),
    P('Leitung','rhodes','chime pulse kit',.90,'brass'),
    P('Höhe','mono','pad sub kit rise',.93),
    P('Signal','reed','synth pulse flash',1.,'piano'),
    P('Strom','piano','strings pad',.72),
    P('Leitung','mono','offbeat pulse kit',.91,'rhodes'),
    P('Höhe','piano','pad sub kit rise',.99),
    P('Signal','reed','pad synth pulse flash',1.06,'piano'),
    P('Ausklang','rhodes','pad half sub',.79)
),room=1.89)

FLIMMERN = Song('Flimmern','Der rote Draht',STATION,114,4,'disco',{
    'Draht': F('Dm7 G7 Cmaj7 Am7',
        'R D F A2! F D R | B, D G2 R G A B | c B2 G E2 R D | C3 E A2 R2'),
    'Takt': F('Dm7 G7 Cmaj7 Am7 Dm7 G7 Em7 A7',
        'D3 A F R D F | G B2 G2 R D E | G3 E C2 E G | A3 E R2 E C | '
        'D F3 A2 c A | B2 G F D3 R | E G2 B A2 G E | C#3 A, E2 C#2',
        'R3 D4 R | R3 B,4 R | R3 C4 R | R3 A,4 R | R3 F4 R | R3 D4 R | R3 B,4 R | R3 A,4 R'),
    'Funkeln': F('Dm7 G7 Cmaj7 Am7 Dm7 G7 Am7 A7',
        'R D F A2 F D R | B, D G2 R G A B | c B2 G E2 R D | C3 E A2 R2 | '
        'R F A d2 c A F | G B d2 R d c B | A E2 C A,2 E G | A2 G E C#4',
        'F2 R3 A, D F | D3 R B,2 R2 | C3 R G,2 R2 | E2 C2 R4 | F3 R D2 R2 | B,3 D G4 | C2 R2 E2 R2 | A,2 C#2 E3 R'),
    'Kontakt': F('Fmaj7 Em7 Dm7 Am7 Fmaj7 Em7 Bm7b5 E7',
        'A3 E F2 A2 | B G2 E D2 R E | F2 D A,2 C D E | C2 R E G A2 B | '
        'c2 A G F2 C2 | E2 G2 B4 | A F2 D B,2 D F | E2 B,2 G#,3 R'),
    'Rot': F('Dm7 G7 Cmaj7 C6',
        'R D F A2 F D R | B, D G2 R G A B | c B2 G E D2 E | C4 R4'),
}, (
    P('Draht','brass','chop sub kit',.9),
    P('Takt','rhodes','offbeat electric kit',.93,'brass'),
    P('Funkeln','mono','chop offbeat electric flash',1.,'rhodes'),
    P('Kontakt','piano','pad half sub hands',.81),
    P('Takt','brass','chop pulse kit',.94,'wurl'),
    P('Funkeln','mono','offbeat electric flash',1.,'piano'),
    P('Kontakt','sax','comp pulse kit rise',.93),
    P('Funkeln','mono','chop pad electric flash',1.04,'rhodes'),
    P('Rot','brass','chop sub kit',.88),
),room=1.31)


NORDLICHT = Song('Nordlicht','Spulen im Nordlicht',STATION,86,4,'waves',{
    'Fjord': F('Ebadd9 Bb/D Cm7 Abmaj7',
        'G3 F Eb2 Bb,2 | D4 R F G Bb | c3 Bb G Eb2 D | C6 R2'),
    'Dunkel': F('Cm7 Abmaj7 Eb Bb/D Cm7 Abmaj7 Fm7 Bb',
        'G Eb3 R C D Eb | C3 Bb, Ab,3 C | Eb G3 F Eb2 G | D4 R2 D F | '
        'G2 c Bb G2 F Eb | C Eb3 G4 | Ab2 G F Eb C2 Ab, | Bb,4 R2 F2',
        'C2 R6 | R4 C2 Eb2 | G,4 R4 | R4 Bb,2 D2 | Eb4 R4 | Ab,2 C2 R4 | C4 R4 | D4 R4'),
    'Bogen': F('Ebadd9 Bb/D Cm7 Abmaj7 Eb/G Abmaj7 Fm7 Bb',
        'G3 F Eb2 Bb,2 | D4 R F G Bb | c3 Bb G Eb2 D | C3 Eb G2 R F | '
        'G Bb eb3 d c Bb | c2 Ab2 G Eb2 C | F2 C Eb2 F Ab2 | Bb5 R3',
        'Eb2 G,2 Bb,3 R | F2 D2 R4 | Eb2 C2 R4 | C2 Eb4 R2 | G3 F Eb3 R | Eb2 Ab,4 R2 | C3 Eb F2 R2 | F2 D2 Bb,4'),
    'Polar': F('Abmaj7 Eb/G Fm7 Cm7 Abmaj7 Eb/G Fm7 Bbsus4:Bb',
        'C Eb G2 Bb3 Ab | G3 F Eb2 Bb,2 | Ab,2 C2 F2 G Ab | G6 R2 | '
        'C2 Eb Ab c3 Bb | G Bb eb2 Bb4 | c2 Ab G F3 Eb | Eb3 C D3 R'),
    'Küste': F('Abmaj7 Bb Ebadd9 Eb',
        'Ab2 G2 Eb C2 Ab, | Bb,2 D3 F Eb D | Eb Bb, G,3 Bb,2 F | Eb6 R2'),
}, (
    P('Fjord','piano','pad half',.69),
    P('Dunkel','rhodes','chime sub kit',.87,'reed'),
    P('Bogen','mono','pad strings sub flash',1.,'piano'),
    P('Polar','piano','harp pad',.79),
    P('Dunkel','mono','offbeat sub kit',.83,'rhodes'),
    P('Bogen','piano','strings high pad sub flash',1.05,'reed'),
    P('Küste','rhodes','pad strings',.76),
),room=2.58)
