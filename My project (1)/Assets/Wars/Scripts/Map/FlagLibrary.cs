using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// Flag pictures by name:
    ///   "fr"                                a country flag from Resources/Flags (two-letter country code)
    ///   "stripes:h:FF0000:FFFFFF:0000FF"    a three-stripe flag made in the editor (h = lying, v = standing)
    ///   "draw:..."                          a flag from the past, see FlagPainter
    ///   "file:mine.png"                     your own picture from the MyFlags folder
    /// </summary>
    public static class FlagLibrary
    {
        private static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        private static List<string> codes;

        public static string MyFlagsFolder => Path.Combine(Application.persistentDataPath, "MyFlags");

        // Unity can keep static data between two Plays, so start clean each time.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear()
        {
            cache.Clear();
            codes = null;
        }

        /// <summary>The flag picture, or null when there is none.</summary>
        public static Texture2D Get(string flag)
        {
            if (string.IsNullOrEmpty(flag)) return null;
            if (cache.TryGetValue(flag, out var texture)) return texture;

            if (flag.StartsWith("stripes:")) texture = DrawStripes(flag);
            else if (flag.StartsWith("draw:")) texture = FlagPainter.Paint(flag);
            else if (flag.StartsWith("file:")) texture = LoadFile(flag.Substring(5));
            else texture = Resources.Load<Texture2D>("Flags/" + flag.ToLowerInvariant());

            cache[flag] = texture;
            return texture;
        }

        /// <summary>A black flag: its armies need a light edge, or nobody sees them on their own land.</summary>
        public static bool IsBlack(string flag) => flag != null && (flag == "draw:h 111111" || flag.StartsWith("draw:h 111111;"));

        /// <summary>Every country flag in Resources/Flags, A to Z.</summary>
        public static List<string> Codes
        {
            get
            {
                if (codes != null) return codes;
                codes = new List<string>();
                foreach (var t in Resources.LoadAll<Texture2D>("Flags"))
                {
                    codes.Add(t.name);
                    cache[t.name] = t;
                }
                codes.Sort();
                return codes;
            }
        }

        /// <summary>Pictures the player has put in the MyFlags folder.</summary>
        public static List<string> MyFlags()
        {
            var found = new List<string>();
            Directory.CreateDirectory(MyFlagsFolder);
            foreach (var path in Directory.GetFiles(MyFlagsFolder))
            {
                string ext = Path.GetExtension(path).ToLowerInvariant();
                if (ext == ".png" || ext == ".jpg" || ext == ".jpeg") found.Add("file:" + Path.GetFileName(path));
            }
            return found;
        }

        public static string Stripes(bool standing, Color a, Color b, Color c) =>
            $"stripes:{(standing ? "v" : "h")}:{ColorUtility.ToHtmlStringRGB(a)}:{ColorUtility.ToHtmlStringRGB(b)}:{ColorUtility.ToHtmlStringRGB(c)}";

        private static Texture2D DrawStripes(string flag)
        {
            var parts = flag.Split(':');
            if (parts.Length != 5) return null;
            bool standing = parts[1] == "v";
            const int w = 48, h = 30;
            var t = new Texture2D(w, h) { name = flag, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int stripe = standing ? x * 3 / w : (h - 1 - y) * 3 / h;
                    ColorUtility.TryParseHtmlString("#" + parts[2 + stripe], out pixels[y * w + x]);
                }
            t.SetPixels(pixels);
            t.Apply();
            return t;
        }

        private static Texture2D LoadFile(string name)
        {
            // Only plain file names: a saved map can't point outside the MyFlags folder.
            string path = Path.Combine(MyFlagsFolder, Path.GetFileName(name));
            if (!File.Exists(path)) return null;
            var t = new Texture2D(2, 2) { name = name, hideFlags = HideFlags.DontSave };
            if (!t.LoadImage(File.ReadAllBytes(path))) return null;
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }
    }
}
