using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// Remembers how the map looked in every month of a game, for the movie of your war. It keeps one square for every 2 x 2
    /// cells, and for each month only what changed, so a long game still fits in the saved file.
    /// </summary>
    public class Chronicle
    {
        public const int Step = 2, W = LandGrid.W / Step, H = LandGrid.H / Step;

        /// <summary>A country in the movie. Beaten countries stay in the list.</summary>
        [Serializable] public class Actor { public string id, name, flag, color; public bool painted; }
        [Serializable] public class Caption { public int month; public string text; public bool big; }
        [Serializable] public class SavedMoment { public int month, changed; public string land; }
        [Serializable]
        public class Saved
        {
            public List<Actor> cast = new List<Actor>();
            public List<SavedMoment> moments = new List<SavedMoment>();
            public List<Caption> captions = new List<Caption>();
        }

        public class Moment
        {
            public int Month, Changed;
            public byte[] Land; // three numbers for each run of squares: how many to skip, how many change, the new owner
            public string Text; // the same for the saved file, made when it is first needed
        }

        public readonly List<Actor> Cast = new List<Actor>();
        public readonly List<Moment> Moments = new List<Moment>();
        public readonly List<Caption> Captions = new List<Caption>();

        private readonly ushort[] now = new ushort[W * H]; // 0 = sea, otherwise 1 + the place in Cast
        private readonly Dictionary<string, int> places = new Dictionary<string, int>();
        private readonly List<byte> writing = new List<byte>();

        /// <summary>Writes down what changed on the map since the last time.</summary>
        public void Look(EditableMap map, int month)
        {
            var grid = map.Grid;
            var number = new ushort[map.Nations.Count + 1];
            for (int i = 0; i < map.Nations.Count; i++) number[i + 1] = (ushort)(PlaceOf(map.Nations[i]) + 1);

            const int tile = LandGrid.Tile / Step, across = W / tile;
            writing.Clear();
            int end = 0, start = -1, last = -1, changed = 0;
            ushort value = 0;
            void Finish(int at)
            {
                if (start < 0) return;
                Put(start - end);
                Put(at - start);
                Put(value);
                changed += at - start;
                end = at;
                start = -1;
            }
            for (int y = 0; y < H; y++)
                for (int t = 0; t < across; t++)
                {
                    if (!grid.NewTiles[y / tile * across + t]) continue;
                    for (int x = t * tile, stop = x + tile; x < stop; x++)
                    {
                        int square = y * W + x, cell = y * Step * LandGrid.W + x * Step;
                        int owner = grid.Owner[cell];
                        if (owner == 0) owner = grid.Owner[cell + 1];
                        if (owner == 0) owner = grid.Owner[cell + LandGrid.W];
                        if (owner == 0) owner = grid.Owner[cell + LandGrid.W + 1];
                        ushort next = owner < number.Length ? number[owner] : (ushort)0;
                        if (next == now[square]) { if (start >= 0) Finish(last + 1); continue; }
                        if (start >= 0 && (next != value || last != square - 1)) Finish(last + 1);
                        if (start < 0) { start = square; value = next; }
                        now[square] = next;
                        last = square;
                    }
                }
            Finish(last + 1);
            Array.Clear(grid.NewTiles, 0, grid.NewTiles.Length);
            if (changed > 0) Moments.Add(new Moment { Month = month, Changed = changed, Land = writing.ToArray() });
        }

        public void Tell(int month, string text, bool big = false)
        {
            if (Captions.Count > 0 && Captions[Captions.Count - 1].text == text) return;
            Captions.Add(new Caption { month = month, text = text, big = big });
        }

        private int PlaceOf(MapNation n)
        {
            if (places.TryGetValue(n.Id, out int place)) return place;
            places[n.Id] = Cast.Count;
            Cast.Add(new Actor { id = n.Id, name = n.Name, flag = n.Flag, color = ColorUtility.ToHtmlStringRGB(n.Color), painted = n.Painted });
            return Cast.Count - 1;
        }

        // Small numbers take one byte, bigger ones two or more.
        private void Put(int n)
        {
            for (; n >= 128; n >>= 7) writing.Add((byte)(n & 127 | 128));
            writing.Add((byte)n);
        }

        /// <summary>Reads the runs of one moment: the first square, how many, and the new owner.</summary>
        public static void Read(byte[] land, Action<int, int, ushort> run)
        {
            int at = 0, square = 0;
            int Get()
            {
                int n = 0;
                for (int shift = 0; at < land.Length && shift < 32; shift += 7)
                {
                    byte b = land[at++];
                    n |= (b & 127) << shift;
                    if (b < 128) break;
                }
                return n;
            }
            while (at < land.Length)
            {
                square += Get();
                int count = Get(), owner = Get();
                if (square < 0 || count <= 0 || square + count > W * H) return; // a damaged file
                run(square, count, (ushort)owner);
                square += count;
            }
        }

        // ---------- Saving ----------

        public Saved Save()
        {
            var s = new Saved { cast = Cast, captions = Captions };
            foreach (var m in Moments)
            {
                if (m.Text == null) m.Text = Convert.ToBase64String(m.Land);
                s.moments.Add(new SavedMoment { month = m.Month, changed = m.Changed, land = m.Text });
            }
            return s;
        }

        /// <summary>Goes on with a saved story. A game saved before there were movies starts its story now.</summary>
        public static Chronicle From(Saved s)
        {
            var c = new Chronicle();
            if (s?.moments == null || s.moments.Count == 0 || s.cast == null) return c;
            try
            {
                foreach (var a in s.cast) { c.places[a.id] = c.Cast.Count; c.Cast.Add(a); }
                foreach (var m in s.moments)
                {
                    var moment = new Moment { Month = m.month, Changed = m.changed, Land = Convert.FromBase64String(m.land), Text = m.land };
                    Read(moment.Land, (square, count, owner) =>
                    {
                        if (owner > c.Cast.Count) throw new FormatException("unknown country");
                        for (int i = 0; i < count; i++) c.now[square + i] = owner;
                    });
                    c.Moments.Add(moment);
                }
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException)
            {
                Debug.LogWarning("[Wars] The story of this game could not be read: " + e.Message);
                return new Chronicle();
            }
            if (s.captions != null) c.Captions.AddRange(s.captions);
            return c;
        }
    }
}
