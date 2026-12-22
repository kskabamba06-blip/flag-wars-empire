using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// Everything you hear: bombs, guns and ships of the wars on the screen, the music, and the two buttons that turn them off.
    /// The sounds are in Resources/Sounds (made by Tools/make_sounds.py).
    /// </summary>
    public class WarSound : MonoBehaviour
    {
        private const int Voices = 16;
        private const float MusicLoud = 0.26f;

        private static WarSound me;
        private static readonly Rect Buttons = new Rect(20f, -72f, 112f, 54f); // from the bottom left corner

        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private readonly AudioSource[] voices = new AudioSource[Voices];
        private readonly float[] voiceEnds = new float[Voices];
        private AudioSource calm, battle;
        private bool sounds, music, atWar, swords;
        private float guns, nextGun, nextBlast, nextBugle = -1f;
        private int warFrame;

        private void Awake()
        {
            me = this;
            sounds = PlayerPrefs.GetInt("Sounds", 1) == 1;
            music = PlayerPrefs.GetInt("Music", 1) == 1;
            foreach (var clip in Resources.LoadAll<AudioClip>("Sounds")) clips[clip.name] = clip;
            for (int i = 0; i < Voices; i++) voices[i] = Source(null);
            calm = Source("calm");
            battle = Source("battle");
        }

        private void OnDestroy()
        {
            if (me == this) me = null;
        }

        private AudioSource Source(string song)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            if (song == null) return s;
            s.loop = true;
            s.volume = 0f;
            s.priority = 0;
            clips.TryGetValue(song, out AudioClip clip);
            s.clip = clip;
            return s;
        }

        // ---------- What the rest of the game calls ----------

        public static void Click() => Say("click", 0.35f);
        public static void Win() => Say("win", 0.8f);
        public static void Lose() => Say("lose", 0.8f);

        private static void Say(string name, float loud)
        {
            if (me != null) me.Play(name, loud, 0f, 1f);
        }

        /// <summary>Call it every frame while you are in a war: it plays the battle music, and a bugle when the war starts.</summary>
        public static void InWar()
        {
            if (me == null) return;
            if (!me.atWar && Time.unscaledTime > me.nextBugle) Say("war", 0.55f);
            me.atWar = true;
            me.warFrame = Time.frameCount;
            me.nextBugle = Time.unscaledTime + 20f; // not again when you only looked at the menu
        }

        /// <summary>Plays what happens in a war that is being drawn. Near the middle of the screen and from close by it is louder.</summary>
        public static void Hear(LiveWar war, MapLabels labels, Camera cam)
        {
            if (me != null) me.Listen(war, labels, cam);
        }

        /// <summary>One sound of a battle that is being led. The name gets a number when there are more of them: "gun" 4 is gun1 to gun4.</summary>
        public static void InBattle(string name, int many, float loud, float pan)
        {
            if (me != null) me.Play(many > 0 ? name + Random.Range(1, many + 1) : name, loud, Mathf.Clamp(pan, -0.8f, 0.8f), Random.Range(0.88f, 1.12f));
        }

        /// <summary>Is this place on the screen, counted from the bottom left, on the sound buttons?</summary>
        public static bool Covers(Vector2 screen) => me != null && (Place().Contains(At(screen)) || MapCamera.Turned && !HideCompass && Compass().Contains(At(screen)));

        private static Vector2 At(Vector2 screen) => new Vector2(screen.x / Ui.Scale, (Screen.height - screen.y) / Ui.Scale);

        // Above the sound buttons, only while the map is turned: it puts north up again.
        private static Rect Compass() { var r = Place(); return new Rect(r.x, r.y - 62f, 56f, 56f); }

        /// <summary>True while a town or a battle covers the map.</summary>
        public static bool HideCompass => Camera.main == null || Camera.main.cullingMask == 0;

        // ---------- The war ----------

        private void Listen(LiveWar war, MapLabels labels, Camera cam)
        {
            bool moving = war.Clock > war.HeardUntil && war.Winner < 0;
            war.HeardUntil = war.Clock;
            float near = Mathf.Clamp(22f / cam.orthographicSize, 0.22f, 1f);

            foreach (var b in war.Blasts)
            {
                if (b.Heard) continue;
                b.Heard = true;
                if (Time.unscaledTime < nextBlast || !Where(labels, cam, b.At, out float pan, out float loud)) continue;
                nextBlast = Time.unscaledTime + 0.07f; // in a big war many fall at once: that would only be noise
                if (war.Old) Play("thud" + Random.Range(1, 4), loud * near * (b.Big ? 0.75f : 0.5f), pan, Random.Range(0.8f, 1.15f)); // a stone from a catapult
                else Play(b.Big ? "bigboom" + Random.Range(1, 3) : "boom" + Random.Range(1, 5), loud * near * (b.Big ? 0.7f : 0.5f), pan, Random.Range(0.86f, 1.14f));
            }
            foreach (var s in war.Shots)
            {
                if (s.Heard) continue;
                s.Heard = true;
                if (s.T > 0.2f || !Where(labels, cam, s.Start, out float pan, out float loud)) continue;
                if (s.Ship) Play("horn", loud * near * 0.4f, pan, Random.Range(0.85f, 1.1f));
                else if (war.Old) { if (!s.March) Play("arrows" + Random.Range(1, 4), loud * near * 0.5f, pan, Random.Range(0.85f, 1.15f)); }
                else if (!s.March) Play(Random.value < 0.6f ? "cannon" + Random.Range(1, 4) : "rocket" + Random.Range(1, 3), loud * near * 0.42f, pan, Random.Range(0.9f, 1.1f));
            }

            if (!moving) return;
            int armies = 0;
            foreach (var u in war.Units)
                if (u.Seen > 0.5f && Where(labels, cam, u.At, out _, out _)) armies++;
            guns = Mathf.Max(guns, Mathf.Clamp01(armies / 24f) * near);
            swords = war.Old;
        }

        private static bool Where(MapLabels labels, Camera cam, Vector2 lonLat, out float pan, out float loud)
        {
            pan = loud = 0f;
            if (!labels.OnScreen(cam, lonLat, out Vector2 p)) return false;
            float x = p.x / Ui.Width * 2f - 1f, y = p.y / Ui.Height * 2f - 1f;
            if (Mathf.Abs(x) > 1.1f || Mathf.Abs(y) > 1.1f) return false;
            pan = Mathf.Clamp(x * 0.7f, -0.7f, 0.7f);
            loud = 1f - 0.4f * Mathf.Clamp01(new Vector2(x, y).magnitude);
            return true;
        }

        // ---------- Playing ----------

        private void Play(string name, float loud, float pan, float pitch, float wait = 0f)
        {
            if (!sounds || loud < 0.02f || !clips.TryGetValue(name, out AudioClip clip)) return;
            int best = 0;
            for (int i = 1; i < Voices; i++)
                if (voiceEnds[i] < voiceEnds[best]) best = i; // a free one, or the one that is done first
            var s = voices[best];
            s.Stop();
            s.clip = clip;
            s.volume = loud;
            s.panStereo = pan;
            s.pitch = pitch;
            if (wait > 0f) s.PlayDelayed(wait); else s.Play();
            voiceEnds[best] = Time.unscaledTime + wait + clip.length / pitch;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            if (atWar && Time.frameCount > warFrame + 5) atWar = false; // frames, so that it also works on a slow phone

            // The rattle of guns, or the clash of swords: the more armies you see, the more of it.
            if (guns > 0.03f && now > nextGun)
            {
                string kind = swords ? "sword" + Random.Range(1, 7) : Random.value < 0.45f ? "gun" + Random.Range(1, 5) : "rifle" + Random.Range(1, 5);
                Play(kind, Random.Range(0.1f, 0.3f) * Mathf.Sqrt(guns), Random.Range(-0.8f, 0.8f), Random.Range(0.85f, 1.12f));
                nextGun = now + Random.Range(0.06f, 0.5f) / Mathf.Lerp(0.5f, 1.6f, guns);
            }
            guns = Mathf.MoveTowards(guns, 0f, Time.unscaledDeltaTime * 2f);

            Fade(calm, music && !atWar);
            Fade(battle, music && atWar);
        }

        private static void Fade(AudioSource song, bool on)
        {
            if (song.clip == null) return;
            if (on && !song.isPlaying) song.Play();
            song.volume = Mathf.MoveTowards(song.volume, on ? MusicLoud : 0f, Time.unscaledDeltaTime * MusicLoud / 1.8f);
            if (!on && song.isPlaying && song.volume <= 0f) song.Stop(); // it starts from the beginning the next time
        }

        // ---------- The two buttons ----------

        private static Rect Place() => new Rect(Buttons.x, Ui.Height + Buttons.y, Buttons.width, Buttons.height);

        private void OnGUI()
        {
            useGUILayout = false; // every place is worked out by hand, so half of the events are not needed
            GUI.depth = -10; // on top of every window, so you can always turn it off
            Ui.Begin();
            var r = Place();
            if (MapCamera.Turned && !HideCompass)
            {
                var c = Compass();
                GUI.Box(c, GUIContent.none, Ui.Panel);
                if (GUI.Button(c, GUIContent.none, GUIStyle.none)) { MapCamera.TurnBack(); Click(); }
                var keep = GUI.matrix;
                GUI.matrix = keep * Matrix4x4.TRS(c.center, Quaternion.Euler(0f, 0f, Map3D.Yaw), Vector3.one) * Matrix4x4.Translate(-c.center);
                Ui.Icon(new Rect(c.center.x - 20f, c.center.y - 20f, 40f, 40f), "south", Ui.Soft);
                Ui.Icon(new Rect(c.center.x - 20f, c.center.y - 20f, 40f, 40f), "north", new Color(0.86f, 0.16f, 0.18f));
                GUI.matrix = keep;
            }
            GUI.Box(r, GUIContent.none, Ui.Panel);
            if (Toggle(new Rect(r.x + 7f, r.y + 5f, 46f, 44f), "sound", sounds))
            {
                sounds = !sounds;
                PlayerPrefs.SetInt("Sounds", sounds ? 1 : 0);
                PlayerPrefs.Save();
                if (!sounds) foreach (var v in voices) v.Stop();
                Click();
            }
            if (Toggle(new Rect(r.x + 59f, r.y + 5f, 46f, 44f), "music", music))
            {
                music = !music;
                PlayerPrefs.SetInt("Music", music ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        private static bool Toggle(Rect r, string icon, bool on)
        {
            bool pressed = Ui.Flat(r, icon);
            if (!on) Ui.Icon(new Rect(r.center.x - 17f, r.center.y - 17f, 34f, 34f), "off", new Color(0.85f, 0.12f, 0.15f));
            return pressed;
        }
    }
}
