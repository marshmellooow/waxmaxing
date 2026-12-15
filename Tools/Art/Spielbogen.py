"""Build the two-sided A4 field guide from the game's actual course data and stills.

On Windows, run with Python 3, reportlab and pypdf. No game instance required.
"""
from pathlib import Path
import math
import os
import re
from reportlab.lib.colors import HexColor
from reportlab.lib.pagesizes import A4
from reportlab.lib.utils import ImageReader
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.pdfgen import canvas
from pypdf import PdfReader


ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / 'Reports' / 'Goldschicht' / 'Bilder'
BOOK = ROOT / 'output' / 'pdf' / 'Spielbogen.pdf'
PLAY = ROOT / 'Assets' / 'WaxMaxing' / 'Play'
FONTS = Path(os.environ.get('WINDIR', 'C:/Windows')) / 'Fonts'
W, H = A4
L, R = 37, W - 37
INK, TEAL, MUTE = '#322322', '#07555B', '#574F49'
FIRE, HONEY, PAPER, LINE = '#A44224', '#F3AD3F', '#FCF3E1', '#DACBB5'
DYES = [TEAL, '#95502A', '#8F3747']
FORMS = {}


def courses():
    code = (PLAY / 'ShiftTrial.cs').read_text(encoding='utf-8-sig')
    routes = []
    for part in code.split('new Trail("')[1:]:
        name, _, data = part.partition('"')
        points = re.findall(r'new Vector2\(([\d.]+)f?,\s*([\d.]+)f?\)', data.split('};', 1)[0])
        routes.append((name, [(float(x), float(y)) for x, y in points]))
    assert [len(gates) for name, gates in routes] == [22, 20, 26], 'Streckendaten prüfen.'
    return routes


def txt(x, y, string, size=11, face='Body', color=INK, align='l', width=None):
    extent = pdfmetrics.stringWidth(string, face, size)
    if align == 'c':
        x -= extent / 2
    if align == 'r':
        x -= extent
    assert width is None or extent <= width, (string, extent, width)
    assert 20 < x and x + extent < W - 20 and 15 < y < H - 15, (string, x, y)
    c.setFillColor(HexColor(color))
    c.setFont(face, size)
    c.drawString(x, H - y, string)


def rule(x, y, u, v, color=LINE, weight=0.65):
    c.setStrokeColor(HexColor(color))
    c.setLineWidth(weight)
    c.line(x, H - y, u, H - v)


def rect(x, y, w, h, color):
    c.setFillColor(HexColor(color))
    c.rect(x, H - y - h, w, h, fill=1, stroke=0)


def dot(x, y, radius, color):
    c.setFillColor(HexColor(color))
    c.circle(x, H - y, radius, fill=1, stroke=0)


def seal(x, y, radius, color):
    outline = c.beginPath()
    for i in range(6):
        a = i * math.pi / 3 + math.pi / 6
        (outline.lineTo if i else outline.moveTo)(x + math.cos(a)*radius, H-y+math.sin(a)*radius)
    outline.close()
    c.setFillColor(HexColor(color))
    c.drawPath(outline, stroke=0, fill=1)


def still(name, x, y, w, h, u=0, v=0, span=1):
    image = ImageReader(str(ART / (name + '.png')))
    iw, ih = image.getSize()
    scale = w / (iw * span)
    left, top = x - u * iw * scale, y - v * ih * scale
    assert left + iw * scale >= x + w - .01 and top + ih * scale >= y + h - .01
    rect(x - 4, y + 4, w, h, HONEY)
    c.saveState()
    clip = c.beginPath()
    clip.rect(x, H - y - h, w, h)
    c.clipPath(clip, stroke=0, fill=0)
    c.drawImage(image, left, H - top - ih * scale, iw * scale, ih * scale)
    c.restoreState()


def masthead(page, section, kicker, titles, photo):
    seal(L+6, 33, 6, HONEY)
    seal(L+6, 33, 2.45, INK)
    txt(L+21, 37, 'WAXMAXING    /    GOLDSCHICHT', 11, 'Strong', TEAL)
    txt(R, 37, section.upper(), 10, 'Strong', MUTE, 'r')
    rule(L, 48, R, 48, INK, 1)
    txt(L, 78, kicker, 10.1, 'Strong', FIRE)
    for i, word in enumerate(titles):
        txt(L-1, 120 + 39*i, word, 34, 'Head', INK, width=286)
    if photo == 'Melli':
        still(photo, R-215, 65, 215, 116)
    else:
        still(photo, R-215, 65, 215, 116, .336, .16, .655)
    rule(L, 794, R, 794, INK, 1)
    txt(L, 812, 'KERZENTAL    /    GIESSHOF', 9.5, 'Strong', TEAL)
    txt(R, 812, '01    /    EINSTIEG' if page == 1 else '02    /    WERKSPOKAL', 9.5, 'Strong', TEAL, 'r')


def guide():
    masthead(1, 'Soloschicht', 'DIE ERSTEN FÜNF MINUTEN', ['Dein erster', 'Fächerschnitt'], 'Melli')
    steps = [
        ('Bring den Griff zum Leuchten.',
         'Geh zur Wachskante und schau schräg nach unten. Halte die linke Maustaste und zieh die Klinge',
         'mit A oder D seitwärts durch die Fläche. Wenn der Griff voll leuchtet, ist der Fächer bereit.'),
        ('Erwisch drei Blüten auf einmal.',
         'Ziel auf die Wurzeln einer Blütengruppe und drück die rechte Maustaste. Triff den goldenen Span',
         'innerhalb von gut vier Sekunden mit der linken Maustaste. Nach drei Spänen beginnt der Goldrausch.'),
        ('Folge Melli zum Ofen.',
         'Bei voller Tasche zeigt dir die Posthummel den Weg. Mit E wirfst du die Ladung ein. Der Ofen',
         'schmilzt das Wachs und zahlt Münzen aus, während du schon die nächste Bahn schneidest.'),
        ('Hol dir den Handschaber.',
         'Öffne mit Tab den Fähigkeitenbaum und markiere den Handschaber. Für 65 Münzen bekommst du',
         'ihn an der Werkbank. Beim nächsten Ausflug kannst du mit dem Mausrad zwischen Klingen wechseln.')
    ]
    for i, (head, a, b) in enumerate(steps):
        y = 219+61*i
        seal(L+12, y-4, 13, HONEY)
        txt(L+12, y, str(i+1), 12, 'Strong', INK, 'c')
        txt(L+38, y, head, 14, 'Strong', TEAL)
        txt(L+38, y+16, a, 11.2, width=R-L-38)
        txt(L+38, y+30, b, 11.2, width=R-L-38)
    rule(L, 454, R, 454, INK, 1)
    txt(L, 481, 'Die wichtigsten Tasten', 17.8, 'Head')
    txt(R, 481, 'GRUNDBELEGUNG', 9.6, 'Strong', FIRE, 'r')
    rows = [
        ('Aktion', 'Maus und Tastatur', 'Controller'),
        ('Gehen und umsehen', 'WASD und Maus', 'Linker und rechter Stick'),
        ('Schneiden oder erhitzen', 'Linke Maustaste', 'RT'),
        ('Fächerschnitt', 'Rechte Maustaste', 'LT'),
        ('Springen und Jetschub', 'Leertaste, in der Luft halten', 'A, in der Luft halten'),
        ('Benutzen und abliefern', 'E', 'X'),
        ('Werkzeug wechseln', 'Mausrad oder 1 bis 6', 'LB und RB'),
        ('Schulterkamera', 'C', 'Linken Stick drücken'),
        ('Gussbuch und Aufträge', 'J', 'Y'),
        ('Bauziel wählen', 'Tab', 'Steuerkreuz links'),
        ('Revierkarte', 'M', 'Steuerkreuz oben'),
        ('Pause und Schichtzettel', 'Esc', 'Menü')
    ]
    for i, row in enumerate(rows):
        y = 494 + i*20.8
        if not i or i % 2 == 0:
            rect(L, y, R-L, 20.8, TEAL if not i else PAPER)
        for j, x in enumerate([L+9, L+185, L+367]):
            txt(x, y+14.1, row[j], 10.8, 'Strong' if not i or not j else 'Body',
                '#FFFFFF' if not i else INK, width=[172,176,145][j])
    rule(L, 743.6, R, 743.6)
    txt(L, 772, 'F1', 13, 'Strong', FIRE)
    txt(L+25, 772, 'Zehn kurze Filme zeigen dir die Handgriffe. Du findest sie auch unter Esc im Werkstattwissen.', 11.2, 'Strong', TEAL)
    c.showPage()


def plot(x, y, gates, color):
    xs, ys = zip(*gates)
    sx, sy = min(xs)+max(xs), min(ys)+max(ys)
    k = min(127/(max(xs)-min(xs)), 70/(max(ys)-min(ys)))
    line = [(x+(a-sx/2)*k, y-(b-sy/2)*k) for a,b in gates]
    c.setLineCap(1)
    for (a,b), (u,v) in zip(line, line[1:]+line[:1]):
        rule(a,b,u,v,color,2)
    for a,b in line[1:]:
        dot(a,b,2.1,color)
        dot(a,b,.8,'#FFFFFF')
    a,b = line[0]
    dot(a,b,5.1,INK)
    dot(a,b,3.8,HONEY)
    c.setLineCap(0)


def field(name, label, x, y, width, length):
    assert name not in FORMS
    FORMS[name] = label
    c.acroForm.textfield(name=name, tooltip=label, x=x+3, y=H-y-26, width=width-6, height=22,
                         maxlen=length, fontSize=10.4 if name.endswith('_name') else 11,
                         fontName='Helvetica', fillColor=HexColor('#FFFFFF'),
                         textColor=HexColor(INK), borderWidth=0, forceBorder=False,
                         annotationFlags='print', fieldFlags='doNotSpellCheck')


def tournament():
    masthead(2, 'Zwei bis vier an einem PC', '90 SEKUNDEN PRO PERSON', ['Wer holt den', 'Werkspokal?'], 'Werkspokal')
    txt(L, 213, 'Wählt im Hauptmenü Zeitrennen, dann oben eure Spielerzahl und eine Strecke. Spielt nacheinander.', 12.1, 'Strong', TEAL)
    txt(L, 231, 'Schneidet ins Wachs im leuchtenden Ring. Die weiße Kante weist zum nächsten Ziel. Trefft es innerhalb', 11.45)
    txt(L, 246, 'von 6,5 Sekunden, um die Serie zu halten. Das bringt bis zu 500 Punkte pro Ring. Ein Fächer gibt 60 extra.', 11.45)
    rule(L, 265, R, 265, INK, 1)
    routes = courses()
    hints = [
        ('Schaber und Laufschuhe', 'Nimm die Kurven innen.', 'Schau schon zum nächsten Ring.'),
        ('Heißklinge und Jetpack', 'Gib kurze Schubstöße.', 'Geh vor dem Treffer tiefer.'),
        ('Breite Flamme und Kufen', 'Bremse vor engen Kehren', 'mit S oder dem Stick nach hinten.')
    ]
    col = (R-L)/3
    for i, (course, gates) in enumerate(routes):
        x = L+(i+.5)*col
        color = DYES[i]
        if i:
            rule(x-col/2, 278, x-col/2, 456)
        txt(x, 292, course, 15, 'Head', color, 'c')
        txt(x, 308, str(len(gates))+' RINGE', 9, 'Strong', MUTE, 'c')
        plot(x, 359, gates, color)
        for j, t in enumerate(hints[i]):
            txt(x, 417 + j*15, t, 10.65, 'Body' if j else 'Strong', INK, 'c', col-9)
    rule(L, 469, R, 469, INK, 1)
    txt(L, 497, 'Eure Ergebnisse', 17.8, 'Head')
    txt(R, 497, 'NACH JEDER STRECKE EINTRAGEN', 9.5, 'Strong', FIRE, 'r')
    start = L+149
    cw = (R-start)/3
    rect(L, 511, start-L, 40, PAPER)
    txt(L+10, 535, 'Startplatz und Name', 11.3, 'Strong', INK)
    for i, (course, gates) in enumerate(routes):
        x = start+i*cw
        rect(x,511,cw,20,DYES[i])
        txt(x+cw/2,525,course,11.3,'Strong','#FFFFFF','c')
        rect(x,531,cw,20,PAPER)
        txt(x+37,545,'Punkte',10.2,'Strong',INK,'c')
        txt(x+cw-25,545,'Serie',10.2,'Strong',INK,'c')
        rule(x,531,x,671)
        rule(x+cw-50,531,x+cw-50,671)
    for i in range(5):
        y=551+i*30
        rule(L,y,R,y,INK if i==4 else LINE,.9 if i==4 else .6)
        if i == 4:
            break
        prefix='Platz'+str(i+1)
        who='Spieler '+str(i+1)
        txt(L+12, y+19, str(i+1), 12, 'Strong', FIRE,'c')
        field(prefix+'_name', who+' / Name', L+22, y, 127, 12)
        for j, (course, gates) in enumerate(routes):
            x = start+j*cw
            for key, title, offset, width, length in [('punkte','Punkte',0,cw-50,8), ('serie','Serie',cw-50,50,4)]:
                field(prefix+'_'+str(j+1)+'_'+key, who+' / '+course+' / '+title,x+offset,y,width,length)
    txt(L, 704, 'Bei Gleichstand zählt die längste Serie.', 14, 'Strong', TEAL)
    txt(L, 722, 'Übertragt Punkte und Serie vom Podium in eure Zeile. Wer die meisten Punkte hat, gewinnt die Strecke.', 11.3)
    txt(L, 737, 'Sind Punkte und Serie gleich, teilt ihr euch den Platz. Ohne Ringtreffer gibt es keinen Pokal.', 11.3)
    txt(L, 771, 'Lust auf die nächste Runde?', 11.8, 'Strong', FIRE)
    txt(L+144, 771, 'Wählt Streckenauswahl für einen neuen Kurs oder Revanche für denselben.', 11.1, 'Strong', TEAL)
    c.showPage()


def check():
    reader = PdfReader(str(BOOK))
    assert len(reader.pages)==2
    assert 'Fächerschnitt' in reader.pages[0].extract_text() and 'Höhenpost' in reader.pages[1].extract_text()
    entries=reader.get_fields()
    assert len(entries)==28 and set(entries)==set(FORMS)
    assert not reader.trailer['/Root']['/AcroForm'].get('/NeedAppearances')
    widgets=[a.get_object() for a in reader.pages[1]['/Annots']]
    assert len(widgets)==28 and {w['/T'] for w in widgets}==set(entries)
    for w in widgets:
        key=w['/T']
        assert w['/TU']==FORMS[key] and w['/F'] & 4 and w['/Subtype']=='/Widget'
        assert entries[key].get('/V','')==w.get('/V','')=='' and w['/AP']['/N'].get_data()
    print('Zwei A4-Seiten, 28 druckbare Textfelder und 68 Ringe geprüft.', BOOK.stat().st_size, 'Bytes')


if __name__ == '__main__':
    for alias, file in [('Head','georgiab.ttf'),('Strong','calibrib.ttf'),('Body','calibri.ttf')]:
        pdfmetrics.registerFont(TTFont(alias, str(FONTS/file)))
    BOOK.parent.mkdir(parents=True, exist_ok=True)
    c=canvas.Canvas(str(BOOK), pagesize=A4, pageCompression=1, invariant=True, lang='de-DE')
    c.setTitle('WaxMaxing · Goldschicht | Einstieg und Werkspokal')
    c.setAuthor('WaxMaxing')
    c.setSubject('Spielbogen für die erste Schicht und drei Rennen am selben PC')
    guide()
    tournament()
    c.save()
    check()
