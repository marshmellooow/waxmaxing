"""Assemble sequential inspection sheets from frames captured by the Windows player."""
import argparse
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


def detail(frame, sequence):
    if sequence == "Ladesiegel":
        return frame.crop((70, 496, 505, 656))
    if sequence == "Freischaltung":
        route = frame.crop((208, 218, 522, 322))
        seal = frame.crop((777, 503, 1093, 585))
        card = Image.new("RGB", (316, 187), "#30251f")
        card.paste(route, (1, 0))
        card.paste(seal, (0, 106))
        return card
    return frame.crop((226, 138, 586, 586))


def assemble(folder, output, count):
    files = sorted(folder.glob("[0-9][0-9][0-9].jpg"))
    if [p.stem for p in files] != [f"{i:03}" for i in range(count)]:
        raise ValueError(f"Unvollständige Bildfolge in {folder}")
    figures = folder.name not in ("Ladesiegel", "Freischaltung")
    resting = folder.name.endswith("-Stand")
    tile = (126, 157) if resting else (207, 258) if figures else (316, 187)
    cols, per_sheet = (8, 64) if resting else (4, 12)
    font = ImageFont.load_default()
    frames = []
    for i, path in enumerate(files):
        with Image.open(path) as frame:
            if frame.size != (1280, 720):
                raise ValueError(f"Unerwartetes Format {path}: {frame.size}")
            piece = detail(frame, folder.name)
        piece.thumbnail(tile, Image.Resampling.LANCZOS)
        frames.append(piece)
        slot = i % per_sheet
        if slot == 0:
            rows = (min(per_sheet, len(files) - i) + cols-1) // cols
            page = Image.new("RGB", (cols*(tile[0]+6)+6, rows*(tile[1]+23)+6), "#211a16")
            draw = ImageDraw.Draw(page)
        x = 5 + slot % cols * (tile[0]+6)
        y = 5 + slot // cols * (tile[1]+23)
        draw.text((x+2, y), f"{folder.name}  {i:03}", fill="#ffd995", font=font)
        page.paste(piece, (x, y+16))
        if slot == per_sheet-1 or i == count-1:
            page.save(output / f"{folder.name}-{i-slot:03}-{i:03}.jpg", quality=93)
    # The sheets retain the order and both endpoints. Playback omits the repeated
    # turn/seal endpoint and holds the final unlock briefly before restarting.
    if folder.name == "Freischaltung":
        durations = [round(1200/(count-1))]*(count-1) + [650]
    else:
        frames = frames[:-1]
        durations = [round((8000 if resting else 1200 if folder.name == "Ladesiegel" else
                            1000 if folder.name.endswith("Gang") else 2000)/len(frames))]*len(frames)
    frames[0].save(output / (folder.name+".webp"), save_all=True, append_images=frames[1:],
                   duration=durations, loop=0, quality=93)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("gallery", type=Path)
    root = parser.parse_args().gallery
    out = root / "Einzelbildkontrolle"
    out.mkdir(exist_ok=True)
    assemble(root / "Ladesiegel", out, 37)
    assemble(root / "Faehigkeitenbaum" / "Freischaltung", out, 25)
    for body in ("Mann", "Frau"):
        assemble(root / "Umkleide" / (body+"-Stand"), out, 193)
        for movement in ("Drehung", "Gang"):
            assemble(root / "Umkleide" / (body+"-"+movement), out, 24)
