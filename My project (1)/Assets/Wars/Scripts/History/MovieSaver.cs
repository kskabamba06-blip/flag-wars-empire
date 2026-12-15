using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// Makes a video from what is on the screen. Windows has a video maker of its own, and a browser can film the game.
    /// Every step answers with an error in plain words, or with null when all is well.
    /// </summary>
    public abstract class MovieSaver
    {
        protected const int Rate = 44100;

        /// <summary>A browser films at the speed of a clock. Windows takes as long as it needs for each picture.</summary>
        public virtual bool RealTime => false;
        /// <summary>What to tell the player when the video is ready.</summary>
        public string Where { get; protected set; }
        public string Folder { get; protected set; }

        /// <summary>The area is counted in pixels from the bottom left corner of the screen.</summary>
        public abstract string Begin(RectInt area, bool tall, string name, float seconds);
        public abstract string Frame(float seconds);
        public abstract string End();
        public abstract void Cancel();

        public static MovieSaver Make()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new WebMovieSaver();
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            return new WindowsMovieSaver();
#else
            return new NoMovieSaver();
#endif
        }

        /// <summary>The war music for a movie of this length, left and right by turns, with a soft end. Null when it can't be read.</summary>
        protected static float[] Music(float seconds)
        {
            var clip = Resources.Load<AudioClip>("Movie/movie");
            if (clip == null || clip.channels != 2 || clip.frequency != Rate || clip.loadState != AudioDataLoadState.Loaded) return null;
            var all = new float[clip.samples * 2];
            if (!clip.GetData(all, 0)) return null;
            int count = Mathf.CeilToInt(seconds * Rate), fade = Rate * 2;
            var part = new float[count * 2];
            for (int i = 0; i < count; i++)
            {
                float loud = Mathf.Clamp01((count - i) / (float)fade);
                int from = i % clip.samples * 2;
                part[i * 2] = all[from] * loud;
                part[i * 2 + 1] = all[from + 1] * loud;
            }
            return part;
        }
    }

    public class NoMovieSaver : MovieSaver
    {
        public override string Begin(RectInt area, bool tall, string name, float seconds) => "Videos can be saved on the website and in the Windows game.";
        public override string Frame(float seconds) => null;
        public override string End() => null;
        public override void Cancel() { }
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    /// <summary>The browser films the game's picture. The page then shows the video with a button to save or share it (see MovieSaver.jslib).</summary>
    public class WebMovieSaver : MovieSaver
    {
        [DllImport("__Internal")] private static extern int WarsMovieBegin(int x, int y, int w, int h, int tall, string name, byte[] music, int size, float seconds);
        [DllImport("__Internal")] private static extern int WarsMovieFrame();
        [DllImport("__Internal")] private static extern void WarsMovieEnd(int keep);

        public override bool RealTime => true;

        public override string Begin(RectInt area, bool tall, string name, float seconds)
        {
            var song = Resources.Load<TextAsset>("Movie/moviesong"); // a browser can't give the game its sounds back, so it unpacks this one itself
            var music = song != null ? song.bytes : new byte[0];
            int y = Screen.height - area.yMax; // a browser counts from the top
            Where = "Your video is ready!";
            return WarsMovieBegin(area.x, y, area.width, area.height, tall ? 1 : 0, name, music, music.Length, seconds) == 1 ? null
                : "This browser can't make videos. Try the newest Chrome, Edge or Safari, or the Windows game.";
        }

        public override string Frame(float seconds) => WarsMovieFrame() == 1 ? null : "The browser stopped making the video. Please try again.";
        public override string End() { WarsMovieEnd(1); return null; }
        public override void Cancel() => WarsMovieEnd(0);
    }
#endif

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    /// <summary>Writes an MP4 file with the video maker that is part of Windows (Media Foundation).</summary>
    public class WindowsMovieSaver : MovieSaver
    {
        private const int Fps = 30;
        private const uint Version = 0x00020070;

        [DllImport("mfplat.dll")] private static extern int MFStartup(uint version, uint flags);
        [DllImport("mfplat.dll")] private static extern int MFShutdown();
        [DllImport("mfplat.dll")] private static extern int MFCreateMediaType(out IntPtr type);
        [DllImport("mfplat.dll")] private static extern int MFCreateMemoryBuffer(uint size, out IntPtr buffer);
        [DllImport("mfplat.dll")] private static extern int MFCreateSample(out IntPtr sample);
        [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode)] private static extern int MFCreateSinkWriterFromURL(string file, IntPtr stream, IntPtr attributes, out IntPtr writer);

        private static readonly Guid Major = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f"), Sub = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
        private static readonly Guid Video = new Guid("73646976-0000-0010-8000-00aa00389b71"), Audio = new Guid("73647561-0000-0010-8000-00aa00389b71");
        private static readonly Guid H264 = new Guid("34363248-0000-0010-8000-00aa00389b71"), Rgb32 = new Guid("00000016-0000-0010-8000-00aa00389b71");
        private static readonly Guid Aac = new Guid("00001610-0000-0010-8000-00aa00389b71"), Pcm = new Guid("00000001-0000-0010-8000-00aa00389b71");
        private static readonly Guid Bitrate = new Guid("20332624-fb0d-4d9e-bd0d-cbf6786c102e"), FrameSize = new Guid("1652c33d-d6b2-4012-b834-72030849a37d");
        private static readonly Guid FrameRate = new Guid("c459a2e8-3d2c-4e44-b132-fee5156c7bb0"), PixelShape = new Guid("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6");
        private static readonly Guid Interlace = new Guid("e2724bb8-e676-4806-b4b2-a8d6efb44ccd");
        private static readonly Guid Samples = new Guid("5faeeae7-0290-4c31-9e8a-c534f68d9dba"), Channels = new Guid("37e48bf5-645e-4c5b-89de-ada9e29b696a");
        private static readonly Guid Bits = new Guid("f2deb57f-40fa-4764-aa33-ed4f2d1ff669"), BytesPerSecond = new Guid("1aab75c8-cfef-451c-ab95-ac034b8e1731"), Block = new Guid("322de230-9eeb-43bd-ab7a-ff412251541d");

        // What these Windows objects can do, found by the place in their table of functions.
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Simple(IntPtr self);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetInt(IntPtr self, ref Guid key, uint value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetLong(IntPtr self, ref Guid key, ulong value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetGuid(IntPtr self, ref Guid key, ref Guid value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int AddStream(IntPtr self, IntPtr type, out uint index);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetInput(IntPtr self, uint index, IntPtr type, IntPtr attributes);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int WriteSample(IntPtr self, uint index, IntPtr sample);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Lock(IntPtr self, out IntPtr data, IntPtr most, IntPtr now);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int OneInt(IntPtr self, uint value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int OneLong(IntPtr self, long value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int OnePointer(IntPtr self, IntPtr value);

        private static T Do<T>(IntPtr o, int place) where T : Delegate =>
            Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(o), place * IntPtr.Size));

        private IntPtr writer;
        private bool started;
        private uint video, sound;
        private RectInt area;
        private Texture2D picture, sized;
        private RenderTexture scaler;
        private int wide, high; // the size of the video
        private string file;
        private int pictures, soundAt;
        private float[] music;

        public override string Begin(RectInt part, bool tall, string name, float seconds)
        {
            area = part;
            int big = Mathf.Min(area.width, area.height) >= 900 ? 1080 : 720; // sizes that every website takes
            wide = tall ? big : big * 16 / 9;
            high = tall ? big * 16 / 9 : big;
            try
            {
                Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Flag Wars");
                Directory.CreateDirectory(Folder);
                foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '-');
                file = Path.Combine(Folder, name + ".mp4");
                for (int i = 2; File.Exists(file); i++) file = Path.Combine(Folder, name + " (" + i + ").mp4"); // never over an older video
                music = Music(seconds);
                Check(MFStartup(Version, 0));
                started = true;
                OpenWriter();
                picture = new Texture2D(area.width, area.height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
                sized = new Texture2D(wide, high, TextureFormat.BGRA32, false) { hideFlags = HideFlags.DontSave };
                scaler = new RenderTexture(wide, high, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                return null;
            }
            catch (Exception e) { return Failed(e); }
        }

        private void OpenWriter()
        {
            Check(MFCreateSinkWriterFromURL(file, IntPtr.Zero, IntPtr.Zero, out writer));
            ulong size = (ulong)(uint)wide << 32 | (uint)high, one = 1UL << 32 | 1;
            IntPtr to = NewType(Video, H264), from = NewType(Video, Rgb32);
            try
            {
                Put(to, Bitrate, (uint)Mathf.Clamp(wide * high * 6, 6000000, 14000000));
                foreach (var t in new[] { to, from })
                {
                    Put(t, Interlace, 2);
                    Put(t, FrameSize, size);
                    Put(t, FrameRate, (ulong)Fps << 32 | 1);
                    Put(t, PixelShape, one);
                }
                Check(Do<AddStream>(writer, 3)(writer, to, out video));
                Check(Do<SetInput>(writer, 4)(writer, video, from, IntPtr.Zero));
            }
            finally { Marshal.Release(to); Marshal.Release(from); }
            if (music != null)
            {
                to = NewType(Audio, Aac);
                from = NewType(Audio, Pcm);
                try
                {
                    foreach (var t in new[] { to, from })
                    {
                        Put(t, Bits, 16);
                        Put(t, Samples, Rate);
                        Put(t, Channels, 2);
                    }
                    Put(to, BytesPerSecond, 20000);
                    Put(from, BytesPerSecond, Rate * 4);
                    Put(from, Block, 4);
                    Check(Do<AddStream>(writer, 3)(writer, to, out sound));
                    Check(Do<SetInput>(writer, 4)(writer, sound, from, IntPtr.Zero));
                }
                finally { Marshal.Release(to); Marshal.Release(from); }
            }
            Check(Do<Simple>(writer, 5)(writer)); // begin
        }

        public override string Frame(float seconds)
        {
            try
            {
                picture.ReadPixels(new Rect(area.x, area.y, area.width, area.height), 0, 0, false);
                picture.Apply(false);
                var before = RenderTexture.active; // Blit changes it
                Graphics.Blit(picture, scaler);
                RenderTexture.active = scaler;
                sized.ReadPixels(new Rect(0, 0, wide, high), 0, 0, false);
                RenderTexture.active = before;
                var pixels = sized.GetRawTextureData<byte>();
                Write(video, pixels.Length, to => { CopyPicture(pixels, to); }, pictures * 10000000L / Fps, 10000000L / Fps);
                pictures++;
                WriteMusic((int)((long)pictures * Rate / Fps));
                return null;
            }
            catch (Exception e) { return Failed(e); }
        }

        private byte[] copy;

        private void CopyPicture(Unity.Collections.NativeArray<byte> pixels, IntPtr to)
        {
            if (copy == null) copy = new byte[pixels.Length];
            pixels.CopyTo(copy);
            Marshal.Copy(copy, 0, to, copy.Length);
        }

        private void WriteMusic(int until)
        {
            if (music == null) return;
            until = Mathf.Min(until, music.Length / 2);
            int count = until - soundAt;
            if (count <= 0) return;
            var samples = new short[count * 2];
            for (int i = 0; i < samples.Length; i++) samples[i] = (short)(Mathf.Clamp(music[soundAt * 2 + i], -1f, 1f) * 32767f);
            Write(sound, samples.Length * 2, to => Marshal.Copy(samples, 0, to, samples.Length), soundAt * 10000000L / Rate, count * 10000000L / Rate);
            soundAt = until;
        }

        private void Write(uint stream, int bytes, Action<IntPtr> fill, long at, long lasts)
        {
            IntPtr buffer = IntPtr.Zero, sample = IntPtr.Zero;
            try
            {
                Check(MFCreateMemoryBuffer((uint)bytes, out buffer));
                Check(Do<Lock>(buffer, 3)(buffer, out IntPtr data, IntPtr.Zero, IntPtr.Zero));
                fill(data);
                Check(Do<Simple>(buffer, 4)(buffer));
                Check(Do<OneInt>(buffer, 6)(buffer, (uint)bytes));
                Check(MFCreateSample(out sample));
                Check(Do<OnePointer>(sample, 42)(sample, buffer));
                Check(Do<OneLong>(sample, 36)(sample, at));
                Check(Do<OneLong>(sample, 38)(sample, lasts));
                Check(Do<WriteSample>(writer, 6)(writer, stream, sample));
            }
            finally
            {
                if (sample != IntPtr.Zero) Marshal.Release(sample);
                if (buffer != IntPtr.Zero) Marshal.Release(buffer);
            }
        }

        public override string End()
        {
            try
            {
                Check(Do<Simple>(writer, 11)(writer)); // finish the file
                Where = "Your video is saved: " + Path.GetFileName(file) + ", in Videos > Flag Wars.";
                CleanUp();
                return null;
            }
            catch (Exception e) { return Failed(e); }
        }

        public override void Cancel()
        {
            CleanUp();
            try { if (file != null && File.Exists(file)) File.Delete(file); } // only the unfinished video that was being made now
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Debug.LogWarning("[Wars] " + e.Message); }
            file = null;
        }

        private string Failed(Exception e)
        {
            Debug.LogWarning("[Wars] Could not make the video: " + e);
            Cancel();
            return e is IOException || e is UnauthorizedAccessException ? "The video could not be saved: " + e.Message : "Windows could not make the video on this computer.";
        }

        private void CleanUp()
        {
            if (writer != IntPtr.Zero) Marshal.Release(writer);
            writer = IntPtr.Zero;
            if (started) MFShutdown();
            started = false;
            if (picture != null) UnityEngine.Object.Destroy(picture);
            if (sized != null) UnityEngine.Object.Destroy(sized);
            if (scaler != null) { scaler.Release(); UnityEngine.Object.Destroy(scaler); }
            picture = sized = null;
            scaler = null;
            copy = null;
            music = null;
        }

        private static IntPtr NewType(Guid major, Guid sub)
        {
            Check(MFCreateMediaType(out IntPtr type));
            Put(type, Major, major);
            Put(type, Sub, sub);
            return type;
        }

        private static void Put(IntPtr type, Guid key, uint value) => Check(Do<SetInt>(type, 21)(type, ref key, value));
        private static void Put(IntPtr type, Guid key, ulong value) => Check(Do<SetLong>(type, 22)(type, ref key, value));
        private static void Put(IntPtr type, Guid key, Guid value) => Check(Do<SetGuid>(type, 24)(type, ref key, ref value));

        private static void Check(int result)
        {
            if (result < 0) throw new InvalidOperationException("Windows said 0x" + result.ToString("X8"));
        }
    }
#endif
}
