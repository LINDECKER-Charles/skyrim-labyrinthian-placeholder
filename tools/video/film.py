"""The film as data: what each shot shows, when, and from where.

Pure Python: scene.py (Blender), sound.py and assemble.py all read it. Positions are in game units; the times of a shot
count from its first picture, in seconds. The music is one cue of the game, played whole from its first note: the cuts fall
where its harmony changes.
"""
from dataclasses import dataclass, field
from math import atan2, dist

FPS, SIZE, LENGTH = 30, (1920, 1080), 36.5
RISE = 0.9  # seconds that a mask takes to appear, from its chin to its forehead

LEFT = ("Volsung", "Vokun", "Otar", "Morokei")  # from the edge of the altar to its middle
RIGHT = ("Rahgot", "Nahkriin", "Hevnoraak", "Krosis")  # from the middle to the other edge
EIGHT = (*LEFT, *RIGHT)
KING = "Konahrik"
MASKS = (*EIGHT, KING)
VOLSUNG = (-6239.7, 10303.9, -216.4)

# The lights of tools/visuals/shots.json: the whole altar, the same one open, and the bust of Volsung.
WARM, COOL = (1.0, 0.78, 0.5), (0.62, 0.8, 1.0)
ALTAR = (((-6250, 10050, -60), 40, WARM), ((-6000, 10050, -60), 20, COOL))
OPENED = (*ALTAR, ((-6144, 10240, -185), 3, WARM))
BUST = (((-6290, 10230, -150), 10, WARM), ((-6170, 10220, -150), 5, COOL))
FOUR = (((-6260, 10180, -130), 14, WARM), ((-6150, 10190, -130), 7, COOL))

# The head of the altar opens as animations/open.hkx plays it in one second: a cubic spline, its knots in pictures and its
# points as (sine, cosine) of half the angle.
OPENING = 1.0
KNOTS = (0, 0, 0, 0, 10, 18, 30, 30, 30, 30)
POINTS = ((0.0, 1.0), (-0.00035, 1.0), (0.13368, 0.99102), (0.47221, 0.88149), (0.62317, 0.78209), (0.62248, 0.78264))


@dataclass(frozen=True)
class Shot:
    name: str
    start: float  # second of the film
    end: float
    path: tuple  # camera: (second, eye, target, lens, pace towards this point)
    lamps: tuple = ALTAR  # (position, watts, colour); they do not move within a shot
    bare: bool = False  # nothing on the busts yet
    real: tuple = ()  # masks already placed, the others of the eight are in glass
    cast: dict = field(default_factory=dict)  # second at which a glass appears, for those that are not there at first
    earned: dict = field(default_factory=dict)  # second at which a glass becomes the mask
    opened: float | None = None  # second at which the head of the altar starts to open; negative: it already has
    held: float | None = None  # second from which the picture stays the same
    seen: tuple = EIGHT  # masks, or their places, that are whole and in plain view from the first picture to the last
    focus: tuple | None = None  # what stays sharp; everything does without it
    stop: float = 4.0
    ambient: float = 0.7
    exposure: float = 1.35

    @property
    def first(self):
        return round(self.start * FPS)

    @property
    def count(self):
        return round(self.end * FPS) - self.first

    @property
    def drawn(self):
        """Pictures to compute: a held one is computed once."""
        return self.count if self.held is None else min(self.count, round(self.held * FPS) + 1)


PACES = {
    "even": lambda x: x,
    "smooth": lambda x: x * x * x * (x * (6 * x - 15) + 10),
    "stop": lambda x: 1 - (1 - x) ** 3,
}


def camera(shot, second):
    """Eye, target and lens at a second of the shot."""
    path = shot.path
    if second <= path[0][0]:
        before, after, x = path[0], path[0], 0.0
        if path[1][4] == "even":  # keeps its speed through the cut, for the motion blur
            before, after, x = path[0], path[1], (second - path[0][0]) / (path[1][0] - path[0][0])
    elif second >= path[-1][0]:
        before, after, x = path[-2], path[-1], 1.0
        if after[4] == "even":
            x = (second - before[0]) / (after[0] - before[0])
    else:
        before, after = next((a, b) for a, b in zip(path, path[1:]) if a[0] <= second <= b[0])
        x = PACES[after[4]]((second - before[0]) / (after[0] - before[0]))
    mix = lambda a, b: a + (b - a) * x  # noqa: E731
    return tuple(map(mix, before[1], after[1])), tuple(map(mix, before[2], after[2])), mix(before[3], after[3])


def level(start, second, length=RISE):
    """0 before, 1 after: how far a mask has appeared."""
    return min(1.0, max(0.0, (second - start) / length))


def masks(shot, second):
    """{mask: (glass, real)}: how much of each has appeared, from its chin up. The real one replaces the glass.

    Konahrik has no glass before his mask is taken, and the game puts it in place as the head starts to open.
    """
    shown = {
        name: (0.0 if shot.bare else level(shot.cast[name], second) if name in shot.cast else 1.0,
               level(shot.earned[name], second) if name in shot.earned else float(name in shot.real))
        for name in EIGHT
    }
    return shown | {KING: (0.0, float(shot.opened is not None and second >= shot.opened))}


def opening(second):
    """Angle of the head, in radians, so many seconds after it starts to open."""
    at = min(OPENING, max(0.0, second)) * 30
    last = max(i for i in range(3, len(POINTS)) if KNOTS[i] <= at)
    points = list(POINTS[last - 3:last + 1])
    for r in range(1, 4):  # de Boor
        for j in range(3, r - 1, -1):
            low, high = KNOTS[j + last - 3], KNOTS[j + 1 + last - r]
            x = (at - low) / (high - low)
            points[j] = tuple((1 - x) * a + x * b for a, b in zip(points[j - 1], points[j]))
    return 2 * atan2(*points[3])


def head(shot, second):
    """Angle of the head of the altar at a second of the shot."""
    return 0.0 if shot.opened is None else opening(second - shot.opened)


def wave(names, start, end):
    """Seconds at which the names come, one after the other, faster and faster."""
    last = len(names) - 1
    return {name: start + (end - start) * (1 - (1 - i / last) ** 1.35) for i, name in enumerate(names)}


FACE = ((-6215, 10212, -205), (-6240, 10304, -222), 36)  # Volsung in front of the player
ASIDE = ((-6215, 10215, -205), (-6256.5, 10297.5, -217), 36)  # the same, leaving room for the message on his right hand
PUSH = 1.04  # the held picture is enlarged that much by the end of its shot
FRONT = (-6144, 10340, -190)

SHOTS = (
    Shot("room", 0, 5.0, (
        (0, (-6290, 9905, -216), (-6165, 10340, -195), 24, ""), (5.0, (-6222, 9945, -207), (-6165, 10340, -195), 24, "even")),
        bare=True),
    Shot("missing", 5.0, 8.75, (
        (0, (-6144, 9985, -187), FRONT, 35, ""), (3.75, (-6144, 10025, -184.5), FRONT, 35, "even")),
        cast=wave(EIGHT, 0.15, 2.3)),
    Shot("hint", 8.75, 19.1, (
        (0, (-6207, 10186, -203), (-6240, 10304, -220), 36, ""),
        (1.1, *FACE, "smooth"), (1.8, *FACE, "smooth"), (2.6, *ASIDE, "smooth")),
        lamps=BUST, held=2.6, focus=VOLSUNG, seen=("Volsung",)),
    Shot("place", 19.1, 22.9, (
        (0, (-6190, 10197, -187), (-6204, 10322, -197), 34, ""), (3.8, (-6174, 10202, -183), (-6204, 10322, -197), 34, "even")),
        lamps=FOUR, earned={"Volsung": 0.2, "Vokun": 0.95, "Otar": 1.7, "Morokei": 2.45}, focus=(-6206, 10322, -195), stop=5.6, seen=LEFT),
    Shot("eight", 22.9, 25.6, (
        (0, (-6144, 10010, -185), FRONT, 35, ""), (2.7, (-6144, 10038, -183), FRONT, 35, "even")),
        real=LEFT, earned={"Rahgot": 0.1, "Nahkriin": 0.45, "Hevnoraak": 0.8, "Krosis": 1.3}),
    Shot("open", 25.6, 28.35, (
        (0, (-6144, 10163, -181), (-6144, 10345, -156), 30, ""), (2.75, (-6144, 10194, -176), (-6144, 10345, -156), 30, "even")),
        lamps=OPENED, real=EIGHT, opened=0.2, seen=("Otar", "Morokei", "Rahgot", "Nahkriin")),
    Shot("all", 28.35, 31.05, (
        (0, (-6144, 10050, -183), FRONT, 33, ""), (2.7, (-6144, 10003, -186), FRONT, 33, "stop")),
        lamps=OPENED, real=EIGHT, opened=-OPENING),
)

# Words on the picture, by second of the film. The page lays them out.
TITLES = (
    ("name", 1.1, 4.85), ("missing", 5.05, 8.65), ("hint", 8.8, 10.85), ("place", 19.3, 22.8), ("all", 28.45, 30.95), ("end", 31.2, LENGTH),
)
PROMPT = (9.85, 10.55)  # the name of the bust, then the player presses the key
BOX = (10.95, 18.9)  # the message of the mod


def shot_at(frame):
    """The shot of a picture of the film, and the second of the shot. The last picture stays under the end card."""
    last = SHOTS[-1]
    if frame >= last.first + last.count:
        return last, (last.count - 1) / FPS
    shot = next(s for s in SHOTS if s.first <= frame < s.first + s.count)
    return shot, min(frame - shot.first, shot.drawn - 1) / FPS


def distance(shot, second):
    return dist(camera(shot, second)[0], shot.focus)


if __name__ == "__main__":
    for s in SHOTS:
        print(f"{s.name:10s} {s.start:6.2f} -> {s.end:6.2f} s  pictures {s.first:4d} + {s.count:3d}, computed {s.drawn:3d}")
    print(f"{sum(s.drawn for s in SHOTS)} pictures to compute, {round(LENGTH * FPS)} in the film")
