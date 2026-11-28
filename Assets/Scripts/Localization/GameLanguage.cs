namespace SpaceKitchen.Localization
{
    /// <summary>
    /// Supported in-game languages. The integer value is the column index inside LocalizationTable2D.
    /// New languages (ZH, AR, RU) can be appended here and as an extra column in the table.
    /// </summary>
    public enum GameLanguage
    {
        English = 0,
        Turkish = 1,
        Portuguese = 2
    }
}
