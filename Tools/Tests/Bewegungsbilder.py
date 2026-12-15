"""Make numbered inspection sheets and a short reel from the motion check's actual frames."""
import argparse
from pathlib import Path
import shutil
import subprocess

from PIL import Image, ImageDraw, ImageFont, ImageStat


def detail(path, frame):
    name = path.name
    if name == "Revierlos-Drehung":
        return frame.crop((335, 146, 946, 575))
    if path.parent.name == "Praegerei":
        if name == "Ladeventil":
            return frame.crop((64, 492, 500, 664))
        if name == "HUD":
            return frame.crop((12, 104, 385, 204))
        if name == "Werkbank":
            return frame.crop((295, 177, 1070, 717))
        if name == "Menütaste":
            return frame.crop((64, 329, 473, 396))
        return frame.crop((178, 192, 1100, 606))
    if name == "Arbeitsmarke":
        return frame.crop((413, 160, 866, 590))
    if name in ("Anprobe", "Anprobe-Frau"):
        return frame.crop((225, 137, 586, 586))
    if name == "Kesselguss":
        return frame.crop((188, 112, 1025, 668))
    if name == "Schichtabschluss":
        return frame.crop((360, 473, 924, 705))
    if name == "Schmelzschub":
        # Keep the personal payout, active boost and physical flywheel readable in the same cell.
        plate = Image.new("RGB", (480, 254), "#30211c")
        plate.paste(frame.crop((14, 573, 386, 718)).resize((316, 123)), (0, 0))
        plate.paste(frame.crop((956, 6, 1279, 91)).resize((316, 83)), (0, 143))
        plate.paste(frame.crop((535, 204, 755, 552)).resize((157, 248)), (323, 3))
        return plate
    if name == "Bergungsstart":
        return frame
    if path.parent.name == "Welt":
        return frame.crop((236, 80, 1044, 643))
    if path.parent.name == "Werkzeuge":
        return frame.crop((500, 265, 1280, 720)) if name[:2] < "08" else frame.crop((465, 170, 824, 554))
    return frame


def inspect(sequence, out):
    paths = sorted(sequence.glob("[0-9][0-9][0-9].jpg"))
    if [p.stem for p in paths] != [f"{i:03}" for i in range(len(paths))]:
        raise ValueError(f"Unvollständige Folge in {sequence}")
    title = sequence.name
    font = ImageFont.load_default()
    for i, path in enumerate(paths):
        at = i % 24
        if at == 0:
            rows = (min(24, len(paths) - i) + 5) // 6
            sheet = Image.new("RGB", (6 * 224, rows * 150), "#211914")
            pen = ImageDraw.Draw(sheet)
        with Image.open(path) as frame:
            if frame.size != (1280, 720):
                raise ValueError(f"Bildformat {path}: {frame.size}")
            piece = detail(sequence, frame)
            if max(ImageStat.Stat(piece).stddev) < 2:
                # A quiet/empty HUD can occupy a patch of a flat wall. Its full frame must still render.
                if max(ImageStat.Stat(frame).stddev) < 4:
                    raise ValueError(f"Leeres Bild in {path}")
            piece.thumbnail((218, 126), Image.Resampling.LANCZOS)
        x, y = (at % 6) * 224 + 3, (at // 6) * 150
        pen.text((x, y+2), f"{i:03}   {title}", fill="#ffe0a5", font=font)
        sheet.paste(piece, (x, y+17))
        if at == 23 or i == len(paths)-1:
            sheet.save(out / f"{title}-{i-at:03}-{i:03}.jpg", quality=92)
    return paths


def reel(groups, target, order=None):
    if order is None:
        order = [("Anprobe", "Anprobe", 24), ("Anprobe-Frau", "Anprobe", 24), ("Ladeventil", "Schichtbeginn", 30),
             ("Werkzeuge", "Messingpresse", 30), ("03-Schaufel", "Breite Schaufel", 30),
             ("09-Druckluft", "Druckluftrucksack", 30), ("Kesselguss", "Einwurf in den Schmelzofen", 24),
             ("Probenkassette", "Fund im Wachs", 24), ("Pad-Andocken", "Thermopresse", 24),
             ("Pad-Leeren", "Ladung übernehmen", 24), ("Bergungsstart", "Bergungsstart", 24),
             ("Schichtabschluss", "Schicht abgeschlossen", 24)]
    encoder = shutil.which("ffmpeg")
    if not encoder:
        raise RuntimeError("Für den MP4-Zusammenschnitt wird ffmpeg benötigt.")
    font_path = Path("C:/Windows/Fonts/bahnschrift.ttf")
    font = ImageFont.truetype(str(font_path), 20) if font_path.exists() else ImageFont.load_default()
    # A common 60 Hz timeline preserves every source pose from the 24 and 30 Hz clips.
    command = [encoder, "-hide_banner", "-loglevel", "error", "-y", "-f", "rawvideo",
               "-pixel_format", "rgb24", "-video_size", "960x582", "-framerate", "60", "-i", "-",
               "-an", "-c:v", "libx264", "-threads", "2", "-preset", "veryfast", "-crf", "18",
               "-pix_fmt", "yuv420p", "-movflags", "+faststart", str(target)]
    with subprocess.Popen(command, stdin=subprocess.PIPE) as video:
        try:
            for key, label, fps in order:
                frame = Image.new("RGB", (960, 582), "#32221d")
                ImageDraw.Draw(frame).text((19, 549), label, fill="#ffe2a5", font=font)
                for i, path in enumerate(groups[key]):
                    with Image.open(path) as source:
                        frame.paste(source.resize((960, 540), Image.Resampling.LANCZOS), (0, 0))
                    pixels = frame.tobytes()
                    for _ in range(round((i+1)*60/fps) - round(i*60/fps)):
                        video.stdin.write(pixels)
        finally:
            video.stdin.close()
        if video.wait():
            raise RuntimeError("MP4-Kodierung fehlgeschlagen.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("gallery", type=Path)
    parser.add_argument("--revier", action="store_true", help="Vorschau der Dünen, der Gießerei und des Prägewerks")
    options = parser.parse_args()
    root = options.gallery
    sheets = root / "Einzelbildkontrolle"
    sheets.mkdir(exist_ok=True)
    groups = {}
    for first_frame in sorted(root.rglob("000.jpg")):
        sequence = first_frame.parent
        if sequence.name in groups:
            raise ValueError(f"Doppelter Name {sequence}")
        groups[sequence.name] = inspect(sequence, sheets)
        print(f"{sequence.name}: {len(groups[sequence.name])}")
    print(f"{len(groups)} Reihen, {sum(map(len, groups.values()))} Einzelbilder.")
    if options.revier:
        order = []
        for name, title, fps in [
            ("01-Ladebild.png", "Das Dünenrevier", 24), ("Duenenfahrt", "Zwischen den Wachsdünen", 24),
            ("Giesshof-Fahrt", "Am Gießhof", 24), ("06-Wachsadern.png", "Ein Schnitt durch die Schichten", 24),
            ("10-Fundlot.png", "Eine Fundstelle", 24), ("11-Schatzkassette.png", "Die freigelegte Loskassette", 24),
            ("Revierlos-Drehung", "Das Prägewerk", 30), ("13-Gewinn.png", "Der Fund", 24)
        ]:
            if name.endswith(".png"):
                groups[name] = [root / name] * 30
            order.append((name, title, fps))
        reel(groups, root / "Das-Duenenrevier.mp4", order)
    else:
        reel(groups, root / "Werkstatt-in-Bewegung.mp4")
