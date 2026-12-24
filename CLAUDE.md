# Dragon Priest Mask Placeholders — brief projet

Petit mod Skyrim SE sans SKSE (menu facultatif avec SkyUI) : dans le sanctuaire de Bromjunaar (Labyrinthian), chaque buste
dont le masque n'est pas posé le montre en verre ; l'examiner sans avoir le masque dit de quel prêtre-dragon il s'agit et
où le chercher. `DragonPriestMaskPlaceholders.esp` (ESL, seul master `Skyrim.esm`), préfixe `DPMP_`.

## Règles

- **Le buste reste au jeu.** Poser et reprendre un masque passent par le script du jeu, jamais par le nôtre : voir
  « Le clic » plus bas. `Verification/ScriptRules.cs` et `GlassVerifier.cs` le contrôlent.
- **Aucun record du jeu modifié.** Une cellule éditée annulerait la lumière et la musique d'un autre mod : nos verres
  naissent dans la cellule `DPMP_Room` et `DPMP_Sanctuary` les déplace sur les bustes.
- **FormIDs figés** (`Plugins/FormIds.cs`, ordre de `MaskCatalog.All`) : les sauvegardes les gardent. L'ordre des huit
  premiers est aussi le numéro (`myIndex`) que le jeu donne à chaque buste.
- **Aucun fichier du jeu dans git.** Les meshes en verre sont faits à la compilation depuis les archives du jeu :
  ignorés par git, livrés seulement dans l'archive de release.
- Bustes, prêtres, lieux, quêtes et directions des indices sont lus et contrôlés dans `Skyrim.esm`
  (`Game/SanctuaryReader.cs`). La phrase libre de chaque indice, elle, se vérifie à la main avant de changer.
- Hors du dépôt : lecture seule, sauf `deploy` dans le dossier du mod chez MO2, jamais activé d'office.
- Textes du mod, docs publiques et sources en anglais ; `README.fr.md` et sorties de l'outil en français.

## Le clic

Le script de chaque buste (`dunLabyrinthianMaskBustSCRIPT`, et `dunLabyrinthianUltraMaskBustSCRIPT` pour Konahrik) affiche
sa propriété `defaultLackTheItemMSG` quand le joueur n'a pas le masque. `DPMP_Sanctuary` met notre indice dans cette
propriété pendant que le joueur est dans le sanctuaire, et remet le message d'avant quand il part (celui du jeu si rien n'y était).

- Le jeu décide seul de ce que fait un clic : pas de deuxième boîte, pas de course avec le retrait de l'objet, rien
  d'intercepté. Le verre est un objet statique sans collision : le clic le traverse.
- Pire cas (mod retiré d'une partie sauvegardée dans le sanctuaire) : ce buste ne dit plus rien quand le masque manque.
  Poser et reprendre marchent toujours.
- L'Unofficial Patch remplace les deux scripts mais garde les noms des propriétés et leur sens.

## Pièges du jeu

- Les huit déclencheurs des bustes ne sont pas persistants : une propriété ne peut pas les tenir. `FindBust` les cherche
  cellule chargée, par leur FormID puis par leur base autour du buste. Les bustes eux-mêmes sont persistants.
- L'état des huit masques est dans le script du buste de Konahrik (`Mask01placed` à `Mask08placed`), écrit après
  l'animation. `hasBeenUnlocked` ne redevient jamais faux.
- Le buste de Konahrik est enfermé dans la tête de dragon de l'autel jusqu'à l'ouverture : son verre ne se montre
  qu'ensuite, et chaque indice rappelle donc que les huit masques réunis ouvrent l'autel.
- Le mesh d'un masque est presque plat : le visage est sur l'image. Les huit masques sont le même en huit métaux ; le verre
  prend l'image en acier, la seule sans couleur, et celle de Konahrik est teintée pour perdre son or.
- Au repos, le masque du jeu attend caché, un peu décalé ; l'animation le ramène à zéro. Le verre est à zéro.
- Le masque de Rahgot n'est pas dans sa tenue : un alias de *Siege on the Dragon Cult* le crée.
- `DPMP_Menu` ne se charge pas sans SkyUI : rien d'autre ne doit dépendre de lui. Les scripts de SkyUI ne sont que
  déclarés, dans `src/Papyrus/Stubs/` ; livrés, ils casseraient les menus de tous les mods.

## Commandes

```
dotnet run --project src/MaskPlaceholders -- build     # meshes, plugin et scripts dans dist/, puis verify
dotnet run --project src/MaskPlaceholders -- verify    # relit dist/
dotnet run --project src/MaskPlaceholders -- package   # archive de release dans artifacts/
dotnet run --project src/MaskPlaceholders -- deploy --mods <dossier mods de MO2>
dotnet test --solution DragonPriestMaskPlaceholders.slnx
```

## commit

Carte `chemin → scope` (Conventional Commits en français).

| Chemin | Scope |
|---|---|
| `src/Papyrus/` | `(scripts)` |
| `src/MaskPlaceholders/Masks/` | `(masques)` |
| `src/MaskPlaceholders/Meshes/` | `(meshes)` |
| `src/MaskPlaceholders/Plugins/`, `Game/` | `(plugin)` |
| reste de `src/MaskPlaceholders/` | `(outil)` |
| `tests/` | scope du code testé, sinon `test` |
| `dist/` | `build(dist)` |
| `README.md`, `README.fr.md` | `docs(readme)` |
| `docs/images/`, `tools/visuals/` | `(images)` |
| `docs/nexus/` | `docs(nexus)` |
| autres docs | `docs` |
| `.github/workflows/`, `.github/dependabot.yml` | `ci` |
| fichiers de build racine, `CLAUDE.md`, `.gitignore`, `.gitattributes` | `build` / `chore` |
