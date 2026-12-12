using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>A territory on the map. It is owned by a Nation and holds troops.</summary>
    public class Country
    {
        public int Index;
        public string Id;
        public string Name;
        public string Continent;
        /// <summary>Flag picture name (see FlagLibrary).</summary>
        public string Flag;
        public double Population;
        public double GdpMillions;

        /// <summary>New troops this territory raises at the start of its owner's turn (1 to 6).</summary>
        public int Production;

        /// <summary>Where the troop label is drawn (world position, inside the country's largest piece).</summary>
        public Vector2 Center;
        public Rect Bounds;

        /// <summary>Countries you can attack or move to: land borders plus short sea crossings.</summary>
        public readonly List<Country> Neighbors = new List<Country>();
        public readonly HashSet<Country> SeaNeighbors = new HashSet<Country>();

        public Nation Owner;
        public int Troops;

        /// <summary>Each territory may attack or move once per turn.</summary>
        public bool HasActed;

        /// <summary>The drawing of this country (null when the rules run without a scene, e.g. in tests).</summary>
        public CountryView View;

        public bool IsNeighbor(Country other) => other != null && Neighbors.Contains(other);

        public bool BordersEnemy
        {
            get
            {
                foreach (var n in Neighbors)
                    if (n.Owner != Owner) return true;
                return false;
            }
        }

        public override string ToString() => Name;

        /// <summary>Makes a country from map data: production, label position and bounds.</summary>
        public static Country FromShape(CountryShape shape, int index)
        {
            var country = new Country
            {
                Index = index,
                Id = shape.Id,
                Name = shape.Name,
                Continent = shape.Continent,
                Flag = shape.Iso2,
                Population = shape.Population,
                GdpMillions = shape.GdpMillions,
                Production = ProductionFor(shape.Population, shape.GdpMillions),
            };

            // Label goes in the largest piece (so France's label sits in Europe, not French Guiana).
            int largest = 0;
            float largestArea = -1f;
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            for (int i = 0; i < shape.Polygons.Count; i++)
            {
                var poly = shape.Polygons[i];
                float area = Mathf.Abs(Triangulator.SignedArea(poly));
                if (area > largestArea) { largestArea = area; largest = i; }
                foreach (var p in poly)
                {
                    minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                    minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
                }
            }
            country.Bounds = Rect.MinMaxRect(minX, minY, maxX, maxY);
            country.Center = Triangulator.InteriorPoint(shape.Polygons[largest], shape.Holes[largest]);
            return country;
        }

        /// <summary>Bigger population and economy = more troops per turn (1 to 6).</summary>
        public static int ProductionFor(double population, double gdpMillions)
        {
            double pop = System.Math.Max(population, 10000);
            int p = 1 + (int)System.Math.Floor(System.Math.Log10(pop) - 5.0);
            if (gdpMillions >= 1000000) p += 1; // trillion-dollar economies
            return Mathf.Clamp(p, 1, 6);
        }
    }

    /// <summary>A side in the war. At the start every country is its own nation.</summary>
    public class Nation
    {
        public string Name;
        public Color Color;
        public bool IsPlayer;
        public Country Homeland;

        /// <summary>AI only: how good the odds must be before it attacks (lower = braver).</summary>
        public float Caution = 1.3f;

        public readonly List<Country> Territories = new List<Country>();

        public bool IsAlive => Territories.Count > 0;

        public int TotalTroops
        {
            get
            {
                int sum = 0;
                foreach (var t in Territories) sum += t.Troops;
                return sum;
            }
        }

        public int Income
        {
            get
            {
                int sum = 0;
                foreach (var t in Territories) sum += t.Production;
                return sum;
            }
        }

        public override string ToString() => Name;
    }
}
