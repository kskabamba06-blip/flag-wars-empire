using System.Globalization;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// Paints simple flags from a line of text, for countries of the past. Example:
    ///   "draw:h FF0000 FFFFFF;star FFD700 .5 .5 .3" = two lying stripes with a star in the middle.
    /// Shapes: h / v (stripes), disc, star, moon, sickle (colour x y size), bar and cross (colour place width),
    /// box (colour x y width height), saltire (colour width), tri (colour), wave (colour), canton (a country code in the corner).
    /// x and y go from 0 to 1, from the bottom left. Sizes are a part of the flag's height.
    /// </summary>
    public static class FlagPainter
    {
        private const int W = 240, H = 150, Samples = 2;

        public static Texture2D Paint(string flag)
        {
            var shapes = flag.Substring("draw:".Length).Split(';');
            var words = new string[shapes.Length][];
            var colors = new Color[shapes.Length][];
            var numbers = new float[shapes.Length][];
            for (int i = 0; i < shapes.Length; i++)
            {
                words[i] = shapes[i].Trim().Split(' ');
                colors[i] = new Color[words[i].Length];
                numbers[i] = new float[8];
                for (int k = 1; k < words[i].Length; k++)
                {
                    ColorUtility.TryParseHtmlString("#" + words[i][k], out colors[i][k]);
                    if (k < 8) float.TryParse(words[i][k], NumberStyles.Float, CultureInfo.InvariantCulture, out numbers[i][k]);
                }
            }

            var pixels = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    Color sum = Color.clear;
                    for (int s = 0; s < Samples * Samples; s++)
                    {
                        float u = (x + (s % Samples + 0.5f) / Samples) / W, v = (y + (s / Samples + 0.5f) / Samples) / H;
                        Color c = Color.gray;
                        for (int i = 0; i < shapes.Length; i++) Draw(words[i], colors[i], numbers[i], u, v, ref c);
                        sum += c;
                    }
                    pixels[y * W + x] = sum / (Samples * Samples);
                }
            for (int i = 0; i < shapes.Length; i++)
                if (words[i][0] == "canton" && words[i].Length > 1) Corner(pixels, FlagLibrary.Get(words[i][1]));

            var t = new Texture2D(W, H) { name = flag, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            t.SetPixels(pixels);
            t.Apply();
            return t;
        }

        private static void Draw(string[] word, Color[] color, float[] n, float u, float v, ref Color c)
        {
            if (word.Length < 2) return;
            float wide = W / (float)H;
            // Where this spot is, seen from the middle of the shape, in parts of the flag's height.
            var p = new Vector2((u - n[2]) * wide, v - n[3]);
            switch (word[0])
            {
                case "h": c = color[1 + Mathf.Clamp((int)((1f - v) * (word.Length - 1)), 0, word.Length - 2)]; return;
                case "v": c = color[1 + Mathf.Clamp((int)(u * (word.Length - 1)), 0, word.Length - 2)]; return;
                case "disc": if (p.magnitude < n[4]) c = color[1]; return;
                case "star": if (InStar(p / Mathf.Max(0.01f, n[4]))) c = color[1]; return;
                case "moon":
                    if (p.magnitude >= n[4]) return;
                    c = (p - new Vector2(n[4] * 0.3f, 0f)).magnitude < n[4] * 0.8f && word.Length > 5 ? color[5] : color[1];
                    return;
                case "sickle":
                {
                    bool blade = p.magnitude < n[4] && (p - new Vector2(-n[4] * 0.28f, n[4] * 0.2f)).magnitude > n[4] * 0.84f;
                    bool handle = Mathf.Abs(p.x - p.y) < n[4] * 0.2f && p.x > -n[4] * 0.75f && p.x < n[4] * 0.35f;
                    if (blade || handle) c = color[1];
                    return;
                }
                case "bar": if (Mathf.Abs(v - n[2]) < n[3] / 2f) c = color[1]; return; // a lying bar
                case "box": if (Mathf.Abs(u - n[2]) < n[4] / 2f && Mathf.Abs(v - n[3]) < n[5] / 2f) c = color[1]; return; // colour, middle x y, width, height
                case "cross": if (Mathf.Abs((u - n[2]) * wide) < n[3] / 2f || Mathf.Abs(v - 0.5f) < n[3] / 2f) c = color[1]; return;
                case "saltire": if (Mathf.Abs(v - u) < n[2] || Mathf.Abs(v - 1f + u) < n[2]) c = color[1]; return;
                case "tri": if (u < 0.4f * (1f - Mathf.Abs(v - 0.5f) * 2f)) c = color[1]; return;
                case "wave": if (u > 0.12f && u < 0.72f && Mathf.Abs(v - 0.5f - 0.2f * Mathf.Sin(u * 14f)) < 0.08f * (1.4f - u)) c = color[1]; return;
            }
        }

        private static bool InStar(Vector2 p)
        {
            float turn = Mathf.PI * 2f / 5f, angle = Mathf.Repeat(Mathf.Atan2(p.x, p.y), turn);
            if (angle > turn / 2f) angle = turn - angle;
            // Inside the line from a point of the star (distance 1) to the next inner corner (distance 0.382).
            var a = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * p.magnitude;
            var tip = new Vector2(1f, 0f);
            var inner = new Vector2(Mathf.Cos(turn / 2f), Mathf.Sin(turn / 2f)) * 0.382f;
            return (inner.x - tip.x) * (a.y - tip.y) - (inner.y - tip.y) * (a.x - tip.x) > 0f;
        }

        // Copies another flag into the top left corner.
        private static void Corner(Color[] pixels, Texture2D small)
        {
            if (small == null) return;
            const int w = W / 2, h = H / 2;
            var copy = RenderTexture.GetTemporary(w, h, 0);
            Graphics.Blit(small, copy);
            var before = RenderTexture.active;
            RenderTexture.active = copy;
            var t = new Texture2D(w, h);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(copy);
            var c = t.GetPixels();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) pixels[(y + H - h) * W + x] = c[y * w + x];
            Object.Destroy(t);
        }
    }
}
