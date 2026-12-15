"""Paint the enamel case and brass reel bezels for the wax assay locker."""
import WaxInterfaceArt as art

art.S = 2
p = art.Plate(608, 426)
p.round((8, 15, 597, 420), 29, "#271b22")
p.gradient((6, 6, 595, 414), 28, [(0,"#ffe4a3"),(.055,"#c88c4d"),(.42,"#97603e"),(.82,"#ca9359"),(1,"#543529")], 1.6)
p.round((10, 10, 591, 409), 25, "#583c33")
p.gradient((13, 12, 588, 405), 23, [(0,"#53847c"),(.10,"#3c6b67"),(.63,"#254849"),(1,"#173238")], 1.1)
p.round((24, 24, 575, 101), 16, "#193738")
p.gradient((26, 25, 573, 98), 15, [(0,"#c69254"),(.06,"#74503d"),(.11,"#493630"),(.88,"#3d2b29"),(1,"#745236")], .8)
# Engraved fan at each side of the maker's plate.
for side in (0, 1):
    def x(n):
        return 600-n if side else n
    for row in range(3):
        a, b = 53+row*6, 89+row*7
        p.path(f"M{x(a)} {46+row*9} L{x(b)} {54+row*6} L{x(b+7)} {58+row*6} L{x(a+8)} {52+row*9} Z", "#b78448")
    p.ellipse((x(67)-4, 72, x(67)+4, 80), "#dfaf6d", "#412e2a")
p.round((42,112,509,263),18,"#172c30")
p.gradient((43,110,508,258),18,[(0,"#f3c47a"),(.05,"#ab7345"),(.45,"#95613c"),(.89,"#e4b675"),(1,"#71503a")],1.2)
p.round((48,115,503,253),13,"#372d2c")
for center in (133,275,417):
    p.round((center-66,120,center+66,248),10,"#986844")
    p.round((center-64,122,center+64,246),8,"#4d352c")
    p.gradient((center-60,125,center+60,243),6,[(0,"#584034"),(.09,"#bb9160"),(.29,"#ead6a6"),(.48,"#fff0c8"),(.75,"#e5c28c"),(.90,"#ad875b"),(1,"#664535")],.75)
    for pos in (center-60,center+60):
        p.path(f"M{pos} 178 L{pos+(-8 if pos>center else 8)} 184 L{pos} 190 Z","#a95437")
for side in (-1,1):
    u=534
    p.path(f"M{u-15} {186+side*43} L{u+15} {186+side*43}",stroke="#bd915c",width=2)
p.gradient((522,122,547,248),12,[(0,"#1a3033"),(.5,"#a17a50"),(1,"#18292d")])
p.round((529,128,540,241),5,"#2c2526")
p.round((44,272,558,323),11,"#796044")
p.gradient((46,274,556,321),9,[(0,"#47332e"),(.16,"#3d302e"),(1,"#342b2b")],.65)
for x in (23,576):
    for y in (20,104,269,390):
        art.screw(p,x,y)
for x in (56,495):
    for y in (124,242):
        art.screw(p,x,y)
p.save("AssayCase")

knob = art.Plate(44, 48)
knob.round((17,30,28,46),3,"#312729")
knob.gradient((19,29,26,45),2,[(0,"#715137"),(.5,"#e3b774"),(1,"#966739")])
knob.ellipse((3,4,42,41),"#39292a")
knob.ellipse((4,3,40,38),"#853b33")
knob.ellipse((5,2,38,34),"#bc4e36")
knob.ellipse((7,3,33,29),"#da6941")
knob.ellipse((10,5,25,15),"#f4ae71")
knob.ellipse((12,6,20,11),"#ffe0a3")
knob.save("AssayLever")
