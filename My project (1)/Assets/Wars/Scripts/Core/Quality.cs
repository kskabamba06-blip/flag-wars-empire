using UnityEngine;

namespace Wars
{
    /// <summary>
    /// How good the 3D pictures are. Auto looks at the speed and makes them simpler when this computer or phone is too slow;
    /// Low, Medium and High always stay as they are.
    /// </summary>
    public static class Quality
    {
        public const int Auto = 0, Low = 1, Medium = 2, High = 3;
        public static readonly string[] Names = { "Auto", "Low", "Medium", "High" };

        private static int chosen = -1;

        public static int Level
        {
            get
            {
                if (chosen < 0) chosen = Mathf.Clamp(PlayerPrefs.GetInt("Quality", Auto), Auto, High);
                return chosen;
            }
        }

        public static void Choose(int level)
        {
            chosen = Mathf.Clamp(level, Auto, High);
            PlayerPrefs.SetInt("Quality", chosen);
            PlayerPrefs.Save();
            Stage3D.Again();
        }

        /// <summary>Four buttons next to each other. Call it from OnGUI.</summary>
        public static void Draw(Rect r)
        {
            float each = r.width / Names.Length;
            for (int i = 0; i < Names.Length; i++)
                if (Ui.IconButton(new Rect(r.x + i * each + 3f, r.y, each - 6f, r.height), null, Names[i], i == Level)) Choose(i);
        }
    }
}
