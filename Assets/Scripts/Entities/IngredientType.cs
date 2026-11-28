namespace SpaceKitchen.Entities
{
    /// <summary>
    /// Identifies all ingredients, processed components, and final dishes in the space kitchen.
    /// </summary>
    public enum IngredientType
    {
        None = 0,
        RawTomato = 1,
        SlicedTomato = 2,
        RawPepper = 3,
        ChoppedPepper = 4,
        Egg = 5,
        RawOnion = 6,
        ChoppedOnion = 7,
        BurgerBun = 8,
        BurgerPatty = 9,
        RawPotato = 11,
        ChoppedPotato = 12,

        // Finished Dishes (Planet 1 - Main Restaurant)
        SpaceMenemen = 10,
        SpaceBurger = 20,
        CosmicStew = 21,

        // Planet 2 (Sweet Planet) Raw & Processed Dessert Ingredients
        RawStrawberry = 30,
        SlicedStrawberry = 31,
        RawBanana = 32,
        SlicedBanana = 33,
        RawCocoa = 34,
        CrushedCocoa = 35,
        WaffleBatter = 36,
        StarCream = 37,

        // Finished Space Desserts (Planet 2 - Sweet Planet)
        CosmicWaffle = 40,
        GalacticSouffle = 41,
        StarSundae = 42
    }
}
