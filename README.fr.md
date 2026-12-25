![Dragon Priest Mask Placeholders](docs/images/banner.jpg)

# Dragon Priest Mask Placeholders

[English](README.md) | **Français**

[![CI](https://github.com/LINDECKER-Charles/skyrim-labyrinthian-placeholder/actions/workflows/ci.yml/badge.svg)](https://github.com/LINDECKER-Charles/skyrim-labyrinthian-placeholder/actions/workflows/ci.yml)
[![CodeQL](https://github.com/LINDECKER-Charles/skyrim-labyrinthian-placeholder/actions/workflows/codeql.yml/badge.svg)](https://github.com/LINDECKER-Charles/skyrim-labyrinthian-placeholder/actions/workflows/codeql.yml)
[![Licence : GPL-3.0-or-later](https://img.shields.io/badge/license-GPL--3.0--or--later-blue.svg)](LICENSE)

Un petit mod pour Skyrim Special Edition. Le Wooden Mask de Labyrinthian vous emmène dans le sanctuaire de
Bromjunaar, où neuf bustes attendent les masques des prêtres-dragons. Ce mod montre chaque masque manquant en verre
transparent sur son buste.

- **Voir ce qui manque.** Un masque en verre attend sur chaque buste. Il disparaît quand vous posez le vrai.
- **Savoir où chercher.** Examinez un buste sans avoir son masque : il dit de qui il s'agit et donne un petit indice, sans
  raconter l'histoire.
- **Reprendre ses masques quand on veut.** Ils se posent et se reprennent comme dans le jeu de base. Reprenez-en un, et son
  verre revient.

SKSE n'est pas nécessaire, pas de nouvelle quête dans le journal. Le plugin est léger (ESL) et ne modifie aucun record du
jeu. Les textes du mod sont en anglais.

![L'autel au départ, avec huit masques en verre](docs/images/altar-missing.jpg)

| Examiner un buste | Quelques prêtres plus tard |
|---|---|
| ![Le message d'un buste : nom, lieu et indice](docs/images/hint.jpg) | ![Une partie des masques en place, les autres en verre](docs/images/altar-progress.jpg) |

| À qui est-il ? | Tous réunis |
|---|---|
| ![Chaque buste, son prêtre et son lieu](docs/images/whose.jpg) | ![L'autel ouvert, avec les neuf masques](docs/images/altar-full.jpg) |

*Rendus faits dans Blender à partir des fichiers du jeu, pas des captures en jeu
([crédits](docs/images/CREDITS.md)).*

## Les neuf masques

Les noms sont ceux de la version anglaise du jeu.

| Buste | Ce que dit l'indice |
|---|---|
| Volsung, Vokun, Otar, Krosis | Le lieu, sa direction depuis une ville, et où repose le prêtre |
| Rahgot, Hevnoraak | La même chose, avec la quête du lieu |
| Morokei | *The Staff of Magnus*, la quête qui ouvre Labyrinthian |
| Nahkriin | *The World-Eater's Eyrie*. On n'y va qu'une fois : l'indice prévient de ne pas repartir sans le masque. |
| Konahrik | Il est dans la tête de l'autel, qui s'ouvre quand les huit autres sont en place ensemble |

Konahrik reste caché jusqu'à l'ouverture de l'autel, comme dans le jeu de base. Ensuite, son verre se montre quand vous
reprenez son masque. Un masque déjà apporté à l'autel n'a plus besoin d'indice : une fois l'autel ouvert, les bustes disent
seulement que leur place est gardée.

## Installation

Téléchargez l'archive depuis les [releases](https://github.com/LINDECKER-Charles/skyrim-labyrinthian-placeholder/releases/latest)
et installez-la avec votre gestionnaire de mods. Il ne faut que Skyrim Special Edition, 1.5.97 ou plus récent. La place
dans l'ordre de chargement n'a pas d'importance.
[SkyUI](https://www.nexusmods.com/skyrimspecialedition/mods/12604) ajoute la page de réglages, et reste facultatif.

MO2 et Vortex ouvrent un petit installeur avec la bannière du mod et une seule option *Thanks*, cochée et verrouillée :
rien à choisir, il suffit de valider.

Le mod s'ajoute à une partie en cours : l'autel montre tout de suite son état réel.

## Réglages

Avec SkyUI, ouvrez la configuration des mods, puis *Dragon Priest Masks*. Sans lui, tapez la commande dans la console. Le
choix est gardé dans la sauvegarde.

| Réglage | Par défaut | Console |
|---|---|---|
| **Show the hints** (montrer les indices). Désactivé, un buste dit seulement que l'objet vous manque, comme dans le jeu de base. | Activé | `set DPMP_ShowHints to 0` (ou `1`) |

![La page de réglages : indices activés](docs/images/menu.jpg)

## Compatibilité

- **Refontes du sanctuaire :** le plugin ne touche pas à la cellule, donc leur lumière, leur musique et leurs meubles
  restent. Si l'une d'elles déplace les bustes du jeu de base, le verre suit.
- **Mods qui ajoutent des masques ou des bustes :** les leurs restent tels quels. Ce mod ne connaît que les neuf du jeu de
  base.
- **Remplacements de meshes et de textures :** un masque posé utilise votre version. Le verre garde la forme du jeu de
  base, avec le visage de vos textures en acier et en or. Les huit masques ont la même forme, donc le même verre.
- **Unofficial Skyrim Special Edition Patch :** fonctionne avec ou sans.

## Désinstallation

Sortez du sanctuaire en retirant le Wooden Mask, sauvegardez, puis retirez le mod. Les masques et l'autel restent tels quels. Si la dernière
sauvegarde a été faite dans le sanctuaire, un buste peut ne rien dire quand son masque vous manque ; poser et reprendre
marchent toujours.

## Le construire soi-même

Le plugin et les meshes sont faits par un outil C# à partir de votre propre copie du jeu : voir
[CONTRIBUTING](.github/CONTRIBUTING.md) (en anglais). Le dépôt ne contient aucun fichier du jeu.

## Licence

[GPL-3.0-or-later](LICENSE) pour le plugin, les scripts et l'outil. Les masques en verre de la release dérivent des meshes
de Skyrim, qui appartiennent à Bethesda Softworks.
