using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>A real piece of land that no country wants.</summary>
    public class FreeLand
    {
        public const string NationId = "NEW", RegionId = "FREE-1";
        public string Id, Name, About, Easy, Hard, Storm;
        public Vector2[] Outline;
        public Vector2 Middle;
        public float Farm, Water, Wood, Stone, Sand, Mine; // how much a worker gets there
        public bool Cold;
        public double Room;      // how many people can live there
        public string[] Near;    // the countries next to it
        public Color Ground, Ground2;

        public static readonly List<FreeLand> All = new List<FreeLand>
        {
            new FreeLand
            {
                Id = "tawil", Name = "Bir Tawil", About = "A hot desert between Egypt and Sudan. Both say it is not theirs.",
                Easy = "Lots of sand, stone and oil.", Hard = "Little water, and farming is hard.", Storm = "sandstorm",
                Middle = new Vector2(33.72f, 21.87f), Near = new[] { "EGY", "SDN" },
                Outline = new[] { new Vector2(33.17f, 22f), new Vector2(34.1f, 22f), new Vector2(34.07f, 21.8f), new Vector2(33.97f, 21.72f), new Vector2(33.58f, 21.72f) },
                Farm = 0.8f, Water = 0.75f, Wood = 0.6f, Stone = 1.1f, Sand = 1.4f, Mine = 1.2f, Room = 4e6,
                Ground = new Color(0.87f, 0.72f, 0.47f), Ground2 = new Color(0.8f, 0.62f, 0.37f),
            },
            new FreeLand
            {
                Id = "siga", Name = "Gornja Siga", About = "A small green forest at the Danube, between Croatia and Serbia. On the map it looks bigger than it really is.",
                Easy = "Good farms, clean water and lots of wood.", Hard = "Very little room, and neighbours on every side.", Storm = "flood",
                Middle = new Vector2(18.87f, 45.77f), Near = new[] { "HRV", "SRB" },
                Outline = new[] { new Vector2(18.74f, 45.89f), new Vector2(18.98f, 45.9f), new Vector2(19.0f, 45.72f), new Vector2(18.9f, 45.65f), new Vector2(18.74f, 45.7f) },
                Farm = 1.2f, Water = 1.4f, Wood = 1.5f, Stone = 0.75f, Sand = 0.7f, Mine = 0.7f, Room = 1.5e6,
                Ground = new Color(0.5f, 0.69f, 0.36f), Ground2 = new Color(0.4f, 0.59f, 0.29f),
            },
            new FreeLand
            {
                Id = "byrd", Name = "Marie Byrd Land", About = "Endless ice in Antarctica. It is far away from everybody.",
                Easy = "A lot of land, riches under the ice, and no neighbours.", Hard = "It is freezing. Almost nothing grows here.", Storm = "blizzard",
                Middle = new Vector2(-125f, -77.5f), Near = new string[0],
                Outline = new[] { new Vector2(-157f, -77f), new Vector2(-148f, -76f), new Vector2(-136f, -74.6f), new Vector2(-124f, -74f), new Vector2(-112f, -74.6f), new Vector2(-104f, -75.2f), new Vector2(-104f, -82f), new Vector2(-157f, -82f) },
                Farm = 0.72f, Water = 1.6f, Wood = 0.4f, Stone = 1f, Sand = 0.8f, Mine = 1.6f, Cold = true, Room = 6e6,
                Ground = new Color(0.87f, 0.93f, 0.98f), Ground2 = new Color(0.74f, 0.84f, 0.93f),
            },
        };

        public static FreeLand Find(string id) => All.Find(l => l.Id == id);
    }
}
