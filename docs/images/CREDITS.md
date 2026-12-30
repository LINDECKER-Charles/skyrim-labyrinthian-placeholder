# Image credits

The images of this folder are **renders, not in-game screenshots**. [`tools/visuals/`](../../tools/visuals/README.md)
reads an installed copy of **The Elder Scrolls V: Skyrim Special Edition** on the maintainer's machine, assembles
Bromjunaar Sanctuary in Blender at the positions of `Skyrim.esm`, adds the glass masks of the built mod, and lays the
titles over the view. Each image says so in a corner.

The meshes and the textures of the game belong to Bethesda Game Studios. No file of the game is in this repository, not
even in converted form: the tools copy what they need into the git-ignored `work/` folder, and only the rendered images
are versioned. The archive of the mod contains none of these images.

| File | Size | Content |
|---|---|---|
| `banner.jpg` | 1280x400 | the altar, title of the mod |
| `nexus-cover.jpg` | 1920x1080 | the altar, title of the mod |
| `nexus-header.jpg` | 1300x372 | the altar, without a title: Nexus writes the name of the mod over it |
| `altar-missing.jpg` | 1920x1080 | the eight glass masks, the altar shut |
| `hint.jpg` | 1920x1080 | the message of the bust of Volsung, with the text of the plugin |
| `altar-progress.jpg` | 1920x1080 | four masks placed, the others in glass |
| `whose.jpg` | 1920x1080 | the nine busts in glass, with the names and places of their hints |
| `altar-full.jpg` | 1920x1080 | the nine masks placed, the altar open |
| `menu.jpg` | 1920x1080 | the settings page, with the text of its script and the default setting |
| `emblem-mask.png` | 900x900 | the mark of the mod |

**What differs from the game.** The renderer is Blender's Cycles, not the engine of the game: light bounces, materials
are approximated, a few fill lights are added, and the beams of dust are left out. The message box of `hint.jpg` and the
settings page of `menu.jpg` are drawn, not captured. `whose.jpg` shows the altar open with every mask in glass, to show
the nine busts at once: in game, the eight masks have to be in place for it to open.

The mark on the images, a mask in gold, is rendered in Blender without any file of the game, by [`emblem.py`](https://github.com/LINDECKER-Charles/skyrim-placeholder/blob/main/tools/visuals/emblem.py)
of Skyrim Placeholders. `compose.py` lays it on the views.
