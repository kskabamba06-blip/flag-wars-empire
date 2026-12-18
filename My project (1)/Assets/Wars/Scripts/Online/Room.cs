using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Wars
{
    /// <summary>What comes out of a room: a message from another player, or news about the room itself.</summary>
    public struct RoomEvent
    {
        public string Kind;  // "room" (made, Code is set), "hello" (joined, Id is set), "join", "leave", "msg", "closed", "failed"
        public int From;     // who sent it, or who came or left (1 = the host)
        public string Data;
    }

    /// <summary>
    /// One online room on the rooms server (Server/worker.js): the host makes it and gets a short code, the others join with that code.
    /// The server only passes messages on. Call Poll every frame.
    /// </summary>
    public class Room
    {
        /// <summary>The rooms server. A file called "rooms.txt" next to the game, or the setting "Rooms", can point somewhere else for tests.</summary>
        public static string Server
        {
            get
            {
                string mine = PlayerPrefs.GetString("Rooms", "");
                if (!string.IsNullOrEmpty(mine)) return mine;
                string env = Environment.GetEnvironmentVariable("WARS_ROOMS");
                return !string.IsNullOrEmpty(env) ? env : DefaultServer;
            }
        }
        public const string DefaultServer = "wss://flagwars-rooms.kskabamba06.workers.dev";

        public bool IsHost { get; private set; }
        public string Code { get; private set; }
        public int MyId { get; private set; }
        public bool Gone { get; private set; }
        public string Error { get; private set; }
        /// <summary>For tests: the room lives in this program and needs no server.</summary>
        internal static bool InMemory;

        private ILink link;

        /// <summary>Lets the person type on a phone in the browser, where the game's own text boxes get no keyboard. Null when it can't, or it was cancelled.</summary>
        public static string AskInBrowser(string question, string now)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return Application.isMobilePlatform ? BrowserLink.Prompt(question, now) : null;
#else
            return null;
#endif
        }

        /// <summary>True when text boxes should open the browser's own box (a phone in the browser).</summary>
        public static bool TypesInBrowser => Application.platform == RuntimePlatform.WebGLPlayer && Application.isMobilePlatform;

        public static Room Make() => Open("room?host=1", true);
        public static Room Join(string code) => Open("room?code=" + Uri.EscapeDataString(code.Trim().ToUpperInvariant()), false);

        private static Room Open(string path, bool host)
        {
            var room = new Room { IsHost = host, MyId = host ? 1 : 0 };
            string url = Server.TrimEnd('/') + "/" + path;
            room.link = InMemory ? (ILink)new MemoryLink(url) :
#if UNITY_WEBGL && !UNITY_EDITOR
                new BrowserLink(url);
#else
                new SocketLink(url);
#endif
            return room;
        }

        /// <summary>The host sends to one guest (to = their id) or to everybody (to = 0). A guest always sends to the host.</summary>
        /// <summary>For tests: how many characters all rooms sent.</summary>
        internal static long Sent;

        public void Send(string data, int to = 0)
        {
            if (Gone) return;
            Sent += data.Length;
            link.Send(IsHost ? "{\"to\":" + to + ",\"d\":" + Quote(data) + "}" : data);
        }

        /// <summary>The next thing that happened, or false when there is nothing new.</summary>
        public bool Poll(out RoomEvent e)
        {
            e = default;
            if (Gone) return false;
            if (link.Failed && !link.HasMore)
            {
                Gone = true;
                Error = Code == null && MyId == 0 ? "Could not reach the game server." : "The connection was lost.";
                e.Kind = "failed";
                return true;
            }
            if (!link.Next(out string text)) return false;
            var m = JsonUtility.FromJson<Envelope>(text);
            if (m == null || string.IsNullOrEmpty(m.t)) return false;
            e.Kind = m.t;
            e.From = m.t == "msg" ? (IsHost ? m.from : 1) : m.id;
            e.Data = m.d;
            if (m.t == "room") { Code = m.code; e.Data = m.code; }
            else if (m.t == "hello") MyId = m.id;
            else if (m.t == "closed") { Gone = true; Error = "The host left the game."; }
            return true;
        }

        public void Close()
        {
            Gone = true;
            link?.Close();
        }

        [Serializable] private class Envelope { public string t, code, d; public int id, from; }

        private static string Quote(string s)
        {
            var b = new StringBuilder(s.Length + 16).Append('"');
            foreach (char c in s)
            {
                if (c == '"' || c == '\\') b.Append('\\').Append(c);
                else if (c < ' ') b.Append("\\u").Append(((int)c).ToString("x4"));
                else b.Append(c);
            }
            return b.Append('"').ToString();
        }

        // ---------- The wire ----------

        private interface ILink
        {
            bool Failed { get; }
            bool HasMore { get; }
            void Send(string text);
            bool Next(out string text);
            void Close();
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        private class BrowserLink : ILink
        {
            [DllImport("__Internal")] private static extern void WarsNetOpen(string url);
            [DllImport("__Internal")] private static extern int WarsNetState();
            [DllImport("__Internal")] private static extern void WarsNetSend(string text);
            [DllImport("__Internal")] private static extern IntPtr WarsNetNext();
            [DllImport("__Internal")] private static extern void WarsNetFree(IntPtr ptr);
            [DllImport("__Internal")] private static extern void WarsNetClose();
            [DllImport("__Internal")] private static extern IntPtr WarsNetPrompt(string question, string now);

            /// <summary>The browser's own box for typing, for phones. Null when it was cancelled.</summary>
            internal static string Prompt(string question, string now)
            {
                IntPtr p = WarsNetPrompt(question, now ?? "");
                if (p == IntPtr.Zero) return null;
                string text = PtrToUtf8(p);
                WarsNetFree(p);
                return text;
            }

            private readonly Queue<string> waiting = new Queue<string>(); // sent before the socket was open
            public BrowserLink(string url) => WarsNetOpen(url);
            public bool Failed => WarsNetState() == 3;
            public bool HasMore => false;

            public void Send(string text)
            {
                if (WarsNetState() != 2) { waiting.Enqueue(text); return; }
                while (waiting.Count > 0) WarsNetSend(waiting.Dequeue());
                WarsNetSend(text);
            }

            public bool Next(out string text)
            {
                if (WarsNetState() == 2) while (waiting.Count > 0) WarsNetSend(waiting.Dequeue());
                text = null;
                IntPtr p = WarsNetNext();
                if (p == IntPtr.Zero) return false;
                text = PtrToUtf8(p);
                WarsNetFree(p);
                return true;
            }

            private static string PtrToUtf8(IntPtr p)
            {
                int n = 0;
                while (Marshal.ReadByte(p, n) != 0) n++;
                var bytes = new byte[n];
                Marshal.Copy(p, bytes, 0, n);
                return Encoding.UTF8.GetString(bytes);
            }

            public void Close() => WarsNetClose();
        }
#else
        private class SocketLink : ILink
        {
            private readonly System.Net.WebSockets.ClientWebSocket socket = new System.Net.WebSockets.ClientWebSocket();
            private readonly ConcurrentQueue<string> inbox = new ConcurrentQueue<string>();
            private readonly BlockingCollection<string> outbox = new BlockingCollection<string>();
            private readonly CancellationTokenSource stop = new CancellationTokenSource();
            private volatile bool failed;

            public SocketLink(string url)
            {
                Task.Run(async () =>
                {
                    try
                    {
                        await socket.ConnectAsync(new Uri(url), stop.Token);
                        _ = Task.Run(Writer);
                        var buffer = new byte[64 * 1024];
                        var message = new System.IO.MemoryStream();
                        while (socket.State == System.Net.WebSockets.WebSocketState.Open)
                        {
                            var got = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), stop.Token);
                            if (got.MessageType == System.Net.WebSockets.WebSocketMessageType.Close) break;
                            message.Write(buffer, 0, got.Count);
                            if (!got.EndOfMessage) continue;
                            inbox.Enqueue(Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length));
                            message.SetLength(0);
                        }
                    }
                    catch (Exception) { }
                    failed = true;
                });
            }

            private async Task Writer()
            {
                try
                {
                    foreach (string text in outbox.GetConsumingEnumerable(stop.Token))
                        await socket.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(text)), System.Net.WebSockets.WebSocketMessageType.Text, true, stop.Token);
                }
                catch (Exception) { failed = true; }
            }

            public bool Failed => failed;
            public bool HasMore => !inbox.IsEmpty;
            public void Send(string text) { if (!failed) outbox.Add(text); }
            public bool Next(out string text) => inbox.TryDequeue(out text);

            public void Close()
            {
                failed = true;
                try { stop.Cancel(); } catch (Exception) { }
                try { socket.Abort(); } catch (Exception) { }
            }
        }
#endif

        // A room server inside this program, for tests: it works like Server/worker.js.
        private class MemoryLink : ILink
        {
            private class Place { public MemoryLink Host; public readonly Dictionary<int, MemoryLink> Guests = new Dictionary<int, MemoryLink>(); public int Next = 2; }
            private static readonly Dictionary<string, Place> rooms = new Dictionary<string, Place>();
            private static int made;

            private readonly Queue<string> inbox = new Queue<string>();
            private Place place;
            private int id;
            private bool failed;

            public MemoryLink(string url)
            {
                var q = url.Substring(url.IndexOf('?') + 1);
                if (q.StartsWith("host=1"))
                {
                    string code = "T" + (++made).ToString("0000");
                    place = rooms[code] = new Place { Host = this };
                    id = 1;
                    inbox.Enqueue("{\"t\":\"room\",\"code\":\"" + code + "\"}");
                    return;
                }
                string want = Uri.UnescapeDataString(q.Substring(q.IndexOf('=') + 1));
                if (!rooms.TryGetValue(want, out place)) { failed = true; return; }
                id = place.Next++;
                place.Guests[id] = this;
                inbox.Enqueue("{\"t\":\"hello\",\"id\":" + id + "}");
                place.Host.inbox.Enqueue("{\"t\":\"join\",\"id\":" + id + "}");
            }

            public bool Failed => failed;
            public bool HasMore => inbox.Count > 0;

            public void Send(string text)
            {
                if (failed || place == null) return;
                if (id != 1) { place.Host.inbox.Enqueue("{\"t\":\"msg\",\"from\":" + id + ",\"d\":" + Quote(text) + "}"); return; }
                var m = JsonUtility.FromJson<Out>(text);
                string wrapped = "{\"t\":\"msg\",\"d\":" + Quote(m.d) + "}";
                foreach (var g in place.Guests)
                    if (m.to == 0 || m.to == g.Key) g.Value.inbox.Enqueue(wrapped);
            }

            public bool Next(out string text)
            {
                text = null;
                if (inbox.Count == 0) return false;
                text = inbox.Dequeue();
                return true;
            }

            public void Close()
            {
                if (failed || place == null) return;
                failed = true;
                if (id == 1)
                {
                    foreach (var g in place.Guests.Values) g.inbox.Enqueue("{\"t\":\"closed\"}");
                    place.Guests.Clear();
                }
                else if (place.Guests.Remove(id)) place.Host.inbox.Enqueue("{\"t\":\"leave\",\"id\":" + id + "}");
            }

            [Serializable] private class Out { public int to; public string d; }
        }
    }
}
