using UnityEngine;

namespace Wars
{
    /// <summary>Where mountains and snow make war hard. The shader WarsEarth.cginc draws the same snow.</summary>
    public static class Ground
    {
        // Each line is one range: how high it is (0 to 1), how wide in degrees, and then points along it as longitude and latitude.
        private static readonly float[][] Ranges =
        {
            new[] { 1f, 1.3f, 6.5f, 44.3f, 7.5f, 46f, 10.5f, 46.7f, 13.5f, 47.1f },                        // Alps
            new[] { 0.7f, 0.7f, -1.5f, 43f, 1f, 42.6f, 2.5f, 42.4f },                                       // Pyrenees
            new[] { 0.5f, 0.8f, 8.5f, 44.4f, 11f, 44.1f, 13.5f, 42.4f, 16f, 40.3f },                        // Apennines
            new[] { 0.6f, 1.1f, 14.5f, 45.2f, 17.5f, 43.8f, 20f, 42.4f, 21.5f, 39.8f },                     // Dinaric Alps and Pindus
            new[] { 0.65f, 0.9f, 19.5f, 49.2f, 23f, 48.6f, 25.2f, 47.2f, 26f, 45.6f, 23f, 45.4f },          // Carpathians
            new[] { 0.55f, 0.6f, 23f, 42.8f, 26f, 42.7f },                                                  // Balkan
            new[] { 0.6f, 1.6f, 7f, 60f, 10f, 62f, 14f, 65.5f, 19f, 68.5f },                                // Norway
            new[] { 0.45f, 1.2f, 59f, 52.5f, 58.5f, 57f, 59.5f, 61f, 63f, 66f },                            // Urals
            new[] { 1f, 1f, 39.5f, 43.8f, 43f, 43.1f, 46.5f, 42.2f, 48f, 41.3f },                           // Caucasus
            new[] { 0.7f, 1f, 30f, 37f, 34f, 37.1f, 37f, 38f },                                             // Taurus
            new[] { 0.8f, 1.8f, 39f, 39.5f, 43f, 39.3f },                                                   // Armenian highland
            new[] { 0.8f, 1.5f, 45f, 37f, 47.5f, 34f, 50.5f, 31.5f, 53.5f, 29f },                           // Zagros
            new[] { 0.75f, 0.8f, 49f, 37f, 52f, 36f, 55.5f, 36.9f },                                        // Alborz
            new[] { 1f, 1.8f, 66f, 34.5f, 69f, 35.3f, 72f, 36.5f },                                         // Hindu Kush
            new[] { 0.65f, 1f, 70.3f, 34f, 69.5f, 32f, 67.8f, 30f, 66.5f, 27.5f },                          // Sulaiman
            new[] { 1f, 2f, 72f, 38.5f, 76f, 36f },                                                         // Pamir and Karakoram
            new[] { 1f, 1.6f, 74f, 34.2f, 78f, 31.5f, 83f, 29f, 88f, 27.9f, 93f, 28.2f, 96f, 28.5f },       // Himalaya
            new[] { 0.95f, 4f, 80f, 33.5f, 86f, 32.5f, 92f, 32.5f, 97f, 32f },                              // Tibet
            new[] { 0.85f, 1.8f, 100f, 31f, 101f, 28f },                                                    // Hengduan
            new[] { 0.95f, 1.5f, 71f, 42f, 76f, 41.8f, 81f, 42.5f, 87f, 43.3f },                            // Tian Shan
            new[] { 0.75f, 1.6f, 86f, 49.5f, 90f, 48f, 95f, 46f },                                          // Altai
            new[] { 0.5f, 1.8f, 95f, 52f, 103f, 51.5f, 110f, 53f, 118f, 56f },                              // Sayan and Baikal
            new[] { 0.5f, 2.2f, 130f, 64f, 138f, 64f, 146f, 64f },                                          // Verkhoyansk and Chersky
            new[] { 0.7f, 0.9f, 137.8f, 35.6f, 138.6f, 36.8f, 140.4f, 38.5f },                              // Japan
            new[] { 0.4f, 0.6f, 128.3f, 38.5f, 127f, 40.8f },                                               // Korea
            new[] { 0.45f, 1f, 98.5f, 18f, 103.5f, 21f, 104f, 22.5f },                                      // north of Indochina
            new[] { 0.4f, 0.6f, 74f, 18.5f, 75.5f, 13f, 77f, 9.8f },                                        // Western Ghats
            new[] { 0.75f, 1f, -8f, 31f, -5f, 32.3f, -2f, 33.5f, 4f, 35.5f },                               // Atlas
            new[] { 0.85f, 2.2f, 38.5f, 13f, 39f, 9.5f, 37.5f, 7f },                                        // Ethiopia
            new[] { 0.55f, 1.2f, 30f, 0f, 29.3f, -3f, 36.5f, -1f },                                         // the lakes of East Africa
            new[] { 0.6f, 0.9f, 28f, -30f, 29.5f, -28.5f },                                                 // Drakensberg
            new[] { 0.55f, 0.8f, 44f, 14f, 42.5f, 18.5f },                                                  // Yemen and Asir
            new[] { 0.8f, 1.9f, -135f, 60f, -124f, 54f, -117f, 51f, -113.5f, 47f, -109.5f, 43f, -106f, 39f, -105.8f, 36f }, // Rockies
            new[] { 0.7f, 0.8f, -121.5f, 48.5f, -122f, 44f, -119.5f, 38.5f, -118.3f, 36.2f },               // Cascades and Sierra Nevada
            new[] { 0.4f, 1f, -83f, 35.8f, -79f, 39f, -73f, 44f },                                          // Appalachians
            new[] { 0.65f, 1.3f, -106f, 27f, -104f, 23f, -99f, 19.3f, -97f, 17f },                          // Mexico
            new[] { 0.5f, 0.7f, -91.5f, 15.2f, -87f, 14f, -84f, 9.8f },                                     // Central America
            new[] { 0.9f, 1.2f, -73.5f, 7.5f, -76f, 3f, -78.5f, -1.5f, -77.5f, -9f, -73f, -14f },           // northern Andes
            new[] { 1f, 2f, -70f, -16f, -67.5f, -20f, -68f, -25f },                                         // Altiplano
            new[] { 0.95f, 0.9f, -69.8f, -29f, -70.2f, -34f, -71.3f, -39f, -72.5f, -46f, -73f, -50.5f },    // southern Andes
            new[] { 0.6f, 0.8f, 168f, -45f, 171.5f, -43f },                                                 // New Zealand
            new[] { 0.7f, 0.9f, 138f, -4.2f, 145f, -6f },                                                   // New Guinea
            new[] { 0.35f, 0.8f, 147.5f, -37f, 150f, -33f },                                                // Australia
        };

        private const int Wide = 1440, High = 720; // it is worked out once for each quarter of a degree
        private static float[] known;

        /// <summary>From 0 (flat) to 1 (the highest mountains).</summary>
        public static float Mountain(Vector2 at)
        {
            known ??= new float[Wide * High]; // 0 = not asked yet
            int x = Mathf.Clamp((int)((at.x + 180f) * 4f), 0, Wide - 1), y = Mathf.Clamp((int)((at.y + 90f) * 4f), 0, High - 1), i = y * Wide + x;
            if (known[i] == 0f) known[i] = 1f + MountainAt(new Vector2((x + 0.5f) / 4f - 180f, (y + 0.5f) / 4f - 90f));
            return known[i] - 1f;
        }

        private static float MountainAt(Vector2 at)
        {
            float most = 0f;
            foreach (var r in Ranges)
            {
                float high = r[0], wide = r[1];
                if (high <= most) continue;
                float near = float.MaxValue, squeeze = Mathf.Cos(at.y * Mathf.Deg2Rad);
                for (int i = 2; i + 3 < r.Length; i += 2)
                {
                    Vector2 a = new Vector2((r[i] - at.x) * squeeze, r[i + 1] - at.y), b = new Vector2((r[i + 2] - at.x) * squeeze, r[i + 3] - at.y), way = b - a;
                    float t = Mathf.Clamp01(-Vector2.Dot(a, way) / Mathf.Max(0.0001f, way.sqrMagnitude));
                    near = Mathf.Min(near, (a + way * t).sqrMagnitude);
                }
                if (near < wide * wide * 2.25f) most = Mathf.Max(most, high * Mathf.Clamp01(1.5f - Mathf.Sqrt(near) / wide));
            }
            return Mathf.Min(most, 1f);
        }

        private const int LandWide = 720, LandHigh = 360; // made by Tools/make_land.py from the picture of the Earth
        private static byte[] land;

        /// <summary>From 0 (open) to 1 (thick forest or jungle).</summary>
        public static float Forest(Vector2 at) => (LandAt(at) >> 4) / 15f;

        /// <summary>From 0 to 1 (sand and stones only).</summary>
        public static float Desert(Vector2 at) => (LandAt(at) & 15) / 15f;

        private static int LandAt(Vector2 at)
        {
            land ??= Resources.Load<TextAsset>("Earth/land")?.bytes ?? new byte[0];
            int i = Mathf.Clamp((int)((at.y + 90f) * 2f), 0, LandHigh - 1) * LandWide + Mathf.Clamp((int)((at.x + 180f) * 2f), 0, LandWide - 1);
            return i < land.Length ? land[i] : 0;
        }

        /// <summary>From 0 (green) to 1 (deep snow). season is the part of the year, 0 = the start of January, or less than 0 for no seasons.</summary>
        public static float Snow(Vector2 at, float season)
        {
            if (season < 0f) return 0f;
            float winter = EarthBackdrop.Winter(season);
            if (at.y < 0f) winter = 1f - winter;
            float line = Mathf.Lerp(80f, 47f, winter);
            if (at.y > 0f) line += winter * (9f * Bell(at.x - 2f, 16f) + 7f * Bell(at.x + 127f, 8f) - 3f * Bell(at.x - 100f, 45f));
            float cold = Mathf.Abs(at.y) + Mountain(at) * Mathf.Lerp(15f, 22f, winter);
            return Mathf.SmoothStep(0f, 1f, (cold - line + 2.5f) / 6.5f);
        }

        private static float Bell(float far, float wide) => Mathf.Exp(-far * far / (wide * wide));
    }
}
