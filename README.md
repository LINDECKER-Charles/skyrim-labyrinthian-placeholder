![Dragon Priest Mask Placeholders](docs/images/banner.jpg)

# Dragon Priest Mask Placeholders

**English** | [Français](README.fr.md)

[![CI](https://github.com/LINDECKER-Charles/skyrim-labyrinthian-placeholder/actions/workflows/ci.yml/badge.svg)](https://github.com/LINDECKER-Charles/skyrim-labyrinthian-placeholder/actions/workflows/ci.yml)
[![CodeQL](https://github.com/LINDECKER-Charles/skyrim-labyrinthian-placeholder/actions/workflows/codeql.yml/badge.svg)](https://github.com/LINDECKER-Charles/skyrim-labyrinthian-placeholder/actions/workflows/codeql.yml)
[![License: GPL-3.0-or-later](https://img.shields.io/badge/license-GPL--3.0--or--later-blue.svg)](LICENSE)

A small mod for Skyrim Special Edition. The Wooden Mask of Labyrinthian takes you to Bromjunaar Sanctuary,
where nine busts wait for the masks of the dragon priests. This mod shows each missing mask as see-through glass on its
bust.

- **See what is missing.** A glass mask waits on each bust. It leaves when you place the real one.
- **Know where to look.** Examine a bust without its mask: it tells whose it is, and gives a small hint, without telling
  the story.
- **Take them back when you like.** Masks are placed and taken as in the base game. Take one, and its glass comes back.

No SKSE needed, no new quest in your journal. The plugin is light (ESL) and edits no record of the game.

![The altar at the start, with eight glass masks](docs/images/altar-missing.jpg)

| Examining a bust | A few priests later |
|---|---|
| ![The message of a bust: name, place and hint](docs/images/hint.jpg) | ![Some masks in place, the others in glass](docs/images/altar-progress.jpg) |

| Whose is it? | All of them, together |
|---|---|
| ![Each bust, its priest and his place](docs/images/whose.jpg) | ![The altar open, with the nine masks](docs/images/altar-full.jpg) |

*Renders made in Blender from the files of the game, not in-game screenshots
([credits](docs/images/CREDITS.md)).*

## The nine masks

| Bust | What the hint says |
|---|---|
| Volsung, Vokun, Otar, Krosis | The place, which side of a town it is on, and where the priest rests |
| Rahgot, Hevnoraak | The same, with the quest of the place |
| Morokei | *The Staff of Magnus*, the quest that opens Labyrinthian |
| Nahkriin | *The World-Eater's Eyrie*. You go there only once: the hint warns you not to leave without the mask. |
| Konahrik | He is inside the head of the altar, which opens once the other eight are in place together |

Konahrik stays hidden until the altar opens, as in the base game. After that, his glass shows when you take his mask. A
mask that you have already brought to the altar no longer needs a hint: once it has opened, the busts only tell that their
place is kept.

## Installation

Download the archive from the [releases](https://github.com/LINDECKER-Charles/skyrim-labyrinthian-placeholder/releases/latest)
and install it with your mod manager. Its only requirement is Skyrim Special Edition, 1.5.97 or later.
[SkyUI](https://www.nexusmods.com/skyrimspecialedition/mods/12604) adds the settings page, and is optional.
The place of the mod in the load order does not matter.

MO2 and Vortex open a small installer with the banner of the mod and a single *Thanks* option, ticked and locked: there is
nothing to choose, just confirm.

You can add it to a save in progress: the altar shows its real state at once.

## Settings

With SkyUI, open *Mod Configuration*, *Dragon Priest Masks*. Without it, type the command in the console. The choice is
kept in your save.

| Setting | Default | Console |
|---|---|---|
| **Show the hints.** Off, a bust only tells that you lack the item, as in the base game. | On | `set DPMP_ShowHints to 0` (or `1`) |

![The settings page: hints on](docs/images/menu.jpg)

## Compatibility

- **Overhauls of the sanctuary:** the plugin does not touch the cell, so their light, music and furniture stay. If one
  moves the busts of the base game, the glass follows.
- **Mods that add masks or busts:** theirs stay as they are. This mod only knows the nine of the base game.
- **Mesh and texture replacers:** a placed mask uses yours. The glass keeps the shape of the base game, with the face of
  your steel and golden textures. The eight masks share one shape, so their glass looks the same.
- **Unofficial Skyrim Special Edition Patch:** works with it and without it.

## Uninstalling

Leave the sanctuary by taking the Wooden Mask off, save, then remove the mod. Masks and altar stay as they are. If the last save was made inside the
sanctuary, a bust may say nothing when you lack its mask; placing and taking still work.

## Building it yourself

The plugin and the meshes are made by a C# tool from your own copy of the game: see
[CONTRIBUTING](.github/CONTRIBUTING.md). The repository holds no game file.

## License

[GPL-3.0-or-later](LICENSE) for the plugin, the scripts and the tool. The glass meshes of the release derive from those
of Skyrim, which belong to Bethesda Softworks.
