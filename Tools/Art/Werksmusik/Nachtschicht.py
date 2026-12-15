"""Nachtschicht. Largo, a chamber miniature and a late-night electric set."""
from Partitur import Song, Phrase as F, Part as P

STATION = 'Nachtschicht'
BLAUSTUNDE = Song('Blaustunde','Wenn der Kessel schweigt',STATION,70,4,'blue',{
    'Licht': F('Am9 Fmaj7 C/E Gsus4:G',
        'R2 E3 D C B, | A,3 C E4 | G E2 D C3 G, | C4 B,2 R2'),
    'Leer': F('Am7 Em7 F6 C/G Dm7 Am/C F6 E7',
        'R2 E3 D C B, | B,3 G, E,2 R2 | A,2 C2 F2 C D | G,4 R4 | '
        'R A, D2 F3 E | E2 C3 B, A,2 | G, A, C2 F3 D | B,6 R2',
        'A,4 R4 | R4 E,2 G,2 | - | R3 E, G, C2 R | - | R4 E,2 G,2 | - | R4 G#,2 B,2'),
    'Oben': F('Fmaj7 G Cmaj7 Am7 Dm7 Em7 Fmaj7 Gsus4:G',
        'A3 G E2 C2 | D2 G3 R G A | B2 G E3 D E | C4 R B, C E | '
        'F3 E D2 A, C | E3 G B4 | A2 G2 E C2 D | C4 B,2 R2',
        'F,4 C3 E | D3 C B, D2 R | E3 D C4 | R4 A,4 | D4 C4 | B,2 D E G4 | F4 C4 | G,6 R2'),
    'Dunst': F('Dm7 Am7 Em7 Am7 Dm7 Am/C Bm7b5 E7',
        'D3 A F3 E | C2 E2 A,4 | B, D G2 B2 G E | E6 R2 | '
        'A3 G F E2 D | E2 G E2 D C2 | D2 F2 B,4 | G#,2 B,2 E4'),
    'Morgen': F('Fmaj7 G6 Am7 Am9',
        'A3 G E2 C2 | D3 E B,2 G,2 | A,2 C E2 D C B, | A,6 R2'),
}, (
    P('Licht','piano','half strings',.70),
    P('Leer','piano','finger upright half',.83,'cello'),
    P('Oben','piano','strings upright light',1.,'cello'),
    P('Dunst','clarinet','harp strings half',.81),
    P('Leer','cello','keys upright half',.78,'piano',-12),
    P('Oben','piano','finger upright strings high brush',1.,'clarinet'),
    P('Morgen','piano','half strings',.73),
),swing=.024,room=2.57)

GLASWIND = Song('Glaswind','Blau hinter Glas',STATION,76,3,'ice',{
    'Rose': F('Bm F#m/A G D/F#',
        'B,2 D F#3 | A3 F#2 C# | D2 G F#2 E | D4 R2'),
    'Reif': F('Bm7 F#m7 G D/F# Em7 Bm/D Gmaj7 F#7',
        'B,2 D F#3 | A3 F#2 C# | D2 G D2 E | D4 R D | '
        'E2 G2 B2 | F#3 E D2 | A,2 B, D F#2 | C#4 R2',
        '- | R3 A, C#2 | - | F#,3 A, D2 | - | R3 B, A, F#, | - | R3 F#, C# E'),
    'Schimmer': F('D A/C# Bm G D/F# G A7sus A7',
        'F# A d4 | c#2 e2 A2 | d2 B F#2 A | G4 R D | '
        'A2 F# E D E | B3 A G D | E2 A d3 | c#4 R A',
        'D3 F#3 | E4 R2 | F#3 D C# B, | D4 R2 | D3 A,3 | G3 D3 | A,2 D E3 | E4 R2'),
    'Frost': F('Em7 Bm/D A/C# D Em7 G F#7 Bm',
        'G2 B3 A | F# E D3 F# | E3 A2 E | F#3 D3 | '
        'E G B2 e2 | d3 B2 G | A#3 C#2 E | D5 R'),
    'Fenster': F('G D/F# Em7 A7 G D/A A7 Dadd9',
        'B2 G E D2 | F#3 A3 | G2 B2 d2 | c#4 R A | '
        'B d3 B G | F#2 D2 A,2 | E2 D C#2 A, | D5 R'),
}, (
    P('Rose','harp','half strings',.73),
    P('Reif','piano','harp',.85,'cello'),
    P('Schimmer','piano','harp strings',1.,'clarinet'),
    P('Frost','flute','roll strings',.91),
    P('Reif','cello','roll',.79,'harp',-12),
    P('Schimmer','piano','strings high harp',1.02,'violin'),
    P('Fenster','piano','harp strings',.93),
),room=2.84)


FUNKENFLUG = Song('Funkenflug','Docht im Regen',STATION,74,4,'rain',{
    'Tropfen': F('Bbmaj7 Am7 Gm7 C9',
        'R2 D F A3 R | G E2 C R2 E G | F2 D Bb,2 D F2 | E3 D C2 R2'),
    'Regen': F('Fmaj9 Dm7 Gm7 C9 Am7 D7 Gm7 C7sus:C7',
        'R2 A3 G E C | F A2 D3 R C | D F2 G Bb3 A | G4 R E F G | '
        'C2 E G A G2 R | F#3 A c2 A D | Bb, D F2 G2 F D | C3 G E3 R',
        '- | R3 F, A, C E2 | - | R3 C E G3 | - | D3 C R4 | - | R4 C2 R2'),
    'Laterne': F('Bbmaj7 Am7 Gm7 C9 Fmaj7 Dm7 Gm7 C9',
        'R2 D F A3 R | G E2 C R2 E G | F2 D Bb,2 D F2 | E3 D C2 R2 | '
        'R2 A c e3 R | d3 A F2 E F | G2 Bb A G3 D | E6 R2',
        'F3 R D4 | E3 R C4 | Bb,4 R4 | R3 G, Bb, D E2 | F3 R C4 | F4 D4 | D4 Bb,4 | C4 R4'),
    'Glut': F('Dm7 Am7 Bbmaj7 C7 Fmaj7 A7 Dm9 C7',
        'D2 A c d2 c A | G2 C E3 R E | F2 A2 d2 c A | Bb3 G E2 R C | '
        'A3 E G F2 C | C# E2 A G2 R C# | D4 F2 A2 | G2 E3 D C2'),
    'Nacht': F('Bbmaj7 C7 Fmaj7 F6',
        'F2 A3 G F D | C2 E G Bb2 A G | A3 G E C2 A, | F,6 R2'),
}, (
    P('Tropfen','rhodes','half pad',.72),
    P('Regen','muted','comp electric soft',.88,'nylon'),
    P('Laterne','rhodes','strings electric kit',.98,'sax'),
    P('Glut','piano','comp upright brush',.88),
    P('Regen','sax','comp electric kit',.89,'piano'),
    P('Laterne','rhodes','strings electric kit',1.01,'muted'),
    P('Nacht','piano','comp half',.71),
),swing=.078,room=1.89)
