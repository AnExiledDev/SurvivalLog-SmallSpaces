using ExiledToolkit.Kit;

namespace SmallSpaces.Core;

/// <summary>Every line the mod shows a player, in English and Chinese.</summary>
public static class Texts
{
    /// <summary>A piece's package. {0} is the piece's name.</summary>
    public static readonly Phrase Package = new("{0} Package", "{0}包裹");

    /// <summary>A coloured package. {0} is the dye's colour, {1} the piece's name.</summary>
    public static readonly Phrase DyedPackage = new("{0} {1} Package", "{0}{1}包裹");

    // The unpack lines of every package, plain or coloured. {0} is the package's name.
    public static readonly Phrase Unpack = new("Unpack {0}", "拆封 {0}");
    public static readonly Phrase Unpacking = new("Unpacking {0}...", "拆封 {0}中…");

    public static class MiniFridge
    {
        public static readonly Phrase Name = new("Mini Fridge", "迷你冰箱");

        public static readonly Phrase Description = new(
            "A waist-high fridge that fits a small spot. Keeps food cold as long as there is power.",
            "齐腰高的小冰箱，小型位置就能放下。通电时可以冷藏食物。");
    }

    public static class Armchair
    {
        public static readonly Phrase Name = new("Armchair", "单人沙发");

        public static readonly Phrase Description = new(
            "A soft chair for one. Sit down for a rest, or take a nap in it.",
            "柔软的单人沙发，可以坐下休息，也可以打个盹。");

        // What the Rest button's action is called while it runs.
        public static readonly Phrase Rest = new("Rest in the armchair", "在单人沙发上休息");
        public static readonly Phrase Resting = new("Resting in the armchair...", "在单人沙发上休息中…");
    }

    public static class SlimWasher
    {
        public static readonly Phrase Name = new("Slim Washing Machine", "窄身洗衣机");

        public static readonly Phrase Description = new(
            "A narrow washing machine for a small spot. Needs power to wash clothes.",
            "机身窄小的洗衣机，小型位置就能放下。通电后可以清洗脏衣服。");
    }

    public static class CornerShelf
    {
        public static readonly Phrase Name = new("Corner Shelf", "墙角置物架");

        public static readonly Phrase Description = new(
            "A tall wooden shelf that stands in a corner. The top is open, and a sliding door covers the bottom.",
            "立在墙角的高木架，上面是开放层板，下面有一扇推拉门。");
    }

    public static class WallCabinet
    {
        public static readonly Phrase Name = new("Wall Cabinet", "吊柜");

        public static readonly Phrase Description = new(
            "A wooden cabinet that hangs on the wall, with two doors and storage inside.",
            "挂在墙上的双门木柜，里面可以放东西。");
    }

    /// <summary>The game's eight dye colours, as its coloured packages name them.</summary>
    public static class DyeColours
    {
        public static readonly Phrase SageGreen = new("Sage Green", "鼠尾草绿");
        public static readonly Phrase Terracotta = new("Terracotta", "陶土橙");
        public static readonly Phrase CreamYellow = new("Cream Yellow", "奶油黄");
        public static readonly Phrase DuskBlue = new("Dusk Blue", "暮蓝");
        public static readonly Phrase CherryBlossom = new("Cherry Blossom", "樱花粉");
        public static readonly Phrase OatWhite = new("Oat White", "燕麦白");
        public static readonly Phrase MistPurple = new("Mist Purple", "雾紫");
        public static readonly Phrase OchreRed = new("Ochre Red", "赭红");
    }

    /// <summary>Why a list of item id:count pairs cannot be read. Each fills a slot in a line below.</summary>
    public static class ListProblems
    {
        public static readonly Phrase Empty = new("it lists no materials", "清单里没有材料");

        /// <summary>{0} is the pair as written.</summary>
        public static readonly Phrase NotAPair = new("'{0}' is not written as item id:count", "「{0}」没有写成「物品编号:数量」");

        /// <summary>{0} is the pair as written, {1} the most of one material.</summary>
        public static readonly Phrase OutOfRange = new("'{0}' needs an item id above 0 and a count from 1 to {1}", "「{0}」的物品编号要大于 0，数量要在 1 到 {1} 之间");

        /// <summary>{0} is the item id, {1} how many the list has in all, {2} the most of one material.</summary>
        public static readonly Phrase TooManyOfOne = new("item {0} is listed {1} times, more than {2}", "物品 {0} 一共列了 {1} 个，超过了 {2} 个");

        /// <summary>{0} is how many different materials the list has, {1} the most a recipe can show.</summary>
        public static readonly Phrase TooManyKinds = new("it lists {0} different materials, more than the {1} a recipe can show", "清单里有 {0} 种材料，超过了配方能显示的 {1} 种");
    }

    /// <summary>Mod Manager's notes on a piece's Materials setting when the piece can't use the list.</summary>
    public static class MaterialsNotes
    {
        public static readonly Phrase Empty = new("The list is empty, so this piece keeps its default materials.", "材料清单是空的，这件家具会改用默认材料。");

        /// <summary>{0} is why, from <see cref="ListProblems"/>.</summary>
        public static readonly Phrase Unreadable = new("The list cannot be read ({0}), so this piece keeps its default materials.", "这份清单无法读取（{0}），这件家具会改用默认材料。");

        /// <summary>{0} is the item id.</summary>
        public static readonly Phrase NoSuchItem = new("The game has no item {0}, so this piece keeps its default materials.", "游戏里没有物品 {0}，这件家具会改用默认材料。");

        public static readonly Phrase Dye = new(
            "A dye cannot be one of the materials: picking a colour adds one when crafting, so this piece keeps its default materials.",
            "染料不能作为材料：制作时选颜色会自动加上一份。这件家具会改用默认材料。");

        /// <summary>{0} is what the other recipe makes.</summary>
        public static readonly Phrase RecipeUses = new(
            "The game's {0} recipe takes exactly these materials. Two recipes cannot take the same materials, so this piece keeps its default materials.",
            "游戏里{0}的配方用的正是这些材料。两个配方不能用完全相同的材料，这件家具会改用默认材料。");

        public static readonly Phrase SomeRecipeUses = new(
            "A recipe the game already has takes exactly these materials. Two recipes cannot take the same materials, so this piece keeps its default materials.",
            "游戏里已有配方用的正是这些材料。两个配方不能用完全相同的材料，这件家具会改用默认材料。");

        /// <summary>{0} is the other piece.</summary>
        public static readonly Phrase OtherDefault = new(
            "These are the {0}'s default materials, which it keeps in case its own list cannot be used. Two recipes cannot take the same materials, so this piece keeps its default materials.",
            "这是{0}的默认材料，要留给它备用。两个配方不能用完全相同的材料，这件家具会改用默认材料。");

        /// <summary>{0} is the other piece.</summary>
        public static readonly Phrase OtherUses = new(
            "The {0} already takes exactly these materials. Two recipes cannot take the same materials, so this piece keeps its default materials.",
            "{0}已经用了完全相同的材料。两个配方不能用完全相同的材料，这件家具会改用默认材料。");
    }

    /// <summary>Mod Manager's notes on a piece's Returns setting.</summary>
    public static class ReturnsNotes
    {
        /// <summary>{0} is why, from <see cref="ListProblems"/>.</summary>
        public static readonly Phrase Unreadable = new("The list cannot be read ({0}), so taking the piece down gives back its Return percent share.", "这份清单无法读取（{0}），拆除时改按「Return percent」返还。");

        /// <summary>{0} is the item id.</summary>
        public static readonly Phrase NoSuchItem = new("The game has no item {0}, so taking the piece down gives back its Return percent share.", "游戏里没有物品 {0}，拆除时改按「Return percent」返还。");

        /// <summary>Under a blank Returns. {0} is the Return percent.</summary>
        public static readonly Phrase Blank = new("Follows Return percent: {0}% of the materials.", "按「Return percent」返还材料的 {0}%。");
    }
}
