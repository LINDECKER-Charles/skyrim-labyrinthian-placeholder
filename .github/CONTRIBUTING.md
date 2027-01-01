# Contributing

Bug reports, compatibility reports and pull requests are welcome. Report a bug with the
[issue template](https://github.com/LINDECKER-Charles/skyrim-labyrinthian-placeholder/issues/new/choose).

## Ground rules

- **The busts belong to the game.** It alone takes a mask, gives it back and plays the animations. Our scripts read the
  state of the altar and change one thing: the message a bust shows when the player lacks its mask. `verify` refuses a
  script that does more, and a glass mesh with a collision.
- **No game file, ever.** The glass meshes are made on your machine from the archives of your own game. They are
  git-ignored, and only the release archive holds them.
- **No edit of a record of the game.** The glass starts in a room of its own and `DPMP_Sanctuary` moves it to the busts,
  so that the light, the music and the furniture of other mods stay as they are.
- **FormIDs never move.** Saves keep them, and they follow the order of `MaskCatalog.All`.
- **A hint is checked.** The build reads the priest, his place, his quest and the map in `Skyrim.esm`, and stops if the
  text of `MaskCatalog` says otherwise.
- No SKSE. The menu needs SkyUI, and nothing else in the mod may need the menu.
- Scripts of other mods are declared in `src/Papyrus/Stubs`, for the compiler only. They never go to `dist/`: a copy of
  ours would replace the real script.
- Security issues are reported privately: see [SECURITY.md](../SECURITY.md).

## Build and test

Tests need the .NET SDK of `global.json`, and nothing else:

```
dotnet test --solution DragonPriestMaskPlaceholders.slnx
```

Building the mod also needs Skyrim Special Edition and the Creation Kit (Papyrus compiler and `Data\Scripts.zip`):

```
dotnet run --project src/MaskPlaceholders -- <verb> [--game <folder>] [--mods <folder>]
```

| Verb | Effect |
|---|---|
| `build` | Read the altar in `Skyrim.esm`, make the glass meshes, the plugin and the scripts in `dist/`, then verify. |
| `verify` | Check `dist/` again. Writes nothing. |
| `package` | Verify, then write `artifacts/DragonPriestMaskPlaceholders-<version>.zip` and `SHA256SUMS.txt`. |
| `deploy` | Verify, then copy `dist/` to the mods folder of Mod Organizer 2. Never enables the mod. |
| `version` | Print the version. |

Without `--game` and `--mods`, the folders come from the global instance of Mod Organizer 2.

## Commits and branches

[Conventional Commits](https://www.conventionalcommits.org/) in French: `type(scope): description`, infinitive, lower
case, no final period, 72 characters at most, one coherent change per commit. Branches are named
`type/short-description`, start from `main` and come back by pull request.

| Path | Scope |
|---|---|
| `src/Papyrus/` | `scripts` |
| `src/MaskPlaceholders/Masks/` | `masques` |
| `src/MaskPlaceholders/Meshes/` | `meshes` |
| `src/MaskPlaceholders/Plugins/`, `Game/` | `plugin` |
| the rest of `src/MaskPlaceholders/` | `outil` |
| `docs/images/`, `tools/visuals/` | `images` |
| `README.md`, `README.fr.md` | `readme` |

## Releases

The version has one source, `ModVersion.Current`. A release is made on a machine that has the game:

1. Change `ModVersion.Current`, date the section of `.github/CHANGELOG.md`, run `build` and commit `dist/`.
2. Merge to `main`, then run `package` there.
3. `gh release create v<version> artifacts/DragonPriestMaskPlaceholders-<version>.zip artifacts/SHA256SUMS.txt`.
