"""The sound of the film, from the files of the game: music.wav, which can be replaced, and effects.wav.

The music is one cue of the game, played once from its first note to its last: nothing cuts it, nothing joins it to another
one, nothing makes it dip. The effects follow the times of film.py. Both files are levelled together: the loudness and the
peaks are those of their sum.
"""
from pathlib import Path

import numpy as np

import film
import toolkit

RATE, LOUDNESS, CEILING = 48000, -14.0, -1.8  # samples per second, LUFS, dB
MUSIC, FX = "music", "sound/fx"

CUE = f"{MUSIC}/reveal/mus_reveal_04.xwm"
# (second, decibels), slow moves only: the swell under the message stays below the one that opens the altar, and the last
# note lasts longer under the end card.
RIDE = ((0.0, 1.0), (8.5, 0.0), (12.0, -3.5), (14.5, -3.0), (19.0, 2.0), (22.0, 2.5), (24.0, -0.5), (26.0, 0.0), (28.0, 2.5), (33.5, 10.0), (99.0, 10.0))
LEAVE = 1.2  # seconds that the end of the cue takes to go, with the picture
ROOM = f"{FX}/ambt/ambt_interiorgeneric_01_lp.wav", -16.0  # what the sanctuary sounds like; the file loops
GLASS = [f"{FX}/ui/focus/ui_menu_focus_0{n}.wav" for n in (2, 4, 5, 6)]
PLACED = [f"{FX}/itm/generic/down/itm_generic_down_0{n}.wav" for n in (1, 2)]
SHIMMER, NAMED = f"{FX}/ui/skills/perkselect/a/ui_perkselect_a_01.wav", f"{FX}/ui/ui_quest_new.wav"
STONE = f"{FX}/drs/labyrinthian/drs_stone_labyrinthian_open.wav"  # a door of the same ruin: the game opens the altar without a sound
OPEN, CLOSE = (tuple(f"{FX}/ui/{name}.wav" for name in names) for names in (("ui_menu_ok", "ui_select_on"), ("ui_menu_cancel", "ui_select_off")))


def gain(decibels):
    return 10 ** (decibels / 20)


class Sounds:
    """The files of the game, as (samples, 2) arrays."""

    def __init__(self, game):
        self.game, self.read = game, {}

    def __call__(self, name):
        if name not in self.read:
            raw = toolkit.run("-i", self.game / name, "-ac", 2, "-ar", RATE, "-f", "f32le", "-", capture_output=True).stdout
            self.read[name] = np.frombuffer(raw, np.float32).reshape(-1, 2)
        return self.read[name]


def lay(track, sound, second, decibels=0.0, side=0.0, speed=1.0):
    """Adds a sound to a track; side goes from -1, left, to 1, right."""
    if speed != 1:
        at = np.arange(0, len(sound) - 1, speed)
        sound = np.stack([np.interp(at, np.arange(len(sound)), sound[:, c]) for c in (0, 1)], 1)
    start = round(second * RATE)
    sound = sound[max(0, -start):][:len(track) - max(0, start)]
    start = max(0, start)
    track[start:start + len(sound)] += sound * gain(decibels) * (np.sqrt([1 - side, 1 + side]))


def ride(length):
    """Gain of the music, sample by sample: slow enough not to be heard moving."""
    at = np.arange(length) / RATE
    leaving = np.clip((film.LENGTH - at) / LEAVE, 0, 1)
    return gain(np.interp(at, *zip(*RIDE))) * np.sin(leaving * np.pi / 2) ** 2


def score(sounds, track):
    cue = sounds(CUE)[:len(track)]
    track[:len(cue)] += cue * ride(len(cue))[:, None]


def room(sounds, track):
    """The background of the sanctuary, from the first picture to the last: the whole film stays there."""
    name, decibels = ROOM
    loop, at = sounds(name), np.arange(len(track)) / RATE
    track += loop[np.arange(len(track)) % len(loop)] * gain(decibels) * (np.clip(at / 1.0, 0, 1) * np.clip((film.LENGTH - at) / LEAVE, 0, 1))[:, None]


def side_of(name):
    """Where a mask is heard, from the left to the right, as it stands on the altar."""
    return 0.6 * (2 * film.EIGHT.index(name) / (len(film.EIGHT) - 1) - 1)


def effects(sounds, track):
    """What the pictures do, one frame after they do it."""
    late = 1 / film.FPS
    lay(track, sounds(NAMED), film.TITLES[0][1] - 0.3, -13)
    placed = 0
    for shot in film.SHOTS:
        for n, (name, second) in enumerate(sorted(shot.cast.items(), key=lambda item: item[1])):
            lay(track, sounds(GLASS[n % len(GLASS)]), shot.start + second + late, 1, side_of(name), 0.92 * 1.018 ** n)
        for name, second in sorted(shot.earned.items(), key=lambda item: item[1]):
            at = shot.start + second + late
            lay(track, sounds(PLACED[placed % len(PLACED)]), at, -3, side_of(name))
            lay(track, sounds(SHIMMER), at, -12, side_of(name))
            placed += 1
        if shot.opened is not None and shot.opened >= 0:
            stone = sounds(STONE)
            going = np.clip((1.9 - np.arange(len(stone)) / RATE) / 0.9, 0, 1)[:, None]  # it settles once the head is open
            lay(track, stone * going, shot.start + shot.opened, -9)
    for names, second in ((OPEN, film.PROMPT[1] + late), (CLOSE, film.BOX[1] - 0.05)):
        for name, decibels in zip(names, (-8, 3)):
            lay(track, sounds(name), second, decibels)


def holding(sound, below=None):
    """The gain that keeps a sound under the ceiling, or under what another one leaves of it.

    It falls 5 ms ahead of a peak and comes back in 120 ms.
    """
    step = RATE // 1000

    def peaks(samples):
        return np.abs(samples[:len(samples) // step * step]).reshape(-1, step, 2).max((1, 2))

    free = gain(CEILING) - (0 if below is None else peaks(below))
    needed = np.minimum(1, np.maximum(free, 0.02) / np.maximum(peaks(sound), 1e-9))
    ahead = np.min([np.roll(needed, -k) for k in range(6)], 0)
    kept, level = np.empty_like(ahead), 1.0
    for i, wanted in enumerate(ahead):
        level = wanted if wanted < level else level + (wanted - level) * (1 - np.exp(-1 / 120))
        kept[i] = level
    smooth = np.convolve(np.pad(kept, 2, "edge"), np.ones(5) / 5, "valid")
    return np.interp(np.arange(len(sound)) / step, np.arange(len(smooth)) + 0.5, np.minimum(smooth, ahead))[:, None]


def write(game, assets):
    """Returns the loudness and the true peak of the film."""
    sounds, length = Sounds(game), round(film.LENGTH * RATE)
    music, others = np.zeros((length, 2)), np.zeros((length, 2))
    score(sounds, music)
    room(sounds, others)
    effects(sounds, others)
    whole, level = assets / "whole.wav", 0.0

    def save(file, samples):
        toolkit.run("-f", "f32le", "-ar", RATE, "-ac", 2, "-i", "pipe:0", "-c:a", "pcm_s24le", file, data=samples.astype(np.float32).tobytes())

    for _ in range(4):  # the ceiling takes some loudness away: a few turns give it back
        cue, rest = music * gain(level), others * gain(level)
        cue = cue * holding(cue)
        rest = rest * holding(rest, cue)  # the effects make room for the music, never the other way round
        save(whole, cue + rest)
        loud, peak = toolkit.loudness(whole)
        if abs(loud - LOUDNESS) < 0.15:
            break
        level += LOUDNESS - loud
    save(assets / "music.wav", cue)
    save(assets / "effects.wav", rest)
    whole.unlink()
    return loud, peak


if __name__ == "__main__":
    root = Path(__file__).resolve().parents[2] / "work" / "video"
    print("%.1f LUFS, crête %.1f dBTP" % write(root / "game", root / "film" / "assets"))
