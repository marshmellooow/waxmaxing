"""Build the German playtest sheets and the PT01 participant archive offline.

Run this file with Python 3, ReportLab, pypdf and the Windows fonts below.
Use --lichtspiel for PT05, optionally --kit after packaging.
Use --lichtspiel-pt05a for the illustrated research and co-op playtest.
Use --lichtspiel-pt05b for the same playtest with the new music and radio.
Use --lichtspiel-pt05c for the Lo-Fi and Jazz stations with direct track selection.
Use --lichtspiel-pt06 for the first shift, radial tool selection and launch site.
Use --lichtspiel-pt06a for the wick fork, expert equipment, saves and completion.
Use --lichtspiel-pt06b for the skippable studio opening.
Use --revier for the PT04 Wegweiser and feedback form, optionally --kit after packaging.
Use --fuhrpark for the PT03 illustrated guide and form, --online for PT02.
Use --fuhrpark --kit after packaging PT03 to collect the organizer files.
Use --sample for a filled QA copy under tmp/pdfs. Never package that copy.
"""
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
from hashlib import sha256
from shutil import copyfile
import os
import sys
from urllib.parse import urlparse
from reportlab.lib.colors import HexColor
from reportlab.lib.pagesizes import A4
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.pdfgen import canvas
from pypdf import PdfReader, PdfWriter
if not __debug__:
    raise RuntimeError("Run without -O. Page geometry checks must be enabled.")

ROOT = Path(__file__).resolve().parents[2]
FONTS = Path(os.environ.get("WINDIR", "C:/Windows")) / "Fonts"
PDF = ROOT / "output" / "pdf"
KIT = ROOT / "output" / "Playtest"
COVER = KIT / "WaxMaxing-Cover-itch-630x500.png"
BUILD = ROOT / "Builds" / "Gussatelier"
GAME = BUILD / "WaxMaxing-Gussatelier-Windows-x64.zip"
ARCHIVE = BUILD / "Playtest" / "WaxMaxing-Gussatelier-PT01-Win64.zip"
ORIGINAL = "edb8d4b1630bec78dd4330c154cb3ceab5e9768d80ceb48c481268fb7dfab383"
FLEET = "--fuhrpark" in sys.argv
REVIER = "--revier" in sys.argv
OPENING = "--lichtspiel-pt06b" in sys.argv
WICK = "--lichtspiel-pt06a" in sys.argv or OPENING
ONBOARD = "--lichtspiel-pt06" in sys.argv or WICK
EVENING = "--lichtspiel-pt05c" in sys.argv or ONBOARD
MUSIC = "--lichtspiel-pt05b" in sys.argv or EVENING
PROGRESS = "--lichtspiel-pt05a" in sys.argv or MUSIC
LICHT = "--lichtspiel" in sys.argv or PROGRESS
if sum((FLEET,REVIER,LICHT))>1:
    raise SystemExit("Choose one edition.")
ONLINE = "--online" in sys.argv or FLEET or REVIER or LICHT
ROUND = "PT06b" if OPENING else "PT06a" if WICK else "PT06" if ONBOARD else "PT05c" if EVENING else "PT05b" if MUSIC else "PT05a" if PROGRESS else "PT05" if LICHT else "PT04" if REVIER else "PT03" if FLEET else "PT02" if ONLINE else "PT01"
EDITION = "Lichtspiel" if LICHT else "Wegweiser" if REVIER else "Fuhrpark" if FLEET else "Gussatelier"
FAQ = PDF / ("FAQ-und-Feedback-"+ROUND+".pdf" if ONLINE else "FAQ-und-Feedback.pdf")
GUIDE = PDF / "Playtest-Anleitung.pdf"
FLEET_GUIDE = PDF / "Fuhrpark-PT03.pdf"
ART = ROOT / "Reports" / ("Revier" if REVIER else EDITION) / "Bilder"
PROGRESS_ART = ROOT / "Reports" / "Lichtspiel-PT05a" / "Bilder"
RADIO_ART = ROOT / "Reports" / ("Lichtspiel-PT05c" if ONBOARD else f"Lichtspiel-{ROUND}") / "Bilder"
ONBOARD_ART = ROOT / "Reports" / "Lichtspiel-PT06" / "Bilder"
WICK_ART = ONBOARD_ART.parent / "Docht"
LOGO = ROOT / "Assets" / "WaxMaxing" / "Resources" / "WaxPrint" / "Wordmark.png"
SAMPLE = ROOT / "tmp" / "pdfs" / (ROUND+"-Probe.pdf")
W,H = A4
L,R = 37, W-37
C = R-L
INK = "#263033"
COCOA = "#392420"
TEAL = "#00585B"
DEEP = "#0A3B40"
MUTE = "#4D5C60"
SEA = "#E8F4F2"
AMBER = "#F8B448"
IVORY = "#FFF3DA"
RUST = "#913D22"
LINE = "#CFDAD6"
PAPER = "#FFFFFF"
EDGE = "#597875"
fields = {}
urls = []
for face, f in (("normal","calibri.ttf"), ("bold","calibrib.ttf"), ("title","georgiab.ttf"), ("mono","consola.ttf")):
    pdfmetrics.registerFont(TTFont(face, str(FONTS/f)))


def begin(path, title):
    global c
    path.parent.mkdir(parents=True, exist_ok=True)
    c = canvas.Canvas(str(path), pagesize=A4, pageCompression=1, invariant=True, lang="de-DE")
    c.setAuthor("WaxMaxing")
    c.setTitle("WaxMaxing | " + title)
    c.setSubject(EDITION+" · Playtest "+ROUND+" · Windows x64")
    c.setCreator("WaxMaxing · Playtest")
    c.setViewerPreference("DisplayDocTitle", "true")


def width(s,face="normal",size=11):
    return pdfmetrics.stringWidth(s,face,size)


def txt(x,y,s,sz=11,face="normal",col=INK,anchor="l",limit=None):
    span=width(s,face,sz)
    if anchor=="r":
        x-=span
    if anchor=="c":
        x-=span/2
    assert limit is None or span<=limit+0.1, (s,span,limit)
    assert 20<=x and x+span<=W-20 and 15<=y<=H-14, (s,x,y,span)
    c.setFillColor(HexColor(col))
    c.setFont(face,sz)
    c.drawString(x,H-y,s)
    return x+span


def rect(x,y,w,h,fill,r=0,stroke=None):
    c.setFillColor(HexColor(fill))
    if stroke:
        c.setStrokeColor(HexColor(stroke))
        c.setLineWidth(.8)
    c.roundRect(x,H-y-h,w,h,r,fill=1,stroke=int(bool(stroke)))


def rule(x,y,u,v,col=LINE,wt=.7):
    c.setLineWidth(wt)
    c.setStrokeColor(HexColor(col))
    c.line(x,H-y,u,H-v)


def wrap(s,w,sz,face):
    result=[]
    for para in s.split("\n"):
        line=""
        for word in para.split():
            test=(line+" "+word).strip()
            if width(test,face,sz)>w:
                assert line, (word,w)
                result.append(line)
                line=word
            else:
                line=test
        result.append(line)
    return result


def prose(x,y,s,w=C,sz=11.6,lead=14.7,face="normal",col=INK,maxlines=None):
    lines=wrap(s,w,sz,face)
    assert maxlines is None or len(lines)<=maxlines,(s,len(lines),maxlines,lines)
    for i,line in enumerate(lines):
        txt(x,y+i*lead,line,sz,face,col,limit=w)
    return y+lead*(len(lines)-1)


def logo(x,y,w):
    h=w*341/1024
    c.drawImage(str(LOGO),x,H-y-h,w,h,mask="auto")


def photo(name,x,y,w,aspect=16/9):
    h=w/aspect
    c.saveState()
    clip=c.beginPath()
    clip.roundRect(x,H-y-h,w,h,8)
    c.clipPath(clip,stroke=0,fill=0)
    art = PROGRESS_ART if PROGRESS and (PROGRESS_ART/(name+".png")).is_file() else ART
    if MUSIC and name=="Werksradio":
        art=RADIO_ART
    if ONBOARD and (ONBOARD_ART/(name+".png")).is_file():
        art=ONBOARD_ART
    if WICK and (WICK_ART/(name+".png")).is_file():
        art=WICK_ART
    picture=art/(name+".png")
    if WICK and not picture.is_file():
        picture=ROOT/"Dokumentation"/"Spielbilder"/(name+".png")
    c.drawImage(str(picture),x,H-y-h,w,h,mask="auto")
    c.restoreState()


def header(n,edition,section,title,sub,fontsize=25):
    c.bookmarkPage("p"+str(n))
    c.addOutlineEntry(title,"p"+str(n))
    rect(0,0,W,4,AMBER)
    logo(L,15,114)
    txt(R,31,edition.upper()+"     /     "+ROUND,10.4,"bold",TEAL,"r")
    txt(R,46,EDITION.upper()+"     ·     WINDOWS x64",9.6,"bold",MUTE,"r")
    rule(L,62,R,62)
    txt(L,83,section.upper(),10.2,"bold",RUST)
    txt(L,115,title,fontsize,"title",COCOA,limit=C)
    if sub:
        prose(L,137,sub,C,12.2,15.2,"normal",MUTE,2)


def footer(n,total,kind):
    rule(L,801,R,801)
    txt(L,820,kind,9.7,"bold",MUTE,limit=C-54)
    txt(R,820,f"{n:02}   /   {total:02}",10,"bold",TEAL,"r")
    c.showPage()


def anchor(x,y,label,url,sz=10.4,col=TEAL):
    end=txt(x,y,label,sz,"bold",col)
    urls.append(url)
    rule(x,y+2,end,y+2,col,.55)
    c.linkURL(url,(x,H-y-4,end,H-y+sz),relative=0,thickness=0)
    return end


def links(x,y,*pair):
    for i,(label,url) in enumerate(pair):
        if i:
            x=txt(x+7,y,"·",10.5,"bold",RUST)+7
        x=anchor(x,y,label,url)
    assert x<=R+1,x


def tab(y,label,detail=""):
    txt(L,y,label,15,"bold",TEAL)
    if detail:
        txt(R,y,detail,10,"bold",MUTE,"r")


def step(y,n,label,detail,lines=3,src=None):
    c.setFillColor(HexColor(TEAL))
    c.circle(L+12,H-y+4,11.8,stroke=0,fill=1)
    txt(L+12,y+.1,str(n),11.5,"bold",PAPER,"c")
    txt(L+34,y,label,13.8,"bold",DEEP,limit=C-35)
    bottom=prose(L+34,y+17,detail,C-35,11.4,14.4,maxlines=lines)
    if src:
        links(L+34,bottom+15.3,*src)
        bottom+=15.3
    return bottom


def notice(y,h,title,detail,w=C,tone="mint",size=11.2):
    bg,fg=(SEA,TEAL) if tone=="mint" else (IVORY,RUST)
    rect(L,y,w,h,bg,8)
    txt(L+14,y+20,title,12.5,"bold",fg)
    bottom=prose(L+14,y+37,detail,w-28,size,14)
    assert bottom<=y+h-7,(title,bottom,y+h)


def pitch(x,y,w,title,body,maxlines=3):
    txt(x,y,title,12.6,"bold",TEAL,limit=w)
    return prose(x,y+16,body,w,11.35,14.5,maxlines=maxlines)


def option(key,question,value,mx,my,rad=12):
    fields.setdefault(key,[]).append(value)
    c.acroForm.radio(name=key,tooltip=question,value=value,selected=False,
        x=mx-rad/2,y=H-my-rad/2,size=rad,buttonStyle="circle",shape="circle",
        fieldFlags="radio noToggleToOff",fillColor=HexColor(PAPER),textColor=HexColor(TEAL),
        borderWidth=1.05,borderColor=HexColor(EDGE))


def choices(y,key,q,options,start=L+118,sz=11.1):
    txt(L,y,q,11.8,"bold",COCOA,limit=start-L-10)
    room=R-start
    used=sum(width(label,"normal",sz)+17 for v,label in options)
    gap=(room-used)/(len(options)-1)
    assert gap>=7,(q,used,room,gap)
    x=start
    for v,label in options:
        option(key,q,v,x+6,y-3.5,12)
        x=txt(x+17,y,label,sz)+gap


def grid(y,rows,cols,start,rowheight):
    stride=(R-start)/len(cols)
    for i,(value,label) in enumerate(cols):
        txt(start+(i+.5)*stride,y,label,10.45,"bold",TEAL,"c",stride-2)
    for i,(key,label) in enumerate(rows):
        cy=y+18.5+rowheight*i
        if not i%2:
            rect(L,cy-rowheight/2,C,rowheight,"#F1F6F4",3)
        txt(L+6,cy+3.7,label,11.35,"normal",INK,limit=start-L-8)
        for j,(value,desc) in enumerate(cols):
            option(key,label,value,start+(j+.5)*stride,cy,12.5)


def memo(y,key,label,h=40,cap=160,detail=None):
    assert key not in fields
    fields[key]=cap
    end=txt(L,y,label,12.1,"bold",COCOA,limit=C)
    if detail:
        txt(R,y,detail,10.2,"normal",MUTE,"r",limit=R-end-8)
    c.acroForm.textfield(name=key,tooltip=label,x=L,y=H-y-7-h,width=C,height=h,
        fontName="Helvetica",fontSize=10.6,maxlen=cap,borderWidth=.85,
        borderColor=HexColor(EDGE),textColor=HexColor(INK),fillColor=HexColor(PAPER),
        fieldFlags="multiline doNotScroll" if h>28 else "doNotScroll",forceBorder=True)


def fleet_guide():
    """Two printable pages with unmodified in-game photographs."""
    begin(FLEET_GUIDE, "Fuhrpark und Abbauplan · PT03")
    header(1,"Spielhilfe","01    /    Selbst fahren","Deine erste Schabfahrt",
           "Lust auf eine Probefahrt? Starte solo und wähle im Revier F8, „Testschicht anlegen“ und „Fuhrpark testen“. In dieser Kopie sind alle drei Maschinen bereit.")
    gap=10
    wide=(C-2*gap)/3
    for i,(pic,title,start,stats) in enumerate((
        ("Honigdachs","Honigdachs","Ab 900 WU   /   Radschaber","2,5 m breit   ·   240 WU"),
        ("Walzenbaer","Walzenbär","Stufe 3   /   Kettenfräse","3,5 m breit   ·   420 WU"),
        ("Tiefenkrabbe","Tiefenkrabbe","Stufe 4   /   Schwebemühle","5 m breit   ·   720 WU")
    )):
        x=L+i*(wide+gap)
        photo(pic,x,171,wide)
        txt(x,286,title,15,"bold",COCOA,limit=wide)
        txt(x,303,start,11.3,"bold",TEAL,limit=wide)
        txt(x,318,stats,11.1,"normal",MUTE,limit=wide)
    rule(L,332,R,332)
    tab(356,"Am Steuer","Standardbelegung   /   H öffnet den Fuhrpark.")
    cols=(L+8,L+240,L+386)
    for j,(title,key,pad) in enumerate([
        ("Aktion","Tastatur und Maus","Controller"),
        ("Fuhrpark öffnen","H","View + Y"),
        ("Fahren und lenken","WASD","Linker Stick"),
        ("Tiefer fräsen, auch im Stand","Linksklick halten","RT halten"),
        ("Schild heben oder senken","Rechtsklick","LT"),
        ("Schub beim Vorwärtsfahren","Leertaste halten","A halten"),
        ("Draufsicht wechseln","C","Linken Stick drücken"),
        ("Goldspur starten oder beenden","F","Steuerkreuz rechts"),
        ("Behälter entladen","T","Steuerkreuz unten"),
        ("Zur Figur zurück","E","X")
    ]):
        y=381+j*20
        if j==0 or j%2==0:
            rect(L,y-14,C,19,DEEP if j==0 else "#F1F6F4",3)
        for col,s in enumerate((title,key,pad)):
            txt(cols[col],y,s,11.1,"bold" if j==0 or col==1 else "normal",
                PAPER if j==0 else TEAL if col==1 else INK,limit=(cols[col+1] if col<2 else R)-cols[col]-5)
    photo("Goldspur",L,590,232)
    x=L+249
    txt(x,604,"Drei Tore für den Schub",15,"bold",TEAL)
    prose(x,623,"Drücke F. Schabe mit gesenktem Schild durch die Tore. Für jedes Tor hast du 7,5 Sekunden. Nach drei Treffern ist dein Schub wieder voll und du schabst zwölf Sekunden lang mit 50 Prozent mehr Leistung.",R-x,11.5,14.4,maxlines=5)
    prose(x,701,"Halte auf frischem Wachs das Tempo. Der Schabfluss bringt dir bis zu 30 Prozent mehr Abtrag.",R-x,11.4,14,"bold",RUST,2)
    rect(L,739,C,47,IVORY,5)
    prose(L+11,757,"Honigwachs gesucht? Wähle im Fuhrpark „Honigader suchen“, „Am Ziel absetzen“ und „Selbst fahren“. Fräse im Stand. Am Salbeiwachs fährst du ein Stück weiter.",C-22,11.5,14.5,"bold",COCOA,2)
    footer(1,2,"WaxMaxing   /   PT03     ·     Aussteigen mit E. Dann F8 und „Zur normalen Schicht“ wählen.")

    header(2,"Spielhilfe","02    /    Automatisch abbauen","Mit einem Plan bis zum Schiff",
           "Im normalen Revier schaltest du mit 900 Wachseinheiten (WU) den Honigdachs frei. Drücke H und aktiviere den Fuhrpark. Die Werkpost liefert alle zwei Sekunden an den Ofen.")
    photo("Abbauplan",L,174,286)
    x=L+303
    txt(x,188,"Wann fährt die Flotte selbst?",14,"bold",TEAL,limit=R-x)
    prose(x,206,"Ab Stufe 2 mit 600 WU aus Fahrzeugen. Deine Fahrten auf Stufe 1 zählen mit. Ab Stufe 3 steht der Autopilot immer bereit.",R-x,11.4,14.5,maxlines=4)
    txt(x,273,"Du willst selbst weiterfahren?",14,"bold",TEAL,limit=R-x)
    prose(x,291,"Lass eine Maschine frei. Du kannst im Fuhrpark auch bei einem laufenden Auftrag mitfahren und die Kamera schwenken.",R-x,11.4,14.5,maxlines=4)
    rule(L,350,R,350)
    step(379,1,"Wähle H → Abbauplan → Startplatz.",
         "Lass die Tiefenkrabbe eingeteilt und bestätige „Bis zum Startplatz arbeiten“. Eingeteilte Maschinen suchen sich neue Felder, sobald sie frei und freigeschaltet sind.",2)
    step(441,2,"Bestätige ab Stufe 3 den Kauf des Kerns.",
         "Öffne „Plan ansehen“ und dann „Hochtemperaturkern einplanen“. Prüfe die Kosten. Nach deiner Bestätigung werden die Vorstufen und der Kern gekauft, sobald Münzen und Forschung reichen.",2)
    step(503,3,"Verfolge ab Stufe 5 die Bergung.",
         "Mit dem Kern übernimmt die Tiefenkrabbe den Startplatz. Unter „Plan ansehen“ siehst du die drei Bereiche. Sobald alle frei sind, kehre zur Figur zurück. Mit R meldest du dich zum Start bereit.",2)
    rule(L,551,R,551)
    tab(577,"Wenn die Flotte wartet")
    for i,(label,note) in enumerate((
        ("Behälter voll","Schalte die Werkpost ein. Ist der Ofen voll, bleibt die Fracht an Bord, bis wieder Platz frei ist."),
        ("Startplatz belegt","Beende eine eigene Fahrt mit E. Einzelaufträge haben Vorrang. Lass sie auslaufen oder brich sie im Fuhrpark ab."),
        ("Kern fehlt","Ein Abbauplan allein gibt keine Münzen aus. Prüfe deinen Kaufplan oder kaufe den Kern selbst. Ein Kern reicht für die Gruppe.")
    )):
        y=601+i*44
        txt(L,y,label,11.8,"bold",COCOA,limit=122)
        prose(L+129,y,note,C-129,11.4,14.3,maxlines=2)
    rect(L,734,C,52,SEA,5)
    prose(L+11,753,"Im Koop steuert der Host den Abbauplan. Über deine Tasche und deine Käufe entscheidest du selbst. Zum Abheben drücken alle R. Bei geschlossenem Spiel ruht der Abbau.",C-22,11.3,14.4,"bold",DEEP,2)
    footer(2,2,"WaxMaxing   /   PT03     ·     Ziele für feste Mengen enden bei 10.000, 25.000 oder 50.000 WU.")
    c.save()
    pdf=PdfReader(FLEET_GUIDE)
    assert len(pdf.pages)==2 and len(pdf.outline)==2
    content="\n".join(page.extract_text() for page in pdf.pages)
    for key in ["Honigdachs","Walzenbär","Tiefenkrabbe","600 WU","Startplatz","Hochtemperaturkern","Werkpost","Goldspur"]:
        assert key in content,key
    print(FLEET_GUIDE.name,"2 pages, navigation and text OK")


def fleet_pages(who, end):
    header(1,who,"01    /    Start & FAQ","Deine erste Schicht am Steuer",
           "Fährst du lieber selbst über den Hang oder teilst du lieber die Flotte ein? Probiere beides aus. Für eine kurze Runde reichen etwa 15 Minuten.")
    photo("Walzenbaer",L,170,213)
    x=L+231
    txt(x,184,"Wie starte ich?",14,"bold",TEAL)
    prose(x,203,"Entpacke die ganze ZIP auf einem Windows-PC. Öffne im Ordner Windows die WaxMaxing.exe. Im Titel steht „Fuhrpark · PT03“.",R-x,11.5,14.4,maxlines=3)
    txt(x,256,"Wie komme ich direkt zum Fahren?",14,"bold",TEAL)
    prose(x,274,"Starte solo. Drücke im Revier F8 und wähle „Testschicht anlegen“ oder „Testschicht fortsetzen“, dann „Fuhrpark testen“.",R-x,11.5,14.4,maxlines=3)
    rule(L,315,R,315)
    tab(337,"Drei Dinge zum Ausprobieren","F8 arbeitet in einer eigenen Kopie.")
    step(364,1,"Zieh deine erste Spur.",
         "Wähle den Honigdachs und „Selbst fahren“. Zieh eine lange Bahn und fräse an einer Stelle im Stand. Woran merkst du, dass du mehr Wachs gewinnst?",2)
    step(426,2,"Lass die Maschinen für dich arbeiten.",
         "Drücke H und wähle „Abbauplan“. Wähle 10.000 WU und halte ein Fahrzeug frei. Starte den Plan und fahre selbst weiter. Was kommt am Ofen an?",2)
    step(488,3,"Unterbrich den Auftrag.",
         "Wähle im Fuhrpark „Plan ansehen“. Pausiere den Plan und setze ihn fort. Kannst du erkennen, wer fährt, was noch fehlt und wann die Flotte fertig ist?",2)
    notice(548,79,"Welche Tasten brauche ich?",
        "WASD lenkt, die linke Maustaste fräst, die rechte hebt oder senkt das Schild. Leertaste gibt Schub, C wechselt die Sicht. F startet die Goldspur. H oder View + Y öffnet den Fuhrpark. E bringt dich zur Figur zurück. F1 zeigt den Lehrfilm.",tone="honey")
    pitch(L,653,C,"Wann kommt der Fuhrpark im normalen Revier?",
          "Bei 900 WU ist der Honigdachs da. Ab Stufe 2 und 600 WU aus Fahrten kannst du Aufträge vergeben. Ab Stufe 3 geht das immer. Mit F8 und „Zur normalen Schicht“ verlässt du die Testkopie.",3)
    pitch(L,714,C,"Wie teste ich zu zweit oder mit Freunden?",
          "Alle brauchen PT03. Nutzt „Gemeinsam spielen“ und „Online · Code“. Der Host teilt den Code privat und speichert das Revier. Nehmt eine normale Schicht ab Stufe 1. F8 ist nur solo verfügbar. Weitere Hinweise stehen in ONLINE-KOOP.txt.",3)
    footer(1,3,"WaxMaxing   /   PT03     ·     Auf den nächsten Seiten kannst du deine Eindrücke eintragen.")

    header(2,who,"02    /    Feedback","Fahren oder planen?",
           "Klicke pro Zeile einen Kreis an. Freiwillig, auch einzelne Antworten helfen. Falls der Start nicht geklappt hat, kannst du direkt auf Seite 3 bei „Technik“ weitermachen.")
    choices(177,"start","Start",[("Spiel","Im Spiel"),("Menue","Nur im Menü"),("Fehler","Download oder Start gescheitert")],L+67)
    choices(202,"dauer","Spielzeit",[("Kurz","Unter 5 Min."),("5bis14","5 bis 14 Min."),("15bis29","15 bis 29 Min."),("Lang","30 Min. oder mehr")],L+89)
    choices(227,"modus","Hauptmodus",[("Solo","Solo"),("Test","F8-Testschicht"),("Host","Koop als Host"),("Gast","Koop als Gast")],L+89)
    choices(252,"eingabe","Steuerung",[("Maus","Maus und Tastatur"),("Pad","Controller"),("Beide","Beides")],L+89)
    rule(L,268,R,268)
    tab(291,"Was konntest du ausprobieren?")
    grid(316,[("fahrt","Selbst gefahren"),("plan","Abbauplan gestartet"),("fracht","Werkpost verfolgt"),("pause","Plan pausiert und fortgesetzt")],
         [("Allein","Allein geschafft"),("Hilfe","Mit Hilfe"),("Blockiert","Festgesteckt"),("Offen","Nicht versucht")],L+176,22)
    choices(423,"liebling","Liebstes Fahrzeug",[("Eins","Honigdachs"),("Zwei","Walzenbär"),("Drei","Tiefenkrabbe"),("Keins","Keines")],L+123)
    rule(L,439,R,439)
    tab(463,"Was trifft auf dich zu?")
    txt(L,481,"1 = gar nicht     ·     5 = völlig     ·     Offen = kann ich nicht beurteilen",11,"normal",MUTE)
    grid(503,[("spass","Die Fahrt hat Spaß gemacht."),("lenken","Ich konnte präzise lenken."),
              ("menge","Ich erkannte, wie viel Wachs ich abtrug."),("entlastung","Der Abbauplan nahm mir genug Arbeit ab."),
              ("aktiv","Auch mit Automatik hatte ich genug zu tun."),("fluss","Das Spiel lief flüssig.")],
              [(str(i),str(i)) for i in range(1,6)]+[("Offen","Offen")],L+245,22)
    rule(L,653,R,653)
    choices(681,"zeitpunkt","Die Automatik kam ...",[("Frueh","zu früh"),("Passt","genau richtig"),("Spaet","zu spät"),("Offen","unklar")],L+151)
    choices(714,"wieder","Würdest du morgen von dir aus weiterspielen?",[("Ja","Ja"),("Unsicher","Unsicher"),("Nein","Nein")],L+289)
    rect(L,739,C,43,IVORY,5)
    txt(L+12,765,"Auf Seite 3 ist Platz für eine konkrete Situation oder einen Fehler.",11.6,"bold",RUST)
    footer(2,3,end)


def revier_pages(who, end):
    header(1,who,"01    /    Start & FAQ","Wie findest du dich zurecht?",
           "Spiele etwa 15 Minuten so, wie du es zu Hause tun würdest. Probiere die Aufgaben zuerst ohne Hilfe. Falls du stecken bleibst, findest du unten ein paar Tipps.",23.5)
    photo("Ankunft",L,170,213)
    x=L+231
    txt(x,184,"Was brauche ich?",14,"bold",TEAL)
    prose(x,203,"Entpacke die ganze ZIP auf einem Windows-PC. Öffne im Ordner Windows die WaxMaxing.exe. Im Titel steht „Wegweiser · PT04“.",R-x,11.5,14.4,maxlines=3)
    prose(x,256,"Wähle die Soloschicht oder tritt einer gemeinsamen Schicht bei. Für die Aufgaben reicht das erste Revier.",R-x,11.5,14.4,maxlines=3)
    tab(326,"Drei kleine Aufgaben","Auch ein gescheiterter Versuch hilft uns.")
    step(356,1,"Finde deinen Weg zum Ofen.",
         "Schabe etwas Wachs ab. Entferne dich von der Werkstatt, öffne die Karte und setze dir den Ofen als Ziel. Finde den Rückweg und wirf deine Ladung ein.",2)
    step(421,2,"Sieh dir das Revier von der Seite an.",
         "Wechsle die Perspektive auf der Karte. Drehe das Gelände und zoome auf einen Hang. Woran erkennst du, wo deine Figur steht und in welche Richtung sie schaut?",2)
    step(486,3,"Untersuche eine Pastille.",
         "Suche ein rundes Siegel auf dem Wachs. Finde im Spiel heraus, was es bewirkt. Versuche anschließend, die Wirkung selbst auszulösen.",2)
    rule(L,536,R,536)
    tab(564,"Wenn du Hilfe brauchst","Standardbelegung für Maus und Tastatur")
    pitch(L,590,(C-18)/2,"Wo öffne ich die Karte?",
          "M öffnet die Revierkarte. Wähle oben 3D und ziehe mit der linken Maustaste. Mit 2,5D kommst du zurück zur Übersicht.",4)
    pitch(L+C/2+9,590,(C-18)/2,"Wie sehe ich den Film?",
          "Steck die Pastille mit E ein und drücke I. Schau dir die Schritte an. Mit Esc zurück ins Spiel, dann mit V aktivieren.",4)
    notice(662,63,"Warum zeigt die Karte mein Team noch in Bewegung?",
           "Im Koop läuft die Schicht weiter. In der Soloschicht pausiert sie, während du auf der Karte oder im Lehrfilm bist. Für die Einladung hilft die Datei ONLINE-KOOP.txt.")
    notice(735,53,"Wie gebe ich Feedback?",
           "Trage deine Antworten ab Seite 2 ein. Du kannst Fragen auslassen.",tone="amber")
    footer(1,3,"WaxMaxing   /   PT04     ·     Alle Hinweise mit Bildern findest du im Wegweiser.")

    header(2,who,"02    /    Feedback","Deine Runde",
           "Wähle pro Zeile einen Kreis. Wenn du nicht ins Spiel gekommen bist, reichen die erste Antwort und die Fehlerbeschreibung auf Seite 3.")
    choices(177,"start","Start",[("Spiel","Im Spiel"),("Menue","Nur im Menü"),("Fehler","Download oder Start gescheitert")],L+67)
    choices(202,"dauer","Spielzeit",[("Kurz","Unter 5 Min."),("5bis14","5 bis 14 Min."),("15bis29","15 bis 29 Min."),("Lang","30 Min. oder mehr")],L+89)
    choices(227,"modus","Hauptmodus",[("Solo","Solo"),("Test","F8-Testschicht"),("Host","Koop als Host"),("Gast","Koop als Gast")],L+89)
    choices(252,"eingabe","Steuerung",[("Maus","Maus und Tastatur"),("Pad","Controller"),("Beide","Beides")],L+89)
    rule(L,268,R,268)
    tab(291,"Wo brauchtest du Hilfe?")
    grid(316,[("ofen","Ofen auf der Karte markieren"),("weg","Zum Ofen zurückfinden"),
              ("raum","Karte in 3D drehen"),("film","Passenden Film öffnen"),("nutzen","Pastille im Spiel aktivieren")],
         [("Allein","Allein geschafft"),("Hilfe","Mit Hilfe"),("Blockiert","Festgesteckt"),("Offen","Nicht versucht")],L+176,22)
    choices(448,"sorte","Pastillenfilm",[("Gleit","Gleitwachs"),("Spalt","Spaltwachs"),("Glocke","Glockenwachs"),("Keiner","Keiner")],L+101)
    rule(L,465,R,465)
    tab(490,"Wie sehr stimmst du zu?")
    txt(L,508,"1 = gar nicht     ·     5 = völlig     ·     Offen = kann ich nicht beurteilen",11,"normal",MUTE)
    grid(530,[("spass","Die Runde hat mir Spaß gemacht."),("blick","Ich erkannte meine Blickrichtung auf der Karte."),
              ("symbol","Ich verstand die Symbole beim Spielen."),("wirkung","Nach dem Film wusste ich, was zu tun ist."),
              ("menge","Ich konnte die gewonnene Menge gut lesen."),("fluss","Das Spiel lief flüssig.")],
              [(str(i),str(i)) for i in range(1,6)]+[("Offen","Offen")],L+247,22)
    rule(L,683,R,683)
    choices(709,"anzeige","Die Menge „+ WU“ war ...",[("Leise","zu unauffällig"),("Passt","passend"),("Laut","zu auffällig"),("Offen","unklar")],L+158)
    choices(741,"karte","Meistgenutzte Ansicht",[("Flach","2,5D"),("Raum","3D"),("Beide","Beide gleich"),("Keine","Keine")],L+158)
    choices(773,"wieder","Würdest du morgen von dir aus weiterspielen?",[("Ja","Ja"),("Unsicher","Unsicher"),("Nein","Nein")],L+294)
    footer(2,3,end)


def revier_guide():
    path=PDF/"Wegweiser-PT04.pdf"
    begin(path,"Karte, Abbau und Pastillen · PT04")
    edition="Spielhilfe"
    header(1,edition,"01    /    Revierkarte","Vom Hang zurück zum Ofen",
           "Drücke M oder wähle in der Pause „Revierkarte“. Bei jedem Öffnen siehst du die Landschaft von oben in 2,5D. Norden ist oben. Der türkise Pfeil zeigt deine Blickrichtung.")
    photo("Karte",L,162,C)
    txt(L,474,"Dein Standort, die Wachshöhen und der Gießhof im ersten Revier.",10.5,"normal",MUTE)
    pitch(L,502,C,"Wähle „Zum Ofen“ und schließe die Karte mit M.",
         "Das Flammensymbol weist dir den Weg. Oben links siehst du, wie weit es noch ist. Wirf dein Wachs am Kessel mit E ein. Für einen eigenen Wegpunkt klicke direkt auf das Gelände.",2)
    photo("Raummodell",L,562,244)
    x=L+261
    pitch(x,578,R-x,"Wie steil ist die Düne?",
          "Wähle 3D und ziehe mit der linken Maustaste. Die rechte Maustaste verschiebt die Ansicht. Zum Zoomen drehst du das Mausrad.",4)
    pitch(x,655,R-x,"Wo ist mein Ziel?",
          "Das Fadenkreuz neben „Ziel löschen“ holt das Ziel in die Mitte. Das Fadenkreuz unter der Karte zeigt deine eigene Position.",4)
    notice(719,67,"Mit Controller",
           "Steuerkreuz hoch öffnet die Karte. Bewege den Zeiger mit dem linken Stick. A wählt aus oder zieht, X verschiebt in 3D. Der rechte Stick zoomt. B führt zurück.")
    footer(1,3,"WaxMaxing   /   PT04     ·     Im Koop kannst du auch eine Person auf der Karte auswählen.")

    header(2,edition,"02    /    Schaben & Sammeln","Was habe ich abgebaut?",
           "Ziele auf helles Wachs. Halte die linke Maustaste und ziehe die Klinge seitlich. Die helle Zahl über dem Fadenkreuz zeigt deine Ausbeute in Wachseinheiten (WU).",24)
    photo("Abbau",L,162,C)
    txt(L,474,"Beim Schaben bleibt die Wachskante hinter der Zahl sichtbar.",10.5,"normal",MUTE)
    tab(507,"Ein kurzer Blick genügt")
    for i,(tag,title,detail) in enumerate((
        ("01","Oben links","Hier steht dein nächstes Ziel oder die Entfernung zu deinem Wegpunkt."),
        ("02","Unten links","Lies Werkzeug, Münzen und den Füllstand deiner Tasche ab."),
        ("03","Oben rechts","Hier erscheinen Tasten, Aufträge oder der aktuelle Ofenfüllstand."),
        ("04","Unten rechts","Hier siehst du deine Pastille oder die Aktionen am Ofen."),
    )):
        yy=540+36*i
        rect(L,yy-15,30,22,SEA,5)
        txt(L+15,yy,tag,10.6,"bold",TEAL,"c")
        txt(L+40,yy,title,11.6,"bold",DEEP)
        prose(L+144,yy,detail,C-144,11.5,14,maxlines=2)
    rule(L,675,R,675)
    pitch(L,702,(C-18)/2,"Weniger Anzeigen",
          "Unter „Einstellungen“ in der „Spielansicht“ kannst du Tastenleiste, Abbaumenge und Ofenfüllstand einzeln ausschalten.",4)
    pitch(L+C/2+9,702,(C-18)/2,"Schneller vorankommen",
          "Ist dein Schwung voll, drücke die rechte Maustaste für den Fächerschnitt. Nach 900 gelieferten WU öffnet H den Fuhrpark.",5)
    footer(2,3,"WaxMaxing   /   PT04     ·     Mit F1 öffnest du die 15 Lehrfilme im Werkstattwissen.")

    header(3,edition,"03    /    Pastillen","Erst ansehen, dann aktivieren",
           "Stecke eine Pastille mit E ein. I zeigt dir den Film zur Dose. Erst V aktiviert die Wirkung. Auf der Karte kannst du den Film schon vor dem Aufheben ansehen.",23.8)
    photo("Spaltwachs",L,162,C)
    txt(L,474,"Klicke auf einen Schritt, um dorthin zu springen. Oben rechts kannst du das Tempo halbieren.",10.5,"normal",MUTE,limit=C)
    step(507,1,"Gleitwachs bringt dich bergab in Fahrt.",
         "Für 30 Sekunden gleitest du auf Kufen. Lenke mit den Bewegungstasten. Halte S, um abzubremsen.",2)
    step(568,2,"Spaltwachs löst drei Platten.",
         "Schneide zwei Rinnen im Abstand von etwa einem halben Meter. Das Wachs zwischen ihnen löst sich. Mit einer Gabelklinge reicht ein Schnitt.",2)
    step(634,3,"Glockenwachs sucht nach Schätzen und Dochten.",
         "Schabe Wachs ab. Ein goldener Ring sucht bis zu 24 Meter weit. Der türkise Kreis zeigt den nächsten Fund. Du hast drei Versuche.",2)
    notice(702,82,"Mit Controller",
           "X steckt die Pastille ein. Halte View und drücke B für den Film. Mit LB und RB wechselst du den Schritt. Schließe den Film mit B. Drücke erst im Spiel erneut B, um die Pastille zu nutzen.",tone="amber")
    footer(3,3,"WaxMaxing   /   PT04     ·     In der Revierkarte findest du unter „Pastillen“ weitere Fundorte.")
    c.save()
    doc=PdfReader(path)
    assert len(doc.pages)==3 and len(doc.outline)==3
    assert all(len(p.extract_text())>=450 for p in doc.pages)
    print(path.name,"3 pages OK")


def onboarding_faq(who,end):
    header(1,who,"01    /    Start & FAQ","Dein erster Tag am Gießhof",
           "Nimm dir etwa 15 Minuten Zeit. Probiere zuerst selbst, wie du weiterkommst. Wenn du hängen bleibst, merk dir kurz die Stelle für den Bogen. Du musst das Spiel nicht durchspielen.")
    photo("Erste-Schicht",L,170,213)
    x=L+231
    txt(x,184,"Was brauche ich?",14,"bold",TEAL)
    prose(x,203,f"Entpacke die ZIP und starte WaxMaxing.exe im Ordner Windows. Mit Esc überspringst du den Vorspann. Im Menü steht „Lichtspiel · {ROUND}“." if OPENING else
          f"Entpacke die ganze ZIP auf einem Windows-PC. Öffne im Ordner Windows die WaxMaxing.exe. Auf dem Titelbild steht „Lichtspiel · {ROUND}“.",R-x,11.5,14.4,maxlines=3)
    prose(x,256,"Das Plus neben „Soloschicht“ startet eine neue Welt. Zu zweit bis viert öffnet ihr „Gemeinsam spielen“ und wählt dort „Online · Code“." if OPENING else
        "Starte solo mit dem Plus neben „Soloschicht“. Zu zweit bis viert wählt ihr „Gemeinsam spielen“ und dann „Online · Code“." if WICK else
        "Wähle ein neues Revier und starte das Tutorial. Allein oder zu zweit bis viert über „Online · Code“. Teilt den Code nur mit eurer Gruppe.",R-x,11.5,14.4,maxlines=3)
    tab(326,"Drei kleine Aufgaben","Nur so weit, wie du kommst.")
    step(356,1,"Verdiene dir den Handschaber.",
         "Versuche, deine erste Ladung zu schmelzen und die Werkbank zu finden. Woran merkst du, wann du genug Münzen hast?",2)
    step(421,2,"Wechsle die Werkzeuge.",
         "Probiere die Handklinge und den Handschaber nacheinander aus. Finde heraus, wie du schnell zurückwechselst und welche Werkzeuge dir noch fehlen.",2)
    step(486,3,"Finde heraus, wie die Geschichte weitergeht.",
         "Schau im Gussbuch nach deinem nächsten Ziel. Im Koop könnt ihr euch trennen, wiederfinden und abwechselnd schaben, während die andere Person springt.",2)
    rule(L,536,R,536)
    tab(564,"Wenn du Hilfe brauchst","Standardbelegung")
    pitch(L,590,(C-18)/2,"Wie schabe ich Wachs?",
          "Schau nach unten. Halte die linke Maustaste und ziehe die Klinge über helles Wachs. E wirft die volle Ladung am Ofen ein.",4)
    pitch(L+C/2+9,590,(C-18)/2,"Wo finde ich meine Werkzeuge?",
          "Halte X, zeige mit der Maus auf ein Werkzeug und lass X los. Am Controller nutzt du LB und den rechten Stick.",4)
    notice(662,65,"Wie komme ich zur Schiffssuche?",
           "Öffne mit J das Hauptziel. Ab Forschungsstufe 3 kannst du das Signal orten. Wenn du dir das Ende vorab ansehen willst, wähle solo F8 und „Finale proben“. Dein Fortschritt bleibt erhalten.")
    notice(735,53,"Wie gebe ich Feedback?",
           "Esc → Mehr → Feedback geben öffnet CryptPad. Oder fülle Seite 2 und 3 aus und teile eine Kopie." if WICK else
           "Fülle ab Seite 2 aus, was du beurteilen kannst. Speichere dann eine Kopie.",tone="amber")
    footer(1,3,f"WaxMaxing   /   {ROUND}     ·     Lichtspiel.pdf zeigt dir die einzelnen Schritte im Spiel.")
    header(2,who,"02    /    Feedback","Deine Runde",
           "Wähle pro Zeile einen Kreis. Wenn das Spiel nicht gestartet ist, reichen die erste Antwort und die Fehlerbeschreibung auf Seite 3.")
    choices(177,"start","Start",[("Spiel","Im Spiel"),("Menue","Nur im Menü"),("Fehler","Download oder Start gescheitert")],L+67)
    choices(202,"dauer","Spielzeit",[("Kurz","Unter 5 Min."),("5bis14","5 bis 14 Min."),("15bis29","15 bis 29 Min."),("Lang","30 Min. oder mehr")],L+89)
    choices(227,"modus","Hauptmodus",[("Solo","Solo"),("Test","F8-Testschicht"),("Host","Koop als Host"),("Gast","Koop als Gast")],L+89)
    choices(252,"eingabe","Steuerung",[("Maus","Maus und Tastatur"),("Pad","Controller"),("Beide","Beides")],L+89)
    rule(L,268,R,268)
    tab(291,"Wo brauchtest du Hilfe?","Die Hinweise im Spiel zählen zu „Allein geschafft“.")
    grid(316,[("abgabe","Zum Ofen und einwerfen"),("kauf","Handschaber kaufen"),
              ("rad","Werkzeugrad benutzen"),("wechsel","Schnell zurückwechseln"),("ziel","Hauptziel finden")],
         [("Allein","Allein geschafft"),("Hilfe","Mit Hilfe"),("Blockiert","Festgesteckt"),("Offen","Nicht versucht")],L+176,22)
    choices(448,"einstieg","Tutorial",[("Fertig","Geschafft"),("Dabei","Noch dabei"),("Abbruch","Abgebrochen"),("Ohne","Übersprungen"),("Alt","Alter Stand")],L+80,10.8)
    rule(L,465,R,465)
    tab(490,"Wie sehr stimmst du zu?")
    txt(L,508,"1 = gar nicht     ·     5 = völlig     ·     Offen = kann ich nicht beurteilen",11,"normal",MUTE)
    ratings=[("spass","Die Runde hat mir Spaß gemacht."),("klarheit","Ich wusste, was als Nächstes zu tun war."),
             ("leiste","Ich erkannte meine verfügbaren Werkzeuge."),("praezise","Ich traf im Rad das gewünschte Werkzeug."),
             ("finale","Ich weiß, wo ich nach dem Signal suche."),("tanks","Ich verstand die Funktion der Wachstanks."),
             ("fluss","Das Spiel lief flüssig.")]
    grid(530,ratings,[(str(i),str(i)) for i in range(1,6)]+[("Offen","Offen")],L+247,19.5)
    rule(L,683,R,683)
    choices(709,"ruecksprung","Im Koop zurückversetzt?",[("Nie","Nie"),("Selten","Selten"),("Oft","Oft"),("Solo","Solo gespielt"),("Offen","Offen")],L+151)
    choices(741,"tempo","Die erste Schicht war ...",[("Kurz","zu kurz"),("Passt","passend"),("Lang","zu lang"),("Offen","noch offen")],L+151)
    choices(773,"wieder","Würdest du morgen von dir aus weiterspielen?",[("Ja","Ja"),("Unsicher","Unsicher"),("Nein","Nein")],L+294)
    footer(2,3,end)


def onboarding_guide(edition,total):
    header(1,edition,"01    /    Einstieg","Von der Handklinge zum Handschaber",
           "Wähle zu Beginn einer neuen Schicht „Tutorial starten“. Sechs Abschnitte führen dich bis zum ersten Schnitt mit dem Handschaber. Oben links steht immer dein nächster Schritt.",22)
    photo("Erste-Schicht",L,163,C)
    txt(L,474,"Die Marke zeigt dir das helle Wachs. Unten links siehst du deine Tasche und deine Werkzeuge.",10.7,"bold",RUST,limit=C)
    step(503,1,"Fülle die Tasche.",
         "Schau auf das Wachs, halte die linke Maustaste und ziehe die Klinge seitlich. Ab 100 Schwung löst die rechte Maustaste einen breiten Fächer. Deine erste Tasche fasst 24 WU.",2)
    step(568,2,"Folge der Flamme zu Ofen 01.",
         "Wirf das Wachs mit E ein. Während der Ofen schmilzt, holst du die nächste Ladung. Reicht das Wachs schon für den Kauf, zeigt dir die Anleitung, wann du zur Werkbank kannst.",2)
    step(633,3,"Öffne die Werkbank mit E.",
         "Kaufe den Handschaber für 65 eigene Münzen. Er liegt gleich in deiner Hand. Probiere das Werkzeugrad aus oder schneide direkt eine Scheibe vom hellen Wachs.",2)
    notice(707,74,"Du möchtest frei spielen?",
           "Wähle Esc, „Mehr“ und „Tutorial beenden“. Dort kannst du die Anleitung auch wieder starten. Im Koop behält jede Person ihren eigenen Schritt und kauft ihr persönliches Werkzeug selbst.",tone="amber")
    footer(1,total,"WaxMaxing   /   "+ROUND+"     ·     WU sind Wachseinheiten. M öffnet die Revierkarte.")
    header(2,edition,"02    /    Werkzeugrad","Sechs Plätze für deine Werkzeuge",
           "Die Zahl in der Leiste unten links zeigt dir, wie viele Werkzeuge du besitzt. Im Rad hat jedes Werkzeug einen festen Platz. Der Handschaber ist immer oben rechts.",23)
    photo("Werkzeugrad",L,163,C)
    txt(L,474,"Türkis zeigt, was du hältst. Gold zeigt deine Auswahl. In der Mitte steht die Wirkung.",10.7,"bold",RUST,limit=C)
    pitch(L,508,251,"Maus und Tastatur",
          "Halte X, bewege die Maus zum gewünschten Werkzeug und lass X los. Mit Esc brichst du ab. Die Ziffern 1 bis 6 und das Mausrad wechseln direkt.",5)
    pitch(R-251,508,251,"Controller",
          "Halte LB und zeige mit dem rechten Stick auf ein Werkzeug. Lass LB los, um es zu nehmen. Mit B brichst du ab. Tippe LB oder RB an, um durchzuschalten.",5)
    photo("Handschaber",L,595,202)
    pitch(L+220,610,C-220,"Was bedeuten die Schlösser?",
          "Im Bild sind zwei Werkzeuge frei. Zeige auf ein Schloss, um Preis oder Voraussetzung zu sehen. Wenn du es loslässt, behältst du dein aktuelles Werkzeug.",5)
    notice(725,58,"Schnell zurückwechseln",
           "Tippe X nur kurz an. So springst du zwischen den beiden zuletzt benutzten Werkzeugen hin und her, zum Beispiel zwischen Feuerzeug und Schaufel.")
    footer(2,total,"WaxMaxing   /   "+ROUND+"     ·     Bei eigener Tastenbelegung gilt die Anzeige im Spiel.")


def progress_pages(who,end):
    header(1,who,"01    /    Start & FAQ","Wohin führt die nächste Schicht?",
           "Spiel etwa 15 Minuten in deinem eigenen Tempo. Probiere zuerst selbst, wie du weiterkommst. Du kannst im Bogen auch angeben, was du noch nicht ausprobiert hast.",23)
    photo("Aufstieg",L,170,213)
    x=L+231
    txt(x,184,"Was brauche ich?",14,"bold",TEAL)
    prose(x,203,f"Entpacke die ganze ZIP auf einem Windows-PC. Öffne im Ordner Windows die WaxMaxing.exe. Auf dem Titelbild steht „Lichtspiel · {ROUND}“.",R-x,11.5,14.4,maxlines=3)
    prose(x,256,f"Spiele solo oder zu zweit bis viert über „Online · Code“. Alle brauchen {ROUND}. Gib den Code nur deiner Gruppe.",R-x,11.5,14.4,maxlines=3)
    tab(326,"Drei kleine Aufgaben","Nur so weit, wie du kommst.")
    step(356,1,"Finde heraus, wie du die nächste Stufe erreichst.",
         "Suche einen gesperrten Bauplan. Was fehlt dir dazu? Markiere ein passendes Vorkommen und finde es im Revier. Woran erkennst du, dass dein Abbau zählt?",2)
    step(421,2,"Plane einen Tagebau.",
         "Schau nach, ab wann ein Fahrzeug selbst arbeitet. Wähle eine Fläche auf der Karte. Wenn die Maschine schon bereit ist, starte sie und beobachte, was passiert.",2)
    step(486,3,"Im Koop kannst du auch die Bewegung testen.",
         "Lauft vom Ofen zum Wachs. Springt im Stand und im Laufen, während eine Person schabt. Gibt es Ruckler oder springt eine Figur plötzlich zurück?",2)
    rule(L,536,R,536)
    tab(564,"Wenn du Hilfe brauchst","Standardbelegung")
    pitch(L,590,(C-18)/2,"Wie finde ich mein Ziel?",
          "Öffne mit J das Gussbuch und wähle „Hauptziel“. Im Baum unter Tab siehst du die Forschung. M öffnet und schließt die Karte.",4)
    pitch(L+C/2+9,590,(C-18)/2,"Wie teste ich die Fahrzeuge?",
          "Im Fuhrpark unter H findest du „Automatik“. Solo kannst du über F8 in einer Testschicht den Fuhrpark ausprobieren.",4)
    if MUSIC:
        notice(662,65,"Wie wechsle ich die Musik?",
               "Hör dir im Werksradio unter Esc → Einstellungen → Ton je ein Stück auf Lo-Fi und Jazz an. Wähle eine geringe Lautstärke. Spielst du stumm, wähle bei den Tonfragen „Offen“." if EVENING else
               "Unter Esc → Einstellungen → Ton findest du das Werksradio. Hör dir bei geringer Lautstärke zwei Sender an. Du kannst auch stumm spielen und bei den Tonfragen „Offen“ wählen.")
    else:
        notice(662,65,"Was ist mit dem Ton?",
               "Stell die Lautstärke für dich angenehm ein oder bleib stumm. Unter Esc, „Einstellungen“ und „Ton“ kannst du die Hinweise getrennt regeln. Bei stummen Tests lasse die Tonfrage offen.")
    notice(735,53,"Wie gebe ich Feedback?",
           "Fülle ab Seite 2 aus, was du beurteilen kannst. Speichere dann eine Kopie.",tone="amber")
    footer(1,3,f"WaxMaxing   /   {ROUND}     ·     Lichtspiel.pdf zeigt dir die einzelnen Schritte im Spiel.")
    header(2,who,"02    /    Feedback","Deine Runde",
           "Wähle pro Zeile einen Kreis. Wenn das Spiel nicht gestartet ist, reichen die erste Antwort und die Fehlerbeschreibung auf Seite 3.")
    choices(177,"start","Start",[("Spiel","Im Spiel"),("Menue","Nur im Menü"),("Fehler","Download oder Start gescheitert")],L+67)
    choices(202,"dauer","Spielzeit",[("Kurz","Unter 5 Min."),("5bis14","5 bis 14 Min."),("15bis29","15 bis 29 Min."),("Lang","30 Min. oder mehr")],L+89)
    choices(227,"modus","Hauptmodus",[("Solo","Solo"),("Test","F8-Testschicht"),("Host","Koop als Host"),("Gast","Koop als Gast")],L+89)
    choices(252,"eingabe","Steuerung",[("Maus","Maus und Tastatur"),("Pad","Controller"),("Beide","Beides")],L+89)
    rule(L,268,R,268)
    tab(291,"Wo brauchtest du Hilfe?")
    grid(316,[("ziel","Nächstes Hauptziel finden"),("stufe","Forschungsstufe verstehen"),
              ("fundort","Richtige Wachssorte finden"),("karte","Abbaufläche markieren"),("autopilot","Autopilot starten")],
         [("Allein","Allein geschafft"),("Hilfe","Mit Hilfe"),("Blockiert","Festgesteckt"),("Offen","Nicht versucht")],L+176,22)
    choices(448,"ansicht","Klarste Karte",[("Relief","2,5D"),("Raum","3D"),("Beide","Beide gleich"),("Keine","Keine"),("Offen","Offen")],L+110)
    rule(L,465,R,465)
    tab(490,"Wie sehr stimmst du zu?")
    txt(L,508,"1 = gar nicht     ·     5 = völlig     ·     Offen = kann ich nicht beurteilen",11,"normal",MUTE)
    ratings=[("spass","Die Runde hat mir Spaß gemacht."),("siegel","Ich habe den Stufenaufstieg bemerkt."),
              ("finale","Ich weiß, wo die Geschichte weitergeht."),("ton","Die Hinweise klangen angenehm."),
              ("sprung","Meine Sprünge reagierten sofort."),("fluss","Das Spiel lief flüssig.")]
    if MUSIC:
        ratings.insert(4,("musik","Die Musik höre ich gern länger."))
    grid(530,ratings,[(str(i),str(i)) for i in range(1,6)]+[("Offen","Offen")],L+247,19.5 if MUSIC else 22)
    rule(L,683,R,683)
    choices(709,"ruecksprung","Im Koop zurückversetzt?",[("Nie","Nie"),("Selten","Selten"),("Oft","Oft"),("Solo","Solo gespielt"),("Offen","Offen")],L+151)
    choices(741,"tempo","Die Automatik kam ...",[("Frueh","zu früh"),("Passt","passend"),("Spaet","zu spät"),("Offen","noch nicht erreicht")],L+145)
    choices(773,"wieder","Würdest du morgen von dir aus weiterspielen?",[("Ja","Ja"),("Unsicher","Unsicher"),("Nein","Nein")],L+294)
    footer(2,3,end)


def licht_pages(who, end):
    header(1,who,"01    /    Start & FAQ","Wie fühlt sich deine Figur an?",
           "Nimm dir etwa 10 bis 15 Minuten Zeit. Probiere die Aufgaben zuerst auf eigene Faust. Wenn dir etwas unangenehm wird, brich den Versuch ab und sag uns, an welcher Stelle.",23)
    photo("Umkleide",L,170,213)
    x=L+231
    txt(x,184,"Was brauche ich?",14,"bold",TEAL)
    prose(x,203,"Entpacke die ganze ZIP auf einem Windows-PC. Öffne im Ordner Windows die WaxMaxing.exe. Auf dem Titelbild steht „Lichtspiel · PT05“.",R-x,11.5,14.4,maxlines=3)
    prose(x,256,"Die Soloschicht reicht für alle Aufgaben. Im Koop können zwei bis vier Personen gemeinsam spielen. Alle brauchen PT05.",R-x,11.5,14.4,maxlines=3)
    tab(326,"Drei kleine Aufgaben","Du kannst jederzeit aufhören.")
    step(356,1,"Suche dir eine Figur aus.",
         "Schau dir zwei Gesichter und eine offene Hand an. Nimm eine Klinge und ein Feuerzeug in die Hand. Wie sehen Daumen und Finger aus, wenn du den Griff wendest?",2)
    step(421,2,"Sieh dir deine Figur von vorn an.",
         "Beginne eine Schicht. Bleib auf einer freien Fläche stehen und drehe die Kamera um deine Figur. Lauf aus der Frontansicht los. Wiederhole das in der Nähe einer Wand.",2)
    step(486,3,"Lege eine kleine Pause ein.",
         "Bleib ohne Eingabe im Revier stehen oder nutze die Vorschau. Schau dir zwei Kamerafahrten an. Beende die Fahrt mit einer Eingabe. Kannst du gleich weiterspielen?",2)
    rule(L,536,R,536)
    tab(564,"Wenn du Hilfe brauchst","Standardbelegung")
    pitch(L,590,(C-18)/2,"Wo finde ich die Hand?",
          "Wähle „Charakter auswählen“ oder im Spiel Esc, „Mehr“ und „Meine Figur“. Unter „Hand“ wechselst du unten mit den Pfeilen das Werkzeug.",4)
    pitch(L+C/2+9,590,(C-18)/2,"Wie drehe ich die Kamera?",
          "Drücke C. Lass die Bewegungstasten los und bewege die Maus seitlich. Am Controller drückst du den linken Stick und drehst mit dem rechten.",4)
    notice(662,65,"Muss ich für die Kamerafahrt warten?",
           "Nein. Bleib zu Fuß stehen und öffne mit Esc die Einstellungen. Unter „Spielansicht“ findest du die AFK-Vorschau. Die Werkstatt läuft während der Kamerafahrten weiter.")
    notice(735,53,"Wie gebe ich Feedback?",
           "Fülle ab Seite 2 aus, was du beurteilen kannst. Speichere dann eine Kopie.",tone="amber")
    footer(1,3,"WaxMaxing   /   PT05     ·     In Lichtspiel.pdf siehst du die einzelnen Schritte im Spiel.")

    header(2,who,"02    /    Feedback","Deine Runde",
           "Wähle pro Zeile einen Kreis. Wenn das Spiel nicht gestartet ist, reichen die erste Antwort und die Fehlerbeschreibung auf Seite 3.")
    choices(177,"start","Start",[("Spiel","Im Spiel"),("Menue","Nur im Menü"),("Fehler","Download oder Start gescheitert")],L+67)
    choices(202,"dauer","Spielzeit",[("Kurz","Unter 5 Min."),("5bis14","5 bis 14 Min."),("15bis29","15 bis 29 Min."),("Lang","30 Min. oder mehr")],L+89)
    choices(227,"modus","Hauptmodus",[("Solo","Solo"),("Test","F8-Testschicht"),("Host","Koop als Host"),("Gast","Koop als Gast")],L+89)
    choices(252,"eingabe","Steuerung",[("Maus","Maus und Tastatur"),("Pad","Controller"),("Beide","Beides")],L+89)
    rule(L,268,R,268)
    tab(291,"Wo brauchtest du Hilfe?")
    grid(316,[("wahl","Figur wechseln"),("griff","Werkzeuggriff ansehen"),
              ("blick","Figur von vorn betrachten"),("fahrt","AFK-Kamera starten"),("zurueck","Zum Spielen zurückkehren")],
         [("Allein","Allein geschafft"),("Hilfe","Mit Hilfe"),("Blockiert","Festgesteckt"),("Offen","Nicht versucht")],L+176,22)
    choices(448,"ansicht","Meistgenutzte Sicht",[("Ich","Ich-Sicht"),("Schulter","Schulter"),("Beide","Beide gleich"),("Keine","Keine")],L+150)
    rule(L,465,R,465)
    tab(490,"Wie sehr stimmst du zu?")
    txt(L,508,"1 = gar nicht     ·     5 = völlig     ·     Offen = kann ich nicht beurteilen",11,"normal",MUTE)
    grid(530,[("spass","Die Runde hat mir Spaß gemacht."),("auswahl","Die Figuren waren gut zu unterscheiden."),
              ("hand","Die Hand griff natürlich um das Werkzeug."),("kontrolle","Beim Loslaufen behielt ich die Orientierung."),
              ("film","Die Kamerafahrten waren angenehm."),("fluss","Das Spiel lief flüssig.")],
              [(str(i),str(i)) for i in range(1,6)]+[("Offen","Offen")],L+247,22)
    rule(L,683,R,683)
    choices(709,"tempo","Die Rückkehr beim Laufen war ...",[("Langsam","zu langsam"),("Passt","passend"),("Schnell","zu schnell"),("Offen","unklar")],L+181)
    choices(741,"afk","Wann soll die AFK-Kamera starten?",[("Aus","Nie"),("Kurz","30 Sek."),("Mitte","1 Min."),("Lang","2 Min."),("Spaet","Später")],L+188)
    choices(773,"wieder","Würdest du morgen von dir aus weiterspielen?",[("Ja","Ja"),("Unsicher","Unsicher"),("Nein","Nein")],L+294)
    footer(2,3,end)


def wick_guide(edition,total):
    header(3,edition,"03    /    Dochtader","Wie komme ich an das Honigwachs?",
           "Such in den Dünen einen geflochtenen Docht. Schabe mit der linken Maustaste das Wachs direkt darunter ab. Wenn die Spitze frei ist, zünde sie mit E an und folge dem Funken zur Gabel.",22)
    photo("Dochtgabel",L,163,C)
    txt(L,474,"Ziele auf einen der beiden Ringe. Die Zahl am Ring zeigt, wie viel Honigwachs du bekommst.",10.7,"bold",RUST,limit=C)
    pitch(L,505,251,"Kurzer Weg · 8 WU",
          "Ziele auf den einzelnen Ring. Drücke E, sobald „8 WU wählen“ erscheint. Wenn die Zeit abläuft, nimmt der Funke von selbst diesen Weg.",5)
    pitch(R-251,505,251,"Langer Weg · 18 WU",
          "Ziele auf den Doppelring und bestätige mit E. Am Controller drückst du X. Das klappt auch auf hartem Wachs.",5)
    photo("Lang",L,594,202)
    pitch(L+220,605,C-220,"Folge dem Funken zum Wachsband.",
          "Geh zum leuchtenden Ende. Nimm das Honigwachs mit E. Ist deine Tasche voll, kannst du den Rest später holen. Im Koop teilt ihr euch die Ausbeute.",5)
    notice(723,62,"Was heißt „Grabtiefe messen“?",
           "Drücke E am Messingstab. Die Raute zeigt, wo du graben musst. Die Zahl oben links sagt dir, wie viel Wachs noch über dem Fund liegt.",tone="amber")
    footer(3,total,"WaxMaxing   /   "+ROUND+"     ·     Ein Schnitt ins Wachs am Ring wählt den Weg ebenfalls.")


def progress_guide(edition,total):
    start=3 if WICK else 2 if ONBOARD else 0
    header(start+1,edition,f"0{start+1}    /    Forschung","Was fehlt mir für die nächste Stufe?",
           "Schabe mit der linken Maustaste am Wachs. Öffne mit J das Gussbuch und wähle „Hauptziel“. Im Fähigkeitenbaum unter Tab zeigt „Forschung“ die fünf Stufen und alle Baupläne.",22)
    photo("Forschung",L,163,C)
    txt(L,474,"Stufe 2 braucht 7.000 WU insgesamt. Darin enthalten sind 380 WU Honigwachs.",11,"bold",RUST,limit=C)
    step(503,1,"Lies die beiden Balken.",
         "Oben siehst du die gesamte Menge, darunter den Anteil der gesuchten Sorte. Der Abbau zählt sofort, auch vor der Abgabe am Ofen. Deine Gruppe, die Pads und die Fahrzeuge tragen dazu bei.",2)
    step(568,2,"Wähle „Fundort auf Karte“.",
         "Folge der Markierung. Wärme das orange Honigwachs mit dem Feuerzeug an und schaufle es innerhalb von 18 Sekunden ab. Grünes Salbeiwachs löst du mit der Heißklinge.",2)
    step(633,3,"Achte auf das Siegel.",
         "Es zeigt die neue Stufe, wichtige Freischaltungen und eine passende Taste. Der Klang lässt sich unter Esc, „Einstellungen“, „Ton“ und „Menüs und Hinweise“ regeln.",2)
    notice(707,74,"Warum ist die Doppelschnecke noch gesperrt?",
           "Ofentempo I gilt für die ganze Gruppe. Bei 2.350 WU fehlen trotz 516 Münzen noch 2.050 WU. Ab 4.400 WU kann der Host die Doppelschnecke für 430 Münzen kaufen. Als Gast kannst du sie vorschlagen.",tone="amber")
    footer(start+1,total,f"WaxMaxing   /   {ROUND}     ·     WU sind Wachseinheiten. M öffnet und schließt die Karte.")

    header(start+2,edition,f"0{start+2}    /    Fuhrpark","Wann fahren die Maschinen selbst?",
           "Öffne nach 900 WU mit H den Fuhrpark. Aktiviere ihn und probiere den Honigdachs aus. Unter „Automatik“ siehst du, wie viel der ganzen Gruppe noch zum Autopiloten fehlt.",22)
    photo("Tagebau",L,163,C)
    txt(L,474,"Der türkise Rahmen zeigt das Feld. Die Nummern gehören zu den drei Fahrzeugen oben.",10.7,"bold",RUST,limit=C)
    pitch(L,507,251,"Der schnelle Weg",
          "Erreiche Stufe 2 und baue mit Fahrzeugen 600 WU ab. Deine Fahrten auf Stufe 1 zählen mit.",4)
    pitch(R-251,507,251,"Ohne eigene Fahrt",
          "Erreiche Stufe 3. Ab dann genügt die Forschung für den Autopiloten. Du musst keine Fahrt nachholen.",4)
    step(600,1,"Wähle ein freies Fahrzeug und „Tagebau“.",
         "Klicke in 2,5D oder 3D auf das Wachs oder lass dir ein Feld empfehlen. Auf der großen Revierkarte bestätigst du das Feld mit „Übernehmen“.",2)
    step(661,2,"Drücke „Tagebau starten“.",
         "Jetzt bearbeitet die Maschine dieses Feld selbst. Lass die Werkpost eingeschaltet, damit sie den vollen Behälter leert.",2)
    notice(721,63,"Mehrere Flächen nacheinander",
           "Im Abbauplan teilt der Host Fahrzeuge ein. Sie suchen selbst weitere Felder. Wählt „Zur Revierkarte“ und klickt auf ein Fahrzeug, um seinen Auftrag und Füllstand zu sehen.")
    footer(start+2,total,f"WaxMaxing   /   {ROUND}     ·     F1 erklärt die Fahrt. E bringt dich zurück zur Figur.")

    header(start+3,edition,f"0{start+3}    /    Hauptziel & Koop","Folge dem Signal",
           "Im Gussbuch findest du mit J unter „Hauptziel“ den aktuellen Stand. Ab Stufe 3 kannst du dort „Signal orten“ wählen. Die gepunktete Linie verbindet deinen Standort mit der Quelle.")
    photo("Signal",L,163,C)
    txt(L,474,"Der Fundort kann von Revier zu Revier wechseln. In deinem Spielstand bleibt er am selben Ort." if ONBOARD else
        "Der Pfeil zeigt deine Blickrichtung. Das Fadenkreuz neben „Ziel löschen“ zentriert den Fundort.",10.6,"bold",RUST,limit=C)
    step(503,1,"Schalte den Hochtemperaturkern frei.",
         "Auf Stufe 5 führt dich „Zum Kern“ zum Bauplan. Kaufe den Kern für den Abbau in der tiefsten Schicht. Für die automatische Bergung mit der Tiefenkrabbe genügt ein Kern in der Gruppe.",2)
    step(568,2,"Grabe am Signal bis zum Metall.",
         "Räume Einstieg, Wachstanks und Startschacht frei. Die Markierung wechselt mit. Beim Start fließt das Wachs automatisch ins Schiff." if ONBOARD else
         "Nach der Entdeckung zeigt „Hauptziel“ den Fortschritt für drei Bereiche. Die Markierung springt nach jedem Abschnitt zum nächsten offenen Ziel.",2)
    step(633,3,"Entscheidet gemeinsam, wann ihr startet.",
         "Wenn alle drei Bereiche frei sind, kehre zur Figur zurück und drücke R. Im Koop müssen sich alle anwesenden Personen einzeln bereitmelden. Danach könnt ihr im Revier weiterspielen.",2)
    notice(707,74,"Zu zweit bis viert über „Online · Code“",
           f"Öffnet „Gemeinsam spielen“. Der Host lädt das Revier und teilt den Code privat mit der Gruppe. Alle verwenden {ROUND}. Euer gemeinsamer Fortschritt bleibt beim Host. Details stehen in ONLINE-KOOP.txt.",tone="amber")
    footer(start+3,total,f"WaxMaxing   /   {ROUND}     ·     In einer Soloschicht kannst du das Finale unter F8 proben.")


def late_shift_guide(edition,total):
    header(11,edition,"11    /    Meister","Was mache ich mit meinen Münzen?",
           "Öffne mit Tab den Fähigkeitenbaum und wähle „Meister“. Oben siehst du die Leistung deines Werkzeugs. Unten entscheidest du, ob die Werkpost deine Tasche leeren darf.",23)
    photo("Meister",L,163,C)
    txt(L,474,"Die drei Stufen für den Handabbau kosten zusammen 145.000 eigene Münzen.",10.7,"bold",RUST,limit=C)
    step(503,1,"Schneide mehr Wachs in derselben Zeit.",
         "Auf Stufe 3 kostet der Kraftgriff 10.000 Münzen. Auf Stufe 4 folgt das Schwungrad für 35.000. Auf Stufe 5 bringt der Meisterantrieb für 100.000 insgesamt 150 % mehr Handabbau.",2)
    step(568,2,"Lass deine Tasche leeren.",
         "Schalte die Werkpost im Fuhrpark ein und aktiviere unter „Meister“ die Abholung ab 75 %. Der Lastenrahmen bringt dir für 20.000 eigene Münzen weitere 660 WU Platz.",2)
    step(633,3,"Bezahlt den Ausbau für die ganze Gruppe.",
         "Mit der Ofenstraße für 32.000 Münzen schmilzt der Ofen zusätzlich 90 WU pro Sekunde. Unter „Werkbank“ und „Gemeinsam“ könnt ihr Münzen in die Werkstattkasse einzahlen.",2)
    notice(707,74,"Im Tagebau bleibt unten Wachs übrig?",
           "Auf Stufe 5 kann der Host die Tiefenfräse für 100.000 Münzen aus der Werkstattkasse kaufen. Schickt die Maschinen noch einmal in das Feld. Tagebau und Serie erreichen jetzt auch die unterste Schicht.",tone="amber")
    footer(11,total,"WaxMaxing   /   "+ROUND+"     ·     Für den Start des Schiffs sind die Meisterausbauten optional.")

    header(12,edition,"12    /    Spielstände und Abschluss","Ein Revier für jede Runde",
           "Eine Soloschicht und eine gemeinsame Schicht können dasselbe Revier nutzen. Wenn du ganz von vorn anfangen willst, behältst du den alten Spielstand einfach als eigenes Revier.")
    photo("Start",L,165,251)
    photo("Loeschen",R-251,165,251)
    pitch(L,335,251,"Neu anfangen",
          "Das Plus neben „Soloschicht“ legt einen neuen Spielstand an und startet ihn sofort. Unter „Reviere verwalten“ wählst du eine frühere Schicht aus.",5)
    pitch(R-251,335,251,"Ein Revier löschen",
          "Prüfe zuerst die Vorschau. „Endgültig löschen“ entfernt die Welt, den Fortschritt aller Beteiligten in diesem Revier, die Sicherungen und die Testschicht.",5)
    rule(L,430,R,430)
    tab(459,"Nach dem Abheben","Deine Abschlusskarte")
    photo("Abschluss",L,478,258)
    pitch(L+276,493,C-276,"Was bedeutet „Lokal #1“?",
          "Das ist der erste Abschluss in deinem Profil. Daneben siehst du die Uhrzeit und die Dauer der Schicht. Bei einem älteren Stand zählt die Zeit ab dem Update.",6)
    step(658,1,"Weiterspielen oder Feedback geben",
         "Du kannst ins Tal zurückkehren. Die Nummer bleibt dieselbe. Das Formular erreichst du am Ende oder über Esc und „Mehr“. Lass Namen und Einladungscodes bitte weg.",2)
    notice(719,63,"Du willst das Ende nur ansehen?",
           "Öffne in der Soloschicht mit F8 die Option „Finale proben“. Generalprobe, Testschicht und Zeitrennen erhöhen deinen Zähler nicht.",tone="amber")
    footer(12,total,"WaxMaxing   /   "+ROUND+"     ·     Die lokale Nummer gehört zum Profil und bleibt beim Löschen erhalten.")


def licht_guide():
    path=PDF/("Lichtspiel-"+ROUND+".pdf")
    begin(path,("Erste Schicht, Werkzeuge und Schiffssuche" if ONBOARD else "Forschung, Fuhrpark und Hauptziel" if PROGRESS else "Figuren, Hände und Kamera")+" · "+ROUND)
    edition="Spielhilfe"
    offset=6 if WICK else 5 if ONBOARD else 3 if PROGRESS else 0
    total=offset+3+int(MUSIC)+2*int(WICK)
    if ONBOARD:
        onboarding_guide(edition,total)
    if WICK:
        wick_guide(edition,total)
    if PROGRESS:
        progress_guide(edition,total)
    header(1+offset,edition,f"0{1+offset}    /    Umkleide","Finde deine Figur",
           "Wähle im Titelmenü „Charakter auswählen“ oder im Revier Esc, „Mehr“ und „Meine Figur“. Klicke in der Umkleide rechts auf eines der acht Porträts.")
    photo("Umkleide",L,162,C)
    txt(L,474,"Enna trägt eine Schürze mit Sternen. Mit „Gehen“ kannst du dir auch ihren Gang ansehen.",10.5,"normal",MUTE,limit=C)
    pitch(L,501,C,"Ziehe die Figur im Bild zur Seite, um sie zu drehen.",
          "„Gesicht“ zeigt dir den Docht, die Frisur und kleine Details wie Teos Brille. Mit „Figur“ siehst du die ganze Kleidung. Wähle die Kopfbedeckung und die Farben für Jacke, Haut und Haare.",2)
    photo("Griffproben",L,558,182.4,6/5)
    pitch(L+203,575,C-203,"Probiere verschiedene Griffe.",
          "Unter „Hand“ wechselst du mit den unteren Pfeilen das Werkzeug. „Wenden“ zeigt die andere Seite. Du kannst das Bild auch nach oben und unten ziehen.",4)
    pitch(L+203,658,C-203,"Was wird gespeichert?",
          "Mit „Übernehmen“ behältst du das Aussehen. „Zurück“ verwirft die Anprobe.",3)
    notice(724,61,"Die Anprobe ist kostenlos.",
           "Hier kannst du dir Werkzeuge schon vor dem Freischalten ansehen. Dein Werkzeug im Revier und dein Fortschritt bleiben dabei erhalten.")
    footer(1+offset,total,"WaxMaxing   /   "+ROUND+"     ·     Gesperrte Kopfbedeckungen zeigen ihre Freischaltbedingung.")

    header(2+offset,edition,f"0{2+offset}    /    Schulterkamera","Einmal um die eigene Figur",
           "Drücke im Revier C, um zwischen Ich-Sicht und Schulterkamera zu wechseln. Bleib auf einer freien Stelle stehen, lass die Bewegungstasten los und bewege die Maus seitlich.",24)
    photo("Vorn",L,162,C)
    txt(L,474,"So sieht dich dein Team von vorn. Beim Umschauen bleiben die Füße stehen.",10.5,"normal",MUTE)
    photo("Drehung",L,498,252)
    photo("Laufen",R-252,498,252)
    pitch(L,664,252,"Lauf mit W los.",
          "Deine Figur geht in ihre bisherige Blickrichtung. Die Kamera schwenkt dabei hinter dich.",3)
    pitch(R-252,664,252,"Du kannst sofort lenken.",
          "Die Maus steuert jetzt wieder die Laufrichtung. Wenn du im Stand schabst, folgst du deinem Blick.",3)
    notice(724,61,"Mit Controller",
           "Drücke den linken Stick für die Schulterkamera. Lass ihn los und bewege den rechten Stick für den Rundblick. Mit dem linken Stick läufst du weiter.",tone="amber")
    footer(2+offset,total,"WaxMaxing   /   "+ROUND+"     ·     Unter „Spielansicht“ kannst du auch die linke Schulter wählen.")

    header(3+offset,edition,f"0{3+offset}    /    AFK-Kamera","Eine Pause bei Kerzenlicht",
           "Lass die Figur zu Fuß im Revier stehen. Nach einer Minute ohne Eingabe schieben sich oben und unten schwarze Balken ins Bild. Die Kamera zeigt dir Szenen aus deiner aktuellen Welt.",24)
    photo("Kerzen",L,162,C)
    txt(L,474,"Drei Kerzen neben den Schaltern der Werkbank. Beim nächsten Schnitt kann die Kamera zum Luftschiff wechseln.",10.4,"normal",MUTE,limit=C)
    photo("Einstellungen",L,501,244)
    pitch(L+261,516,C-261,"Die Wartezeit bestimmst du.",
          "Öffne mit Esc die Einstellungen und wähle „Spielansicht“. Bei „AFK-Kamera“ kannst du 30 Sekunden, eine oder zwei Minuten einstellen oder sie ganz ausschalten.",5)
    pitch(L+261,624,C-261,"Gleich ausprobieren",
          "Bleib zu Fuß stehen und wähle „Vorschau“. Bewege die Maus oder den Stick, um wieder zu spielen.",4)
    pitch(L,670,243,"Wann bleibt die Kamera bei mir?",
          "Beim Fahren, im Rennen, in Menüs und bei der Arbeit startet keine AFK-Fahrt.",3)
    notice(718,68,"Die Werkstatt läuft weiter.",
           "Die Kamera pausiert das Spiel nicht. Beende die Fahrt durch eine Eingabe. Zum Schaben lass die Arbeitstaste einmal los und drücke sie erneut. Im Koop sieht jeder nur seine eigene Kamerafahrt.",tone="amber")
    footer(3+offset,total,"WaxMaxing   /   "+ROUND+"     ·     Mit F1 öffnest du das Werkstattwissen.")
    if MUSIC:
        header(4+offset,edition,f"{4+offset:02}    /    Werksradio","Finde deinen Sender",
               "Am Werkzeugwagen öffnest du das Werksradio mit E. Von unterwegs kommst du über Esc, „Einstellungen“ und „Ton“ zur Senderwahl. Im Koop stellt jeder die Musik für sich ein.")
        photo("Werksradio",L,162,C)
        txt(L,474,"Der goldene Knopf zeigt deinen Sender. Unter dem Liednamen findest du die Titelliste." if EVENING else
            "Links siehst du die Spielzeit. Rechts steht, welches der drei Lieder des Senders gerade läuft.",10.6,"bold",RUST,limit=C)
        step(503,1,"Wähle die Musik zu deiner Schicht.",
             "Lo-Fi und Jazz spielen je sechs Stücke. Dünenfunk, Gleispost und Nachtschicht haben je drei. Eine versteckte Kassette schaltet Kanal 108 frei." if EVENING else
             "Beim Dünenfunk hörst du Klavier und Gitarren. Die Gleispost spielt mit mehr Schwung, die Nachtschicht ist ruhiger. Ein verstecktes Band schaltet Kanal 108 frei.",2)
        step(568,2,"Öffne die Titelliste." if EVENING else "Spiel dein Lieblingsstück noch einmal.",
             "Wähle ein Lied direkt aus. „Von vorn“ startet es neu. Über „Folge“ hörst du nur einen Sender oder alle verfügbaren Lieder einmal pro Runde." if EVENING else
             "Mit „Von vorn“ beginnt dasselbe Lied neu. „Nächstes Lied“ springt weiter. Über „Folge“ wechselst du zwischen einem Sender und allen freigeschalteten Sendern.",2)
        step(633,3,"Stell die Lautstärke am Radio ein.",
             "Während der Eilschicht pausiert der Sender. Nach dem Rennen hörst du an derselben Stelle weiter. Die Lautstärke der Werkzeuge regelst du getrennt unter „Ton“.",2)
        notice(707,74,"Spielst du nebenbei Spotify?",
               "Spielt Spotify auf diesem PC Musik, blendet sich das Werksradio aus. Bei einer Pause kommt es zurück. Unter „Ton“ kannst du diese Automatik und die Titelanzeige getrennt abschalten.",tone="amber")
        footer(4+offset,total,"WaxMaxing   /   "+ROUND+"     ·     „Ausschalten“ merkt sich deinen letzten Sender.")
    if WICK:
        late_shift_guide(edition,total)
    c.save()
    doc=PdfReader(path)
    assert len(doc.pages)==total and len(doc.outline)==total
    assert all(len(p.extract_text())>=450 for p in doc.pages)
    print(path.name,total,"pages OK")


def tester():
    begin(FAQ, "FAQ und ausfüllbarer Feedbackbogen · "+ROUND)
    who="Für Spielende"
    end="WaxMaxing   /   "+ROUND+"     ·     Deine Antworten bleiben im PDF, bis du es selbst teilst."
    if LICHT or REVIER or FLEET:
        if ONBOARD:
            onboarding_faq(who,end)
        elif PROGRESS:
            progress_pages(who,end)
        elif LICHT:
            licht_pages(who,end)
        elif REVIER:
            revier_pages(who,end)
        else:
            fleet_pages(who,end)
        observations(who,end)
        c.save()
        return
    header(1,who,"01    /    Start & FAQ","Dein erster Tag am Gießhof",
           "Vielen Dank fürs Ausprobieren! Nimm dir etwa 20 Minuten zum Spielen. Wenn du früher aufhörst, interessiert uns gerade der Grund dafür.")
    photo("Giesshof",L,170,213)
    x=L+231
    txt(x,184,"Was brauche ich?",14,"bold",TEAL)
    prose(x,203,"Einen Windows-PC mit x64-Prozessor, etwa 1 GB freien Platz für ZIP und Spiel sowie Maus und Tastatur oder einen Controller.",R-x,11.5,14.4,maxlines=3)
    txt(x,256,"Wie starte ich?",14,"bold",TEAL)
    prose(x,274,"ZIP vollständig entpacken. Im Ordner Windows die WaxMaxing.exe einmal öffnen. Alle Dateien zusammenlassen.",R-x,11.5,14.4,maxlines=3)
    rule(L,315,R,315)
    tab(337,"Was soll ich ausprobieren?","Du kannst jederzeit aufhören.")
    if ONLINE:
        step(364,1,"Gemeinsam spielen → Online · Code",
             "Eine Person wählt „Online-Schicht hosten“ und teilt den Code privat. Die anderen wählen „Einfügen“ und „Beitreten“. Ihr braucht alle PT02 und Internet. Solo geht auch offline.",2)
    else:
        step(364,1,"Die ersten fünf Minuten gehören dir.",
             "Beginne eine Soloschicht. Erkunde das Revier ohne Tipps. Was fällt dir auf? Wo suchst du als Erstes nach einer Erklärung? Merke dir diesen Moment.",2)
    step(426,2,"Danach steht die Klinge im Mittelpunkt.",
         "Bring Wachs zum Ofen. Entwirf eine eigene Klinge, probiere sie aus und gieße sie. Was verändert sich beim nächsten Schnitt? Wenn du noch Zeit hast, besuche Bruno.",2)
    step(488,3,"Sag uns, wie es lief.",
         "Nutze den Link aus deiner Einladung oder fülle die nächsten beiden Seiten aus. Ein Rückweg reicht. Wenn das Spiel nicht startet, spring auf Seite 3 direkt zu „Technik“.",2)
    notice(548,79,"Nur bei Bedarf weiterlesen   /   Wo finde ich Hilfe?",
        "WASD bewegt dich. Halte die linke Maustaste am Wachs. Am Ofen liefert E ab und F öffnet die Gießerei. Halte zum Gießen die linke Maustaste oder A über jeder Mulde. F1 zeigt kurze Filme. Nach 12 gelieferten WU kannst du bei Bruno ein Tallicht gießen.",tone="honey")
    if ONLINE:
        pitch(L,653,C,"Wie trete ich wieder bei? Wer speichert?",
              "Der Host findet den Code mit Esc. Solange die Schicht läuft, kannst du mit dem Code zurückkommen. Der Host speichert das gemeinsame Revier und bleibt im Spiel. Eine neue Schicht bekommt einen neuen Code. Online nutzt ihr Unity Relay mit automatischer anonymer Anmeldung.",3)
    else:
        pitch(L,653,C,"Kann ich offline spielen und meinen bisherigen Stand behalten?",
              "Ja. Solo geht offline. Hast du schon ein Revier, wähle für den Test „Revier wechseln“ und dann „Neues Revier“. Beende die Schicht über Esc und „Speichern und Schicht beenden“. Koop nur nach Absprache.",3)
    pitch(L,714,C,"Was mache ich bei einem Problem?",
          "Prüfe, ob die ZIP vollständig entpackt wurde. Bei einer Sicherheitswarnung brich ab und frag die Person, die dich eingeladen hat. Lass den Schutz eingeschaltet. Beschreibe den Fehler auf Seite 3, auch wenn du noch keine Minute spielen konntest.",3)
    footer(1,3,"WaxMaxing   /   "+ROUND+"     ·     Nächste Seite     Deine Schicht")

    header(2,who,"02    /    Feedback","Wie war deine Schicht?",
           "Pro Zeile kannst du einen Kreis anklicken oder ankreuzen. Du kannst Fragen auslassen. Antworte bitte so, wie es für dich war.")
    choices(177,"start","Start",[("Spiel","Im Spiel"),("Menue","Nur im Menü"),("Fehler","Download oder Start gescheitert")],L+67)
    rect(L,190,C,25,IVORY,5)
    txt(L+9,206,"Nicht ins Spiel gekommen? Dann weiter auf Seite 3 bei „Technik“. Den Rest hier kannst du auslassen.",10.9,"bold",RUST,limit=C-17)
    choices(237,"dauer","Spielzeit",[("Kurz","Unter 5 Min."),("5bis14","5 bis 14 Min."),("15bis29","15 bis 29 Min."),("Lang","30 Min. oder mehr")],L+89)
    choices(261,"modus","Hauptmodus",[("Solo","Solo"),("Host","Koop als Host"),("Gast","Koop als Gast"),("Rennen","Zeitrennen")],L+89)
    choices(285,"eingabe","Steuerung",[("Maus","Maus und Tastatur"),("Pad","Controller"),("Beide","Beides")],L+89)
    rule(L,300,R,300)
    tab(323,"Wie weit bist du gekommen?")
    txt(L,340,"Als Hilfe zählen Tipps im PDF, F1 oder eine andere Person.",11,"normal",MUTE)
    grid(362,[("abgabe","Wachs am Ofen abgegeben"),("klinge","Eigene Klinge gegossen"),("tallicht","Tallicht bei Bruno gegossen")],
         [("Allein","Allein geschafft"),("Hilfe","Mit Hilfe"),("Blockiert","Festgesteckt"),("Offen","Nicht versucht")],L+176,22)
    choices(454,"gussart","Klingenguss",[("Hand","Von Hand"),("Auto","Automatisch"),("Beides","Beides"),("Kein","Kein Guss")],L+99)
    rule(L,469,R,469)
    tab(493,"Was trifft auf dich zu?")
    txt(L,511,"1 = gar nicht     ·     5 = völlig     ·     Offen = kann ich nicht beurteilen",11,"normal",MUTE)
    grid(533,[("spass","Ich hatte Spaß."),("klarheit","Ich wusste, was als Nächstes zu tun war."),
              ("schnitt","Das Schneiden fühlte sich gut an."),("guss","Ich konnte den Guss gezielt steuern."),
              ("schrift","Ich konnte die Schilder gut lesen."),("ton","Die Geräusche passten zu meinen Aktionen."),
              ("fluss","Das Spiel lief flüssig.")],
              [(str(i),str(i)) for i in range(1,6)]+[("Offen","Offen")],L+245,22)
    rule(L,705,R,705)
    choices(731,"wieder","Würdest du morgen von dir aus weiterspielen?",[("Ja","Ja"),("Unsicher","Unsicher"),("Nein","Nein")],L+289)
    txt(L,769,"Auf Seite 3 ist Platz für deine Eindrücke und einen möglichen Fehler.",11.6,"bold",TEAL)
    footer(2,3,end)

    observations(who,end)
    c.save()


def observations(who,end):
    header(3,who,"03    /    Beobachtungen & Fehler","Was ist dir aufgefallen?",
           "Ein konkreter Moment hilft uns mehr als eine lange Liste. Lass Namen, Benutzernamen, private Dateipfade, Zugangscodes und IP-Adressen bitte weg.")
    memo(178,"moment","Welcher Moment ist dir im Kopf geblieben?",45,200,"Zum Beispiel die Dochtgabel." if WICK else "Zum Beispiel dein erster Wechsel." if ONBOARD else "Gern auch ein Lied und die Stelle." if MUSIC else "Das darf auch etwas Negatives sein.")
    memo(252,"huerde","Wo warst du unsicher oder kurz davor, aufzuhören?",45,200,"Was wolltest du tun?")
    memo(326,"wunsch","Was würdest du am Handabbau oder am Fortschritt mit Maschinen ändern?" if WICK else "Was sollte sich an der ersten Schicht oder am Werkzeugrad ändern?" if ONBOARD else "Was würdest du bei Zielen, Fahrzeugen oder Klängen ändern?" if PROGRESS else "Bei welcher Figur oder welchem Werkzeug würdest du etwas ändern?" if LICHT else "Was bewirkt die Pastille, die du dir angesehen hast?" if REVIER else "Welche Aufgabe möchtest du selbst machen, welche soll die Flotte übernehmen?" if FLEET else "Wenn wir eine Sache ändern könnten, welche wäre das?",44,200)
    rule(L,392,R,392)
    tab(415,"Technik","Bei mehreren Fehlern genügt der wichtigste.")
    choices(439,"problem","Technisches Problem?",[("Nein","Nein, ich bin fertig"),("Ja","Ja, Details unten")],L+163)
    choices(464,"auswirkung","Folge",[("BildTon","Bild / Ton"),("Spielbar","Spielbar"),("Blockiert","Blockiert"),("Absturz","Absturz"),("Stand","Spielstand betroffen")],L+59,10.8)
    choices(488,"haeufigkeit","Häufigkeit",[("Einmal","Einmal"),("Manchmal","Manchmal"),("Immer","Jedes Mal"),("Unklar","Unklar")],L+94)
    memo(513,"schritte","Was hast du unmittelbar vorher gemacht?",43,190,"Ort, Schritte, Tasten, ggf. Host oder Gast")
    memo(585,"erwartet","Was hätte passieren sollen?",25,85)
    memo(637,"passiert","Was ist stattdessen passiert?",44,200,"Fehlermeldung ohne private Angaben")
    memo(711,"system","Welches System hast du genutzt?",24,82,"Optional. Windows-Version, Grafikkarte, Auflösung")
    rect(L,752,C,40,SEA,6)
    reply=("Speichere eine Kopie und öffne sie zur Kontrolle erneut. Schicke sie als private Antwort auf die Einladung zurück. Eine kurze Textnachricht hilft uns auch. Danke!" if FLEET or REVIER or LICHT else
           "Kein Online-Formular genutzt? Speichere eine Kopie, öffne sie zur Kontrolle erneut und antworte privat auf die Einladung mit der Kopie. Alternativ reicht eine Textnachricht. Danke!")
    prose(L+10,768,reply,C-20,10.9,13,"bold",TEAL,2)
    footer(3,3,end)


VALUES = {
    "start":"/Spiel","dauer":"/15bis29","modus":"/Solo","eingabe":"/Maus",
    "abgabe":"/Allein","klinge":"/Hilfe","tallicht":"/Offen","gussart":"/Hand",
    "spass":"/4","klarheit":"/3","schnitt":"/5","guss":"/4","schrift":"/5","ton":"/Offen",
    "fluss":"/4","wieder":"/Ja","problem":"/Ja","auswirkung":"/Spielbar","haeufigkeit":"/Einmal",
    "moment":"TEST - Der erste saubere Schnitt mit der Gabelklinge. Der mittlere Steg blieb stehen.\nBeim zweiten Mal war der Unterschied sofort sichtbar.",
    "huerde":"TEST - Beim Gießen wusste ich erst nach dem Ton, dass die zweite Mulde noch leer war.",
    "wunsch":"TEST - Ich hätte gern eine kurze Markierung über der nächsten freien Mulde.",
    "schritte":"TEST - Im Solospiel am Ofen, zwei getrennte Mulden. Die linke füllen, dann loslassen.",
    "erwartet":"TEST - Die zweite Mulde wird hervorgehoben.",
    "passiert":"TEST - Die Mulde war schwer erkennbar. ÄÖÜ, äöü und ß bleiben lesbar.",
    "system":"TEST - Windows, 1920 × 1080",
}


if FLEET:
    VALUES = {k:v for k,v in VALUES.items() if k not in ("abgabe","klinge","tallicht","gussart","klarheit","schnitt","guss","schrift","ton")}
    VALUES.update(modus="/Test",fahrt="/Allein",plan="/Hilfe",fracht="/Allein",pause="/Offen",liebling="/Zwei",
                  lenken="/4",menge="/3",entlastung="/5",aktiv="/Offen",zeitpunkt="/Passt",
                  moment="TEST - Die erste Fahrt mit dem Walzenbär.",
                  huerde="TEST - Ich habe die Pause im Abbauplan gesucht.",
                  wunsch="TEST - Ich fahre selbst und lasse die Werkpost abholen.",
                  schritte="TEST - H drücken, dann den Abbauplan öffnen.",
                  erwartet="TEST - Die freien Maschinen sind erkennbar.")


if REVIER:
    VALUES = {k:v for k,v in VALUES.items() if k not in ("abgabe","klinge","tallicht","gussart","klarheit","schnitt","guss","schrift","ton")}
    VALUES.update(ofen="/Allein",weg="/Allein",raum="/Hilfe",film="/Allein",nutzen="/Offen",sorte="/Spalt",
                  blick="/5",symbol="/3",wirkung="/4",menge="/4",anzeige="/Passt",karte="/Beide",
                  moment="TEST - Von der Kuppe konnte ich direkt zum Ofen zurückfinden.",
                  huerde="TEST - Ich habe den Schalter für die 3D-Ansicht zuerst übersehen.",
                  wunsch="TEST - Ich schneide zwei Rinnen. Die Platte dazwischen löst sich.",
                  schritte="TEST - M öffnen, 3D wählen und die Ansicht drehen.",
                  erwartet="TEST - Der Zielpunkt bleibt auf dem Hang.",
                  passiert="TEST - Ich habe die Markierung gesucht. ÄÖÜ, äöü und ß sind lesbar.")


if LICHT and not PROGRESS:
    VALUES = {k:v for k,v in VALUES.items() if k not in ("abgabe","klinge","tallicht","gussart","klarheit","schnitt","guss","schrift","ton")}
    VALUES.update(wahl="/Allein",griff="/Hilfe",blick="/Allein",fahrt="/Allein",zurueck="/Allein",
                  ansicht="/Schulter",auswahl="/4",hand="/4",kontrolle="/5",film="/4",tempo="/Passt",afk="/Mitte",
                  moment="TEST - Der Kameraschwenk zurück hinter meine Figur beim Loslaufen.",
                  huerde="TEST - Ich habe die Pfeile zum Wechseln der Werkzeuge erst beim zweiten Blick gesehen.",
                  wunsch="TEST - Nia mit der Handklinge. Ich hätte die Finger gern auch von unten gesehen.",
                  schritte="TEST - Im Gang nahe am Ofen geblieben. Mit C umgeschaltet und die Maus seitlich bewegt.",
                  erwartet="TEST - Die Kamera bleibt hinter der Schulter.",
                  passiert="TEST - Die Kamera wechselte in die Ich-Sicht. ÄÖÜ, äöü und ß sind lesbar.")


if PROGRESS:
    VALUES = {k:v for k,v in VALUES.items() if k not in ("abgabe","klinge","tallicht","gussart","klarheit","schnitt","guss","schrift")}
    VALUES.update(modus="/Gast",ziel="/Allein",stufe="/Allein",fundort="/Hilfe",karte="/Allein",
                  autopilot="/Offen",ansicht="/Relief",siegel="/5",finale="/4",sprung="/4",
                  ruecksprung="/Selten",tempo="/Offen",
                  moment="TEST - Die Markierung am Hang nach dem ersten Fund.",
                  huerde="TEST - Ich brauchte einen Hinweis, wo ich die Honigader finde.",
                  wunsch="TEST - Ich würde gern das Feld wechseln, ohne auszusteigen.",
                  schritte="TEST - Als Gast vom Ofen losgelaufen. An der Kante die Leertaste gedrückt.",
                  erwartet="TEST - Ich lande auf der anderen Seite der Kante.",
                  passiert="TEST - Ich war für einen Moment wieder am Ofen. ÄÖÜ, äöü und ß sind lesbar.")


if MUSIC:
    VALUES.update(musik="/4",moment="TEST - Bernstein auf Band bei 0:52. Das E-Piano auf Lo-Fi." if EVENING else
                  "TEST - Die Gitarren im Dünenfunk. Bernstein am Fenster bei 0:40.")


if ONBOARD:
    VALUES = {k:v for k,v in VALUES.items() if k not in ("stufe","fundort","karte","autopilot","ansicht","siegel","ton","musik","sprung")}
    VALUES.update(abgabe="/Allein",kauf="/Hilfe",rad="/Allein",wechsel="/Allein",einstieg="/Fertig",
                  klarheit="/4",leiste="/5",praezise="/4",tanks="/Offen",tempo="/Passt",
                  moment="TEST - Als mein neuer Handschaber direkt in der Hand lag.",
                  huerde="TEST - Am Ofen wusste ich zuerst nicht, ob die Ladung ausreicht.",
                  wunsch="TEST - Die Werkpost beim ersten Meisterkauf erklären." if WICK else
                  "TEST - Den Hinweis auf X nach dem ersten Wechsel noch einmal zeigen.")


def check_form(path,values):
    doc=PdfReader(path)
    assert len(doc.pages)==3 and doc.trailer["/Root"].get("/OpenAction") is None
    regen=doc.trailer["/Root"]["/AcroForm"].get("/NeedAppearances")
    assert regen is None or regen.value is False
    found=doc.get_fields()
    assert set(VALUES)==set(fields)==set(found)
    widgets={key:[] for key in found}
    canonical={o.idnum for o in doc.trailer["/Root"]["/AcroForm"]["/Fields"]}
    assert len(canonical)==len(found)
    for page in doc.pages:
        boxes=[]
        for ref in page.get("/Annots",[]):
            w=ref.get_object()
            assert w["/Subtype"]=="/Widget" and "/AA" not in w and "/A" not in w
            x1,y1,x2,y2=w["/Rect"]
            assert 20<x1<x2<W-20 and 26<y1<y2<H-26
            assert not any(min(x2,X2)>max(x1,X1) and min(y2,Y2)>max(y1,Y1)
                           for X1,Y1,X2,Y2 in boxes)
            boxes.append([x1,y1,x2,y2])
            parent=w["/Parent"] if "/Parent" in w else w
            assert parent.indirect_reference.idnum in canonical
            key=parent["/T"]
            assert parent.get("/TU")
            effective=w.get("/V",parent.get("/V"))
            assert effective==found[key].get("/V")
            normal=w["/AP"]["/N"]
            if w["/FT"]=="/Btn":
                assert ref in parent["/Kids"]
                on,=[k for k in normal if k!="/Off"]
                assert w["/AS"]==(on if values.get(key)==on else "/Off")
                assert normal[on].get_data() and normal["/Off"].get_data()
                widgets[key].append(on[1:])
            else:
                assert normal.get_data()
                widgets[key].append(w["/MaxLen"])
    for key,opts in fields.items():
        assert widgets[key]==(opts if isinstance(opts,list) else [opts])
        stored=found[key].get("/V")
        if values:
            assert stored==values[key], (key,stored,values[key])
        else:
            assert stored in (None,"","/Off")
    print(path.name,len(found),"fields,",sum(map(len,widgets.values())),"widgets, field tree and appearances OK")


def test_fill():
    check_form(FAQ,{})
    writer=PdfWriter()
    writer.clone_document_from_reader(PdfReader(FAQ))
    writer.update_page_form_field_values(None,VALUES,auto_regenerate=False,flatten=False)
    # pypdf 6.21 mirrors each widget's /AS to a local /V when filling a radio group.
    # The field value belongs to the group. In the QA copy, keep only the per-button /AS.
    for page in writer.pages:
        for ref in page.get("/Annots",[]):
            kid=ref.get_object()
            if "/Parent" in kid and kid.get("/FT")=="/Btn" and "/V" in kid:
                assert kid["/V"]==kid["/AS"]
                del kid["/V"]
    SAMPLE.parent.mkdir(parents=True,exist_ok=True)
    with SAMPLE.open("wb") as s:
        writer.write(s)
    check_form(SAMPLE,VALUES)


def digest(path):
    h=sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda:stream.read(1024*1024),b""):
            h.update(chunk)
    return h.hexdigest()


def package():
    from zipfile import ZipInfo
    assert digest(GAME)==ORIGINAL,"Build changed. Check the release and assign a new playtest ID."
    ARCHIVE.parent.mkdir(parents=True,exist_ok=True)
    name="Windows/"+FAQ.name
    def validate(out):
        with ZipFile(GAME) as src, ZipFile(out) as result:
            assert len(src.namelist())==226 and "Windows/WaxMaxing.exe" in src.namelist()
            assert result.namelist()==src.namelist()+[name]
            assert result.read(name)==FAQ.read_bytes()
            for item in src.namelist():
                assert item.startswith("Windows/") and ".." not in item and "\\" not in item
                with src.open(item) as a, result.open(item) as b:
                    while True:
                        block=a.read(1024*1024)
                        assert block==b.read(1024*1024),item
                        if not block: break
    if ARCHIVE.exists():
        with ZipFile(ARCHIVE) as current:
            if current.read(name)==FAQ.read_bytes():
                validate(ARCHIVE)
                checksum=digest(ARCHIVE)
                ARCHIVE.with_suffix(".zip.sha256").write_text(checksum+"  "+ARCHIVE.name+"\n",encoding="ascii")
                return checksum
    temp=ARCHIVE.with_suffix(".zip.part")
    copyfile(GAME,temp)
    with ZipFile(temp,"a",compression=ZIP_DEFLATED) as out:
        info=ZipInfo(name,(2026,12,13,12,0,0))
        out.writestr(info,FAQ.read_bytes(),compress_type=ZIP_DEFLATED)
    validate(temp)
    temp.replace(ARCHIVE)
    checksum=digest(ARCHIVE)
    ARCHIVE.with_suffix(".zip.sha256").write_text(checksum+"  "+ARCHIVE.name+"\n",encoding="ascii")
    return checksum


ITCH="https://itch.io/docs/creators/"
G="https://support.google.com/docs/answer/"
DOCS="https://developers.google.com/apps-script/"
DRIVE="https://support.google.com/drive/answer/"
MS="https://learn.microsoft.com/de-de/"
APP="https://script.google.com/"
TAIL="https://tailscale.com/"


def guide():
    begin(GUIDE,"Dein privater Playtest für 0 Euro")
    who="Für die Testleitung"
    stamp="WaxMaxing   /   PT01     ·     13. Dezember 2026     ·     Unterstrichene Texte öffnen die Originalquellen."
    header(1,who,"01    /    Geschlossener Download","Dein Playtest für 0 €",
           "Für die erste Runde reichen ein kostenloses itch.io-Konto und diese ZIP. Du kannst deinen PC nach dem Hochladen ausschalten. Die Soloschicht läuft bei allen lokal.")
    rect(L,169,C,72,DEEP,9)
    txt(L+15,188,f"SPIEL-DOWNLOAD     /     {ARCHIVE.stat().st_size/1e6:.0f} MB",9.9,"bold",AMBER)
    txt(L+15,209,ARCHIVE.name,15.1,"bold",PAPER,limit=C-112)
    c.drawImage(str(COVER),R-85.6,H-235,75.6,60)
    txt(L+15,228,"Projektordner   /   Builds   /   Gussatelier   /   Playtest     ·     Spiel, FAQ und Feedbackbogen",10.9,"normal",PAPER,limit=C-110)
    assert step(270,1,"Lege das Spiel als Download an.",
        "Melde dich bei itch.io an. Öffne im Dashboard die Option zum Erstellen eines Projekts. Nenne es „WaxMaxing · Gussatelier | Playtest 01“. Wähle Games und Downloadable. Die Windows-Version läuft nach dem Entpacken auf dem PC.",3,
        [("itch.io öffnen","https://itch.io/"),("Erste Projektseite",ITCH+"getting-started"),("Kosten & Uploads",ITCH+"faq")])<345
    assert step(355,2,"Wähle „No payments“ und lade die ZIP hoch.",
        "Markiere die ZIP für Windows. Wähle bei „Cover image“ die Datei WaxMaxing-Cover-itch-630x500.png aus dem Paket für die Testleitung. Kopiere den Seitentext aus der Vorlage. Gib unter AI Disclosure die KI-Inhalte an, darunter das Cover und die Schriftgrafiken.",3,
        [("Preise",ITCH+"pricing"),("Hinweise zur KI-Kennzeichnung",ITCH+"quality-guidelines")])<430
    assert step(440,3,"Beschränke den Zugriff.",
        "Wähle unter Visibility & access den Modus Restricted. Aktiviere „Also allow a password to view page“, vergib ein eigenes Testpasswort und speichere. Ein Entwurf (Draft) eignet sich nicht für Downloads. Lass ein künftiges Freigabedatum leer.",3,
        [("Zugang und Passwort",ITCH+"access-control")])<511
    assert step(525,4,"Prüfe die Seite als Gast.",
        "Öffne die normale Projektadresse in einem privaten Browserfenster ohne Anmeldung. Ohne Passwort muss die Seite gesperrt sein. Mit Passwort muss der Download ohne Zahlung funktionieren. Entpacke die Testkopie in einen neuen Ordner.",3)<584
    assert step(597,5,"Starte einmal und lade dann fünf Personen ein.",
        "Öffne Windows → WaxMaxing.exe. Prüfe, ob daneben FAQ-und-Feedback.pdf liegt. Nutze eine Einladung aus der Textvorlage und sende das Passwort getrennt. Wer einzeln widerrufbare Zugänge braucht, lässt das Passwort aus und vergibt unter Distribute → Download keys je einen Schlüssel.",4,
        [("Individuelle Downloadlinks",ITCH+"download-keys")])<685
    rect(L,692,C,99,IVORY,7)
    txt(L+13,712,"Wenn der Upload am Kontolimit scheitert",13.1,"bold",RUST)
    prose(L+13,729,"In Google Drive unter Neu → Dateien hochladen nur die ZIP wählen. Gib die Datei als „Eingeschränkt“ gezielt für die Konten der Tester mit der Rolle „Betrachter“ frei. Prüfe den Download mit einem Gast. Bei genug freiem Kontospeicher brauchst du dafür kein Abo.",C-26,11.1,14.1,maxlines=3)
    links(L+13,778,("Datei hochladen",DRIVE+"2424368?hl=de"),("Zugriff festlegen",DRIVE+"2494822?hl=de"),("Kostenloser Speicher","https://support.google.com/googleone/answer/9004014?hl=de"))
    footer(1,3,stamp)

    header(2,who,"02    /    FAQ & Rückmeldungen","Wie soll das Feedback ankommen?",
           "Wähle einen Rückweg pro Runde. Der PDF-Bogen liegt schon im Download. Für eine gemeinsame Übersicht kannst du dieselben Fragen in Google Formulare übernehmen.",23)
    notice(171,93,"A     Für wenige Personen reicht die PDF",
        "Nimm Einladung 04 aus „Einladung-und-Seitentext.txt“. Die Gruppe öffnet im entpackten Ordner Windows die Datei FAQ-und-Feedback.pdf, speichert nach dem Ausfüllen eine Kopie und antwortet dir privat. Bitte die Kopie vor dem Senden erneut öffnen. Wenn der Download scheitert, reicht eine Textantwort nach Vorlage 06.",size=11.4)
    tab(290,"B     Optional mit Google Formulare","Du brauchst ein Google-Konto.")
    assert step(318,1,"Erstelle deinen eigenen Entwurf.",
        "Öffne Google-Formular.txt im Texteditor und kopiere den gesamten Inhalt. Öffne Google Apps Script, klicke auf „Neues Projekt“ und ersetze den Beispielcode im Editor vollständig. Speichere das Projekt.",3,
        [("Apps Script öffnen",APP),("Neues Projekt und Ausführen",DOCS+"guides/standalone")])<388
    assert step(399,2,"Führe „erstellePlaytest“ einmal aus.",
        "Wähle oben den Funktionsnamen und klicke auf „Ausführen“. Prüfe die angefragten Formularrechte. Der Code erstellt einen unveröffentlichten Entwurf und versendet nichts. Öffne den Bearbeitungslink im Ausführungsprotokoll. Behalte diesen Link für dich.",3,
        [("Berechtigungen",DOCS+"guides/services/authorization"),("Protokoll",DOCS+"guides/logging"),("Entwurfsmodus",DOCS+"reference/forms/form-app")])<470
    assert step(480,3,"Prüfe Fragen und Privatsphäre.",
        "Teste in der Vorschau einen gescheiterten Start und einen normalen Lauf. Der erste Weg führt direkt zum Fehlerteil. Lass E-Mail-Erfassung, „Maximal eine Antwort“ und die öffentliche Ergebnisübersicht aus. Ergänze Kontakt, Zweck und Löschfrist für deine Runde.",3)<544
    assert step(552,4,"Gib nur den Teilnehmerlink weiter.",
        "Klicke auf „Veröffentlichen“ und „Verwalten“. Wähle die Testkonten oder unter „Allgemeiner Zugriff“ alle mit Link. Bestätige die Veröffentlichung. Klicke dann auf „Veröffentlicht“ → „Teilnehmerlink kopieren“. Bei offenem Link kann jede Person mit dem Link antworten.",3,
        [("Zugriff und Teilnehmerlink",G+"2839588?hl=de")])<621
    assert step(634,5,"Schicke eine Probeantwort und prüfe den Eingang.",
        "Nutze für den Link ein privates Fenster oder ein freigegebenes Testkonto. Unter „Antworten“ muss die Probe auftauchen. Entferne sie vor dem Start. Nutze Einladung 05 mit dem Teilnehmerlink. Wenn dein Konto externe Gäste blockiert, verwende Weg A.",3,
        [("Antworten verwalten und exportieren",G+"139706?hl=de")])<706
    notice(715,74,"Bevor du einlädst",
           "Setze alle Platzhalter in der gewählten Nachricht ein. Lege fest, wann du die Einzelantworten löschst. Bitte um keine privaten Angaben. Eine private Nachricht kann den Absender erkennen lassen. Versprich daher keine Anonymität.",tone="honey")
    footer(2,3,stamp)

    header(3,who,"03    /    Ablauf, Koop & Abschluss","So begleitest du die Testrunde",
           "Vorschlag für PT01 mit fünf Personen. Lass sie einzeln anfangen. Wenn du zusiehst, frage bei einer Pause zuerst „Was erwartest du gerade?“ und gib erst danach einen Tipp.",24)
    timings=[("0 bis 5 Min.","Freies Erkunden","Beobachte, wo die erste Frage aufkommt."),
             ("5 bis 20 Min.","Wachs und Klinge","Abgeben, Entwurf testen, gießen, schneiden. Tallicht freiwillig."),
             ("Danach","Rückmeldung","Etwa vier Minuten. Auch bei einem frühen Abbruch nachfragen.")]
    for i,(time,focus,body) in enumerate(timings):
        y=168+i*31
        rect(L,y,C,28,SEA if i!=1 else "#F5F7F6",4)
        txt(L+9,y+18,time,10.6,"bold",TEAL)
        txt(L+89,y+18,focus,10.9,"bold",COCOA,limit=108)
        txt(L+205,y+18,body,10.5,"normal",INK,limit=C-211)
    tab(290,"Optionaler Koop-Test","Eine Spielinstanz pro Rechner")
    prose(L,310,"itch.io verteilt die Dateien. Eine Person aus der Gruppe hostet die gemeinsame Schicht für zwei bis vier Personen und behält den Spielstand. Ihr braucht dieselbe Version. Für PT01 ist kein Unity-Cloud-Projekt verknüpft. Plant daher ohne Einladungscodes.",C,11.5,14.6,maxlines=3)
    assert step(376,1,"Im selben vertrauenswürdigen Heimnetz",
        "Der Host wählt „Gemeinsam spielen“ → „Direkt / LAN“ → „Schicht hosten“. Mit ipconfig findet er die IPv4-Adresse des aktiven WLAN- oder Ethernet-Adapters. Die Gäste ersetzen 127.0.0.1 durch diese Adresse und wählen „Beitreten“. Der Host bleibt im Spiel.",3)<437
    assert step(448,2,"Falls die Verbindung scheitert",
        "Prüft Version, Netzwerk und Adresse. Das Spiel nutzt UDP 7777. Lasst die Firewall aktiv. Prüft nur die zugelassene App für euer privates Netz. Für diesen Test braucht ihr keine Routerfreigabe. Teilt IP-Adressen ausschließlich in der privaten Gruppe.",3,
        [("IPv4 mit ipconfig",MS+"windows-server/administration/windows-commands/ipconfig"),("Windows-Firewall","https://support.microsoft.com/de-de/windows/security/firewall/risks-of-allowing-apps-through-windows-firewall")])<520
    assert step(530,3,"An verschiedenen Orten",
        "Der einfache Weg bleibt eine Solorunde pro Person. Für private, nicht kommerzielle Runden mit vertrauten Freunden ist Tailscale Personal eine Option. Jeder nutzt ein eigenes Konto. Der Host teilt nur seinen Test-PC unter Machines. Gäste nehmen die Freigabe an und tragen die bei ihnen angezeigte Tailscale-IPv4 des Hosts unter „Direkt / LAN“ ein.",4,
        [("Tarifbedingungen",TAIL+"pricing"),("Gerät freigeben",TAIL+"docs/features/sharing")])<618
    prose(L+34,624,"Eine Gerätefreigabe kann weitere Dienste erreichbar machen. Teile keinen Arbeits-PC. Ziehe die Freigabe danach zurück. Diese Fernverbindung wurde mit PT01 nicht live erprobt.",C-35,10.9,13.3,"bold",RUST,2)
    rule(L,652,R,652)
    tab(674,"Was du nach der Runde machst")
    prose(L,693,"Zähle, wer bis zur Abgabe und zum Guss ohne Hilfe kam. Lass ausgelassene Aufgaben bei der Wertung außen vor. Prüfe zuerst Abstürze und verlorene Spielstände, danach wiederkehrende Hürden. Ändere einen Punkt und teste ihn in der nächsten Runde erneut.",C,11.4,14.4,maxlines=3)
    prose(L,750,"Deaktiviere das Passwort und widerrufe Schlüssel oder Drive-Freigaben. Behalte die itch.io-Seite auf Restricted. Schalte im Formular unter „Veröffentlicht“ die Option „Antworten akzeptieren“ aus. Lösche Antworten und Exporte zum angekündigten Termin. Heruntergeladene Kopien bleiben bei den Testern.",C,11.1,14,maxlines=3)
    footer(3,3,stamp)
    c.save()


def check_guide():
    doc=PdfReader(GUIDE)
    assert len(doc.pages)==3 and not doc.get_fields()
    targets=[]
    for page in doc.pages:
        for ref in page["/Annots"]:
            annot=ref.get_object()
            assert annot["/Subtype"]=="/Link" and annot["/A"]["/S"]=="/URI"
            target=annot["/A"]["/URI"]
            parts=urlparse(target)
            assert parts.scheme=="https" and parts.hostname in {
                "itch.io","support.google.com","script.google.com","developers.google.com",
                "learn.microsoft.com","support.microsoft.com","tailscale.com"}
            targets.append(target)
    assert targets==urls and len(targets)==21
    content="\n".join(page.extract_text() for page in doc.pages)
    for s in [ARCHIVE.name,"Restricted","No payments","127.0.0.1","UDP 7777",
              "erstellePlaytest","Teilnehmerlink","FAQ-und-Feedback.pdf","Anonymität"]:
        assert s in content,s
    print(GUIDE.name,len(targets),"links and 3 pages OK")


def fleet_kit():
    """Keep the organizer copy separate and use exactly the shipped PDFs."""
    from zipfile import ZipInfo
    title=EDITION
    edition=f"Lichtspiel-{ROUND}" if PROGRESS else "Revier" if REVIER else EDITION
    game=ROOT / "Builds" / edition / f"WaxMaxing-{title}-{ROUND}-Win64.zip"
    booklet=PDF / f"{title}-{ROUND}.pdf"
    checksum=game.with_suffix(".zip.sha256")
    assert checksum.read_text().strip()==digest(game)+"  "+game.name
    online=ROOT / "Dokumentation" / ("Online-Koop-PT05.txt" if PROGRESS and not MUSIC else f"Online-Koop-{ROUND}.txt")
    included={title+".pdf":booklet,"FAQ-und-Feedback.pdf":FAQ,"ONLINE-KOOP.txt":online}
    if REVIER or LICHT:
        included["SPIELHILFE.md"]=ROOT/"Dokumentation"/("Lichtspiel-PT06.md" if ONBOARD and not WICK else "Lichtspiel-PT05c.md" if EVENING and not ONBOARD else title+".md")
        included["Spotify.md"]=ROOT/"Dokumentation"/"Spotify.md"
    with ZipFile(game) as player:
        names={n.replace(chr(92),"/"):n for n in player.namelist()}
        for label,local in included.items():
            assert player.read(names["Windows/"+label])==local.read_bytes(),label
    form=PdfReader(FAQ).get_fields()
    assert set(form)==set(VALUES)
    assert all(f.get("/V") in ("",None,"/Off") for f in form.values())
    KIT.mkdir(parents=True,exist_ok=True)
    if WICK:
        for ref in (f"Testrunde-{ROUND}.txt",f"Einladung-{ROUND}.txt"):
            if not (KIT/ref).exists():
                copyfile(ROOT/"Dokumentation"/"Testrunde"/ref,KIT/ref)
        if not COVER.exists():
            copyfile(ROOT/"Dokumentation"/"Spielbilder"/"Cover.png",COVER)
    docs=[KIT/f"Testrunde-{ROUND}.txt",KIT/f"Einladung-{ROUND}.txt",booklet,FAQ,online,COVER,checksum]
    for doc in docs:
        if not doc.is_file():
            raise FileNotFoundError(doc)
    contents={p.name:p for p in docs}
    pictures=("Karte","Raummodell","Abbau","Fund","Spaltsiegel","Dose","Spaltwachs","Teamkarte","Fahrt") if REVIER else ("Honigdachs","Goldspur","Walzenbaer","Tiefenkrabbe","Fuhrpark","Abbauplan")
    if LICHT:
        pictures=("Belegschaft","Umkleide","Teo","Abzeichen","Griffproben","Hand","Handflaeche","Innen",
                  "Feuerzeug","Vorn","Drehung","Laufen","Kerzen","Portraet","Luftschiff","Einstellungen",
                  "Pokalwahl","Podium","Gruppe")
    for i,pic in enumerate(pictures,1):
        contents[f"Spielbilder/{i:02d}-{pic}.png"]=ART/(pic+".png")
    if PROGRESS:
        for pic in sorted(PROGRESS_ART.glob("*.png")):
            if not ONBOARD or not (ONBOARD_ART/pic.name).is_file():
                contents["Fortschritt/"+pic.name]=pic
        if ONBOARD:
            for pic in sorted(ONBOARD_ART.glob("*.png")):
                contents["Erste-Schicht/"+pic.name]=pic
            if WICK:
                for pic in sorted(WICK_ART.glob("*.png")):
                    contents["Docht/"+pic.name]=pic
        else:
            contents["Filme/Fortschritt.mp4"]=PROGRESS_ART.parent/"Filme"/"Fortschritt.mp4"
        contents["Werkstattklang.wav"]=(RADIO_ART if MUSIC else PROGRESS_ART).parent/"Werkstattklang.wav"
    if MUSIC:
        contents["Spielbilder/Werksradio.png"]=RADIO_ART/"Werksradio.png"
        if EVENING:
            for pic in ("Jazz.png","Lo-Fi-Titelliste.png","Jazz-Titelliste.png","Lo-Fi-am-Wagen.png","Jazz-am-Wagen.png"):
                contents["Spielbilder/"+pic]=RADIO_ART/pic
            contents["Cover-Spaetschicht.png"]=ROOT/"Assets/WaxMaxing/Resources/Werksradio/Spaetschicht.png"
        for item in ("Hoerprobe.mp3","Hoerprobe.txt"):
            contents[item]=RADIO_ART.parent/item
    if REVIER or LICHT:
        contents["Spielhilfe.md"]=included["SPIELHILFE.md"]
        contents["Spotify.md"]=included["Spotify.md"]
        clips=("Lichtspiel",) if LICHT else ("Wegweiser","Gleitwachs","Spaltwachs","Glockenwachs")
        for clip in clips:
            contents[f"Filme/{clip}.mp4"]=ART.parent/"Filme"/(clip+".mp4")
    if WICK:
        # A source checkout contains the guide images. Larger historical
        # recordings and development galleries are optional local extras.
        contents={key:path for key,path in contents.items() if path.is_file() or key in included}
        existing={file.name for file in contents.values()}
        for pic in sorted((ROOT/"Dokumentation"/"Spielbilder").glob("*.png")):
            if pic.name!="Cover.png" and pic.name not in existing:
                contents["Spielbilder/"+pic.name]=pic
    output=KIT/f"WaxMaxing-{ROUND}-Testleitung.zip"
    with ZipFile(output,"w",compression=ZIP_DEFLATED) as out:
        for name,src in contents.items():
            out.writestr(ZipInfo(name,(2026,12,15 if EVENING else 14,12,0,0)),src.read_bytes(),compress_type=ZIP_DEFLATED)
    with ZipFile(output) as packed:
        assert packed.namelist()==list(contents)
        assert all(packed.read(n)==src.read_bytes() for n,src in contents.items())
    print(output.name,len(contents),"organizer files OK")


def host_kit():
    from zipfile import ZipInfo
    files=[GUIDE,FAQ,COVER,KIT/"Einladung-und-Seitentext.txt",KIT/"Google-Formular.txt",
           ARCHIVE.with_suffix(".zip.sha256")]
    output=KIT/"WaxMaxing-PT01-Testleitung.zip"
    with ZipFile(output,"w",compression=ZIP_DEFLATED) as out:
        for file in files:
            info=ZipInfo(file.name,(2026,12,13,12,0,0))
            out.writestr(info,file.read_bytes(),compress_type=ZIP_DEFLATED)
    with ZipFile(output) as packed:
        assert packed.namelist()==[f.name for f in files]
        for file in files:
            assert packed.read(file.name)==file.read_bytes()
    print(output.name,len(files),"organizer files OK")


if __name__=="__main__":
    if "--kit" in sys.argv:
        if not (FLEET or REVIER or LICHT) or "--sample" in sys.argv:
            raise SystemExit("Use --kit with --lichtspiel, --revier or --fuhrpark after the Windows build, without --sample.")
        fleet_kit()
        sys.exit(0)
    tester()
    if "--sample" in sys.argv:
        test_fill()
    else:
        check_form(FAQ,{})
    if LICHT:
        licht_guide()
    elif REVIER:
        revier_guide()
    elif FLEET:
        fleet_guide()
    if ONLINE:
        sys.exit(0)  # The online build bundles the form directly, keeping PT01 intact.
    print("Validated game archive",package())
    guide()
    check_guide()
    host_kit()
