"""Lo-Fi. Six small beat tapes for the Werksradio, written in eighth-note units."""
from Partitur import Song, Phrase as F, Part as P

STATION = 'Lo-Fi'


BAND = Song('Magnetband','Bernstein auf Band',STATION,74,4,'dust',{
    'Kassette': F('Dmaj9 Bm9 Gmaj9 A13',
        'F# A d3~ c# B A | F#3 R E F# A2 | B2 A G F#2 E2 | C#3 R3 E A'),
    'Laden': F('Dmaj9 C#m7b5:F#7 Bm9 Am9:D13 Gmaj9 F#m7:Bm7 Em9 A13',
        'R F# A2 d2 A2 | G E2 R F#2 E C# | D2 F#2 A3 R | G E C2 B, R C D | '
        'E3 D B,2 D E | F#2 C#2 D3 F# | B2 A G F#2 E2 | E2 C#3 R2 A,',
        '- | R6 A,2 | R4 D E F#2 | - | R4 B3 A | - | - | R4 A2 G2'),
    'Umkehr': F('Gmaj7 F#m7 Bm9 E9:A9sus',
        'B, D F#4 R2 | A, C# E3 R3 | D F# B3 A F#2 | E3 B, R2 E A'),
    'Fenster': F('D69 Bm9 Gmaj9 A9sus:A13 Dmaj9 Bm7:Bm9 Em9:A13 D69',
        'F# A d3! c# B A | F#2 E D3 F# A | B2 d2 A G2 F# | E3 F# E2 R A | '
        'F# A d2 e2 c#2 | B3 A F# E D2 | E2 B, D C# A,2 B, | D4 R4',
        '- | R5 B, D E | - | R5 A, C#2 | D3 R5 | R4 B,2 D2 | - | R3 F# A d3'),
    'Foto': F('Bm9 F#m7 Gmaj9 D69/F# Em9 F#m7:Bm7 Gmaj9 A13',
        'R2 B, D F#2 A2 | C#5 R E F# | G3 A B2 A2 | F#3 E D2 R2 | '
        'B, E F#2 G3 E | C#2 E2 D3 B, | A,3 D F#3 E | C#3 A, R2 E A',
        'R4 d4 | R4 A4 | - | R4 A2 F#2 | - | R4 F#3 D | - | R3 G E2 R2'),
    'Bandende': F('Gmaj9 Gm6 D69/A D69',
        'F#3 E D2 B,2 | Bb, D G2 E3 D | A,2 D2 F# A3 | D5 R3')
},(
    P('Kassette','felt','couch rest',.79),
    P('Laden','arch','couch round beat',.93,'felt'),
    P('Umkehr','vibes','bench floor ticks warm',.79),
    P('Fenster','rhodes','bench round beat warm',1.,'arch'),
    P('Foto','felt','couch round beat light',.87,'vibes'),
    P('Umkehr','nylon','bench rest bow',.83),
    P('Fenster','felt','couch round beat bow',1.04,'vibes'),
    P('Bandende','rhodes','rail spell',.76),
),swing=.049,room=1.87)


TRAIN = Song('Gleislicht','Letzte Bahn nach West',STATION,82,4,'wagon',{
    'Schienen': F('Fm9 Dbmaj9 Abmaj9 Eb13',
        'R2 C2 F Ab2 G | F2 Eb C R2 F Ab | G3 Eb C Bb,2 Ab, | Bb,4 R2 Eb C'),
    'Abfahrt': F('Fm9 Dbmaj9 Abmaj9 Eb13 Fm9 Bbm9 Cm7 Eb9sus:Eb13',
        'C2 R F Ab2 G Eb | F3 Ab c2 Ab F | C2 G2 Eb C2 Ab, | Bb,2 Eb G F3 R | '
        'C2 F2 Ab2 Bb c | db3 c Ab F Db2 | G2 Eb2 Bb,2 Eb F | Ab G F2 Eb3 R',
        'R4 C2 Eb2 | - | R4 G,2 Ab,2 | R4 Bb,3 R | - | R5 F G Ab | - | R5 G2 Eb'),
    'Vorbei': F('Bbm9 Cm7 Dbmaj7 Eb9sus:Eb13',
        'Ab,2 Bb, Db F2 R2 | G,2 Bb, C Eb3 G | Ab3 G F2 Eb Db | Bb,2 Db F G3 R'),
    'Lichter': F('Ab69 Cm7 Dbmaj9 Eb9sus Fm9 Cm7 Bbm9 Eb13',
        'c3 Bb Ab2 F Eb | G2 F Eb C3 R | F2 Ab2 c db2 Ab | Eb F2 Bb,2 R Eb G | '
        'Ab2 c3 Bb Ab F | G3 R Eb C Bb, G, | F, Ab, Bb,2 Db2 F2 | G2 F/ Eb/ Db Eb3 C',
        '- | R3 G, Bb, C3 | - | R3 Ab, Bb, Db3 | R4 C2 F2 | - | - | R4 G, Bb, C2'),
    'Tunnel': F('Dbmaj9 Abmaj9/C Bbm9 Fm9 Dbmaj9 Cm7 Bbm9 Eb13',
        'F5 R2 Eb | C3 Bb,2 Eb2 C | Db4 F2 Ab Bb | Ab3 F G2 R2 | '
        'c2 Ab2 F2 Eb2 | G4 Eb2 C2 | Bb, Db F2 Ab F2 Db | G4 R4'),
    'Bahnsteig': F('Fm9 Dbmaj9 Eb9sus Ab69',
        'C3 F Ab2 G F | Eb2 C2 F3 R | Bb, Db F2 Eb2 R C | Ab,5 R3')
},(
    P('Schienen','marimba','bench ticks',.74),
    P('Abfahrt','arch','chops round beat',.98,'marimba'),
    P('Vorbei','wurl','bench floor beat stop',.93),
    P('Lichter','tenor','couch round beat',1.02,'felt'),
    P('Tunnel','felt','rail spell round warm',.78),
    P('Abfahrt','marimba','couch round beat',.93,'tenor'),
    P('Lichter','arch','chops round beat warm',1.04,'marimba'),
    P('Bahnsteig','felt','couch rest',.74),
),swing=.036,room=1.48)


RAIN = Song('Dachrinne','Regen am Gießhof',STATION,69,4,'puddle',{
    'Tropfen': F('Am9 Em9 Fmaj9 G69',
        'E2 B, C E3 R | G2 E2 B,4 | C E G3 A2 G | D6 R2'),
    'Ringe': F('Am9 Em9 Fmaj9 G69 Am9 Em7 Fmaj9 E7b9',
        'E2 B, C E3 R | G2 E2 B,2 D E | C E G3 A2 G | D4 R2 B, C | '
        'A,2 C2 E2 A2 | B3 A G E2 R | F2 C E G3 F | E2 D B, G#,3 R',
        '- | R4 G3 R | R4 A,2 C2 | - | R4 E3 C | - | R4 A,2 C2 | R4 E3 R'),
    'Rinne': F('Dm9 G13 Cmaj9 E7sus:E7',
        'R F A c B A2 F | E2 D2 B,3 D | C3 E G2 B2 | A2 G#2 E2 B,2'),
    'Fensterplatz': F('Fmaj9 G13 Em9 Am9 Dm9 Em7 Fmaj9 E9sus:E7b9',
        'A4 G2 E2 | B3 G D E3 | F# E2 D B,2 R2 | C3 B, A, E,2 R | '
        'A, C2 E F2 A2 | G2 B2 d3 B | c3 A G E2 F | D3 B, E3 R',
        'R4 E C2 R | - | R4 B2 G2 | - | - | R4 E D B,2 | - | R3 A, G#,4'),
    'Dunst': F('Dm9 Am9 Em9 Fmaj9',
        'R2 A,2 D4 | C4 R2 B, C | B,3 E G4 | A3 G E4'),
    'Sonne': F('Fmaj9 G69 Am9 Am9',
        'C E G3 A2 G | D3 E B,2 D2 | C2 B, A, E3 R | A,5 R3')
},(
    P('Tropfen','harp','bench rest',.73),
    P('Ringe','felt','couch round beat light',.9,'harp'),
    P('Rinne','vibes','bench floor warm',.88),
    P('Fensterplatz','arch','couch round beat',1.01,'felt'),
    P('Dunst','rhodes','bench rest',.68),
    P('Ringe','harp','couch round beat warm',.91,'arch'),
    P('Fensterplatz','felt','couch round beat bow',1.,'harp'),
    P('Sonne','harp','bench rest',.71),
),swing=.044,room=2.23,lead_gain=.97)


SUGAR = Song('Zucker','Zwei Stück Zucker',STATION,86,4,'honey',{
    'Terrasse': F('Cmaj9 A7b9 Dm9 G13',
        'G2 A G R E D2 | E C#2 Bb, A,2 R E | F2 A2 C E D2 | B,3 G, R2 C D'),
    'Kaffee': F('C69 Em7 A9sus A7b9 Dm9 G13 Cmaj9 Gm9:C13',
        'R G A G R E D2 | E F#2 G B2 G E | A2 B2 G E2 D | C#3 E Bb,2 A,2 | '
        'C2 D F A3 G | E2 D B, G,2 B, D | E G2 A G E2 D | Bb, D2 F E3 R',
        'C3 R5 | R4 D E G2 | - | R4 E2 G2 | - | R4 F2 D2 | - | R4 C2 G,2'),
    'Milch': F('Fmaj9 Fm6 Em9 A7b9 Dm9 G13 C69 Dm7:G13',
        'A2 G A c2 G F | Ab c2 Ab F3 E | G2 B2 d3 c | Bb E2 C# A,2 R E | '
        'F A2 F D2 C2 | B, D F2 E2 B,2 | C3 E G3 A | F2 D2 R2 C D'),
    'Garten': F('Am9 D13 Dm9 G13 Em9 A7b9 Dm9 G9sus:G13',
        'E3 C A,2 B,2 | C D F# A2 F# D2 | F3 E D2 R A, | B, D2 F E3 R | '
        'B,2 D E G4 | Bb3 G E C#2 R | F2 A2 c A F2 | G2 C D B,3 R',
        '- | R4 D3 C | - | R2 B,2 D4 | - | R3 E C#2 Bb,2 | - | R5 G2 E'),
    'Nachschlag': F('Fmaj9 Fm6 Em9 A7b9 Dm9 G13 C69 C69',
        'A G2 E C2 R2 | Ab2 G F D3 R | G B2 G F# E2 D | C#2 G E C#2 A,2 | '
        'D3 A F2 E2 | D B,2 G, R4 | C E G3 A G E | C6 R2')
},(
    P('Terrasse','arch','bench ticks',.81),
    P('Kaffee','felt','nylon round beat',.93,'marimba'),
    P('Milch','marimba','couch round beat',.96),
    P('Kaffee','nylon','couch round beat light',.87,'felt'),
    P('Garten','rhodes','nylon round ticks',.85,'arch'),
    P('Milch','felt','couch round beat warm',1.04),
    P('Nachschlag','arch','bench round beat light stop',.9)
),swing=.019,room=1.44)


INK = Song('Tintenblau','Tintenblau',STATION,78,4,'ink',{
    'Tinte': F('F#m9 C#m7 Dmaj9 Bm9:C#7',
        'C#3 A, G#, A,2 B, | E4 R2 D# E | F#3 A c#2 B A | F#2 E D C#3 R'),
    'Rand': F('F#m9 E69 Dmaj9 C#m7 Bm9 C#m7 Dmaj9 C#7sus:C#7',
        'C#2 R A, G#, A,2 B, | E2 G#3 F# E2 | F#3 A c#2 B A | G# E2 C# R2 B, C# | '
        'D3 F# A B A F# | E2 C#2 G#,2 R B, | A, D F#2 E3 D | C#3 B, G#,4',
        'R4 E3 F# | - | R4 D E F#2 | R4 B2 G#2 | - | R4 E3 R | - | R3 F# F3 R'),
    'Schatten': F('Amaj9 E69/G# F#m9 C#m7 Dmaj9 A69/C# Bm9 C#7b9',
        'E3 B A G# E2 | B,2 E3 G#2 R | A2 C#2 E G# A2 | B G# E2 C#3 R | '
        'R D E F# A2 B2 | c#3 B A F# E2 | D3 F# C# B,2 D | F3 D C#3 R',
        'R4 A,2 C#2 | - | R4 B, C# E2 | - | R4 D3 E | - | R4 F#3 R | -'),
    'Schrift': F('Bm9 E13 Amaj9 Dmaj9 G#m7b5 C#7b9 F#m9 F#7b9',
        'D3 B, F#3 R | G# E2 B, D3 C# | C#3 A, B, C# E2 | A2 R F# E A3 | '
        'B G#2 D F#3 D | F2 G#2 D C#2 R | B, C#2 E F#3 A | E3 C# A#2 G2'),
    'Morgen': F('Bm9 C#7sus:C#7 F#m9 F#m9',
        'D2 F#3 E D B, | C#2 G#2 F G#2 R | A, C# F#2 G#2 E C# | F#,5 R3')
},(
    P('Tinte','wurl','bench rest',.78),
    P('Rand','muted','couch round beat',.94,'felt'),
    P('Schatten','felt','chops floor beat warm',1.,'arch'),
    P('Schrift','tenor','bench round ticks',.84),
    P('Rand','arch','couch floor beat light',.88,'muted'),
    P('Schatten','vibes','bench round beat bow',1.05,'wurl'),
    P('Morgen','felt','couch rest',.75)
),swing=.052,room=2.06,lead_gain=1.01)


ROOF = Song('Dachlicht','Licht unterm Dach',STATION,76,3,'loft',{
    'Hof': F('Gmaj9 D69/F# Em9 Cmaj9',
        'D2 B, D G2 | F#3 E D2 | B3 A G2 | E3 D R2'),
    'Stufen': F('Gmaj9 D69/F# Em9 Cmaj9 Gmaj9 B7b9 Em9 A9',
        'R D B, D G2 | F#3 E D2 | B3 A G2 | E D2 B, C2 | '
        'B,2 D3 G | F# D#2 B, A,2 | E2 G2 B2 | A2 F# E C#2',
        'R2 G,2 A,2 | - | R3 B, D2 | - | R4 B,2 | - | R3 E D2 | -'),
    'Himmel': F('Am9 D13 Gmaj9 Em9 Am9 D13 G69 G13',
        'E A3 G E | F# E2 C D2 | B, D G3 B | A F#2 E R2 | '
        'C2 E F# G2 | A c2 A F#2 | D B,2 D E2 | B,3 R D E',
        '- | R2 A,2 C2 | - | R3 B, D2 | - | R3 D E2 | - | R2 F2 D2'),
    'Wolke': F('Cmaj9 Bm9 Em9 D69 Cmaj9 G69/B Am9 D9sus',
        'G4 E2 | F#3 D B,2 | E3 G B2 | A4 F#2 | '
        'E G2 B d2 | B2 A2 G2 | E3 D C2 | D4 R2'),
    'Treppe': F('Em9 Bm9 Cmaj9 Gmaj9/B Am9 Bm7 Cmaj9 D13',
        'B, E2 F# G2 | F#4 R2 | E D2 B, C2 | B,4 D2 | '
        'C E2 G A2 | D2 F#2 A2 | G3 D E2 | F#4 R2'),
    'Letztes Licht': F('Cmaj9 D13 G69 G69',
        'E2 G A G E | D3 C A,2 | B, D E2 D2 | G,4 R2')
},(
    P('Hof','vibes','bench rest',.75),
    P('Stufen','felt','couch round beat light',.92,'harp'),
    P('Himmel','nylon','bench round beat warm',.99,'felt'),
    P('Wolke','rhodes','rail spell round',.79),
    P('Stufen','vibes','couch floor beat',.92,'arch'),
    P('Treppe','harp','bench round ticks',.8),
    P('Himmel','felt','couch round beat bow',1.06,'vibes'),
    P('Letztes Licht','nylon','bench rest',.73)
),swing=.035,room=2.27)
