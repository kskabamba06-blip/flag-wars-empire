using UnityEngine;

namespace Wars
{
    /// <summary>Things that the 3D town and its windows both have to know. Town3D draws the town itself.</summary>
    public static class VillageView
    {
        /// <summary>The 3D model of each place of Homeland (see Models).</summary>
        public static readonly string[] PlacePictures = { "tent", "farm", "well", "workshop", "lab", "clinic", "market", "barracks", "watchtower", "armoury", "range", "factory", "control", "port", "missiles" };
        // There are three lands next to each other: the farms, the town and the army. The player goes from one to the next with arrows.
        public const int Lands = 3, Town = 1;
        public static readonly string[] LandNames = { "Farms", "Town", "Army" };
        public const int MinePlace = 30;
        public static readonly Color[] TankColors = { new Color(0.45f, 0.5f, 0.32f), new Color(0.82f, 0.7f, 0.46f), new Color(0.88f, 0.9f, 0.93f), new Color(0.35f, 0.42f, 0.52f), new Color(0.72f, 0.22f, 0.2f) };

        /// <summary>How a house looks at a level: from a tent to a skyscraper.</summary>
        public static string HouseLook(FreeLand land, int level) =>
            level >= 14 ? "sky" : level >= 11 ? "tower" : level >= 7 ? "flats" : level >= 4 ? "brick" : level >= 2 && land.Id == "tawil" ? "mud" : land.Id == "byrd" ? "igloo" : land.Id == "siga" ? "cabin" : "tent";
    }
}
