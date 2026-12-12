using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>One country as read from the map file, in (longitude, latitude).</summary>
    public class CountryShape
    {
        public string Id;
        public string Name;
        public string Continent;
        /// <summary>Two-letter country code in lower case, used for the flag ("" if none).</summary>
        public string Iso2 = "";
        public double Population;
        public double GdpMillions;

        /// <summary>Outer outline of each piece of the country (mainland, islands...).</summary>
        public readonly List<Vector2[]> Polygons = new List<Vector2[]>();

        /// <summary>Holes[i] are the holes inside Polygons[i] (e.g. Lesotho inside South Africa).</summary>
        public readonly List<List<Vector2[]>> Holes = new List<List<Vector2[]>>();

        /// <summary>Every outline: outer rings first, then holes.</summary>
        public List<Vector2[]> AllRings()
        {
            var rings = new List<Vector2[]>(Polygons);
            foreach (var holes in Holes) rings.AddRange(holes);
            return rings;
        }
    }

    /// <summary>
    /// Reads country borders from a GeoJSON FeatureCollection, such as Natural Earth's
    /// ne_110m_admin_0_countries file.
    /// </summary>
    public static class GeoJsonLoader
    {
        /// <param name="skipRemote">Leave out Antarctica and tiny open-ocean territories.</param>
        public static List<CountryShape> Load(string json, bool skipRemote = true)
        {
            var shapes = new List<CountryShape>();
            var root = MiniJson.Parse(json) as Dictionary<string, object>;
            if (root == null || !(root.TryGetValue("features", out var f) && f is List<object> features))
                return shapes;

            foreach (var item in features)
            {
                if (!(item is Dictionary<string, object> feature)) continue;
                var props = Get<Dictionary<string, object>>(feature, "properties") ?? new Dictionary<string, object>();
                var geometry = Get<Dictionary<string, object>>(feature, "geometry");
                if (geometry == null) continue;

                var shape = new CountryShape
                {
                    Name = FirstString(props, "NAME", "ADMIN", "name") ?? "Unknown",
                    Id = FirstString(props, "ADM0_A3", "ISO_A3", "id"),
                    Continent = FirstString(props, "CONTINENT", "continent") ?? "",
                    Iso2 = TwoLetters(FirstString(props, "ISO_A2_EH", "ISO_A2")),
                    Population = FirstNumber(props, "POP_EST", "pop_est"),
                    GdpMillions = FirstNumber(props, "GDP_MD", "GDP_MD_EST", "gdp_md_est"),
                };
                if (string.IsNullOrEmpty(shape.Id) || shape.Id == "-99") shape.Id = shape.Name;
                if (skipRemote && (shape.Continent == "Antarctica" || shape.Continent.StartsWith("Seven seas"))) continue;

                string type = Get<string>(geometry, "type");
                var coords = Get<List<object>>(geometry, "coordinates");
                if (coords == null) continue;

                if (type == "Polygon")
                {
                    AddPolygon(shape, coords);
                }
                else if (type == "MultiPolygon")
                {
                    foreach (var poly in coords)
                        if (poly is List<object> rings) AddPolygon(shape, rings);
                }

                if (shape.Polygons.Count > 0) shapes.Add(shape);
            }
            return shapes;
        }

        // rings[0] is the outline, any further rings are holes.
        private static void AddPolygon(CountryShape shape, List<object> rings)
        {
            if (rings.Count == 0) return;
            var outer = ReadRing(rings[0]);
            if (outer == null) return;

            var holes = new List<Vector2[]>();
            for (int i = 1; i < rings.Count; i++)
            {
                var hole = ReadRing(rings[i]);
                if (hole != null) holes.Add(hole);
            }
            shape.Polygons.Add(outer);
            shape.Holes.Add(holes);
        }

        private static Vector2[] ReadRing(object ringObj)
        {
            if (!(ringObj is List<object> ring)) return null;
            var points = new List<Vector2>(ring.Count);
            foreach (var p in ring)
            {
                if (p is List<object> xy && xy.Count >= 2 && xy[0] is double x && xy[1] is double y)
                {
                    var v = new Vector2((float)x, (float)y);
                    if (points.Count == 0 || points[points.Count - 1] != v) points.Add(v); // drop repeats
                }
            }
            if (points.Count > 1 && points[0] == points[points.Count - 1]) points.RemoveAt(points.Count - 1);
            return points.Count >= 3 ? points.ToArray() : null;
        }

        // Northern Cyprus and Somaliland have no code ("-99") in the map file.
        private static string TwoLetters(string code) => code != null && code.Length == 2 ? code.ToLowerInvariant() : "";

        private static T Get<T>(Dictionary<string, object> d, string key) where T : class
        {
            return d.TryGetValue(key, out var v) ? v as T : null;
        }

        private static string FirstString(Dictionary<string, object> d, params string[] keys)
        {
            foreach (var k in keys)
                if (d.TryGetValue(k, out var v) && v is string s && s.Length > 0) return s;
            return null;
        }

        private static double FirstNumber(Dictionary<string, object> d, params string[] keys)
        {
            foreach (var k in keys)
                if (d.TryGetValue(k, out var v) && v is double n) return n;
            return 0;
        }
    }
}
