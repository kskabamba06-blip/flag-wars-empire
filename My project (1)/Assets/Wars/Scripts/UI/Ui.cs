using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Wars
{
    /// <summary>Shared looks for every screen: white rounded panels, round buttons with icons, and map labels.</summary>
    public static class Ui
    {
        /// <summary>Everything is made for a screen 1080 high. In a small window it is drawn bigger than that, so that the letters can still be read.</summary>
        public static float Scale => Application.isMobilePlatform
            ? Mathf.Min(Screen.height / 700f, Screen.width / 1440f) // a small screen: as big as still fits
            : Mathf.Max(Screen.height / 1080f, Mathf.Min(0.74f, Mathf.Min(Screen.height / 700f, Screen.width / 1440f)));
        public static float Width => Screen.width / Scale;
        public static float Height => Screen.height / Scale;

        public static GUIStyle Panel, Bar, Title, Text, Small, Button, ButtonOn, Field, MapName, Big, Row, Centre, SmallCentre, Dark, Shade;
        public static readonly Color Ink = new Color(0.1f, 0.11f, 0.14f);
        public static readonly Color Soft = new Color(0.38f, 0.4f, 0.47f);
        public static readonly Color Accent = new Color(0.2f, 0.45f, 1f);

        private static readonly List<Texture2D> textures = new List<Texture2D>();
        private static GUIStyle round, underButton;

        /// <summary>Call first in every OnGUI: sizes everything for this screen and makes the styles once.</summary>
        public static void Begin()
        {
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));
            if (Panel != null && Panel.normal.background != null) return;
            foreach (var t in textures) if (t != null) Object.Destroy(t);
            textures.Clear();

            Panel = Box(Rounded(20f, new Color(0.99f, 0.99f, 1f, 0.97f), new Color(0.965f, 0.97f, 0.99f, 0.97f), new Color(0.72f, 0.75f, 0.83f, 0.9f)));
            Bar = new GUIStyle { normal = { background = Plain(new Color(0.98f, 0.98f, 1f, 0.97f)) } };
            Dark = Box(Rounded(20f, new Color(0.12f, 0.13f, 0.17f, 0.88f), new Color(0.08f, 0.09f, 0.12f, 0.88f), new Color(0.3f, 0.32f, 0.4f, 0.6f)));
            Shade = new GUIStyle { normal = { background = Plain(new Color(0f, 0f, 0f, 0.42f)) } };
            round = Box(Rounded(6f, Color.white, Color.white, Color.white));
            underButton = Box(Rounded(20f, new Color(0f, 0f, 0f, 0.16f), new Color(0f, 0f, 0f, 0.16f), new Color(0f, 0f, 0f, 0.08f)));

            Title = Words(25, FontStyle.Bold, Ink);
            Text = Words(17, FontStyle.Normal, Ink);
            Text.wordWrap = true;
            Small = Words(14, FontStyle.Normal, Soft);
            Small.wordWrap = true;
            Big = Words(84, FontStyle.Bold, Ink);
            Big.alignment = TextAnchor.MiddleCenter;
            MapName = Words(16, FontStyle.Bold, Ink);
            MapName.alignment = TextAnchor.MiddleCenter;
            MapName.padding = new RectOffset();
            MapName.clipping = TextClipping.Overflow;
            Centre = Words(17, FontStyle.Normal, Ink);
            Centre.alignment = TextAnchor.MiddleCenter;
            SmallCentre = Words(14, FontStyle.Normal, Soft);
            SmallCentre.alignment = TextAnchor.MiddleCenter;
            Row = Words(16, FontStyle.Normal, Ink);
            Row.alignment = TextAnchor.MiddleLeft;
            Row.clipping = TextClipping.Clip;

            Button = ButtonStyle(new Color(0.925f, 0.935f, 0.975f), new Color(0.89f, 0.905f, 0.96f), new Color(0.75f, 0.79f, 0.9f, 1f), Ink);
            ButtonOn = ButtonStyle(new Color(0.25f, 0.5f, 1f), new Color(0.17f, 0.41f, 0.96f), new Color(0.15f, 0.36f, 0.88f, 1f), Color.white);

            var field = Rounded(10f, Color.white, Color.white, new Color(0.62f, 0.66f, 0.75f, 1f));
            var typing = Rounded(10f, Color.white, Color.white, new Color(0.2f, 0.45f, 1f, 1f));
            Field = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 18, padding = new RectOffset(12, 12, 7, 7), border = new RectOffset(22, 22, 22, 22),
            };
            foreach (var state in new[] { Field.normal, Field.hover, Field.focused, Field.active, Field.onNormal, Field.onHover, Field.onFocused, Field.onActive })
            {
                state.background = state == Field.focused || state == Field.onFocused ? typing : field;
                state.textColor = Ink;
            }
        }

        // ---------- Words, in the player's language ----------

        private class Lines { public string[] Text; public float Width; }

        private static readonly Dictionary<(string, int, bool, int), Lines> broken = new Dictionary<(string, int, bool, int), Lines>();

        /// <summary>Like GUI.Label, but it translates the words first, and Arabic is drawn from right to left.</summary>
        public static void Label(Rect r, string text, GUIStyle style)
        {
            text = Lang.T(text);
            if (!Lang.IsArabic(text)) { GUI.Label(r, text, style); return; }
            if (Event.current.type != EventType.Repaint) return;

            var lines = Break(text, style, style.wordWrap ? r.width : 0f);
            float step = Step(style);
            int across = (int)style.alignment % 3, down = (int)style.alignment / 3; // 0 = left or top, 1 = middle, 2 = right or bottom
            float inside = r.height - (down == 1 ? 0f : style.padding.vertical);
            float y = r.y + (down == 1 ? 0f : style.padding.top) + (inside - step * lines.Text.Length) * down / 2f;
            // Text that starts on the left stays there, next to its icon, but its lines begin on the right of each other.
            float width = across == 0 ? lines.Width : r.width;

            var font = style.font;
            var thick = style.fontStyle;
            var anchor = style.alignment;
            var clipping = style.clipping;
            bool wrap = style.wordWrap;
            Arabic(style);
            style.alignment = across == 1 ? TextAnchor.MiddleCenter : TextAnchor.MiddleRight;
            style.clipping = TextClipping.Overflow; // the font is tall, but there is almost nothing in its top and bottom
            foreach (string line in lines.Text)
            {
                GUI.Label(new Rect(r.x, y, width, step), line, style);
                y += step;
            }
            style.font = font;
            style.fontStyle = thick;
            style.alignment = anchor;
            style.clipping = clipping;
            style.wordWrap = wrap;
        }

        /// <summary>How big these words are in the player's language, on one line.</summary>
        public static Vector2 Size(GUIStyle style, string text)
        {
            text = Lang.T(text);
            if (!Lang.IsArabic(text)) return style.CalcSize(new GUIContent(text));
            return new Vector2(Break(text, style, 0f).Width, Step(style) + style.padding.vertical);
        }

        /// <summary>How high these words are in the player's language, when they get this much room.</summary>
        public static float HeightOf(GUIStyle style, string text, float width)
        {
            text = Lang.T(text);
            if (!Lang.IsArabic(text)) return style.CalcHeight(new GUIContent(text), width);
            return Break(text, style, style.wordWrap ? width : 0f).Text.Length * Step(style) + style.padding.vertical;
        }

        private static float Step(GUIStyle style) => Mathf.Round(style.fontSize * 1.3f);

        private static void Arabic(GUIStyle style)
        {
            style.font = Lang.ArabicFont(style.fontStyle == FontStyle.Bold);
            style.fontStyle = FontStyle.Normal;
            style.wordWrap = false;
        }

        // The line breaks are made here, because the first words of Arabic are on the right of the first line. No room given = one line.
        private static Lines Break(string text, GUIStyle style, float room)
        {
            var key = (text, style.fontSize, style.fontStyle == FontStyle.Bold, (int)room);
            if (broken.TryGetValue(key, out var known)) return known;
            if (broken.Count > 1000) broken.Clear();

            var font = style.font;
            var thick = style.fontStyle;
            bool wrap = style.wordWrap;
            Arabic(style);
            float WidthOf(string line) => style.CalcSize(new GUIContent(Lang.Shape(line))).x;
            var made = new List<string>();
            foreach (string part in text.Split('\n'))
            {
                string line = "";
                foreach (string word in part.Split(' '))
                {
                    string longer = line == "" ? word : line + " " + word;
                    if (room > 0f && line != "" && WidthOf(longer) > room)
                    {
                        made.Add(line);
                        line = word;
                    }
                    else line = longer;
                }
                made.Add(line);
            }
            var lines = new Lines { Text = new string[made.Count] };
            for (int i = 0; i < made.Count; i++)
            {
                lines.Width = Mathf.Max(lines.Width, WidthOf(made[i]));
                lines.Text[i] = Lang.Shape(made[i]);
            }
            style.font = font;
            style.fontStyle = thick;
            style.wordWrap = wrap;
            return broken[key] = lines;
        }

        // ---------- Windows that always fit ----------

        /// <summary>A place for a window in the middle of the screen. If the screen is too small for it, everything is drawn smaller until Begin is called again.</summary>
        public static Rect Middle(float width, float height)
        {
            var centre = new Vector2(Width / 2f, Height / 2f);
            Shrink(centre, Mathf.Min((Height - 24f) / height, (Width - 24f) / width));
            return new Rect(centre.x - width / 2f, centre.y - height / 2f, width, height);
        }

        /// <summary>Draws everything smaller, towards one point, until Begin is called again. Does nothing from 1 up.</summary>
        public static void Shrink(Vector2 towards, float times)
        {
            float k = Mathf.Min(1f, times);
            GUI.matrix = Matrix4x4.TRS(towards * (Scale * (1f - k)), Quaternion.identity, new Vector3(Scale * k, Scale * k, 1f));
        }

        /// <summary>Where this really is on the screen, also after Shrink.</summary>
        public static Rect Drawn(Rect r)
        {
            Vector2 from = GUI.matrix.MultiplyPoint3x4(r.min) / Scale, to = GUI.matrix.MultiplyPoint3x4(r.max) / Scale;
            return Rect.MinMaxRect(from.x, from.y, to.x, to.y);
        }

        // ---------- Buttons ----------

        /// <summary>A shaded button with an icon to the left of its text (or a button with only an icon).</summary>
        public static bool IconButton(Rect r, string icon, string text, bool on = false)
        {
            if (Event.current.type == EventType.Repaint) underButton.Draw(new Rect(r.x, r.y + 3f, r.width, r.height), false, false, false, false);
            bool pressed = GUI.Button(r, GUIContent.none, on ? ButtonOn : Button);
            if (pressed) WarSound.Click();
            if (Event.current.type != EventType.Repaint) return pressed;

            float size = Mathf.Min(24f, r.height * 0.6f);
            var style = on ? ButtonOn : Button;
            float textWidth = string.IsNullOrEmpty(text) ? 0f : Ui.Size(style, text).x - style.padding.horizontal;
            bool hasIcon = !string.IsNullOrEmpty(icon);
            float total = textWidth + (hasIcon ? size : 0f) + (hasIcon && textWidth > 0f ? 10f : 0f);
            float x = r.center.x - total / 2f;
            if (hasIcon)
            {
                Icon(new Rect(x, r.center.y - size / 2f, size, size), icon, on ? Color.white : Ink);
                x += size + 10f;
            }
            if (textWidth > 0f) ButtonText(new Rect(x, r.y, textWidth + 4f, r.height), text, 17, on ? Color.white : Ink);
            return pressed;
        }

        /// <summary>A bar button: icon above a small word. "On" ones are lit.</summary>
        public static bool BarButton(Rect r, string icon, string text, bool on = false)
        {
            bool over = GUI.enabled && r.Contains(Event.current.mousePosition);
            bool pressed = GUI.Button(r, GUIContent.none, GUIStyle.none);
            if (pressed) WarSound.Click();
            if (Event.current.type != EventType.Repaint) return pressed;
            if (on) Round(r, new Color(0.84f, 0.875f, 1f));
            else if (over) Round(r, new Color(0f, 0f, 0f, 0.07f));
            Color color = !GUI.enabled ? new Color(0.65f, 0.67f, 0.72f) : on ? Accent : Ink;
            bool word = !string.IsNullOrEmpty(text);
            float size = word ? 28f : 30f;
            Icon(new Rect(r.center.x - size / 2f, word ? r.y + (r.height - 48f) / 2f : r.center.y - size / 2f, size, size), icon, color);
            if (word) ButtonText(new Rect(r.x, r.yMax - (r.height - 48f) / 2f - 18f, r.width, 18f), text, 14, color);
            return pressed;
        }

        /// <summary>Just an icon that lights up under the mouse.</summary>
        public static bool Flat(Rect r, string icon) => BarButton(r, icon, null);

        public static void Icon(Rect r, string icon, Color color)
        {
            var old = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, color.a * old.a);
            GUI.DrawTexture(r, Icons.Get(icon));
            GUI.color = old;
        }

        private static void ButtonText(Rect r, string text, int size, Color color)
        {
            MapName.fontSize = size;
            MapName.normal.textColor = MapName.hover.textColor = color;
            Ui.Label(r, text, MapName);
        }

        // ---------- On the map ----------

        private static Font latin;

        /// <summary>Text with a dark edge, readable on any land or sea.</summary>
        public static void MapText(Rect r, string text, int size, float alpha = 1f, Color? color = null)
        {
            if (UiBatch.On)
            {
                text = Lang.T(text);
                bool arabic = Lang.IsArabic(text);
                Color full = color ?? Color.white;
                full.a = alpha * GUI.color.a;
                if (latin == null) latin = MapName.font != null ? MapName.font : GUI.skin.font != null ? GUI.skin.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                UiBatch.Add(r, arabic ? Lang.Shape(text) : text, size, full, arabic ? Lang.ArabicFont(true) : latin, arabic ? FontStyle.Normal : FontStyle.Bold, size >= 20 ? 1.8f : 1.2f);
                return;
            }
            MapName.fontSize = size;
            MapName.normal.textColor = MapName.hover.textColor = new Color(0.02f, 0.04f, 0.08f, 0.8f * alpha);
            float d = size >= 20 ? 1.8f : 1.2f;
            if (size < 16) // there are many small ones, and two dark copies are enough for them
            {
                Ui.Label(new Rect(r.x - 1f, r.y - 0.8f, r.width, r.height), text, MapName);
                Ui.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), text, MapName);
            }
            else
            {
                Ui.Label(new Rect(r.x - d, r.y, r.width, r.height), text, MapName);
                Ui.Label(new Rect(r.x + d, r.y, r.width, r.height), text, MapName);
                Ui.Label(new Rect(r.x, r.y - d, r.width, r.height), text, MapName);
                Ui.Label(new Rect(r.x, r.y + d, r.width, r.height), text, MapName);
            }
            Color inside = color ?? Color.white;
            MapName.normal.textColor = MapName.hover.textColor = new Color(inside.r, inside.g, inside.b, alpha);
            Ui.Label(r, text, MapName);
        }

        /// <summary>A flag with a soft shadow and a thin light edge, keeping its shape. False when there is no picture.</summary>
        public static bool Flag(Vector2 centre, float height, Texture2D flag)
        {
            if (flag == null) return false;
            float w = Mathf.Min(height * flag.width / flag.height, height * 2f);
            var r = new Rect(centre.x - w / 2f, centre.y - height / 2f, w, height);
            Fill(new Rect(r.x, r.y + 1f, r.width + 3f, r.height + 2f), new Color(0f, 0f, 0f, 0.4f));
            Fill(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), new Color(1f, 1f, 1f, 0.9f));
            GUI.DrawTexture(r, flag, ScaleMode.StretchToFill);
            return true;
        }

        // ---------- Plain shapes ----------

        public static void Fill(Rect r, Color color)
        {
            var old = GUI.color;
            GUI.color = color * old.a;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        /// <summary>A filled box with rounded corners.</summary>
        /// <summary>Colours that must look exactly right. A browser draws them lighter than Windows does, so there they are made darker first.</summary>
#if UNITY_WEBGL && !UNITY_EDITOR
        public static Color Exact(Color c) => c.linear;
#else
        public static Color Exact(Color c) => c;
#endif

        public static void Round(Rect r, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = color;
            round.Draw(r, false, false, false, false);
            GUI.color = old;
        }

        public static string Short(double n)
        {
            if (n >= 1e12) return (n / 1e12).ToString("0.##", CultureInfo.InvariantCulture) + " trillion";
            if (n >= 1e9) return (n / 1e9).ToString("0.##", CultureInfo.InvariantCulture) + " billion";
            if (n >= 1e6) return (n / 1e6).ToString("0.#", CultureInfo.InvariantCulture) + " million";
            return n.ToString("N0", CultureInfo.InvariantCulture);
        }

        private static GUIStyle Words(int size, FontStyle font, Color color) =>
            new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = font, normal = { textColor = color }, hover = { textColor = color } };

        private static GUIStyle Box(Texture2D background) =>
            new GUIStyle { border = new RectOffset(22, 22, 22, 22), normal = { background = background } };

        private static GUIStyle ButtonStyle(Color top, Color bottom, Color edge, Color text)
        {
            var s = new GUIStyle
            {
                fontSize = 17, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                margin = new RectOffset(3, 3, 3, 3), padding = new RectOffset(12, 12, 4, 4), border = new RectOffset(22, 22, 22, 22),
            };
            s.normal.background = Rounded(20f, top, bottom, edge);
            s.hover.background = Rounded(20f, Color.Lerp(top, Accent, 0.12f), Color.Lerp(bottom, Accent, 0.16f), Color.Lerp(edge, Accent, 0.5f));
            s.active.background = Rounded(20f, Color.Lerp(bottom, Color.black, 0.14f), Color.Lerp(top, Color.black, 0.12f), edge);
            s.normal.textColor = s.hover.textColor = s.active.textColor = text;
            return s;
        }

        // A rounded box shaded from top to bottom, with a bright line inside the top edge.
        // It is drawn in a style with 22-pixel borders, so the corners keep their shape at any size.
        private static Texture2D Rounded(float radius, Color top, Color bottom, Color edge)
        {
            const int n = 48;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = Mathf.Max(Mathf.Abs(x + 0.5f - n / 2f) - (n / 2f - radius), 0f);
                    float dy = Mathf.Max(Mathf.Abs(y + 0.5f - n / 2f) - (n / 2f - radius), 0f);
                    float inside = radius - Mathf.Sqrt(dx * dx + dy * dy); // pixels in from the edge
                    Color c = Color.Lerp(bottom, top, (y + 0.5f) / n);
                    if (y > n - 4 && inside > 1.5f) c = Color.Lerp(c, Color.white, 0.12f);
                    c = Color.Lerp(edge, c, Mathf.Clamp01(inside - 1f));
                    c.a *= Mathf.Clamp01(inside + 0.5f);
                    pixels[y * n + x] = c;
                }
            t.SetPixels(pixels);
            t.Apply();
            textures.Add(t);
            return t;
        }

        private static Texture2D Plain(Color color)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, color);
            t.Apply();
            textures.Add(t);
            return t;
        }
    }
}
