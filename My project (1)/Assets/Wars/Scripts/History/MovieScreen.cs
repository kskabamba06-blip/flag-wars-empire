using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// The movie of your war: plays the story of a game on the map, month by month, and can save it as a video.
    /// The map is only borrowed. When the movie closes, the game goes on exactly where it was.
    /// </summary>
    public class MovieScreen : MonoBehaviour
    {
        private const float Intro = 2.2f, Outro = 4.5f, VideoFps = 30f, Strip = 92f; // Strip: the buttons under the movie
        private const string Site = "flagwarsempire.pages.dev";

        public bool IsOpen { get; private set; }

        private Campaign game;
        private EditableMap map;
        private MapEditorView view;
        private MapCamera mapCamera;
        private Camera cam;
        private Action closed, giveBack;
        private Chronicle story;

        private readonly List<MapNation> cast = new List<MapNation>();
        private readonly Dictionary<int, int> held = new Dictionary<int, int>(); // province * 65536 + country: how many cells
        private readonly HashSet<MapNation> moved = new HashSet<MapNation>();
        private int[] holder; // the country of each province, as in cast (0 = nobody yet)
        private double[] area; // land of each country now, in square kilometres
        private float[] starts; // when each moment begins, in seconds
        private float length, time, relay;
        private int moment;    // the moment that is changing the map now
        private int done;      // how many of its squares have changed
        private int[] squares; // in a mixed order, so that the land changes everywhere at once
        private ushort[] owners;
        private int me, foe;
        private double landAtStart;
        private Rect stage;    // the part of the world to show
        private Vector2 heart; // the middle of the player's part of it
        private bool playing, tall;

        private MovieSaver saver;
        private Coroutine saving;
        private Vector2Int screen;
        private string note;
        private float noteUntil;

        // ---------- Opening and closing ----------

        public void Open(Campaign from, MapEditorView on, MapCamera moves, Action whenClosed)
        {
            game = from;
            map = from.Map;
            view = on;
            mapCamera = moves;
            closed = whenClosed;
            story = from.Story;
            cam = Camera.main;
            story.Look(map, from.Month);
            if (story.Moments.Count == 0) { closed?.Invoke(); return; }

            cast.Clear();
            foreach (var a in story.Cast)
            {
                var n = new MapNation { Id = a.id, Name = a.name, Flag = a.flag, Painted = a.painted };
                if (ColorUtility.TryParseHtmlString("#" + a.color, out var c)) n.Color = c;
                cast.Add(n);
            }
            me = cast.FindIndex(n => n.Id == game.Player.Nation.Id) + 1;
            foe = game.Foe != null ? cast.FindIndex(n => n.Id == game.Foe.Nation.Id) + 1 : 0;
            area = new double[cast.Count + 1];
            FindStage();
            PlanTime();

            giveBack = map.Lend(cast);
            IsOpen = enabled = true;
            note = null;
            tall = Screen.height > Screen.width;
            view.Names.Quiet(new MapNation[0]);
            mapCamera.Use(IsPointerOverUi, view, leftDrag: true);
            Rewind();
            mapCamera.North();
            LookAtStage();
            playing = true;
        }

        public void Close()
        {
            if (!IsOpen) return;
            StopSaving();
            IsOpen = enabled = false;
            giveBack();
            giveBack = null;
            view.Names.Visible = true;
            view.ShowAgain();
            closed?.Invoke();
        }

        // ---------- Planning ----------

        // Where the story happens: the land of the player (and the legend), and the land they fought for. A few far islands don't count.
        private void FindStage()
        {
            var across = new double[Chronicle.W];
            var up = new double[Chronicle.H];
            var now = new ushort[Chronicle.W * Chronicle.H];
            double all = 0, sumX = 0, sumY = 0;
            for (int i = 0; i < story.Moments.Count; i++)
            {
                bool first = i == 0;
                Chronicle.Read(story.Moments[i].Land, (square, count, owner) =>
                {
                    for (int s = square; s < square + count; s++)
                    {
                        int before = now[s], x = s % Chronicle.W, y = s / Chronicle.W;
                        now[s] = owner;
                        bool ours = owner == me || before == me, his = foe > 0 && (owner == foe || before == foe);
                        if (!ours && !his) continue;
                        double size = LandGrid.CellKm2(y * Chronicle.Step * LandGrid.W);
                        double weight = size * (first ? 1 : 3) * (ours ? 1 : 0.35);
                        across[x] += weight;
                        up[y] += weight;
                        if (!ours) continue;
                        all += weight;
                        sumX += weight * x;
                        sumY += weight * y;
                    }
                });
            }
            (float left, float right) = Middle(across);
            (float bottom, float top) = Middle(up);
            const float degrees = 360f / Chronicle.W;
            stage = Rect.MinMaxRect(left * degrees - 180f, bottom * degrees - 90f, right * degrees - 180f, top * degrees - 90f);
            heart = all > 0 ? new Vector2((float)(sumX / all) * degrees - 180f, (float)(sumY / all) * degrees - 90f) : stage.center;
            float wide = Mathf.Max(stage.width * 1.15f, 14f), high = Mathf.Max(stage.height * 1.15f, 9f);
            stage = new Rect(stage.center.x - wide / 2f, stage.center.y - high / 2f, wide, high);
        }

        private static (float, float) Middle(double[] weights)
        {
            double all = 0, sum = 0;
            foreach (double w in weights) all += w;
            int from = 0, to = weights.Length - 1;
            for (int i = 0; i < weights.Length; i++)
            {
                sum += weights[i];
                if (sum < all * 0.015) from = i;
                if (sum <= all * 0.985) to = i;
            }
            return (from, to + 1);
        }

        // Quiet months go by fast, and months with a lot of fighting take longer.
        private void PlanTime()
        {
            int count = story.Moments.Count;
            starts = new float[count + 1];
            float sum = 0f;
            for (int i = 1; i < count; i++)
            {
                int quiet = story.Moments[i].Month - story.Moments[i - 1].Month;
                sum += Mathf.Min(quiet, 24) * 0.05f;
                starts[i] = sum;
                sum += 0.12f + 0.25f * Mathf.Log10(1f + story.Moments[i].Changed / 30f);
            }
            float wanted = Mathf.Clamp(sum, 6f, 40f), times = sum > 0f ? wanted / sum : 1f;
            for (int i = 1; i < count; i++) starts[i] = Intro + starts[i] * times;
            starts[count] = Intro + (count > 1 ? wanted : 0f);
            length = starts[count] + Outro;
        }

        // ---------- The map ----------

        private void Rewind()
        {
            time = 0f;
            moment = 0;
            held.Clear();
            moved.Clear();
            Array.Clear(area, 0, area.Length);
            var land = map.Grid.Owner;
            Array.Clear(land, 0, land.Length);
            foreach (var n in cast) n.Regions.Clear();
            foreach (var r in map.Regions) r.Owner = null;
            holder = new int[map.Regions.Count];
            LoadMoment();
            ChangeLand(squares.Length);
            landAtStart = area[me];
            foreach (var r in map.Regions) // land that was too small for the story still needs somebody
                if (r.Owner == null) { r.Owner = cast[0]; cast[0].Regions.Add(r); holder[map.Regions.IndexOf(r)] = 1; }
            moment = 1;
            LoadMoment();
            map.Grid.EverythingChanged();
            moved.Clear();
            view.ShowAgain();
        }

        private void LoadMoment()
        {
            done = 0;
            if (moment >= story.Moments.Count) { squares = new int[0]; return; }
            var m = story.Moments[moment];
            squares = new int[m.Changed];
            owners = new ushort[m.Changed];
            int at = 0;
            Chronicle.Read(m.Land, (square, count, owner) =>
            {
                for (int i = 0; i < count && at < squares.Length; i++, at++) { squares[at] = square + i; owners[at] = owner; }
            });
            if (moment == 0) return;
            var random = new System.Random(moment);
            for (int i = at - 1; i > 0; i--)
            {
                int k = random.Next(i + 1);
                (squares[i], squares[k]) = (squares[k], squares[i]);
                (owners[i], owners[k]) = (owners[k], owners[i]);
            }
        }

        private void ChangeLand(int until)
        {
            for (; done < until && done < squares.Length; done++)
            {
                int square = squares[done], cell = square / Chronicle.W * Chronicle.Step * LandGrid.W + square % Chronicle.W * Chronicle.Step;
                SetCell(cell, owners[done]);
                SetCell(cell + 1, owners[done]);
                SetCell(cell + LandGrid.W, owners[done]);
                SetCell(cell + LandGrid.W + 1, owners[done]);
            }
        }

        private void SetCell(int cell, ushort owner)
        {
            int province = map.Grid.Region[cell], before = map.Grid.Owner[cell];
            if (province == 0 || before == owner || owner == 0) return; // the coast stays as sharp as it is
            double size = LandGrid.CellKm2(cell);
            if (before > 0) { held[province * 65536 + before]--; area[before] -= size; }
            area[owner] += size;
            int key = province * 65536 + owner;
            held.TryGetValue(key, out int mine);
            held[key] = ++mine;
            map.Grid.SetOwner(cell, owner);

            // A province goes to whoever holds most of it: the flags and the names follow the provinces.
            var region = map.Regions[province - 1];
            var to = cast[owner - 1];
            if (region.Owner == to) return;
            if (region.Owner != null)
            {
                held.TryGetValue(province * 65536 + holder[province - 1], out int theirs);
                if (theirs >= mine) return;
                region.Owner.Regions.Remove(region);
                moved.Add(region.Owner);
            }
            region.Owner = to;
            holder[province - 1] = owner;
            to.Regions.Add(region);
            moved.Add(to);
        }

        private void GoOn(float seconds)
        {
            time = Mathf.Min(time + seconds, length);
            while (moment < story.Moments.Count && time >= starts[moment])
            {
                float until = moment + 1 < story.Moments.Count ? starts[moment + 1] : starts[story.Moments.Count];
                float part = until > starts[moment] ? Mathf.Clamp01((time - starts[moment]) / (until - starts[moment]) * 1.1f) : 1f;
                if (time >= until) part = 1f;
                ChangeLand(Mathf.CeilToInt(part * squares.Length));
                if (time < until) break;
                moment++;
                LoadMoment();
            }
            relay -= seconds;
            if (moved.Count == 0 || (relay > 0f && time < starts[story.Moments.Count])) return;
            relay = 0.6f; // flags and names take their new places now and then, not all the time
            view.LandMoved(moved, null);
            moved.Clear();
        }

        // While big words are on the picture, the names on the map make room for them.
        private void LateUpdate()
        {
            if (!IsOpen) return;
            EarthBackdrop.Season = Mathf.Repeat((game.Era.Month - 0.5f + MonthAt(time)) / 12f, 1f);
            view.Names.Visible = time > Intro - 0.2f && time < starts[story.Moments.Count] + 0.25f;
        }

        private void GoTo(float seconds)
        {
            if (seconds < time) Rewind();
            GoOn(seconds - time);
        }

        // ---------- Every frame ----------

        private void Update()
        {
            if (!IsOpen) return;
            if (saving != null) return;
            if (GameInput.CancelPressed) { Close(); return; }
            if (!playing) return;
            WarSound.InWar();
            GoOn(Mathf.Min(Time.unscaledDeltaTime, 0.1f));
            if (time >= length) playing = false;
        }

        // Where the movie is on the screen, in the units of Ui. The buttons are under it, so they are never in the video.
        private Rect Frame()
        {
            float high = Ui.Height - Strip, wide = Ui.Width, shape = tall ? 9f / 16f : 16f / 9f;
            if (wide / high > shape) wide = high * shape; else high = wide / shape;
            return new Rect((Ui.Width - wide) / 2f, (Ui.Height - Strip - high) / 2f, wide, high);
        }

        private void LookAtStage()
        {
            Rect f = Frame();
            float perUnit = Mathf.Max(stage.width / f.width, stage.height / (f.height * 0.76f)); // degrees
            Vector2 middle = stage.center;
            if (tall && perUnit * f.height > stage.height * 1.9f) // a wide story in a tall picture: closer, with the player in the middle
            {
                perUnit = Mathf.Max(stage.width * 0.55f / f.width, stage.height * 1.9f / f.height);
                middle.x = Mathf.Clamp(heart.x, stage.xMin + perUnit * f.width / 2f, stage.xMax - perUnit * f.width / 2f);
            }
            mapCamera.LookAt(middle, perUnit * Ui.Height / 2f);
            perUnit = cam.orthographicSize * 2f / Ui.Height;
            Vector2 off = new Vector2(f.center.x - Ui.Width / 2f, Ui.Height / 2f - f.center.y) * perUnit;
            mapCamera.LookAt(middle - off, cam.orthographicSize);
        }

        public bool IsPointerOverUi(Vector2 at)
        {
            var p = new Vector2(at.x / Ui.Scale, (Screen.height - at.y) / Ui.Scale);
            return saving != null || !Frame().Contains(p) || WarSound.Covers(at);
        }

        // ---------- Saving a video ----------

        private void StartSaving()
        {
            Rect f = Frame();
            screen = new Vector2Int(Screen.width, Screen.height);
            int x = Mathf.CeilToInt(f.x * Ui.Scale), y = Mathf.CeilToInt((Ui.Height - f.yMax) * Ui.Scale);
            int w = Mathf.FloorToInt(f.width * Ui.Scale) / 2 * 2, h = Mathf.FloorToInt(f.height * Ui.Scale) / 2 * 2;
            var area = new RectInt(x, y, Mathf.Min(w, (Screen.width - x) / 2 * 2), Mathf.Min(h, (Screen.height - y) / 2 * 2));
            saver = MovieSaver.Make();
            string error = saver.Begin(area, tall, "Flag Wars - " + cast[me - 1].Name + " " + game.Era.YearText(), length);
            if (error != null) { saver = null; Say(error); return; }
            saving = StartCoroutine(Save());
        }

        private IEnumerator Save()
        {
            mapCamera.enabled = false; // the picture must not move now
            Rewind();
            yield return null;
            yield return null;
            string error = null;
            float began = Time.unscaledTime;
            while (true)
            {
                yield return new WaitForEndOfFrame();
                if (Screen.width != screen.x || Screen.height != screen.y) { error = "The window changed its size, so the video stopped. Please try again."; break; }
                error = saver.Frame(time);
                if (error != null || time >= length) break;
                // On Windows every picture is exactly one step, however long it takes. A browser films what happens on the screen.
                float step = saver.RealTime ? Mathf.Min(Time.unscaledDeltaTime, 0.25f) : 1f / VideoFps;
                GoOn(step);
            }
            if (error != null) { saver.Cancel(); Say(error); }
            else
            {
                error = saver.End();
                Say(error ?? saver.Where);
                if (error == null) saved = saver;
            }
            saver = null;
            saving = null;
            mapCamera.enabled = true;
            playing = false;
        }

        private MovieSaver saved; // the last video that was saved

        private void StopSaving()
        {
            if (saving == null) return;
            StopCoroutine(saving);
            saving = null;
            saver?.Cancel();
            saver = null;
            mapCamera.enabled = true;
        }

        private void OnDestroy()
        {
            if (saving != null) saver?.Cancel();
            if (shade != null) Destroy(shade);
            if (night != null) Destroy(night);
        }

        private void Say(string text)
        {
            note = text;
            noteUntil = Time.unscaledTime + 12f;
        }

        // ---------- The picture ----------

        private void OnGUI()
        {
            useGUILayout = false; // every place is worked out by hand, so half of the events are not needed
            if (!IsOpen) return;
            Ui.Begin();
            Rect f = Frame();
            Cover(new Rect(0, 0, f.x, Ui.Height), 1f);
            Cover(new Rect(f.xMax, 0, Ui.Width - f.xMax, Ui.Height), 1f);
            Cover(new Rect(f.x, 0, f.width, f.y), 1f);
            Cover(new Rect(f.x, f.yMax, f.width, Ui.Height - f.yMax), 1f);
            if (Event.current.type == EventType.Repaint) DrawMovie(f);
            Ui.Begin();
            DrawControls();
        }

        // Everything in here is in the video. It is drawn for a picture 720 high (wide) or 720 wide (tall).
        private void DrawMovie(Rect f)
        {
            float k = (tall ? f.width : f.height) / 720f, w = f.width / k, h = f.height / k;
            GUI.matrix = Matrix4x4.TRS(new Vector3(f.x, f.y) * Ui.Scale, Quaternion.identity, new Vector3(k, k, 1f) * Ui.Scale);
            float end = starts[story.Moments.Count];

            Shade(new Rect(0, 0, w, 130f), true);
            Shade(new Rect(0, h - 150f, w, 150f), false);
            float title = Mathf.Clamp01((time - Intro + 0.4f) / 0.4f) * Mathf.Clamp01((end + 0.3f - time) / 0.3f);
            if (title > 0f)
            {
                Ui.Flag(new Vector2(58f, 44f), 42f * title, FlagLibrary.Get(cast[me - 1].Flag));
                Words(new Rect(104f, 20f, w - 120f, 30f), cast[me - 1].Name, 26, title, TextAnchor.MiddleLeft);
                Words(new Rect(104f, 48f, w - 120f, 24f), LandNow(), 17, title, TextAnchor.MiddleLeft);
                Words(new Rect(30f, h - 78f, w - 60f, 50f), DateAt(time), tall ? 46 : 42, title, tall ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft);
            }
            Words(new Rect(w - 420f, h - 34f, 404f, 24f), Site, 15, 0.75f, TextAnchor.MiddleRight);
            if (time > Intro && time < end) DrawCaption(w, h);

            float opening = 1f - Mathf.Clamp01((time - Intro + 0.4f) / 0.4f);
            if (opening > 0f) DrawOpening(w, h, opening);
            float ending = Mathf.Clamp01((time - end) / 0.5f);
            if (ending > 0f) DrawEnding(w, h, ending);
            Ui.Fill(new Rect(0, h - 5f, w * Mathf.Clamp01(time / length), 5f), new Color(1f, 0.8f, 0.25f));
        }

        private void DrawOpening(float w, float h, float a)
        {
            Cover(new Rect(0, 0, w, h), 0.72f * a);
            Ui.Flag(new Vector2(w / 2f, h / 2f - 130f), 120f, a > 0.5f ? FlagLibrary.Get(cast[me - 1].Flag) : null);
            Words(new Rect(0, h / 2f - 48f, w, 70f), cast[me - 1].Name, Fit(cast[me - 1].Name, 60, w), a);
            string against = game.Legend != null ? "against " + game.Legend.Name : game.Era.Title;
            Words(new Rect(0, h / 2f + 22f, w, 44f), against, 32, a, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.45f));
            Words(new Rect(0, h / 2f + 72f, w, 40f), game.Era.YearText(), 28, a);
            Words(new Rect(0, 22f, w, 30f), "FLAG WARS: EMPIRE", 22, a * 0.9f);
        }

        private void DrawEnding(float w, float h, float a)
        {
            Cover(new Rect(0, 0, w, h), 0.72f * a);
            bool over = game.Ending != null, won = over && game.Won;
            string result = game.Player.Dead || (over && !won) ? "DEFEAT" : won ? game.Legend != null ? "SURVIVED!" : "VICTORY!" : "TO BE CONTINUED";
            var color = result == "DEFEAT" ? new Color(1f, 0.42f, 0.4f) : won ? new Color(0.55f, 0.95f, 0.55f) : new Color(1f, 0.85f, 0.45f);
            Ui.Flag(new Vector2(w / 2f, h / 2f - 140f), 110f, a > 0.5f ? FlagLibrary.Get(cast[me - 1].Flag) : null);
            Words(new Rect(0, h / 2f - 66f, w, 80f), result, 66, a, TextAnchor.MiddleCenter, color);
            string years = game.Era.YearText() == YearAt(time) ? YearAt(time) : game.Era.YearText() + " to " + YearAt(time);
            Words(new Rect(0, h / 2f + 14f, w, 40f), cast[me - 1].Name, Fit(cast[me - 1].Name, 32, w), a);
            Words(new Rect(0, h / 2f + 54f, w, 34f), years, 26, a);
            Words(new Rect(0, h / 2f + 94f, w, 30f), "Land: " + Land(landAtStart) + " at the start, " + (area[me] <= 0.5 ? "nothing" : Land(area[me])) + (game.Ending != null ? " at the end" : " now"), 20, a * 0.95f);
            Words(new Rect(0, 22f, w, 30f), "FLAG WARS: EMPIRE", 22, a * 0.9f);
            Words(new Rect(0, h / 2f + 140f, w, 30f), "Play free: " + Site, 22, a, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.45f));
        }

        // The newest event stays for a while, and big ones are bigger.
        private void DrawCaption(float w, float h)
        {
            Chronicle.Caption best = null;
            float since = 99f;
            foreach (var c in story.Captions)
            {
                float at = TimeOf(c.month);
                if (at > time || time - at > 2.6f) continue;
                if (best != null && best.big && !c.big && time - TimeOf(best.month) < 1.6f) continue;
                best = c;
                since = time - at;
            }
            if (best == null) return;
            float a = Mathf.Clamp01(since / 0.2f) * Mathf.Clamp01((2.6f - since) / 0.4f);
            int size = best.big ? 34 : 24;
            var place = new Rect(20f, tall ? h - 190f : h - 136f, w - 40f, 44f);
            Words(place, best.text, Fit(best.text, size, w), a, TextAnchor.MiddleCenter, best.big ? new Color(1f, 0.85f, 0.45f) : Color.white);
        }

        // When a month is shown.
        private float TimeOf(int month)
        {
            int i = 0;
            while (i + 1 < story.Moments.Count && story.Moments[i + 1].Month <= month) i++;
            float at = Mathf.Max(starts[i], Intro);
            if (story.Moments[i].Month == month || i + 1 >= story.Moments.Count) return at;
            return Mathf.Lerp(at, starts[i + 1], (month - story.Moments[i].Month) / (float)(story.Moments[i + 1].Month - story.Moments[i].Month));
        }

        private int MonthAt(float seconds)
        {
            var m = story.Moments;
            if (moment >= m.Count) return m[m.Count - 1].Month;
            if (seconds >= starts[moment] && moment > 0) return m[moment].Month;
            if (moment == 0) return m[0].Month;
            float from = moment > 1 ? starts[moment - 1] : Intro;
            return Mathf.FloorToInt(Mathf.Lerp(m[moment - 1].Month, m[moment].Month, Mathf.InverseLerp(from, starts[moment], seconds)));
        }

        private string DateAt(float seconds) => game.DateOf(MonthAt(seconds));
        private string YearAt(float seconds) => game.Era.YearText((game.Era.Month - 1 + MonthAt(seconds)) / 12);

        private string LandNow()
        {
            if (area[me] <= 0.5) return "has no land left";
            return Land(area[me]) + ", " + Mathf.RoundToInt((float)(area[me] / Math.Max(1, landAtStart) * 100)) + "% of what it had";
        }

        private static string Land(double km2) => Ui.Short(Math.Round(km2 / 1000) * 1000) + " km²";

        private static int Fit(string text, int size, float width)
        {
            Ui.MapName.fontSize = size;
            float wide = Ui.Size(Ui.MapName, text).x;
            return wide <= width - 40f ? size : Mathf.Max(12, Mathf.FloorToInt(size * (width - 40f) / wide));
        }

        private static void Words(Rect r, string text, int size, float alpha, TextAnchor anchor = TextAnchor.MiddleCenter, Color? color = null)
        {
            var old = Ui.MapName.alignment;
            Ui.MapName.alignment = anchor;
            Ui.MapText(r, text, size, alpha, color);
            Ui.MapName.alignment = old;
        }

        // Dark at the edge of the picture and clear towards the middle.
        private void Shade(Rect r, bool top)
        {
            if (shade == null)
            {
                shade = new Texture2D(1, 64, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
                for (int i = 0; i < 64; i++) shade.SetPixel(0, i, new Color(0.01f, 0.02f, 0.05f, 0.62f * i / 63f));
                shade.Apply();
            }
            GUI.DrawTextureWithTexCoords(r, shade, top ? new Rect(0f, 0f, 1f, 1f) : new Rect(0f, 1f, 1f, -1f));
        }
        private Texture2D shade, night;

        // The same dark blue everywhere. It is a texture, because a browser mixes plain colours lighter than Windows does.
        private void Cover(Rect r, float alpha)
        {
            if (night == null)
            {
                night = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
                night.SetPixel(0, 0, new Color(0.015f, 0.03f, 0.065f, 1f));
                night.Apply();
            }
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(r, night);
            GUI.color = old;
        }

        // ---------- The buttons under the movie ----------

        private void DrawControls()
        {
            float y = Ui.Height - Strip + 20f;
            var white = new GUIStyle(Ui.Text) { fontSize = 17, alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = Color.white }, hover = { textColor = Color.white } };
            if (saving != null)
            {
                Ui.Label(new Rect(Ui.Width / 2f - 330f, y, 430f, 52f), "Making your video: " + Mathf.RoundToInt(time / length * 100f) + "%" + (saver != null && saver.RealTime ? ". Please keep this page open." : ""), white);
                if (Ui.IconButton(new Rect(Ui.Width / 2f + 130f, y, 160f, 52f), "close", "Stop")) { StopSaving(); playing = false; }
                return;
            }
            float total = 64f + 340f + 150f + 190f + 130f + 4f * 14f, x = Mathf.Max(150f, (Ui.Width - total) / 2f);
            bool atEnd = time >= length;
            if (Ui.IconButton(new Rect(x, y, 64f, 52f), playing ? "pause" : atEnd ? "reset" : "play", null, true))
            {
                if (atEnd) Rewind();
                playing = !playing;
            }
            x += 78f;
            var bar = new Rect(x, y + 21f, 340f, 10f);
            Ui.Fill(new Rect(bar.x, bar.y + 2f, bar.width, bar.height - 4f), new Color(1f, 1f, 1f, 0.22f));
            Ui.Fill(new Rect(bar.x, bar.y + 2f, bar.width * time / length, bar.height - 4f), Ui.Accent);
            Ui.Icon(new Rect(bar.x + bar.width * time / length - 10f, bar.center.y - 10f, 20f, 20f), "dot", Color.white);
            var e = Event.current;
            if (e.type == EventType.MouseDown && new Rect(bar.x - 8f, y, bar.width + 16f, 52f).Contains(e.mousePosition))
            {
                GoTo(Mathf.Clamp01((e.mousePosition.x - bar.x) / bar.width) * length);
                e.Use();
            }
            x += 354f;
            if (Ui.IconButton(new Rect(x, y, 150f, 52f), "expand", tall ? "Tall" : "Wide")) { tall = !tall; LookAtStage(); }
            x += 164f;
            if (Ui.IconButton(new Rect(x, y, 190f, 52f), "save", "Save video", true)) StartSaving();
            x += 204f;
            if (Ui.IconButton(new Rect(x, y, 130f, 52f), "close", "Close")) { Close(); return; }

            if (note == null || Time.unscaledTime > noteUntil) return;
            bool folder = saved != null && saved.Folder != null && note == saved.Where;
            float wide = Mathf.Min(760f, Ui.Width - 40f);
            var r = new Rect((Ui.Width - wide) / 2f, Ui.Height - Strip - 92f, wide, 80f);
            GUI.Box(r, GUIContent.none, Ui.Dark);
            Ui.Label(new Rect(r.x + 20f, r.y + 8f, wide - (folder ? 230f : 40f), 64f), note, white);
            if (folder && Ui.IconButton(new Rect(r.xMax - 200f, r.y + 14f, 180f, 52f), "folder", "Open folder", true)) Application.OpenURL("file:///" + saved.Folder.Replace('\\', '/'));
        }
    }
}
