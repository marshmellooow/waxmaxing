"""Paint the dial and woven grille of the WaxMaxing receiver at native menu resolution."""
from pathlib import Path
import math
import random

from PIL import Image, ImageDraw, ImageFont


OUT=Path(__file__).resolve().parents[2]/"Assets/WaxMaxing/Resources/Werksradio/Skala.png"
W,H=720,326
image=Image.new("RGBA",(W,H))
pen=ImageDraw.Draw(image)
rng=random.Random(4461)


def box(rect,radius,fill,line=None,width=1):
    pen.rounded_rectangle(rect,radius,fill,outline=line,width=width)


def label(at,words,size,fill,tracking=0):
    source=Path("C:/Windows/Fonts/bahnschrift.ttf")
    font=ImageFont.truetype(str(source),size) if source.exists() else ImageFont.load_default()
    full=pen.textlength(words,font=font)+tracking*(len(words)-1)
    x=at[0]-full/2
    baseline=at[1]-font.getbbox("H",anchor="ls")[1]
    for letter in words:
        pen.text((x,baseline),letter,font=font,fill=fill,anchor="ls",stroke_width=0)
        x+=pen.textlength(letter,font=font)+tracking


def screw(x,y):
    pen.ellipse((x-5,y-4,x+5,y+6),fill="#391d1a")
    pen.ellipse((x-4,y-5,x+4,y+3),fill="#bf8a54",outline="#dfb47d")
    pen.line((x-2,y+1,x+2,y-3),fill="#674632",width=2)


box((2,5,W-3,H-2),34,"#281816")
box((4,1,W-5,H-9),32,"#875639","#bf8654",2)
# Quiet hand-rubbed walnut with a few long irregular streaks along the chassis.
for y in range(12,H-15,3):
    edge=round(34-max(0,34**2-(max(0,34-y,y-H+42))**2)**.5)+8
    tone=rng.choice(("#8f5c3e","#986446","#744a37","#80533b"))
    points=[(x,y+2*math.sin(x/53+y/17)+.8*math.cos(x/26)) for x in range(edge,W-edge,5)]
    pen.line(points,fill=tone,width=1)
box((15,11,W-16,H-20),24,"#584435","#d6ac72",2)
box((19,15,W-20,H-24),21,"#345856","#172f31",2)
box((26,22,W-27,H-31),17,"#355953","#52746a",1)
label((360,28),"W E R K S R A D I O",15,"#f3ddad",1)
for x0,x1 in [(62,258),(462,658)]:
    pen.line((x0,35,x1,35),fill="#a69469")
    pen.line((x0+11,39,x1-11,39),fill="#557168")
box((43,56,677,137),13,"#213632","#203933",2)
box((45,53,675,132),12,"#b19362","#ead4a1",2)
box((50,58,670,127),8,"#d9be83","#805b3a",2)
for y in range(61,124):
    f=.9+.1*math.sin((y-61)/63*math.pi)
    pen.line((55,y,665,y),fill=tuple(int(c*f) for c in (241,215,157)))
for n in range(61):
    x=69+n*9.7
    pen.line((x,117,x,117-(13 if n%5==0 else 7 if n%2==0 else 4)),fill="#6f5237",width=1)
for x,frequency in [(127,"88,4"),(360,"96,2"),(593,"104,6")]:
    label((x,71),frequency,19,"#40362b",1)
    pen.line((x-16,99,x+16,99),fill="#947348")
box((44,149,222,273),18,"#21362e","#b29764",2)
box((50,155,216,267),12,"#473d30","#292c25",2)
for y in range(163,263,5):
    for x in range(58,210,6):
        x+=2 if y%2 else 0
        pen.line((x,y+1,x+2,y-1),fill=rng.choice(["#927858","#887456","#9f845d"]),width=2)
        pen.point((x,y+2),fill="#342f27")
for y in (169,193,217,241):
    box((52,y,214,y+5),2,"#9d784b","#654e37")
    pen.line((55,y+1,211,y+1),fill="#d5ba83")
box((236,149,677,239),13,"#223d3c","#877754",2)
box((242,155,671,232),10,"#223e3d","#152f31",1)
box((237,246,676,283),8,"#233c37","#587164",2)
for x,y in [(34,32),(685,32),(34,282),(685,282)]: screw(x,y)
OUT.parent.mkdir(parents=True,exist_ok=True)
image.save(OUT)
