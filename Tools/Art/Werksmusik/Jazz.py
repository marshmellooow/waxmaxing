"""Jazz. Six arrangements for the small stage at the Kerzental foundry."""
from Partitur import Song, Phrase as F, Part as P

STATION = 'Jazz'


EIGHT = Song('NachAcht','Bernstein nach acht',STATION,128,4,'dance',{
    'Ruf': F('D69 Bm7:E9 Em9 A13',
        'R F# A d2! c# B A | F# E2 D R2 B, C# | E2 G2 B A F# E | C# A,2 R R2 E A'),
    'Kopf': F('D69 Bm7 Gmaj9 A9sus:A13 D69/F# Fdim7 Em9 A7b9',
        'F# A d3 c# B A | F#2 E D3 F# A | B2 d2 A G2 F# | E3 F# E2 R A | '
        'F# A B d e2 c#2 | d B2 Ab F R D F | G3 A F# E2 D | C# E G2 Bb A R2',
        'R5 F# E D | - | R4 D3 B, | R4 C#2 B, A, | - | - | R2 B,2 D4 | R5 G2 E'),
    'Steg': F('F#m7 B7b9 Em9 A13 F#m7:B9 Em9:A13 D69 Em7:A7',
        'A C# E F# A2 G#2 | F# D#2 B, R C D# F# | G3 B e d B2 | A2 G E C# E G A | '
        'C# E F#2 D#2 C# B, | B, D E2 C# E G2 | F#2 A3 D R2 | R4 E G A C#',
        '- | R4 A2 F#2 | - | R4 A,2 C#2 | - | R5 A, C#2 | R3 F# A d3 | -'),
    'Tenor': F('Dmaj9 Bm9 Em9 A13 F#m7 Fdim7 Em9 A13',
        'R A, D F# A2 C# E | F# B A F# D B, A, R | E G F# E D B, D E | G2 E C# A,2 R E | '
        'A C# E G# A E F#2 | Ab2 F D B, Ab, R F | G F# E Eb D B, A, G, | E, G, A, C# E G B A'),
    'Tasten': F('Gmaj9 C13 F#m7 B7#5 Em9 A13 D69 F#m7:B7',
        'R2 B, D F# A d3/ R/ | e d Bb G E3 G | A3 F# E C# B, A, | D# F#/ G/ B D# G2 F#2 | '
        'E3 F# G B e2 | R C# E G B A E C# | D F# A B d c# B A | F#2 R2 D# F# B2'),
    'Schluss': F('Em9 A13 D69 D69',
        'G B2 A F# G E2 | C# E G B A2 R2 | R F# A d3 B A | d4! R4'),
},(
    P('Ruf','tenor','trio two',.87),
    P('Kopf','tenor','trio four ride',.98,'piano'),
    P('Steg','piano','rail four ride',.92,'muted'),
    P('Kopf','muted','trio two sweep',.92,'arch'),
    P('Tenor','tenor','trio four ride',1.03),
    P('Tasten','piano','rail four ride',.98),
    P('Steg','vibes','trio two sweep',.91,'tenor'),
    P('Kopf','trumpet','trio four ride',1.06,'tenor'),
    P('Steg','tenor','trio four ride',1.01,'muted'),
    P('Kopf','piano','rail four ride',1.01,'trumpet'),
    P('Schluss','tenor','trio two ride stops',1.05)
),swing=.139,room=1.27)


CAFE = Song('Gleiscafe','Café am Gleis',STATION,116,4,'rio',{
    'Terrasse': F('F69 Gm9:C13 F69 Gm9:C13',
        'R2 G A c2 A G | Bb A G F E3 R | C3 F A2 G F | G2 Bb A G3 R'),
    'Mittag': F('Fmaj9 Fmaj9 Gm9 C13 Am7 D7b9 Gm9 C13',
        'R2 G A c2 A G | A3 F C2 A,2 | Bb, D F2 A2 G F | E2 G E D3 R | '
        'C2 E G B2 A G | F#3 Eb D2 R A, | Bb, D F G A3 F | G E2 D C R C D',
        'C3 R5 | R3 E F2 G2 | - | R3 Bb,2 G,3 | - | R4 C2 A,2 | - | R4 Bb,3 R'),
    'Schatten': F('Fmaj9 Am7:D9 Gm9 C13 Bbmaj9 Bbm6 F69 Gm7:C13',
        'F2 A3 c2 A | G E C2 D F# A2 | Bb3 A G D2 Bb, | C E G2 R4 | '
        'D F A3 c3 | db c2 G Bb G F Db | C2 F2 A2 G F | D2 A, C E3 R',
        '- | R3 A, C E2 R | - | R2 Bb,2 D E G2 | - | R3 Db2 Bb,3 | - | R3 F G Bb2 A'),
    'Brise': F('Am9 D13 Am9 D7b9 Gm9 C13 Gm9 C7b9',
        'A3 B c2 E2 | F# A3 B A F# E | G2 B A E3 C | D3 Eb F#2 D C | '
        'Bb, D F G A2 c2 | A G2 E D2 C2 | R2 D G Bb2 A G | E2 Db Bb, C4'),
    'Kaffee': F('Fmaj9 Am7:D7 Gm9 C13 Bbmaj9 Bbm6 F69 Gm7:C13',
        'R C E F A c A F | E G A2 F# D C A, | Bb, D2 F G Bb A G | R G Bb d c G E C | '
        'D3 F A c d Bb | G Db F Bb G F Db2 | C F A G E2 D C | D F2 A G E C2'),
    'Meersalz': F('Fmaj9 Fmaj9 Gm9 C13 Am7 D7b9 Gm9 C13',
        'A c2 A F2 R G | A G E F C3 R | F2 D Bb, D F A2 | G2 E2 A G F E | '
        'C3 E G B d c | A2 F# Eb D2 C D | Bb,2 D2 F G Bb A | G Bb E2 C4'),
    'Abend': F('Bbmaj9 Bbm6 F69 F69',
        'D F A3 c2 A | Bb G F Db G2 F Db | C E F A G2 C2 | F5 R3')
},(
    P('Terrasse','vibes','nylon clave',.78),
    P('Mittag','tenor','nylon clave rio',.92,'felt'),
    P('Schatten','tenor','nylon couch clave rio',.97,'vibes'),
    P('Brise','vibes','nylon clave ticks',.87),
    P('Mittag','piano','nylon clave rio',.95,'tenor'),
    P('Kaffee','nylon','trio clave rio',.94),
    P('Meersalz','vibes','nylon clave rio',.93),
    P('Brise','piano','nylon two sweep',.83),
    P('Schatten','muted','nylon couch clave rio',1.01,'felt'),
    P('Mittag','tenor','nylon clave rio',.96,'vibes'),
    P('Abend','arch','trio two',.81)
),swing=.007,room=1.46)


BLUES = 'F9 Bb9 F9 Cm7:F13 Bb9 Bdim7 F9/C D7b9 Gm9 C13 F9:D7 Gm7:C13'
BRASS = Song('Messing','Zwölf Takte Messing',STATION,144,4,'bricks',{
    'Blech': F(BLUES,
        'R C Eb E F2! R C | Db D F2 Bb,3 R | R C Eb E F2! A c | Bb G2 Eb C3 R | '
        'Bb,2 D F Ab2 F D | B, D F Ab B3 R | c2 A F Eb E F2 | F# A2 F# Eb2 C2 | '
        'D F G3 A2 G | E G Bb2 A G E2 | F C R A, D F# R A, | Bb,2 D C E G R2',
        'R5 A3 | - | R5 F3 | - | R2 Bb3 R3 | R2 Ab3 R3 | - | R4 F#3 R | '
        '- | R4 G3 E | - | R4 E2 G2'),
    'Antwort': F(BLUES,
        'F2 A R4 C | Bb, D F3 R3 | A3 G F Eb2 C | G2 Eb2 F3 R | '
        'D F Ab2 G F D2 | D F B Ab F D2 R | C Eb E F A2 G F | F# Eb2 D C2 R A, | '
        'Bb, D F G Bb3 F | E3 G A2 Bb G | A2 G F F#2 D C | D2 Bb,2 C2 R2',
        'R3 C Eb E F2 | R4 Bb, D F2 | R4 F2 A2 | R4 C A,2 R | - | R4 Ab2 B2 | '
        '- | R2 A2 F#2 D2 | - | R5 G2 E | - | R2 F2 E C2 R'),
    'Tenor': F(BLUES,
        'R2 A, C Eb F G Ab | A Bb A Ab F D Bb,2 | C F2 A c A G F | G Eb D C A, C D F | '
        'Ab2 R D F G Ab Bb | B d B Ab F D B, R | C2 Eb E F2 A2 | A F# A c A F# D2 | '
        'D2 R F G Bb d c | Bb G E C D E G2 | F2 C A, D F# A C | Bb, D F G A G E C'),
    'Tasten': F(BLUES,
        'R F A c R A Ab F | D F Ab A Bb2 Ab F | C2 Eb2 F2 R A | C Eb G Bb A2 Eb C | '
        'Bb, D R F Ab F G F | D Ab D F B2 R D | A, C Eb E F F# G Ab | A2 R Eb F# A c2 | '
        'Bb A G F D Bb, R D | E G Bb2 R G A Bb | c A G F F# A F# D | G2 D F E C2 R'),
    'Vier': F(BLUES,
        'R C F2 A2 c2 | d2 Bb Ab F2 D2 | C2 F2 Eb E F A | G Eb2 D C3 R | '
        '- | - | - | - | G2 F D Bb,2 D2 | E G Bb G E2 D C | R2 C F F#2 A2 | G F D2 C E G R',
        '- | - | - | - | D2 F Ab Bb3 Ab | B Ab2 F D2 B,2 | C2 Eb E F A c A | F# Eb D C A,2 D2 | '
        'R4 G2 Bb2 | - | R4 F#2 D2 | R2 G E C2 R2'),
    'Schluss': F('F9 Bb9 F9 Cm7:F13 Bb9 Bdim7 F9/C D7b9 Gm9 C13 F69 F69',
        'R C Eb E F2! R C | Db D F2 Bb,3 R | R C Eb E F2! A c | Bb G2 Eb C3 R | '
        'Bb,2 D F Ab2 F D | B, D F Ab B3 R | c2 A F Eb E F2 | F# A2 F# Eb2 C2 | '
        'D G3 Bb2 A G | E G Bb2 c Bb G E | F2 R C Eb E F A | c4! R4',
        '- | R2 F2 D2 Bb,2 | - | R2 Eb2 C4 | - | R2 F3 Ab3 | - | R2 D3 F#3 | '
        '- | R4 E2 Bb,2 | A,2 R2 C2 Eb2 | F4 R4')
},(
    P('Blech','tenor','trio two ride stops',.95,'trumpet'),
    P('Antwort','trumpet','trio four ride',1.,'trombone'),
    P('Tenor','tenor','trio four ride',.96),
    P('Tasten','piano','rail four ride',.96),
    P('Vier','muted','trio two sweep',.9,'tenor'),
    P('Antwort','trombone','trio four ride',.98,'trumpet',-12),
    P('Blech','piano','rail four ride',1.,'tenor'),
    P('Schluss','trumpet','trio four ride',1.05,'trombone')
),swing=.132,room=1.18)


DOORS = Song('Offen','Offene Türen',STATION,114,3,'three',{
    'Wendel': F('Ebmaj9 Fm9:Bb13 Eb69 Fm9:Bb13',
        'Bb2 G F Eb2 | C Eb G F D2 | Bb, Eb F G2 R | Ab F D2 R2'),
    'Tür': F('Ebmaj9 Gm7 Abmaj9 Bb13 Ebmaj9 Cm9 Fm9 Bb13',
        'Bb2 G F Eb2 | D F2 G Bb2 | c3 Bb Ab G | F2 D3 R | '
        'G Bb2 G F Eb | D2 Eb2 G2 | F C Eb G Ab2 | F2 D2 R2',
        '- | R3 Bb,2 D | - | R3 Bb, D F | - | R2 C2 Eb2 | - | R2 Bb,2 D2'),
    'Tanz': F('Abmaj9 G7b9 Cm9 F9 Fm9 Bb13 Eb69 Bbm9:Eb13',
        'C2 Eb F G2 | Ab2 F D B,2 | G, C Eb G3 | A3 G F2 | '
        'Ab2 G2 C2 | D F2 Ab G F | Eb3 G Bb2 | F2 Db2 C2',
        'R2 G,3 R | - | R3 Eb2 C | - | R3 Ab,2 C | - | R2 G2 Eb2 | -'),
    'Fremder': F('Dbmaj9 Eb9sus Cm9 F13 Fm9 Bb13 Gm7 C7b9',
        'F Ab3 F Eb | Db Eb F Bb2 R | G3 Eb D C | A, C2 D F2 | '
        'Ab c2 Ab G F | G F D Bb,2 C | D3 F Bb A | G E2 Db Bb,2'),
    'Glas': F('Ebmaj9 Gm7 Abmaj9 Bb13 Ebmaj9 Cm9 Fm9 Bb13',
        'R G Bb d c Bb | A G2 D Eb F | G Ab c Bb Ab2 | F2 G F D Bb, | '
        'Eb D Eb F G Bb | c G Eb2 D C | Ab, C Eb F G Ab | Bb G F D Bb,2'),
    'Stufen': F('Abmaj9 Abm6 Gm7 C7b9 Fm9 Bb13 Eb69 Fm9:Bb13',
        'Eb2 G F Eb C | B, Eb Ab3 F | D F G Bb A G | E F E Db C2 | '
        'C Eb F2 Ab2 | Bb2 G F D2 | G2 Eb F G2 | Ab G F D R2'),
    'Ausgang': F('Abmaj9 Bb13 Eb69 Eb69',
        'c2 Bb G Eb2 | F D2 Bb, C D | Eb G Bb c Bb G | Eb4 R2')
},(
    P('Wendel','piano','two',.79),
    P('Tür','vibes','trio two sweep',.9,'arch'),
    P('Tanz','clarinet','trio four ride',.99,'vibes'),
    P('Tür','clarinet','rail two sweep',.91,'felt'),
    P('Fremder','piano','rail four ride',.97),
    P('Glas','vibes','trio four ride',1.0),
    P('Stufen','clarinet','trio four ride',.93),
    P('Fremder','vibes','trio two',.81),
    P('Tür','piano','rail two sweep',.92,'vibes'),
    P('Tanz','tenor','trio four ride',1.04,'clarinet'),
    P('Stufen','vibes','trio four ride',1.01),
    P('Tür','clarinet','trio two sweep',.91,'tenor'),
    P('Ausgang','vibes','trio two',.79)
),swing=.078,room=1.8)


TABLE = Song('Tisch','Der letzte Tisch',STATION,72,4,'candle',{
    'Kreis': F('Bbmaj9 Ebm6/Bb Bbmaj9 Dm7:G7b9',
        'D3 F A4 | Gb2 F Eb C3 R | Bb, D F2 A2 c2 | A4 R4'),
    'Blau': F('Bbmaj9 Gm9 Cm9 F13 Dm7 G7b9 Cm9 F13',
        'R D F2 A3 G | F3 D2 R D Bb, | C2 D Eb G2 Bb G | F3 Eb D C2 R | '
        'A, D2 F A3 F | Ab G F D B,2 R G, | Bb,2 C Eb G3 F | A4 G F Eb C',
        '- | R5 F G A | - | R3 C A,2 G,2 | - | R5 D F2 | - | R2 C2 A,3 R'),
    'Lampe': F('Bbmaj9 Gm9 Cm9 F13 Bb69 Bb7 Ebmaj9 Ebm6',
        'D3 F A2 Bb2 | F2 D2 Bb,3 R | C3 D Eb2 G2 | A2 F Eb C4 | '
        'D F3 Bb A G F | Ab2 D F C2 Bb,2 | G4 F2 D Eb | C6 R2'),
    'Messing': F('Dm9 G13 Cmaj9 Am7:D9 Gm9 C13 Cm9 F13',
        'A3 G F E2 D | B,2 D E G3 A | B c3 G2 D C | G3 E F#2 E D | '
        'Bb, D F A Bb3 G | E2 D C A,2 R F, | G, Bb, C D Eb2 G2 | A2 F2 C4'),
    'Solo': F('Bbmaj9 Gm9 Cm9 F13 Dm7 G7b9 Cm9 F13',
        'R F A c d c A F | Bb3 A G D2 Bb, | C G Eb2 D C2 R | A, C Eb G A3 F | '
        'E F2 D C2 A, D | F Ab G F D B,2 G, | G, C D Eb G2 F D | Eb C A,2 F,2 R2'),
    'Gläser': F('Ebmaj9 Ebm6 Bb69 Bb69',
        'G2 F D Eb3 Bb, | C3 Eb Gb2 F Eb | D3 F G2 F D | Bb,6 R2')
},(
    P('Kreis','felt','rest trio',.73),
    P('Blau','muted','trio two sweep',.93,'piano'),
    P('Lampe','tenor','trio two',.91),
    P('Messing','piano','rail two sweep',.88),
    P('Solo','tenor','trio four sweep',1.02),
    P('Blau','vibes','trio two sweep',.93,'muted'),
    P('Gläser','muted','trio rest',.72)
),swing=.109,room=2.03,lead_gain=1.01)


MORNING = Song('Fruehlicht','Mit dem ersten Licht',STATION,164,4,'rush',{
    'Wecker': F('D69 B7b9 Em9 A13 D69 B7b9 Em9 A13',
        'R2 D F# A2 B2 | c2 B A F# D#2 R | E G B d c# B A G | F# E C#2 R4 | '
        'D2 A2 B2 d2 | c B A F# D# E F#2 | G E F# G B3 A | G2 C# E A3 R',
        'A,2 D2 R4 | R4 A,2 D#2 | - | R3 C# E G2 E | R4 F#3 A | - | R4 E D C# B, | R3 G E C#2 R'),
    'Markt': F('D69:B7 Em9:A13 D69:B7 Em9:A13 D9 D9 G69 Gm6:A13',
        'A F# E D D# F# A2 | B2 G E C# E G2 | F# D2 E F# D# B, A, | G, B, D E C#2 R C# | '
        'D F# A c d c A2 | F# E D F# A2 c A | B3 G D B, D E | G Bb2 A G E C# E',
        'R4 D#2 B,2 | - | R4 A3 F# | - | R4 F# E D C | - | R3 D G2 B2 | -'),
    'Wolken': F('F#9 F#9 B9 B9 E9 E9 A9sus A13',
        'A#2 G# F# E2 C# E | F# A# c# e d# c# A# G# | F#2 D# F# B A G# F# | D#3 F# A2 B2 | '
        'B G#2 F# E D E G# | B2 d c# B G# F# E | D3 G A B d2 | c# B A G F# E C#2'),
    'Saiten': F('Dmaj9 B7b9 Em9 A13 F#m7 B7b9 Em9 A13',
        'D F# A c# d A F# E | F#2 D# B, A, B, C D# | E R G B d B G F# | E C#2 A, C# E G A | '
        'c# A F# E C# E G# B | A F# D#2 C B, A, F#, | G, B, D E G F# E D | C#3 E A2 G E'),
    'Stadt': F('D69 B7b9 Em9 A13 D9 D9 G69 Gm6:A13',
        'R F# A B d e d A | F# A c B A F# D# B, | G, R B, D E G B d | c# A G E C# E G E | '
        'D F# A c R A F# F | E F F# A c d c2 | B d e d B A G E | D E G Bb A G E C#'),
    'Vier': F('D69 B7b9 Em9 A13 F#m7 B7b9 Em9 A13',
        'D2 E F# A d B A | F#3 D# B, C D# F# | G B d c# B G E F# | A3 G E C# A,2 | '
        '- | - | - | -',
        '- | - | - | - | C# E F# A c# A G# E | F#2 D# B, C D# F# A | G2 B d e d B G | E G F# E C# A,2 R'),
    'Fenster': F('D69 Bm9 Gmaj9 A9sus:A13 D69 C#7b9:F#7 Bm9 E9',
        'F# A d3! c# B A | F#2 E D3 F# A | B2 d2 A G2 F# | E3 F# E2 R A | '
        'F# A B c# d e d A | G# F D C# E F# A#2 | B A F# D B, D F# A | G#2 F# E D E F# G#'),
    'Schluss': F('Em9 A13 D69 B7b9 Em9 A13 D69 D69',
        'B G2 E D E G B | A2 G E C# E G2 | F#2 A2 B A F# E | D#2 F# A B c B F# | '
        'G E2 D B, D E2 | C# E2 G A3 R | R F# A d2! R A B | d5! R3',
        '- | R3 E C#2 A,2 | - | R4 F#3 R | - | R4 E3 R | R F#2 A2 R D E | F#5 R3')
},(
    P('Wecker','clarinet','trio two ride stops',.92,'muted'),
    P('Markt','tenor','trio four ride',1.,'trumpet'),
    P('Wolken','clarinet','trio four ride',1.0),
    P('Markt','trumpet','rail four ride',1.01,'tenor'),
    P('Saiten','arch','trio four ride',.91),
    P('Stadt','piano','rail four ride',.96),
    P('Vier','tenor','trio two sweep',.9,'muted'),
    P('Wolken','vibes','trio two sweep',.83),
    P('Stadt','clarinet','trio four ride',.96),
    P('Vier','trumpet','trio four ride',1.02,'tenor'),
    P('Markt','piano','rail four ride',.98,'clarinet'),
    P('Fenster','tenor','trio two sweep',.94),
    P('Wecker','trumpet','trio four ride',1.04,'clarinet'),
    P('Schluss','clarinet','trio four ride',1.08,'tenor')
),swing=.116,room=1.35)
