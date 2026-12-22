using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// Draws many words or little flags of the screen with one call each. Every single GUI.Label costs time, and the map has hundreds of them.
    /// Only during the Repaint event: Begin, then Words and Flag as often as you like, then End.
    /// </summary>
    public static class UiBatch
    {
        private struct Word { public Rect R; public string Text; public int Size; public Color Color; public Font Font; public FontStyle Style; public float Edge; }

        private static readonly List<Word> words = new List<Word>();
        private static readonly List<Vector3> points = new List<Vector3>();
        private static readonly List<Color> colors = new List<Color>();
        private static readonly List<Vector2> uvs = new List<Vector2>();
        private static readonly List<int> corners = new List<int>();
        private static readonly List<Font> fonts = new List<Font>();
        private static Mesh mesh;
        private static Material letters, pictures;
        private static bool listening, rebuilt;
        private static int open;

        /// <summary>True between Begin and End: words wait to be drawn together.</summary>
        public static bool On => open > 0;

        public static void Begin() => open++;

        public static void End()
        {
            if (--open > 0) return;
            open = 0;
            DrawWords();
        }

        /// <summary>One line in the middle of a box, with a dark edge.</summary>
        public static void Add(Rect r, string text, int size, Color color, Font font, FontStyle style, float edge) => words.Add(new Word { R = r, Text = text, Size = size, Color = color, Font = font, Style = style, Edge = edge });

        private static Material Make(float only)
        {
            var m = new Material(Solid.Find("Wars/Batch")) { hideFlags = HideFlags.DontSave };
            m.SetFloat("_Words", only);
            return m;
        }

        private static Color Right(Color c) => QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;

        private static void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Color color)
        {
            int n = points.Count;
            points.Add(a); points.Add(b); points.Add(c); points.Add(d);
            uvs.Add(ua); uvs.Add(ub); uvs.Add(uc); uvs.Add(ud);
            for (int i = 0; i < 4; i++) colors.Add(color);
            corners.Add(n); corners.Add(n + 1); corners.Add(n + 2); corners.Add(n); corners.Add(n + 2); corners.Add(n + 3);
        }

        private static void Send(Material m, Texture picture)
        {
            if (points.Count == 0) return;
            if (mesh == null) { mesh = new Mesh { name = "screen", hideFlags = HideFlags.DontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.MarkDynamic(); }
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(corners, 0, false);
            points.Clear(); colors.Clear(); uvs.Clear(); corners.Clear();
            m.mainTexture = picture;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0f, Ui.Width, Ui.Height, 0f);
            m.SetPass(0);
            Graphics.DrawMeshNow(mesh, Matrix4x4.identity);
            GL.PopMatrix();
        }

        // ---------- Words ----------

        private static void DrawWords()
        {
            if (words.Count == 0) return;
            if (!listening) { listening = true; Font.textureRebuilt += _ => { rebuilt = true; forms.Clear(); }; }
            float scale = Ui.Scale;
            for (int tries = 0; tries < 3; tries++) // when the picture of the letters gets bigger, the letters move in it
            {
                rebuilt = false;
                foreach (var w in words) FormOf(w, Pixels(w.Size, scale));
                if (!rebuilt) break;
                forms.Clear();
            }
            fonts.Clear();
            foreach (var w in words) if (!fonts.Contains(w.Font)) fonts.Add(w.Font);
            if (letters == null) letters = Make(1f);
            foreach (var font in fonts)
            {
                foreach (var w in words)
                {
                    if (w.Font != font) continue;
                    int size = Pixels(w.Size, scale);
                    Color dark = Right(new Color(0.02f, 0.04f, 0.08f, 0.8f * w.Color.a)), light = Right(w.Color);
                    float d = w.Edge;
                    if (w.Size < 16) { Line(w, size, -1f, -0.8f, dark, scale); Line(w, size, 1f, 1f, dark, scale); }
                    else { Line(w, size, -d, 0f, dark, scale); Line(w, size, d, 0f, dark, scale); Line(w, size, 0f, -d, dark, scale); Line(w, size, 0f, d, dark, scale); }
                    Line(w, size, 0f, 0f, light, scale);
                }
                Send(letters, font.material.mainTexture);
            }
            words.Clear();
        }

        // Where the letters of a word are, from its middle, in pixels. Unity works it out once and then it is kept.
        private class Form { public Vector2[] At, Uv; }

        // A browser makes its thick letters by itself, and tiny ones run together. There they are drawn bigger and then made smaller, like the rest of the texts.
        private static int Pixels(int size, float scale)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return Mathf.Max(size, Mathf.RoundToInt(size * scale));
#else
            return Mathf.Max(1, Mathf.RoundToInt(size * scale));
#endif
        }

        private static readonly Dictionary<(string, int, Font, FontStyle), Form> forms = new Dictionary<(string, int, Font, FontStyle), Form>();
        private static readonly List<UIVertex> letterCorners = new List<UIVertex>();
        private static TextGenerator maker;

        private static Form FormOf(Word w, int size)
        {
            var key = (w.Text, size, w.Font, w.Style);
            if (forms.TryGetValue(key, out var form)) return form;
            if (forms.Count > 3000) forms.Clear();
            maker ??= new TextGenerator();
            maker.Invalidate();
            maker.Populate(w.Text, new TextGenerationSettings
            {
                font = w.Font, fontSize = size, fontStyle = w.Style, color = Color.white, scaleFactor = 1f, lineSpacing = 1f, textAnchor = TextAnchor.MiddleCenter, pivot = new Vector2(0.5f, 0.5f),
                generationExtents = new Vector2(2000f, 200f), horizontalOverflow = HorizontalWrapMode.Overflow, verticalOverflow = VerticalWrapMode.Overflow,
            });
            maker.GetVertices(letterCorners);
            form = new Form { At = new Vector2[letterCorners.Count], Uv = new Vector2[letterCorners.Count] };
            for (int i = 0; i < letterCorners.Count; i++) { form.At[i] = letterCorners[i].position; form.Uv[i] = letterCorners[i].uv0; }
            return forms[key] = form;
        }

        private static void Line(Word w, int size, float dx, float dy, Color color, float scale)
        {
            var form = FormOf(w, size);
            // whole pixels, so that the letters are sharp
            float k = 1f / scale, z = Mathf.Max(1, Mathf.RoundToInt(w.Size * scale)) / (float)size * k, x = Mathf.Round((w.R.center.x + dx) * scale) * k, y = Mathf.Round((w.R.center.y + dy) * scale) * k;
            for (int i = 0; i + 3 < form.At.Length; i += 4)
            {
                Vector2 a = form.At[i], b = form.At[i + 1], c = form.At[i + 2], d = form.At[i + 3];
                if (a.x == c.x) continue; // a space
                Quad(new Vector2(x + a.x * z, y - a.y * z), new Vector2(x + b.x * z, y - b.y * z), new Vector2(x + c.x * z, y - c.y * z), new Vector2(x + d.x * z, y - d.y * z), form.Uv[i], form.Uv[i + 1], form.Uv[i + 2], form.Uv[i + 3], color);
            }
        }

        // ---------- Little flags ----------

        private const int Across = 8, Down = 16, CellWide = 64, CellHigh = 40;
        private static Texture2D sheet;
        private static readonly Dictionary<Texture2D, int> cells = new Dictionary<Texture2D, int>();
        private static readonly List<(Rect r, Texture2D flag, Color color)> flags = new List<(Rect, Texture2D, Color)>();

        /// <summary>A box with one colour, or a flag when there is one.</summary>
        public static void Box(Rect r, Color color, Texture2D flag = null) => flags.Add((r, flag, color));

        /// <summary>Draws all the boxes and flags, in the order in which they came.</summary>
        public static void SendFlags()
        {
            if (flags.Count == 0) return;
            bool fresh = sheet == null;
            foreach (var f in flags)
                if (f.flag != null && !cells.ContainsKey(f.flag))
                {
                    if (cells.Count >= Across * Down - 1) { cells.Clear(); foreach (var g in flags) if (g.flag != null && cells.Count < Across * Down - 1) cells[g.flag] = cells.Count + 1; }
                    else cells[f.flag] = cells.Count + 1; // number 0 is white
                    fresh = true;
                }
            if (fresh) MakeSheet();
            if (pictures == null) pictures = Make(0f);
            foreach (var f in flags)
            {
                int n = f.flag != null && cells.TryGetValue(f.flag, out int c) ? c : 0;
                float u0 = n % Across / (float)Across, v0 = n / Across / (float)Down, u1 = u0 + 1f / Across, v1 = v0 + 1f / Down, e = 1.5f / (Across * CellWide), g = 1.5f / (Down * CellHigh);
                u0 += e; u1 -= e; v0 += g; v1 -= g;
                Quad(new Vector2(f.r.x, f.r.yMax), new Vector2(f.r.x, f.r.y), new Vector2(f.r.xMax, f.r.y), new Vector2(f.r.xMax, f.r.yMax), new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0), Right(f.color));
            }
            flags.Clear();
            Send(pictures, sheet);
        }

        // All the flags next to each other in one picture.
        private static void MakeSheet()
        {
            if (sheet == null) sheet = new Texture2D(Across * CellWide, Down * CellHigh, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp, name = "flags" };
            var before = RenderTexture.active;
            bool srgb = GL.sRGBWrite;
            GL.sRGBWrite = true; // the screen drawing turns this off, and then all colours come out too dark
            var one = RenderTexture.GetTemporary(CellWide, CellHigh, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var white = new Color32[CellWide * CellHigh];
            for (int i = 0; i < white.Length; i++) white[i] = new Color32(255, 255, 255, 255);
            sheet.SetPixels32(0, 0, CellWide, CellHigh, white);
            var half = RenderTexture.GetTemporary(CellWide * 2, CellHigh * 2, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            foreach (var p in cells)
            {
                if (p.Key == null) continue;
                Graphics.Blit(p.Key, half);
                Graphics.Blit(half, one);
                RenderTexture.active = one;
                sheet.ReadPixels(new Rect(0, 0, CellWide, CellHigh), p.Value % Across * CellWide, p.Value / Across * CellHigh, false);
            }
            sheet.Apply(false);
            RenderTexture.active = before;
            GL.sRGBWrite = srgb;
            RenderTexture.ReleaseTemporary(one);
            RenderTexture.ReleaseTemporary(half);
        }
    }
}
