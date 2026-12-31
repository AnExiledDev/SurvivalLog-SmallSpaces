# Small Spaces

Adds five pieces of furniture to Survival Log for the small spots in your home. They look like a set.

- **Mini Fridge**: a waist-high fridge that keeps food cold.
- **Armchair**: a sofa for one that you can nap or rest in.
- **Slim Washing Machine**: washes clothes like the normal one.
- **Corner Shelf**: a tall shelf with storage that stands in a corner.
- **Wall Cabinet**: a cabinet with storage that hangs on the wall.

The Wall Cabinet goes on a wall spot. The other four go on small spots, where a Nightstand goes. Each piece has its own model and icon. You can craft one in any of the game's 8 colors, or dye it later like other furniture.

## What each piece does

These are the default settings, and you can change every number.

| Piece | Storage | Power | Good to know |
| --- | --- | --- | --- |
| Mini Fridge | 6 x 5 | 1, all the time | Food lasts as long as it does in a Fridge. A Fridge holds 8 x 7 and draws 2 power |
| Armchair | | | A nap gives as much Stamina as one on a Sofa. A full rest gives 3 Morale |
| Slim Washing Machine | | 2, only while it washes | Washes like the game's Washing Machine |
| Corner Shelf | 6 x 10 | | Fits a corner on its left. A setting turns it for a corner on its right |
| Wall Cabinet | 6 x 4 | | |

- The Mini Fridge's door opens and a light comes on inside while you look in it. The door closes when you are done.
- The Slim Washing Machine's drum turns while it washes.
- The `RightCorner` setting turns every corner shelf in your home, so you can't have one of each.

## Getting them

- **Craft them** at the workbench. Each recipe shows once you reach its Production level.
- **Buy them** before the disaster in the furniture shops.

| Piece | Production level | Materials | Shop price | In each shop |
| --- | --- | --- | --- | --- |
| Mini Fridge | 3 | 2 Fine Sheet Metal, 1 Electrical Wire, 2 Electronic Components, 1 Container | 30 | 2 |
| Armchair | 2 | 2 Wooden Plank, 3 Wood Chips, 2 Waste Plastic, 2 Cardboard | 15 | 2 |
| Slim Washing Machine | 3 | 2 Fine Sheet Metal, 2 Electronic Components, 1 Plastic Sheet, 1 Electrical Wire | 40 | 2 |
| Corner Shelf | 2 | 3 Wooden Plank, 2 Wood Strip, 1 Iron Parts | 25 | 2 |
| Wall Cabinet | 2 | 2 Wooden Plank, 1 Wood Strip, 1 Iron Parts | 20 | 2 |

These are the defaults, and you can change all of them. Taking a piece down gives back about half of its materials by default.

**Test buttons**: with Cheat Menu installed, its Mod tests tab gets two buttons. **Show pieces** lists the numbers each piece is using. **Unlock all recipes now** unlocks all five recipes right away.

## Settings

Settings live in `BepInEx\config\com.dev.survivallog.smallspaces.cfg`, created the first time the game starts with the mod. Change them in game on the Mod Manager's Mods screen, or edit the file while the game is closed. See [CONFIG.md](CONFIG.md) for every setting.

## Save safety

The game saves each piece as furniture it already has, and the mod turns it back when the save loads. Without the mod, the save still loads and your pieces become these:

| Piece | Without the mod |
| --- | --- |
| Mini Fridge | Fridge |
| Armchair | Sofa |
| Slim Washing Machine | Washing Machine |
| Corner Shelf | Medium Storage Rack |
| Wall Cabinet | Medium Storage Rack |

These are bigger than the pieces they replace, so they can stick out of a small spot, and the rack from a Wall Cabinet stays on the wall. Pack them up and place them somewhere else.

## Uninstall

A package from this mod in a bag or in storage would be lost without the mod, so do this first:

1. Turn on `UninstallPrep` (on the Mods screen, or in the config file while the game is closed).
2. Load your save. Every package from this mod, wherever it is, becomes the package of the furniture in the table above, and the shops stop selling the pieces. `BepInEx\LogOutput.log` says what was changed.
3. Save the game. Do steps 2 and 3 for each save you want to keep, then quit.

Then delete `SmallSpaces.dll` from the `BepInEx\plugins` folder. To remove its settings too, also delete `com.dev.survivallog.smallspaces.cfg` from `BepInEx\config`.

All five pieces have a Christmas look. It works like the Christmas looks in the game: pick it in the Renovation tab of Planning Mode. You need the game's free Christmas DLC, Survival Log: Christmas at World's End, and to claim its Christmas Furniture Skins in your save.

The mod comes in English, Chinese, Korean, Japanese, Russian, French and Spanish. Korean, Japanese, Russian, French and Spanish are machine translations. The furniture's names and descriptions follow the game's language pack. The game has no French pack, so French covers only the mod's settings, once you pick it in Exiled's Toolkit's `Language` setting.

## Requirements

- Survival Log 1.3.25706.
- BepInEx for Survival Log.
- [Exiled's Toolkit](https://github.com/AnExiledDev/SurvivalLog-ExiledToolkit) 0.55.0 or newer. Small Spaces does not load without it. It applies settings changed on the Mod Manager's Mods screen without a restart.
- Optional: [Mod Manager](https://www.nexusmods.com/survivallog/mods/73). With it, you can change every setting in game on its Mods screen and see what each one does, without opening the config file. Each piece's materials and what it gives back when taken down show as item cards with the item's picture and name: pick an item from a list and set how many, with no item ids to look up.

## Install

1. Install the [BepInEx Pack for Survival Log](https://www.nexusmods.com/survivallog/mods/12) (if no other mods were installed before, start the game once so BepInEx finishes setup, then quit).
2. Install Exiled's Toolkit. Download `ExiledToolkit-x.y.z.zip` from [its latest release](https://github.com/AnExiledDev/SurvivalLog-ExiledToolkit/releases/latest) or from [Nexus Mods](https://www.nexusmods.com/survivallog/mods/61), and extract it into the game folder (the folder with `SurvivalLog.exe`).
3. Download `SmallSpaces-x.y.z.zip` from the [latest release](https://github.com/AnExiledDev/SurvivalLog-SmallSpaces/releases/latest) and extract it into the game folder too. It puts `SmallSpaces.dll` in `BepInEx/plugins`.

## Configuration

See [CONFIG.md](CONFIG.md).

## Feedback and bug reports

Found a bug, have an idea, or something feels off? Come say hi in the [unofficial modding Discord for Survival Log](https://discord.gg/pDrQtqbZgb). When reporting a bug, attach `BepInEx\LogOutput.log`.

To reach me directly, message `exiled.dev` on Discord. You can find me in the [unofficial modding Discord](https://discord.gg/pDrQtqbZgb) and the [official Survival Log Discord](https://discord.gg/MZGg4gQAUe). I'm also on X as [@AnExiledDev](https://x.com/AnExiledDev).

## License

MIT
