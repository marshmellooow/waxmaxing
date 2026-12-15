"""The valley theme in the timed events. Keep picture sync and the engine stem."""
from Partitur import Song, Phrase as F, Part as P
from Duenenfunk import THEME

# 42 bars at 112 bpm. The first refrain starts exactly 30 seconds in.
EILSCHICHT = Song('Eilschicht','Letzte Fahrt ins Kerzental','Zeitrennen',112,4,'race',{
    'Start': F('D A7sus:A7','D2 R D F# A2 d | E2 R E A c#2 e'),
    'Fahrt': F('D D/F# G A Bm7 G Em7 A7sus:A',
        'F# E D R D F# A2 | d A2 F# E2 F#2 | G D2 G B2 A G | E3 C# A,2 E2 | '
        'F# A B3 A F# E | D G B2 d3 B | G2 B A G F# E D | E2 D E C#2 R A,'),
    'Kurve': F('Bm7 G D/F# A',
        'B, D F#2 B2 F#2 | G2 A B d2 B A | F# A d2 e d2 A | c#3 B A2 R2'),
    'Sprung': F('D Bm7 G A7sus:A D/F# G Em7:A7 D',
        THEME + ' | d3 A F# A d2 | e d B2 G2 B d | e B2 G A3 C# | D4 R4',
        'D2 R2 A,2 C# D | B,4 R4 | G,2 R2 D3 E | E2 R2 A, E2 A | F#2 A2 D4 | G2 D3 E G2 | E4 C#4 | D2 F# A d2 R2'),
    'Tunnel': F('Em7 D/F# G Bm7 Em7 G A7sus A',
        'E3 G B4 | A F#2 D A,2 D E | G2 B d2 B A G | F#3 A B3 A | '
        'G2 B3 A G D | D B2 A G2 B d | e2 d2 A2 G2 | A2 c# e c#3 R'),
    'Ziel': F('D Bm7 G A7sus:A D/F# G Em7:A7 D',
        THEME + ' | d3 A F# A d2 | e d B2 G2 B d | e B2 G A3 c# | d5 R3',
        'D2 R2 A,2 C# D | B,4 R4 | G,2 R2 D3 E | E2 R2 A, E2 A | F#2 A2 D4 | G2 D3 E G2 | E4 C#4 | D5 R3'),
}, (
    P('Start','piano','electric strum power',.91),
    P('Fahrt','brass','chop keys electric kit',.91),
    P('Kurve','piano','strum electric kit strings rise',.98),
    P('Sprung','piano','strum electric power strings',1.,'brass'),
    P('Tunnel','reed','pulses sub kit',.87),
    P('Kurve','piano','strum electric power strings rise',1.),
    P('Ziel','piano','strum electric power strings high',1.07,'brass'),
),room=1.34,tail=0)

# LaunchCamera cuts at 2.07 and 6.12 s. At 120 bpm, the two scheduled
# downbeats land there including LiftOff's 44 ms lead and the sampler pickup.
SUNRISE = Song('sunrise','Über dem Kerzental','Finale',120,4,'launch',{
    'Zündung': F('D Bm7',
        'F# A d3 c# B A | F#2 E D2 F# A B',
        'D3 F# A4 | B2 A F# D2 E F#'),
    'Flug': F('G:A Dadd9',
        'd B2 G A c#2 e | d6 R2',
        'G2 B2 A2 E2 | F#3 E D3 R'),
}, (
    P('Zündung','piano','harp strings half rise',.86,'horn'),
    P('Flug','piano','strings high harp half',1.11,'horn'),
),room=2.27,tail=1.78)
