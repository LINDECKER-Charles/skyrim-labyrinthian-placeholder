# Film

A 36.5-second film that presents the mod: 1920 x 1080, 30 pictures a second, H.264. The room, its altar, the masks, the
letters, the sounds and the music come from the installed game; the glass and the text of the hint come from the built mod.
Nothing of the game enters the repository: everything is written to the git-ignored `work/video/`.

```
tools\video\render.ps1 -Game <folder> -Check     # checks everything and computes no picture
tools\video\render.ps1 -Game <folder> -Draft     # film-draft.mp4: the same film, small and rough, to judge its rhythm
tools\video\render.ps1 -Game <folder>            # film.mp4
```

`<folder>` is the one of the game, read once; later runs do without it. A stopped run goes on where it was: start the same
command again. It checks the film before its first picture, and stops there if something is wrong. It waits while the game
runs and for ten minutes after, and while two other Blender are at work. To compute one shot again, delete its pictures in
`work/video/frames/`; `python tools/video/film.py` tells their numbers.

## The film

| Seconds | Picture | Title |
|---|---|---|
| 0 - 5 | Bromjunaar Sanctuary and its altar, the busts bare | the name of the mod |
| 5 - 8.75 | Eight glass masks appear, one after the other | See what is missing |
| 8.75 - 19.1 | The bust of Volsung is examined, the mod answers | Know where to look |
| 19.1 - 22.9 | Four glasses turn into their masks, each in its own metal | Each mask takes its place |
| 22.9 - 25.6 | The four others, the whole altar in sight | |
| 25.6 - 28.35 | The head of the altar opens on Konahrik | |
| 28.35 - 31.05 | The nine masks | All of them, together |
| 31.05 - 36.5 | End card | the name, what it needs, how it was made |

## How it is made

| File | What it does |
|---|---|
| `film.py` | The film as data: shots, cameras, when each mask appears, when each title comes. Change the film here |
| `scene.py` | Blender: builds the room of `../visuals/sanctuary.py`, moves it, computes the pictures |
| `extract.cs` | Copies from the archives of the game the letters, the message box, the music, the sounds and the animation of the altar |
| `swf.py`, `interface.py` | Read the interface files of the game, and turn them into fonts and drawings |
| `sound.py` | Mixes `music.wav` and `effects.wav`, together at -14 LUFS |
| `plate.py` | The picture track: held pictures, vignette, end card |
| `page.html`, `assemble.py` | The titles, as a HyperFrames page, and all that it needs |
| `verify.py` | Compares the film with the files of the game, measures its texts and its sound |
| `render.ps1` | Runs everything in order |

The music is one cue of the game, `mus_reveal_04`, played once from its first note to its last: no cut, no loop, no other
music over it. Its level only moves slowly, and the effects make room for it. The cuts of the film fall where its harmony
changes; moving one means listening to the cue again.

To put another music, replace `work/video/film/assets/music.wav` by a 36.5-second file, then run
`avt hyperframes render work/video/film -o work/video/film.mp4 --quality delivery --video-frame-format png`.

## What is checked

`verify.py`: the opening of the altar is the one of `open.hkx`, point by point; shots follow each other; no title crosses
a cut or meets another; the hint fits in its box; the music is a single take; loudness and peaks.

`scene.py --check` goes through every picture without computing it: textures and materials, the camera and the head of the
altar where `film.py` puts them, nothing too close to the camera, no large view outside the room, and the masks that a shot
has to show whole and in plain view.

## Needs

The build of the mod, .NET 10, Python 3.13 with Pillow, NumPy and fontTools, Blender 5.1 with an OptiX graphics card,
[PyNifly](https://github.com/BadDogSkyrim/PyNifly), FFmpeg and HyperFrames. The script finds the last four where the
local toolkits put them; `BLENDER` and `PYNIFLY` name other places.

## What differs from the game

This is a render, and the film says so: it shows the shapes and the pictures of the game under the lamps of its rooms, not
what the game itself draws. A few lamps are added, and the flames of the sconces are left out. The slow change from glass to
metal belongs to the film: in the game, one replaces the other at once. The head of the altar moves as in the game, which
opens it in silence and plays another music there; the stone heard in the film is that of a door of Labyrinthian.
