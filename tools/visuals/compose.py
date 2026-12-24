"""Turns the views of sanctuary.py (work/visuals/frames/) into the pictures of docs/images/.

    python tools/visuals/compose.py [--frames DIR] [--out DIR]

The hints are those of the built plugin, the menu is read from its script. Every picture says that it is a render.
"""
import argparse
import json
import re
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageOps

ROOT = Path(__file__).resolve().parents[2]
WORK = ROOT / "work" / "visuals"
FACE = Path("C:/Windows/Fonts/bahnschrift.ttf")

WHITE, GREY, GLASS, INK = (238, 238, 232), (186, 190, 192), (170, 214, 240), (8, 10, 12)
TITLE = ("Dragon Priest", "Mask Placeholders")
CREAM = (226, 214, 184)
NOTICE = "Rendered in Blender from the files of the game, not an in-game screenshot"

# The picture that tells whose each bust is: the columns on both sides of the altar, from top to bottom.
COLUMNS = ["Morokei", "Otar", "Vokun", "Volsung"], ["Konahrik", "Rahgot", "Nahkriin", "Hevnoraak", "Krosis"]


def font(size, style="Light Condensed"):
    face = ImageFont.truetype(str(FACE), size)
    face.set_variation_by_name(style)
    return face


class Picture:
    """A view cropped to `size`, on which shades and text are laid."""

    def __init__(self, frame, size, centring=(0.5, 0.5)):
        with Image.open(frame) as view:
            self.image = ImageOps.fit(view.convert("RGB"), size, Image.Resampling.LANCZOS, centering=centring)
        self.size, self.grounded = size, False

    def shade(self, stops, horizontal):
        """Darkens along one axis: (position 0..1, strength 0..255) stops."""
        length = self.size[0] if horizontal else self.size[1]
        line = []
        for i in range(length):
            at = i / (length - 1)
            (p0, v0), (p1, v1) = next((a, b) for a, b in zip(stops, stops[1:]) if at <= b[0])
            line.append(round(v0 + (v1 - v0) * (at - p0) / ((p1 - p0) or 1)))
        mask = Image.new("L", (length, 1) if horizontal else (1, length))
        mask.putdata(line)
        self.image.paste(Image.new("RGB", self.size, INK), mask=mask.resize(self.size))

    def text(self, at, words, size, colour=WHITE, style="Light Condensed", anchor="ls", spacing=0.0):
        """One line over a soft halo, letters `spacing` ems apart. Returns its width."""
        face, x, y = font(size, style), *at
        widths = [face.getlength(c) + size * spacing for c in words]
        total = sum(widths) - size * spacing
        left = x - total / 2 if anchor[0] == "m" else x - total if anchor[0] == "r" else x
        halo = Image.new("L", self.size)
        pen = ImageDraw.Draw(halo)
        places = [left + sum(widths[:i]) for i in range(len(words))]
        for place, letter in zip(places, words):
            pen.text((place, y), letter, 200, face, anchor="l" + anchor[1])
        self.image.paste(Image.new("RGB", self.size, INK), mask=halo.filter(ImageFilter.GaussianBlur(max(2, size / 9))))
        pen = ImageDraw.Draw(self.image)
        for place, letter in zip(places, words):
            pen.text((place, y), letter, colour, face, anchor="l" + anchor[1])
        return total

    def sigil(self, middle, height, colour=CREAM):
        """The mark of the mod: the outline of a mask, its closed eyes and the ridge of its nose."""
        scale = 4
        box = round(height * scale * 1.1)
        drawn = Image.new("L", (box, box))
        pen, unit, stroke = ImageDraw.Draw(drawn), height * scale, max(3, round(height * scale * 0.036))

        def both_sides(points, closed=False):
            sides = [[(box / 2 + side * x * unit, box / 2 + y * unit) for x, y in points] for side in (-1, 1)]
            outline = [[*sides[0], *reversed(sides[1])]] if closed else sides
            for line in outline:
                pen.line([*line, *line[:2]] if closed else line, fill=255, width=stroke, joint="curve")

        both_sides([(0.13, -0.5), (0.31, -0.36), (0.36, 0.02), (0.27, 0.32), (0.1, 0.5)], closed=True)
        both_sides([(0.07, -0.05), (0.15, -0.15), (0.27, -0.17), (0.21, -0.05), (0.07, -0.05)])
        both_sides([(0, -0.3), (0.12, -0.38)])
        both_sides([(0, 0.0), (0.08, 0.2), (0, 0.16)])
        both_sides([(0.3, 0.12), (0.13, 0.3), (0.1, 0.38)])
        mark = Image.new("L", self.size)
        small = drawn.resize((round(box / scale),) * 2, Image.Resampling.LANCZOS)
        mark.paste(small, (round(middle[0] - small.width / 2), round(middle[1] - small.height / 2)))
        self.image.paste(Image.new("RGB", self.size, INK), mask=mark.filter(ImageFilter.GaussianBlur(max(2, height / 16))))
        self.image.paste(Image.new("RGB", self.size, colour), mask=mark)

    def leader(self, points):
        """A line that ends in a dot, drawn large then reduced: PIL does not smooth its lines."""
        drawn = Image.new("L", [v * 3 for v in self.size])
        pen, large = ImageDraw.Draw(drawn), [(x * 3, y * 3) for x, y in points]
        pen.line(large, fill=255, width=6, joint="curve")
        x, y = large[-1]
        pen.ellipse([x - 19, y - 19, x + 19, y + 19], fill=255)
        mask = drawn.resize(self.size, Image.Resampling.LANCZOS)
        self.image.paste(Image.new("RGB", self.size, INK), mask=mask.filter(ImageFilter.GaussianBlur(3)))
        self.image.paste(Image.new("RGB", self.size, GLASS), mask=mask)

    def rule(self, x, y, width):
        """A thin line that fades at its right end."""
        fade = Image.linear_gradient("L").rotate(90).resize((round(width), 3))
        self.image.paste(Image.new("RGB", fade.size, GLASS), (round(x), round(y)), ImageOps.invert(fade) if fade.getpixel((0, 0)) < 128 else fade)

    def ground(self):
        """Darkens the lower edge, once, for the notice that every picture carries."""
        if not self.grounded:
            self.shade([(0, 0), (0.92, 0), (1, 170)], horizontal=False)
            self.grounded = True

    def caption(self, title, line):
        width, height = self.size
        self.ground()
        self.shade([(0, 0), (0.7, 0), (1, 225)], horizontal=False)
        self.sigil((112, height - 108), 124)
        self.text((186, height - 118), title, 60, style="SemiBold Condensed", spacing=0.02)
        self.text((186, height - 66), line, 34, GREY)
        return self

    def save(self, out, name):
        width, height = self.size
        self.ground()
        self.text((width - 20, height - 14), NOTICE, max(13, round(height / 62)), GREY, anchor="rs")
        self.image.save(out / f"{name}.jpg", quality=90, optimize=True, progressive=True)
        print(f"{name}.jpg {width}x{height}")


def titled(frame, size, scale, top, lines, sigil=0):
    """The name of the mod on the left, over a shade."""
    picture = Picture(frame, size)
    picture.shade([(0, 215), (0.3, 150), (0.56, 0), (1, 0)], horizontal=True)
    left, y = round(76 * scale), top
    if sigil:
        picture.sigil((left + sigil * 0.29, y - sigil * 0.78), sigil)
    picture.text((left, y), "SKYRIM SPECIAL EDITION", round(27 * scale), GREY, spacing=0.22)
    for word in TITLE:
        y += round(104 * scale)
        width = picture.text((left, y), word, round(100 * scale), style="SemiBold Condensed", spacing=0.01)
    y += round(34 * scale)
    picture.rule(left, y, width)
    for line in lines:
        y += round(54 * scale)
        picture.text((left, y), line, round(38 * scale), WHITE if line == lines[0] else GREY)
    return picture


def wrap(text, face, width):
    lines = []
    for paragraph in text.split("\n"):
        line = ""
        for word in paragraph.split():
            if face.getlength(f"{line} {word}") > width:
                lines.append(line)
                line = word
            else:
                line = f"{line} {word}".strip()
        lines.append(line)
    return lines


def stack(wanted, heights, top, bottom, gap):
    """Places blocks as close as possible to the heights they want, in order and without overlap."""
    places, floor = [], top
    for y, height in zip(wanted, heights):
        places.append(max(y, floor))
        floor = places[-1] + height + gap
    ceiling = bottom
    for i in reversed(range(len(places))):
        places[i] = min(places[i], ceiling - heights[i])
        ceiling = places[i] - gap
    if places[0] < top:
        raise SystemExit("the hints do not fit beside the view")
    return places


def annotated(frame, size, hints):
    """The view between two columns: for each bust, the name and the place that its hint tells."""
    picture = Picture(frame, size)
    picture.shade([(0, 225), (0.2, 205), (0.33, 0), (0.67, 0), (0.8, 205), (1, 225)], horizontal=True)
    places = json.loads(frame.with_suffix(".json").read_text(encoding="utf-8"))
    places = {name: [v * size[i % 2] for i, v in enumerate(box)] for name, box in places.items()}
    width, wide = size[0], 400
    for names, right in zip(COLUMNS, (False, True)):
        tops = stack([places[n][1] - 260 for n in names], [120] * len(names), 36, 880, 30)
        left = width - 60 - wide if right else 60
        for name, y in zip(names, tops):
            title, facts, *_ = hints[name].split("\n\n")
            x0, y0, x1, y1 = places[name]
            mark = ((x0 + x1) / 2, (y0 + y1) / 2)
            end = (left - 24 if right else left + wide + 14, y + 26)
            picture.leader([end, (end[0] + (mark[0] - end[0]) * 0.25, end[1]), mark])
            picture.text((left, y + 38), title, 42, style="SemiBold Condensed", spacing=0.01)
            for i, fact in enumerate(facts.split("\n")):
                picture.text((left, y + 74 + 36 * i), fact.removeprefix("Place: "), 29, GLASS if i == 0 else WHITE)
    return picture


def hint(frame, size, text):
    """The view behind the message of a bust, laid out like a message of the game."""
    picture = Picture(frame, size)
    face = font(36)
    lines = wrap(text, face, 800)
    height, middle = 46 * len(lines) + 190, size[0] * 0.34  # the bust is on the right
    box = (round(middle - 500), round((size[1] - height) / 2), round(middle + 500), round((size[1] + height) / 2))
    dark = Image.blend(picture.image.crop(box).filter(ImageFilter.GaussianBlur(6)), Image.new("RGB", (box[2] - box[0], box[3] - box[1]), INK), 0.82)
    picture.image.paste(dark, box[:2])
    pen = ImageDraw.Draw(picture.image)
    pen.rectangle(box, outline=(150, 152, 150), width=2)
    pen.rectangle([box[0] + 7, box[1] + 7, box[2] - 7, box[3] - 7], outline=(80, 82, 82), width=1)
    y = box[1] + 74
    for i, line in enumerate(lines):
        pen.text((middle, y), line, WHITE, font(44, "SemiBold Condensed") if i == 0 else face, anchor="ms")
        y += 46
    pen.text((middle, box[3] - 42), "OK", WHITE, font(38, "SemiBold Condensed"), anchor="ms")
    return picture


def menu(frame, size, script):
    """The page of the mod in the menu of SkyUI, drawn from its script, over the view."""
    source = script.read_text(encoding="utf-8")
    title = re.search(r'ModName = "(.+?)"', source)[1]
    options = re.findall(r'AddToggleOptionST\("(\w+)", "(.+?)", (\w+)\(\)\)', source)
    about = dict(re.findall(r'^State (\w+)\n.*?SetInfoText\("(.+?)"\)', source, re.MULTILINE | re.DOTALL))
    default = {state: value == "True" for state, value in re.findall(r"^State (\w+)\n.*?OnDefaultST\(\)\n\s*\w+\((True|False)\)", source, re.MULTILINE | re.DOTALL)}
    chosen = options[-1][0]

    picture = Picture(frame, size)
    left, top, right, bottom, split = 72, 190, 1150, 790, 420
    box = (left, top, right, bottom)
    behind = picture.image.crop(box).filter(ImageFilter.GaussianBlur(9))
    picture.image.paste(Image.blend(behind, Image.new("RGB", behind.size, INK), 0.84), box[:2])
    pen, line = ImageDraw.Draw(picture.image), (112, 114, 112)
    pen.rectangle(box, outline=line, width=2)
    pen.line([(split, top + 96), (split, bottom - 210)], fill=line, width=1)
    for y in (top + 96, bottom - 210):
        pen.line([(left + 34, y), (right - 34, y)], fill=line, width=1)
    picture.text((left + 40, top + 62), "MOD CONFIGURATION", 32, GREY, spacing=0.05)
    picture.text((split + 36, top + 62), title.upper(), 40, style="SemiBold Condensed", spacing=0.05)
    picture.text((left + 40, top + 172), title, 34, style="SemiBold Condensed")
    for i, (state, label, _) in enumerate(options):
        y = top + 176 + 84 * i
        if state == chosen:
            band = Image.new("L", picture.size)
            ImageDraw.Draw(band).rectangle([split + 20, y - 46, right - 34, y + 22], fill=46)
            picture.image.paste(Image.new("RGB", picture.size, GLASS), mask=band)
        pen = ImageDraw.Draw(picture.image)
        picture.text((split + 40, y), label, 38, WHITE if state == chosen else GREY)
        x = right - 96
        pen = ImageDraw.Draw(picture.image)
        pen.rectangle([x, y - 30, x + 34, y + 4], outline=CREAM, width=2)
        if default[state]:
            pen.line([(x + 7, y - 14), (x + 15, y - 5), (x + 28, y - 24)], fill=CREAM, width=4, joint="curve")
    y = bottom - 162
    for told in wrap(about[chosen].replace("\\n", "\n"), font(30), right - left - 90):
        picture.text((left + 44, y), told, 30, WHITE)
        y += 40
    return picture


def main():
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--frames", type=Path, default=WORK / "frames")
    ap.add_argument("--out", type=Path, default=ROOT / "docs" / "images")
    args = ap.parse_args()
    args.out.mkdir(parents=True, exist_ok=True)
    hints = {m["name"]: m["hint"].replace("\r\n", "\n") for m in json.loads((WORK / "sanctuary.json").read_text(encoding="utf-8"))["masks"]}
    if sorted(COLUMNS[0] + COLUMNS[1]) != sorted(hints):
        raise SystemExit("each bust must be told once on the annotated picture")
    full = (1920, 1080)

    def frame(name):
        return args.frames / f"{name}.png"

    titled(frame("cover"), full, 0.98, 372, ["See what is missing. Know where to look.", "No SKSE needed, light plugin"], sigil=170).save(args.out, "nexus-cover")
    # Nexus writes the name of the mod over the lower left of its header.
    header = Picture(frame("wide"), (1300, 372))
    header.shade([(0, 220), (0.26, 190), (0.46, 0), (1, 0)], horizontal=True)
    header.save(args.out, "nexus-header")
    titled(frame("wide"), (1280, 400), 0.66, 98, ["See what is missing. Know where to look."]).save(args.out, "banner")
    Picture(frame("missing"), full).caption("Nothing on the altar yet", "Eight glass masks wait on their busts").save(args.out, "altar-missing")
    Picture(frame("progress"), full).caption("The first masks are back", "The glass leaves when the mask arrives").save(args.out, "altar-progress")
    Picture(frame("full"), full).caption("All of them, together", "The altar opens, as in the base game").save(args.out, "altar-full")
    annotated(frame("whose"), full, hints).caption("Whose is it?", "Each bust tells the name of its priest, and where he rests").save(args.out, "whose")
    menu(frame("cover"), full, ROOT / "src" / "Papyrus" / "DPMP_Menu.psc").caption("Hints, or not", "Settings page for SkyUI, optional").save(args.out, "menu")
    message = hint(frame("close"), full, hints["Volsung"])
    message.ground()
    message.sigil((112, full[1] - 108), 124)
    message.save(args.out, "hint")


main()
