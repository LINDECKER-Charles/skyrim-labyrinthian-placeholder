"""Prepares the HyperFrames project of the film in work/video/film: letters, drawings, sound, picture track and page.

    python tools/video/assemble.py [--frames DIR] [--gaps | --prepare]

--prepare does all that needs no computed picture. --gaps accepts missing pictures, to look at the titles before the pictures are computed.
"""
import argparse
import html
import json
import re
import shutil
import subprocess
from pathlib import Path

import film
import interface
import plate
import sound
import toolkit

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
WORK = ROOT / "work" / "video"
BOX = (410, 356)  # the message, in pixels of the interface of the game
BOX_MIDDLE = (640, 520)  # where the film puts it: the mask stays in sight on its right
# The mark of tools/visuals/compose.py: a mask, its height being 1. The second list is the left half of its face.
OUTLINE = (-0.13, -0.5), (0.13, -0.5), (0.31, -0.36), (0.36, 0.02), (0.27, 0.32), (0.1, 0.5), (-0.1, 0.5), (-0.27, 0.32), (-0.36, 0.02), (-0.31, -0.36)
FACE = (
    ((0.07, -0.05), (0.15, -0.15), (0.27, -0.17), (0.21, -0.05), (0.07, -0.05)),
    ((0, -0.3), (0.12, -0.38)), ((0, 0), (0.08, 0.2), (0, 0.16)), ((0.3, 0.12), (0.13, 0.3), (0.1, 0.38)),
)


def sigil():
    def stroke(points, end=""):
        d = " L".join(f"{54 + 136 * x:.1f} {72 + 136 * y:.1f}" for x, y in points)
        return f'<path class="drawn" pathLength="1" stroke-dasharray="1" d="M{d}{end}" />'

    lines = [stroke(OUTLINE, " Z"), *(stroke([(side * x, y) for x, y in line]) for line in FACE for side in (-1, 1))]
    return ('<svg class="sigil" viewBox="0 0 108 144" fill="none" stroke="#e2d6b8" stroke-width="5" stroke-linejoin="round" stroke-linecap="round">'
            + "".join(lines) + "</svg>")


def on_frame(second):
    return round(round(second * film.FPS) / film.FPS, 4)


def times():
    """The clips of the page: when they come and when they are gone, on whole pictures."""
    clips = {name: (start, end) for name, start, end in film.TITLES}
    clips |= {"aim": (film.PROMPT[0] - 0.35, film.PROMPT[1] + 0.25), "prompt": (film.PROMPT[0], film.PROMPT[1] + 0.25), "box": film.BOX}
    return {name: {"start": on_frame(start), "end": on_frame(end)} for name, (start, end) in clips.items()}


def hint():
    """The message that the mod shows, read from the built plugin by tools/visuals/export.cs."""
    data = json.loads((ROOT / "work" / "visuals" / "sanctuary.json").read_text(encoding="utf-8"))
    return next(m["hint"] for m in data["masks"] if m["name"] == "Volsung").replace("\r", "")


def told():
    return "".join(f"<p>{html.escape(part)}</p>" for part in hint().split("\n\n"))


def page():
    clips = times()
    width, height = (v * interface.SCALE for v in BOX)
    values = {"length": film.LENGTH, "sigil": sigil(), "told": told(), "times": json.dumps({**clips, "press": on_frame(film.PROMPT[1])}),
              "box.width": width, "box.height": height, "box.left": BOX_MIDDLE[0] - width / 2, "box.top": BOX_MIDDLE[1] - height / 2}
    for name, clip in clips.items():
        values |= {f"{name}.start": clip["start"], f"{name}.length": round(clip["end"] - clip["start"], 4)}
    return re.sub(r"\{\{([\w.]+)\}\}", lambda found: str(values[found[1]]), (HERE / "page.html").read_text(encoding="utf-8"))


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--frames", type=Path, default=WORK / "frames")
    parser.add_argument("--gaps", action="store_true")
    parser.add_argument("--prepare", action="store_true")
    options = parser.parse_args()
    project = WORK / "film"
    assets = project / "assets"
    if not (project / "hyperframes.json").exists():
        shutil.rmtree(project, ignore_errors=True)
        subprocess.run([str(toolkit.HOME / "python" / "Scripts" / "avt.exe"), "hyperframes", "init", project.name, "--example", "blank", "--non-interactive"],
                       cwd=WORK, check=True, stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL)
    assets.mkdir(exist_ok=True)
    interface.write(WORK / "game", assets, BOX)
    gsap = sorted(toolkit.HOME.glob("node/node_modules/hyperframes/dist/vendor/npm/gsap@*/dist/gsap.min.js"))
    shutil.copyfile(gsap[-1], assets / "gsap.min.js")
    print("son : %.1f LUFS, crête %.1f dBTP" % sound.write(WORK / "game", assets), flush=True)
    if not options.prepare:
        plate.write(options.frames, assets / "plate.mp4", options.gaps)
    (project / "index.html").write_text(page(), encoding="utf-8")
    print(f"projet prêt : {project}")


if __name__ == "__main__":
    main()
