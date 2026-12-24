"""What can be told of the film without computing a picture: its data against the files of the game, its texts, its sound.

    python tools/video/verify.py

It needs work/video/game/ and what assemble.py --prepare makes; render.ps1 runs both first. The room itself is
checked by scene.py --check.
"""
import struct
import sys
from math import sqrt
from pathlib import Path

import numpy as np
from PIL import ImageFont

import assemble
import film
import interface
import sound
import toolkit

STEP = 0.000345436  # of a coordinate stored on 12 bits
ACTION = "meshes/clutter/dragonpriestmaskaltar/altar/animations/open.hkx"


def played(file):
    """Knots and points of the spline that turns the head of the altar, read in the animation."""
    raw = file.read_bytes()
    data = raw[raw.index(bytes(film.KNOTS)) - 3:]
    last, degree = struct.unpack_from("<HB", data)
    knots = tuple(data[3:3 + last + degree + 2])
    points = []
    for n in range(last + 1):
        at = 3 + len(knots) + 5 * n
        packed = int.from_bytes(data[at:at + 5], "little")
        x, y, z = (((packed >> 12 * i & 0xFFF) - 2047) * STEP for i in range(3))
        points.append((x, y, z, sqrt(1 - x * x - y * y - z * z)))
    return knots, points


def altar(game):
    knots, points = played(game / ACTION)
    if knots != film.KNOTS or len(points) != len(film.POINTS):
        yield "l'animation de l'autel n'a pas les nœuds de film.py"
    for (x, y, z, w), (sine, cosine) in zip(points, film.POINTS):
        if max(abs(x - sine), abs(w - cosine), abs(y), abs(z)) > 2e-4:
            yield f"l'animation de l'autel passe par {x:.5f} {w:.5f}, film.py par {sine} {cosine}"


def times():
    shots = film.SHOTS
    if shots[0].start or any(a.end != b.start for a, b in zip(shots, shots[1:])):
        yield "les plans ne se suivent pas"
    shown = sorted((start, end, name) for name, start, end in (*film.TITLES, ("message", *film.BOX)))
    for (_, end, one), (start, _, other) in zip(shown, shown[1:]):
        if end > start:
            yield f"« {one} » et « {other} » sont ensemble à l'écran"
    for start, end, name in shown:
        if name != "end" and not any(s.start <= start and end <= s.end for s in shots):
            yield f"« {name} » passe une coupe"


def message(assets):
    """The hint has to fit between the top of its box and the line above the button."""
    font = ImageFont.truetype(str(assets / "fonts" / "medium.ttf"), 396)  # ten times larger, for the fractions
    width = assemble.BOX[0] * interface.SCALE - 2 * 54
    lines, paragraphs = 0, assemble.hint().split("\n\n")
    for paragraph in paragraphs:
        row = ""
        for word in paragraph.split():
            longer = f"{row} {word}".strip()
            if row and font.getlength(longer) / 10 + 1.4 * len(longer) > width:
                lines, longer = lines + 1, word
            row = longer
        lines += 1
    height, room = 50 + 47 * lines + 30 * (len(paragraphs) - 1), assemble.BOX[1] * interface.SCALE - 112
    print(f"message : {lines} lignes, {height} px sur {room:.0f}")
    if height > room - 20:
        yield f"le message est trop haut : {height} px sur {room:.0f}"


def music(game, assets):
    """One take: what the film plays is the cue of the game from its first sample, under a gain that only moves slowly."""
    sounds = sound.Sounds(game)
    source, mixed = sounds(sound.CUE), sounds((assets / "music.wav").resolve())
    if len(mixed) != round(film.LENGTH * sound.RATE):
        yield "la musique n'a pas la durée du film"
    size, gains = sound.RATE // 2, []
    for at in range(0, min(len(source), len(mixed)) - size, size):
        one, other = source[at:at + size].ravel().astype(float), mixed[at:at + size].ravel().astype(float)
        if np.sqrt((one ** 2).mean()) < 1e-3:
            continue
        gain = one @ other / (one @ one)
        gains.append((at / sound.RATE, 20 * np.log10(gain) if gain > 0 else -99))
        if at / sound.RATE < film.LENGTH - sound.LEAVE - 0.5 and np.corrcoef(one, other)[0, 1] < 0.999:
            yield f"la musique n'est plus celle du jeu à {at / sound.RATE:.1f} s"
    steps = [(abs(b - a), t) for (_, a), (t, b) in zip(gains, gains[1:]) if t < film.LENGTH - sound.LEAVE - 0.5]
    print(f"musique : une prise, gain de {min(g for _, g in gains[:-4]):.1f} à {max(g for _, g in gains):.1f} dB, au plus {max(steps)[0]:.1f} dB en une demi-seconde")
    if max(steps)[0] > 2:
        yield f"le niveau de la musique bouge de {max(steps)[0]:.1f} dB en une demi-seconde, à {max(steps)[1]:.1f} s"
    loud, peak = levels(assets)
    print(f"son : {loud:.1f} LUFS, crête {peak:.1f} dBTP")
    if abs(loud - sound.LOUDNESS) > 0.5 or peak > -1:
        yield f"niveau du film : {loud:.1f} LUFS, crête {peak:.1f} dBTP"


def levels(assets):
    whole = assets / "whole.wav"
    toolkit.run("-i", assets / "music.wav", "-i", assets / "effects.wav", "-filter_complex", "amix=inputs=2:normalize=0", "-c:a", "pcm_s24le", whole)
    try:
        return toolkit.loudness(whole)
    finally:
        whole.unlink()


def main():
    game, assets = assemble.WORK / "game", assemble.WORK / "film" / "assets"
    wrong = [*altar(game), *times(), *message(assets), *music(game, assets)]
    print("\n".join(f"ERREUR {w}" for w in wrong) or "film : rien à signaler")
    sys.exit(1 if wrong else 0)


if __name__ == "__main__":
    main()
