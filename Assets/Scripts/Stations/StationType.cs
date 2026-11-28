namespace SpaceKitchen.Stations
{
    /// <summary>
    /// Types of food processing stations in the kitchen.
    /// </summary>
    public enum StationType
    {
        CuttingBoard = 0,
        Stove = 1,
        Blender = 2
    }

    /// <summary>
    /// Current operational state of an individual station.
    /// </summary>
    public enum StationState
    {
        Idle = 0,
        Processing = 1,
        Completed = 2
    }
}
