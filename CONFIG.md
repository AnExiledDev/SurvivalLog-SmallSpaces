# Small Spaces settings

Settings live in `BepInEx\config\com.dev.survivallog.smallspaces.cfg`, created the first time the game starts with the mod. Change them in game on the Mod Manager's Mods screen, where they take effect at once, or edit the file while the game is closed. Delete the file to get the defaults back.

On the Mod Manager's Mods screen (0.14.0 or newer), `Materials` and `Returns` show as item cards you pick from every item in the game, and the screen says when a piece cannot use a list.

## MiniFridge

The Mini Fridge.

| Setting | Default | What it does |
| --- | --- | --- |
| `StorageWidth` | `6` | How many slots wide its storage is. If you make it smaller, things that no longer fit move to a free spot or drop on the floor next to it the next time the save loads. Any value from `1` to `8`. |
| `StorageHeight` | `5` | How many slots high its storage is. If you make it smaller, things that no longer fit move to a free spot or drop on the floor next to it the next time the save loads. Any value from `1` to `7`. |
| `ColdRate` | `0.2` | How fast food spoils in it while it has power. Lower keeps food longer. `0.2` is a fifth of the normal speed, the same as the game's Fridge. Any value from `0.01` to `0.95`. |
| `PowerCost` | `1` | Power it draws all the time. The game's Fridge draws 2. Any value from `1` to `50`. |
| `Materials` | `20360:2, 20372:1, 20210:2, 20102:1` | What it takes to craft the piece, written as item id:count pairs split by commas. 20360 is Fine Sheet Metal, 20372 Electrical Wire, 20210 Electronic Components and 20102 Container. Up to 7 different items and up to 99 of each. A list the game cannot use (one it cannot read, an item that does not exist, a dye, or the same materials as another recipe) falls back to the default, with a line in `BepInEx\LogOutput.log` saying why. |
| `Returns` | blank | What the piece gives back when you take it down, written like `Materials`. Left blank, it gives back the share of its materials set by `ReturnPercent`. `none` gives nothing back. A list gives back exactly what it names, and it can name any item in the game. Up to 7 different items and up to 99 of each. A list the game cannot use gives back the `ReturnPercent` share instead, with a line in `BepInEx\LogOutput.log` saying why. |
| `CraftLevel` | `3` | The Production level you need to craft it. Its recipe shows at the workbench once you reach it. Any value from `2` to `5`. |
| `ShopPrice` | `30` | What the furniture shops ask for it before the disaster. Any value from `0` to `9999`. |
| `ShopStock` | `2` | How many each furniture shop has for sale before the disaster. `0` takes it off the shelves. If a shop already has more than this, its stock drops to this number. Pieces you already bought stay yours. Any value from `0` to `20`. |

## Armchair

The Armchair.

| Setting | Default | What it does |
| --- | --- | --- |
| `NapStamina` | `6` | How much Stamina a nap in it gives, counted each half hour. The game's sofas give 6. Any value from `0` to `100`. |
| `RestMorale` | `3` | How much Morale you get for resting in it until the time runs out. `0` gives none. Any value from `0` to `100`. |
| `Materials` | `20106:2, 20005:3, 20003:2, 20101:2` | What it takes to craft the piece, written as item id:count pairs split by commas. 20106 is Wooden Plank, 20005 Wood Chips, 20003 Waste Plastic and 20101 Cardboard. Up to 7 different items and up to 99 of each. A list the game cannot use (one it cannot read, an item that does not exist, a dye, or the same materials as another recipe) falls back to the default, with a line in `BepInEx\LogOutput.log` saying why. |
| `Returns` | blank | What the piece gives back when you take it down, written like `Materials`. Left blank, it gives back the share of its materials set by `ReturnPercent`. `none` gives nothing back. A list gives back exactly what it names, and it can name any item in the game. Up to 7 different items and up to 99 of each. A list the game cannot use gives back the `ReturnPercent` share instead, with a line in `BepInEx\LogOutput.log` saying why. |
| `CraftLevel` | `2` | The Production level you need to craft it. Its recipe shows at the workbench once you reach it. Any value from `2` to `5`. |
| `ShopPrice` | `15` | What the furniture shops ask for it before the disaster. Any value from `0` to `9999`. |
| `ShopStock` | `2` | How many each furniture shop has for sale before the disaster. `0` takes it off the shelves. If a shop already has more than this, its stock drops to this number. Pieces you already bought stay yours. Any value from `0` to `20`. |

## SlimWasher

The Slim Washing Machine.

| Setting | Default | What it does |
| --- | --- | --- |
| `PowerCost` | `2` | Power it draws while it washes. The rest of the time it draws nothing. The game's Washing Machine draws 2. Any value from `1` to `50`. |
| `Materials` | `20360:2, 20210:2, 20103:1, 20372:1` | What it takes to craft the piece, written as item id:count pairs split by commas. 20360 is Fine Sheet Metal, 20210 Electronic Components, 20103 Plastic Sheet and 20372 Electrical Wire. Up to 7 different items and up to 99 of each. A list the game cannot use (one it cannot read, an item that does not exist, a dye, or the same materials as another recipe) falls back to the default, with a line in `BepInEx\LogOutput.log` saying why. |
| `Returns` | blank | What the piece gives back when you take it down, written like `Materials`. Left blank, it gives back the share of its materials set by `ReturnPercent`. `none` gives nothing back. A list gives back exactly what it names, and it can name any item in the game. Up to 7 different items and up to 99 of each. A list the game cannot use gives back the `ReturnPercent` share instead, with a line in `BepInEx\LogOutput.log` saying why. |
| `CraftLevel` | `3` | The Production level you need to craft it. Its recipe shows at the workbench once you reach it. Any value from `2` to `5`. |
| `ShopPrice` | `40` | What the furniture shops ask for it before the disaster. Any value from `0` to `9999`. |
| `ShopStock` | `2` | How many each furniture shop has for sale before the disaster. `0` takes it off the shelves. If a shop already has more than this, its stock drops to this number. Pieces you already bought stay yours. Any value from `0` to `20`. |

## CornerShelf

The Corner Shelf.

| Setting | Default | What it does |
| --- | --- | --- |
| `RightCorner` | `false` | Off, corner shelves fit a corner on their left. On, they turn to fit a corner on their right. This changes every corner shelf in your home, including the ones already placed. |
| `StorageWidth` | `6` | How many slots wide its storage is. If you make it smaller, things that no longer fit move to a free spot or drop on the floor next to it the next time the save loads. Any value from `1` to `8`. |
| `StorageHeight` | `10` | How many slots high its storage is. If you make it smaller, things that no longer fit move to a free spot or drop on the floor next to it the next time the save loads. Any value from `1` to `10`. |
| `Materials` | `20106:3, 20376:2, 20362:1` | What it takes to craft the piece, written as item id:count pairs split by commas. 20106 is Wooden Plank, 20376 Wood Strip and 20362 Iron Parts. Up to 7 different items and up to 99 of each. A list the game cannot use (one it cannot read, an item that does not exist, a dye, or the same materials as another recipe) falls back to the default, with a line in `BepInEx\LogOutput.log` saying why. |
| `Returns` | blank | What the piece gives back when you take it down, written like `Materials`. Left blank, it gives back the share of its materials set by `ReturnPercent`. `none` gives nothing back. A list gives back exactly what it names, and it can name any item in the game. Up to 7 different items and up to 99 of each. A list the game cannot use gives back the `ReturnPercent` share instead, with a line in `BepInEx\LogOutput.log` saying why. |
| `CraftLevel` | `2` | The Production level you need to craft it. Its recipe shows at the workbench once you reach it. Any value from `2` to `5`. |
| `ShopPrice` | `25` | What the furniture shops ask for it before the disaster. Any value from `0` to `9999`. |
| `ShopStock` | `2` | How many each furniture shop has for sale before the disaster. `0` takes it off the shelves. If a shop already has more than this, its stock drops to this number. Pieces you already bought stay yours. Any value from `0` to `20`. |

## WallCabinet

The Wall Cabinet.

| Setting | Default | What it does |
| --- | --- | --- |
| `StorageWidth` | `6` | How many slots wide its storage is. If you make it smaller, things that no longer fit move to a free spot or drop on the floor next to it the next time the save loads. Any value from `1` to `8`. |
| `StorageHeight` | `4` | How many slots high its storage is. If you make it smaller, things that no longer fit move to a free spot or drop on the floor next to it the next time the save loads. Any value from `1` to `10`. |
| `Materials` | `20106:2, 20376:1, 20362:1` | What it takes to craft the piece, written as item id:count pairs split by commas. 20106 is Wooden Plank, 20376 Wood Strip and 20362 Iron Parts. Up to 7 different items and up to 99 of each. A list the game cannot use (one it cannot read, an item that does not exist, a dye, or the same materials as another recipe) falls back to the default, with a line in `BepInEx\LogOutput.log` saying why. |
| `Returns` | blank | What the piece gives back when you take it down, written like `Materials`. Left blank, it gives back the share of its materials set by `ReturnPercent`. `none` gives nothing back. A list gives back exactly what it names, and it can name any item in the game. Up to 7 different items and up to 99 of each. A list the game cannot use gives back the `ReturnPercent` share instead, with a line in `BepInEx\LogOutput.log` saying why. |
| `CraftLevel` | `2` | The Production level you need to craft it. Its recipe shows at the workbench once you reach it. Any value from `2` to `5`. |
| `ShopPrice` | `20` | What the furniture shops ask for it before the disaster. Any value from `0` to `9999`. |
| `ShopStock` | `2` | How many each furniture shop has for sale before the disaster. `0` takes it off the shelves. If a shop already has more than this, its stock drops to this number. Pieces you already bought stay yours. Any value from `0` to `20`. |

## Dismantle

| Setting | Default | What it does |
| --- | --- | --- |
| `ReturnPercent` | `50` | How much of its materials a piece gives back when you take it down, as a percent of its recipe. `50` is about half, like other furniture in the game. `0` gives nothing back and `100` gives back everything. The total is rounded down, but it is always at least one item unless this is `0`. A piece whose `Returns` is filled in gives back that list instead. Any value from `0` to `100`. |

## Uninstall

| Setting | Default | What it does |
| --- | --- | --- |
| `UninstallPrep` | `false` | Turn this on before you remove the mod, then load your save. Every package from this mod, in bags, in storage, on the floor and anywhere else in the save, becomes the package of a piece the game has without the mod: a Fridge, a Sofa, a Washing Machine or a Medium Storage Rack. The shops also stop selling the pieces. Pieces you have placed or packed up are always saved that way, so they are already safe. Then save the game, quit, and remove `SmallSpaces.dll`. `BepInEx\LogOutput.log` says what was changed. Turning it off again does not change the packages back. |
