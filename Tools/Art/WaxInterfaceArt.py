"""Paint the foundry's cast enamel, poured wax, and die-stamped pictograms at UI scale."""
import math
import re
from pathlib import Path

import numpy as np
from PIL import Image, ImageColor, ImageDraw


ROOT = Path(__file__).resolve().parents[2] / "Assets/WaxMaxing/Resources/WaxInterface"
S = 4
RNG = np.random.default_rng(1907)
INK = "#492a26"


def coords(points):
    return [(round(x*S), round(y*S)) for x, y in points]


def path_contour(commands):
    """M, L, C and Z suffice for the small hand-drawn dies below."""
    items = iter(re.findall(r"[MLCZ]|-?\d+(?:\.\d+)?", commands))
    points = []
    for cmd in items:
        if cmd in ("M", "L"):
            points.append((float(next(items)), float(next(items))))
        elif cmd == "C":
            a = np.array(points[-1])
            b, c, d = np.array([float(next(items)) for _ in range(6)]).reshape(3, 2)
            for i in range(1, 17):
                t = i/16
                points.append(tuple((1-t)**3*a + 3*(1-t)**2*t*b + 3*(1-t)*t*t*c + t**3*d))
        elif cmd == "Z":
            points.append(points[0])
        else:
            raise ValueError(cmd)
    return points


class Plate:
    def __init__(self, w, h, image=None):
        self.w, self.h = w, h
        self.image = image or Image.new("RGBA", (w*S, h*S))
        self.pen = ImageDraw.Draw(self.image)

    def path(self, commands, fill=None, stroke=None, width=1):
        pts = coords(path_contour(commands))
        if fill:
            self.pen.polygon(pts, fill)
        if stroke:
            self.pen.line(pts, stroke, max(1, round(width*S)), joint="curve")

    def ellipse(self, box, fill, outline=None, width=1):
        self.pen.ellipse(tuple(round(v*S) for v in box), fill, outline, max(1, round(width*S)))

    def round(self, box, radius, fill):
        self.pen.rounded_rectangle(tuple(round(v*S) for v in box), round(radius*S), fill)

    def gradient(self, box, radius, stops, grain=.0):
        """Enamel has a broad upper light, a matt centre and a narrow reflection at the foot."""
        mask = Image.new("L", self.image.size)
        ImageDraw.Draw(mask).rounded_rectangle(tuple(round(v*S) for v in box), round(radius*S), 255)
        w, h = self.image.size
        y = (np.arange(h)/S - box[1]) / (box[3]-box[1])
        stops_at = [stop[0] for stop in stops]
        palette = [ImageColor.getrgb(stop[1]) for stop in stops]
        ramp = np.stack([np.interp(y, stops_at, [c[channel] for c in palette]) for channel in range(3)], axis=-1)
        noise = RNG.normal(0, grain, (h, w, 1))
        rgb = np.clip(ramp[:, None, :] + noise, 0, 255).astype(np.uint8)
        self.image.paste(Image.fromarray(rgb), mask=mask)

    def image_at_scale(self):
        return self.image.resize((self.w, self.h), Image.Resampling.LANCZOS)

    def save(self, name):
        self.image_at_scale().save(ROOT / (name + ".png"), optimize=True)


def screw(p, x, y):
    p.ellipse((x-2.3,y-1.9,x+2.3,y+2.4),"#1e161b")
    p.ellipse((x-1.9,y-2.2,x+1.9,y+1.5),"#b87d42")
    p.path(f"M{x-1.1} {y+.5} L{x+1.1} {y-.7}",stroke="#543827",width=.7)


def panel(poured):
    p = Plate(160, 96)
    p.round((0,3,159,95),13,"#201418")
    p.gradient((0,0,159,92),12,[(0,"#f2b56d"),(.1,"#a2643e"),(.53,"#81503a"),(.95,"#a97042"),(1,"#633d32")])
    p.round((2,2,157,90),10,"#342021")
    p.gradient((3,3,156,89),9,[(0,"#513034"),(.19,"#432b2d"),(.68,"#352329"),(1,"#39252a")],4)
    # The interior rule follows the casting and disappears under the solidifying pour.
    p.path("M7 23 L7 13 C7 9 10 7 14 7 L146 7 C151 7 153 10 153 14 L153 24",stroke="#8e6148",width=.95)
    p.path("M7 70 L7 80 C7 84 11 86 15 86 L145 86 C150 86 153 83 153 79 L153 70",stroke="#715047",width=.85)
    screw(p,13,79)
    screw(p,147,79)
    if poured:
        # Three clusters are cast as one poured lip. The uninterrupted centre is the slicing seam.
        p.path("M1 18 L1 12 C1 4 6 1 14 1 L146 1 C154 1 158 4 158 11 L158 20 "
               "C156 23 152 23 150 20 C148 16 151 13 147 13 C143 13 146 24 140 24 "
               "C134 24 138 11 132 11 C128 11 129 14 125 14 C120 14 121 8 115 8 "
               "L44 8 C40 8 40 11 36 11 C31 11 32 7 27 8 C21 9 24 16 19 17 "
               "C14 18 17 11 13 11 C8 11 12 20 7 21 C4 22 2 20 1 18 Z",fill="#84412c",stroke="#633229",width=1)
        p.path("M1 16 L1 11 C1 4 6 1 14 1 L146 1 C154 1 158 4 158 10 L158 17 "
               "C157 21 153 22 152 18 C151 15 152 11 148 10 C141 8 145 22 140 22 "
               "C136 22 141 9 133 8 C129 8 128 12 125 12 C121 12 122 6 115 6 "
               "L44 6 C40 6 40 9 36 9 C32 9 33 5 27 6 C20 6 23 15 19 15 "
               "C15 15 19 9 14 8 C8 6 10 17 7 18 C4 20 2 18 1 16 Z",fill="#efa64b")
        p.path("M4 10 C4 5 9 3 15 3 L145 3 C151 3 155 6 156 9",stroke="#ffdf9b",width=1.65)
        p.path("M138.7 14 C139 11 140 10 141 10 M139 17 L139 19",stroke="#ffd78c",width=1.1)
        p.path("M5 13 L5 15",stroke="#ffe0a0",width=1.2)
    p.save("PourPlate" if poured else "EnamelPlate")


def button(primary):
    p = Plate(120, 52)
    p.round((0,3,119,51),14,"#24161b")
    p.gradient((0,1,119,49),13,[(0,"#c98b50"),(.52,"#865139"),(.84,"#69372b"),(1,"#4b2b27")])
    p.round((1.8,1.6,117.2,45.5),11,"#5e3629")
    face = [(0,"#ffe9a0"),(.10,"#ffdc80"),(.25,"#ffcc65"),(.75,"#f7b44c"),(1,"#ec973e")] if primary else [
        (0,"#a66649"),(.12,"#92543e"),(.27,"#784234"),(.74,"#69382e"),(1,"#794431")]
    p.gradient((2.5,1.1,116.9,43.9),10.5,face,3)
    # Pressed glass edge and small glints on the shoulders, outside the caption.
    p.path("M6 17 L6 12 C6 8 10 5 15 5 L103 5 C109 5 113 8 114 13", stroke="#ffeeb6" if primary else "#d69a70",width=1.2)
    p.path("M8 33 C9 37 13 40 17 40 L103 40",stroke="#dc8e3e" if primary else "#985b43",width=.9)
    p.path("M7 43 C11 46 14 46 18 46 L102 46",stroke="#e2a15a" if primary else "#a06947",width=.8)
    p.path("M12 9 L17 8",stroke="#fff1bc" if primary else "#cf9370",width=1)
    p.save("HoneyKey" if primary else "KilnKey")


def channels():
    p=Plate(64,24)
    p.round((0,0,63,23),11,"#21171a")
    p.gradient((.5,.6,62.5,22.5),10.5,[(0,"#734a35"),(.25,"#87603c"),(.67,"#b48a59"),(1,"#d19b59")])
    p.round((2.1,2.2,61.1,20.2),8.6,"#281b20")
    p.gradient((3.2,3.4,60.1,18.9),7.5,[(0,"#271a20"),(.38,"#302026"),(.87,"#47302b"),(1,"#694530")])
    p.save("SightGlass")
    p=Plate(48,38)
    p.round((0,0,47,37),8,"#946744")
    p.round((1,0,46,35),7.5,"#291b20")
    p.gradient((2,2,45,34),6,[(0,"#2b1c21"),(.4,"#352329"),(1,"#452c2b")],2.2)
    p.save("InkWell")
    # A continuous flow tile: the two end columns and their derivatives match.
    p=Plate(128,24)
    x=np.arange(p.w*S)/S
    phase=2*math.pi*x/p.w
    top=1.1+.85*np.sin(phase)+.3*np.sin(phase*3)
    y=np.arange(p.h*S)[:,None]/S
    yn=np.clip((y-top)/(23-top),0,1)
    stops=[(0,"#ffde88"),(.12,"#ffe89c"),(.24,"#ffd06a"),(.56,"#f6ad43"),(.84,"#ed8938"),(1,"#b55d33")]
    rgb=[ImageColor.getrgb(c) for _,c in stops]
    colors=np.stack([np.interp(yn,[v for v,_ in stops],[c[k] for c in rgb]) for k in range(3)],axis=-1)
    coverage=(y>=top)&(y<23)
    rgba=np.dstack([colors.astype(np.uint8),(coverage*255).astype(np.uint8)])
    p=Plate(128,24,Image.fromarray(rgba))
    p.path("M9 11 C15 7 21 8 26 9 C20 9 17 10 13 12 Z",fill="#ffdb82")
    p.path("M60 15 C68 10 81 10 87 12 C78 11 72 13 68 15 Z",fill="#ffcd68")
    p.path("M90 5 C95 3.7 102 3.7 107 4.3",stroke="#fff0ac",width=.8)
    p.ellipse((31,13,33.6,15.3),"#dc813c")
    p.ellipse((31.2,13,33,13.8),"#ffdf87")
    p.ellipse((108,16,111.5,18.4),"#e08139")
    p.ellipse((109,15.7,111.4,16.8),"#ffce71")
    p.save("Liquid")
    p=Plate(24,24)
    p.gradient((.4,1.1,23.4,22.9),10.8,[(0,"#ffdc82"),(.19,"#ffe693"),(.48,"#fcb84e"),(.81,"#f1973e"),(1,"#b76334")])
    p.path("M15 4 C18 4.4 20 6 20 8",stroke="#fff0ae",width=1.25)
    p.save("Meniscus")


def wax_seal():
    p=Plate(64,64)
    def outline(radius,dy):
        vertices=[]
        for i in range(160):
            a=i*2*math.pi/160
            r=radius+1.5*math.cos(7*a+.35)+.75*math.cos(11*a-1)+.5*math.sin(3*a)
            vertices.append((32+r*math.cos(a),31+dy+r*math.sin(a)))
        return coords(vertices)
    p.pen.polygon(outline(28,3),"#342026")
    p.pen.polygon(outline(28.2,1.4),"#995034")
    p.pen.polygon(outline(27.6,0),"#ef9d43")
    p.pen.line(outline(26.8,0)[87:149],"#ffd080",round(1.65*S),joint="curve")
    p.ellipse((9,8,55,54),"#fbc273")
    p.ellipse((10.4,10.1,53.8,52.8),"#a25837")
    p.ellipse((12.3,12,52.2,51.2),"#f8bd68")
    p.path("M17 18 C21 14 27 12.7 32 12.7",stroke="#ffe3a2",width=1.2)
    return p


def glyph(p, name):
    def fill(path, color=INK):
        p.path(path,fill=color)
    def line(path, width=2.5, color=INK):
        p.path(path,stroke=color,width=width)
    bright="#f8be70"
    if name=="wax":
        fill("M32 14 C29 23 20 29 20 36 C20 43 25 48 32 48 C40 48 45 42 44 35 C43 29 36 23 32 14 Z")
        line("M25 35 C24 40 28 44 32 44",2.4,bright)
        fill("M45 18 C44 22 41 24 41 27 C41 30 46 31 48 28 C49 25 46 22 45 18 Z")
    elif name=="fire":
        fill("M30 14 C34 15 39 20 38 25 C41 24 43 21 43 20 C48 28 47 38 41 44 C36 49 25 49 20 42 C16 35 20 29 24 26 C23 32 27 33 29 29 C32 25 33 20 30 14 Z")
        fill("M30 44 C25 40 30 36 31 32 C32 36 35 37 35 33 C40 39 36 44 33 45 Z",bright)
    elif name=="coin":
        p.ellipse((15,26,39,44),INK)
        line("M18 35 C22 41 33 41 37 36",1.7,bright)
        p.ellipse((26,17,48,39),bright)
        p.ellipse((27,17,48,38),INK)
        p.ellipse((30,20,45,35),None,bright,1.3)
        fill("M38 22 L34 27 L35 32 L40 27 Z",bright)
    elif name=="tool":
        fill("M17 18 L30 15 L41 25 L32 35 L28 33 L25 36 L16 27 Z")
        line("M18 26 L28 20",2,bright)
        fill("M32 32 L36 28 L47 38 C50 42 45 46 42 44 Z")
        p.ellipse((43,38.7,45.6,41.3),bright)
    elif name=="crew":
        fill("M18 31 C18 25 21 22 26 22 L27 20 L31 21 L31 23 C34 24 36 27 36 31 L37 31 L37 33 L17 33 L17 31 Z")
        line("M28 23 L27 28",1.7,bright)
        fill("M20 35 L34 35 C33 40 31 42 27 42 C23 42 21 39 20 35 Z")
        fill("M16 45 C18 43 21 42 23 42 L27 45 L31 42 C34 43 36 44 37 46 L36 47 L18 47 Z")
        fill("M35 26 C35 22 37 20 40 19 L41 17 L44 18 L44 20 C47 21 48 23 48 26 L49 27 L49 29 L36 29 Z")
        fill("M38 31 L47 31 C47 35 45 37 42 37 L39 36 Z")
        fill("M37 40 L39 38 L42 40 L45 38 L48 41 L48 43 L39 43 Z")
    elif name=="gear":
        points=[]
        for n in range(8):
            for v,r in ((-.46,11.4),(-.30,11.4),(-.25,15.5),(.23,15.5),(.32,11.4)):
                a=(n+v)*math.pi/4
                points.append((32+r*math.cos(a),32+r*math.sin(a)))
        p.pen.polygon(coords(points),INK)
        p.ellipse((25.7,25.7,38.3,38.3),bright)
        p.ellipse((29.8,29.8,34.2,34.2),INK)
    elif name=="pad":
        fill("M17 27 L38 21 L48 29 L27 37 Z")
        fill("M17 30 L27 40 L48 32 L48 37 L27 45 L17 35 Z")
        for x in [24,30,36]:
            line(f"M{x} {28-(x-24)*.25} L{x+5} {31-(x-24)*.25}",1.4,bright)
        line("M26 22 C23 19 29 18 26 15 M33 20 C30 17 36 16 33 13",1.7)
    elif name=="flag":
        line("M21 16 L21 47",3)
        fill("M24 18 C31 14 37 23 46 18 L42 25 L46 31 C36 36 32 26 24 31 Z")
        line("M16 47 L29 47",2.2)
    elif name=="pack":
        p.round((17.5,23,46.5,45.7),5,INK)
        p.path("M25 24 L25 21 C25 16 38 16 38 21 L38 24",stroke=INK,width=3)
        line("M19 31 C25 36 40 36 45 31",2,bright)
        p.round((29,31,35,38),1.4,bright)
        p.round((30.7,33,33.2,35.5),.6,INK)
    elif name=="jet":
        for x in [19,34]:
            fill(f"M{x} 24 C{x} 21 {x+4} 18 {x+5} 17 C{x+7} 18 {x+11} 21 {x+11} 24 L{x+11} 36 L{x+9} 39 L{x+2} 39 L{x} 36 Z")
            line(f"M{x+2} 27 L{x+9} 27",1.6,bright)
            fill(f"M{x+2} 41 L{x+9} 41 L{x+5} 48 Z")
        line("M29 31 L35 31",3)
    elif name=="back":
        fill("M16 31 L31 18 L31 26 L38 26 C44 26 48 30 48 36 L48 41 L42 41 L42 36 C42 33 40 32 37 32 L31 32 L31 42 Z")
    elif name=="mark":
        fill("M15 22 L21 22 L25 35 L29 25 L35 25 L39 35 L43 22 L49 22 L42 43 L37 43 L32 32 L27 43 L22 43 Z")
        line("M18 23 L20 23 M45 23 L47 23",1.1,bright)
    elif name=="play":
        fill("M23 17 C22 17 22 18 22 20 L22 44 C22 46 24 47 26 46 L46 34 C48 33 48 31 46 30 L26 18 Z")
        line("M26 22 L26 38",1.4,bright)
    elif name=="boot":
        fill("M20 17 L31 17 L32 27 C33 32 37 34 43 35 C46 36 48 38 48 41 L46 43 L17 43 L17 37 L19 30 Z")
        line("M20 23 L29 23 M22 27 L29 27 M24 31 L31 31",1.7,bright)
        line("M18 39 L25 39 C32 41 40 41 46 39",1.3,bright)
        for x in (19,25,36,42):
            p.round((x,42,x+3,45),.8,INK)
    else:
        raise ValueError(name)


def dies():
    names=("wax","fire","coin","tool","crew","gear","pad","flag","pack","jet","back","mark","play","boot")
    sheet=Image.new("RGBA",(256,256))
    for index,name in enumerate(names):
        p=wax_seal()
        glyph(p,name)
        sheet.paste(p.image_at_scale(),(64*(index%4),64*(index//4)))
    sheet.save(ROOT/"Dies.png",optimize=True)


def skill_paper():
    """Printed stock under the skill diagram. Its grid stays behind the live connections."""
    w, h = 580, 407
    y, x = np.mgrid[0:h, 0:w]
    edge = np.minimum(np.minimum(x, w - 1 - x), np.minimum(y, h - 1 - y))
    grain = np.random.default_rng(3107).normal(0, 1.05, (h, w))
    shade = 7 * (1 - y / h) - 9 * np.exp(-edge / 21) + grain
    base = np.clip(np.array([224, 204, 159]) + shade[:, :, None], 0, 255).astype(np.uint8)
    im = Image.fromarray(base).convert("RGBA")
    ink = Image.new("RGBA", im.size)
    pen = ImageDraw.Draw(ink)
    for axis, length in enumerate((w, h)):
        for p in range(13, length - 12, 15):
            line = ((p, 10), (p, h-11)) if axis == 0 else ((10, p), (w-11, p))
            pen.line(line, fill=(107, 83, 47, 37 if (p-13)%75==0 else 19))
    pen.rounded_rectangle((2,2,w-3,h-3),6,outline=(94,67,41,145),width=2)
    pen.rounded_rectangle((7,7,w-8,h-8),4,outline=(142,102,57,105))
    for px, py in ((12,12),(w-13,12),(12,h-13),(w-13,h-13)):
        pen.ellipse((px-3,py-3,px+3,py+3),fill=(126,83,41,230),outline=(64,44,32,255))
        pen.line((px-1,py+1,px+1,py-1),fill=(242,208,142,255))
    im = Image.alpha_composite(im, ink)
    mask = Image.new("L", im.size)
    ImageDraw.Draw(mask).rounded_rectangle((0,0,w-1,h-1),7,fill=255)
    im.putalpha(mask)
    im.save(ROOT/"SkillPlan.png",optimize=True)


def stamp_tools():
    # Three transparent, square frames: turned pearwood handle, hot drop and unset wax.
    p=Plate(96,96)
    p.path("M39 53 C40 45 40 40 35 34 C22 24 26 9 39 6 C52 1 68 8 69 21 C70 29 64 33 60 38 C55 43 56 49 57 53 Z",
           fill="#6c352a", stroke="#412525", width=2)
    p.path("M39 9 C29 14 30 24 36 30 C44 36 46 41 44 51 L50 51 C53 39 44 34 43 27 C40 19 48 11 55 9 C49 6 43 7 39 9 Z",
           fill="#ba6947")
    p.path("M34 20 C34 16 37 13 40 12",stroke="#edaa73",width=2.5)
    p.gradient((38,49,58,69),3,[(0,"#513c30"),(.12,"#f9ce85"),(.40,"#9a653d"),(.52,"#e8aa57"),(1,"#78503b")])
    p.path("M25 69 C31 66 40 65 48 65 C57 65 69 67 73 70 L76 79 C73 85 23 85 20 79 L23 71 Z",
           fill="#c98b49", stroke="#4e342d", width=2)
    p.ellipse((21,71,75,85),"#966643","#57392f",1.3)
    p.ellipse((23,71,73,79),"#f1c785")
    p.path("M27 72 C35 68 46 68 52 68",stroke="#ffe8a9",width=2)
    p.path("M26 81 C37 84 59 85 70 81",stroke="#5f442f",width=1.5)
    handle=p.image_at_scale()
    p=Plate(96,96)
    p.path("M48 6 C47 26 21 45 21 64 C19 80 32 90 47 90 C65 90 78 79 75 63 C73 47 53 29 48 6 Z",
           fill="#e8983c",stroke="#955234",width=2.6)
    p.path("M47 24 C44 42 29 50 28 67 C31 74 37 68 37 60 C38 48 48 40 47 24 Z",fill="#ffda7b")
    p.path("M43 85 C56 88 69 80 70 70",stroke="#ba612c",width=2)
    drop=p.image_at_scale()
    p=Plate(96,96)
    p.path("M10 48 C11 36 24 34 30 25 C39 17 51 24 58 21 C71 14 77 27 79 32 C82 40 92 38 90 52 C91 64 75 65 69 71 C61 81 49 72 38 78 C26 84 25 70 18 67 C8 65 5 59 10 48 Z",
           fill="#db8937",stroke="#a65a31",width=2.4)
    p.path("M12 47 C15 37 25 39 33 27 C40 22 47 26 52 25",stroke="#ffe18d",width=3)
    p.path("M65 69 C71 61 79 64 84 57",stroke="#f9b74b",width=2)
    sheet=Image.new("RGBA",(288,96))
    for i,ink in enumerate((handle,drop,p.image_at_scale())):
        sheet.paste(ink,(i*96,0))
    sheet.save(ROOT/"StampTools.png",optimize=True)


if __name__=="__main__":
    ROOT.mkdir(exist_ok=True)
    panel(False)
    panel(True)
    button(False)
    button(True)
    channels()
    dies()
    skill_paper()
    stamp_tools()
