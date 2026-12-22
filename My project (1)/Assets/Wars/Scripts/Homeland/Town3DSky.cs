using UnityEngine;

namespace Wars
{
    // The weather of the town: rain and thunder in the forest, sandstorms in the desert, snow in the ice and in the winter.
    public partial class Town3D
    {
        public enum Sky { Clear, Clouds, Rain, Snow, Sand }

        /// <summary>One day and one night, in seconds.</summary>
        public const float DayLong = 140f;

        /// <summary>For pictures and tests: this weather, whatever the time is.</summary>
        public static Sky? Always;

        private Sky sky;
        private float skyNow, cover = -1f, flash, nextFlash;

        private bool Winter => Plan.Season > 0.9f || Plan.Season < 0.16f;

        private Sky SkyOf(int part)
        {
            float r = Rnd(part, 31 + kind);
            if (part == 0) return Sky.Clear;
            if (kind == 0) return r < 0.62f ? Sky.Clear : r < 0.72f ? Sky.Clouds : r < 0.94f ? Sky.Sand : Sky.Rain;
            if (kind == 2) return r < 0.5f ? Sky.Clear : r < 0.64f ? Sky.Clouds : Sky.Snow;
            return r < 0.45f ? Sky.Clear : r < 0.62f ? Sky.Clouds : Winter ? Sky.Snow : Sky.Rain;
        }

        private void MakeSky(float time, float dt)
        {
            const float part = 62f;
            Sky want = Always ?? SkyOf((int)(time / part) % 997);
            if (Always.HasValue && !Application.isPlaying) { sky = want; skyNow = want == Sky.Clear ? 0f : 1f; }
            if (want == sky) skyNow = Mathf.MoveTowards(skyNow, sky == Sky.Clear ? 0f : 1f, dt / 9f);
            else
            {
                skyNow = Mathf.MoveTowards(skyNow, 0f, dt / 7f);
                if (skyNow <= 0f) sky = want;
            }
            float white = kind == 2 ? 1f : kind == 1 && (Winter || sky == Sky.Snow && Always.HasValue) ? 0.85f : 0f;
            cover = cover < 0f || !Application.isPlaying ? white : Mathf.MoveTowards(cover, white, dt / 20f);
            flash = Mathf.Max(0f, flash - dt * 4.5f);
            if (sky == Sky.Rain && skyNow > 0.8f && time > nextFlash)
            {
                if (nextFlash > 0f && kind == 1) { flash = 1f; WarSound.InBattle("thud", 3, 0.4f, Random.Range(-0.6f, 0.6f)); }
                nextFlash = time + 9f + Rnd((int)time, 5) * 16f;
            }
        }

        private DayLook Cloudy(DayLook l)
        {
            if (skyNow <= 0f) return l;
            float k = Mathf.SmoothStep(0f, 1f, skyNow), light = 1f - 0.86f * l.Night;
            Color C1(string s) => C(s).linear * light;
            void Mix(float sun, Color top, Color low, float thick, float from, float above)
            {
                l.SunPower *= Mathf.Lerp(1f, sun, k);
                l.SkyTop = Color.Lerp(l.SkyTop, top, k * 0.9f);
                l.SkyLow = Color.Lerp(l.SkyLow, low, k * 0.9f);
                l.Haze = Color.Lerp(l.Haze, low, k * 0.9f);
                l.HazeThick = Mathf.Lerp(l.HazeThick, thick, k);
                l.HazeFrom = Mathf.Lerp(l.HazeFrom, from, k);
                l.Above *= Mathf.Lerp(1f, above, k);
                l.GlowPower *= 1f - 0.85f * k;
                l.Stars *= 1f - k;
            }
            switch (sky)
            {
                case Sky.Clouds: Mix(0.6f, C1("7F95AC"), C1("BAC6D0"), 0.0016f, 130f, 1.1f); break;
                case Sky.Rain: Mix(0.34f, C1("5B6B7B"), C1("97A5B1"), 0.0026f, 80f, 1.12f); break;
                case Sky.Snow: Mix(0.42f, C1("93A3B2"), C1("D3DCE4"), 0.0036f, 70f, 1.15f); break;
                case Sky.Sand:
                    Mix(0.6f, C1("BE9562"), C1("E2BD88"), 0.0048f, 45f, 1f);
                    l.Sun = Color.Lerp(l.Sun, C("FFC27A"), k * 0.8f);
                    l.Above = Color.Lerp(l.Above, C1("D9B27E") * 0.6f, k * 0.45f);
                    break;
            }
            if (sky != Sky.Clouds) l.Lamps = Mathf.Max(l.Lamps, 0.55f * k);
            if (flash > 0f) { l.Above += new Color(0.75f, 0.85f, 1.1f) * flash; l.SkyTop += new Color(0.35f, 0.4f, 0.5f) * flash; }
            return l;
        }

        // One place of many that repeat all around the camera, so that drops do not travel with it.
        private static float Round(float v, float middle, float wide) => middle + Mathf.Repeat(v - middle + wide * 0.5f, wide) - wide * 0.5f;

        private void Weather(float time)
        {
            var cam = Stage.Cam.transform;
            float room = Walking ? 26f : Mathf.Clamp(far, 30f, 130f), size = Walking ? 1f : room / 26f;
            Vector3 middle = Walking ? new Vector3(me.x, 0f, me.y) + Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized * room * 0.35f : new Vector3(spot.x, 0f, spot.y);
            bool strong = Stage3D.Strong && Stage3D.Slow == 0;
            float much = skyNow;
            if (sky == Sky.Rain && much > 0.05f)
            {
                int drops = (int)((strong ? 330 : 130) * much);
                Color c = Lit(C("DCEBF7"), 0.55f);
                for (int i = 0; i < drops; i++)
                {
                    float high = room * 0.75f, y = Mathf.Repeat(Rnd(i, 3) * high - time * (21f + 6f * Rnd(i, 4)) * Mathf.Sqrt(size), high);
                    var p = new Vector3(Round(Rnd(i, 1) * 977f + y * 0.12f, middle.x, room * 1.6f), y, Round(Rnd(i, 2) * 977f, middle.z, room * 1.3f));
                    puffs.Line(p, p + new Vector3(0.12f, 1f, 0f) * (0.95f * Mathf.Sqrt(size)), 0.026f * size, c, 0.6f);
                }
                for (int i = 0; i < (strong ? 46 : 18) * much; i++) // rings where the drops fall
                {
                    float t = Mathf.Repeat(time * 1.7f + Rnd(i, 6), 1f);
                    int turnNow = Mathf.FloorToInt(time * 1.7f + Rnd(i, 6));
                    puffs.Flat(new Vector3(Round(Rnd(i + turnNow * 7, 8) * 977f, middle.x, room), 0.2f, Round(Rnd(i + turnNow * 5, 9) * 977f, middle.z, room)), (0.1f + t * 0.5f) * size, (0.1f + t * 0.5f) * size, Lit(Color.white, 0.4f * (1f - t)), 0f, 0.5f, 2);
                }
            }
            bool snows = sky == Sky.Snow && much > 0.05f;
            if (kind == 2 || snows)
            {
                float heavy = snows ? much : 0f;
                int flakes = (int)((strong ? 150 : 70) * (kind == 2 ? 1f : 0f) + (strong ? 260 : 100) * heavy);
                float wind = heavy * 5f;
                Color c = Lit(Color.white, 0.88f);
                for (int i = 0; i < flakes; i++)
                {
                    float high = room * 0.55f, y = Mathf.Repeat(Rnd(i, 3) * high - time * (1.7f + Rnd(i, 4) + heavy) * Mathf.Sqrt(size), high);
                    var p = new Vector3(Round(Rnd(i, 1) * 977f + time * wind + Mathf.Sin(time * 0.7f + i) * 0.7f, middle.x, room * 1.6f), y, Round(Rnd(i, 2) * 977f + Mathf.Cos(time * 0.6f + i) * 0.6f, middle.z, room * 1.3f));
                    puffs.Add(p, (0.045f + 0.03f * Rnd(i, 5)) * size, c, 1f, 0);
                }
            }
            if (kind != 0) return;
            float storm = sky == Sky.Sand ? much : 0f;
            for (int i = 0; i < 9 + (int)(storm * (strong ? 30 : 12)); i++) // dust in the wind
            {
                float wide = Mathf.Max(120f, room * 2.4f), x = Round(Rnd(i, 1) * 977f + time * (5f + i % 3 + storm * 17f), middle.x, wide), fade = Mathf.Clamp01((wide * 0.5f - Mathf.Abs(x - middle.x)) / (wide * 0.15f));
                float z = Round(Rnd(i, 2) * 977f, middle.z + 15f, room * 1.4f), big = Mathf.Lerp(7f, 17f, Mathf.InverseLerp(26f, 130f, room)) + i % 3 * 3f;
                var at = new Vector3(x, 2f + storm * 7f * Rnd(i, 3), z);
                fade *= Mathf.Clamp01(((at - cam.position).magnitude - big * 0.5f) / big); // never right in front of the eye
                puffs.Add(at, big, Lit(C("E8CB98"), (0.1f + storm * 0.2f) * fade), 1f, 1, i, time * 0.1f + i);
            }
            for (int i = 0; i < storm * (strong ? 110 : 45); i++) // sand that flies past
            {
                float y = Rnd(i, 3) * room * 0.3f;
                var p = new Vector3(Round(Rnd(i, 1) * 977f + time * (24f + 9f * Rnd(i, 4)), middle.x, room * 1.6f), y + Mathf.Sin(time * 3f + i) * 0.3f, Round(Rnd(i, 2) * 977f, middle.z, room * 1.3f));
                puffs.Line(p, p + new Vector3(1.1f, 0.05f, 0f) * size, 0.022f * size, Lit(C("F2D6A2"), 0.55f), 0.8f);
            }
        }
    }
}
