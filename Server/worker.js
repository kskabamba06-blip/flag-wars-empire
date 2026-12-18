// The online rooms of Flag Wars: Empire.
// One game (the host) runs the world. The other players join its room with a short code.
// This server only passes messages between them: it never looks inside.
//
//   wss://<server>/room?host=1            makes a new room; the first message back is {"t":"room","code":"ABCD"}
//   wss://<server>/room?code=ABCD         joins a room; the first message back is {"t":"hello","id":2}
//
// The host gets {"t":"join","id":2}, {"t":"leave","id":2}, and every message of a guest as {"t":"msg","from":2,"d":"..."}.
// The host sends {"to":0,"d":"..."} to everybody or {"to":2,"d":"..."} to one guest; guests get {"t":"msg","d":"..."}.
// When the host leaves, the guests get {"t":"closed"}.

const LETTERS = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // no I, O, 0 or 1: easy to read out loud
const MOST_PLAYERS = 8;
const BIGGEST_MESSAGE = 512 * 1024;

export default {
  async fetch(request, env) {
    const url = new URL(request.url);
    if (url.pathname === "/" || url.pathname === "/ping") return new Response("Flag Wars: Empire rooms", { headers: { "Access-Control-Allow-Origin": "*" } });
    if (url.pathname !== "/room") return new Response("Not found", { status: 404 });
    if (request.headers.get("Upgrade") !== "websocket") return new Response("Use a WebSocket", { status: 426 });

    let code = (url.searchParams.get("code") || "").toUpperCase().replace(/[^A-Z0-9]/g, "").slice(0, 6);
    const host = url.searchParams.get("host") === "1";
    if (host) {
      code = "";
      for (let i = 0; i < 5; i++) code += LETTERS[crypto.getRandomValues(new Uint32Array(1))[0] % LETTERS.length];
    } else if (code.length < 4) return new Response("No room code", { status: 400 });

    const room = env.ROOMS.get(env.ROOMS.idFromName(code));
    const inner = new URL(request.url);
    inner.searchParams.set("code", code);
    return room.fetch(new Request(inner.toString(), request));
  },
};

export class Room {
  constructor(state) {
    this.state = state;
    this.hostSocket = null;
    this.guests = new Map(); // id -> socket
    this.nextId = 2;
  }

  async fetch(request) {
    const url = new URL(request.url);
    const host = url.searchParams.get("host") === "1";
    const code = url.searchParams.get("code");
    if (host && this.hostSocket) return new Response("Room taken", { status: 409 });
    if (!host && !this.hostSocket) return new Response("No such room", { status: 404 });
    if (!host && this.guests.size >= MOST_PLAYERS - 1) return new Response("Room full", { status: 403 });

    const pair = new WebSocketPair();
    const [client, server] = Object.values(pair);
    server.accept();

    if (host) {
      this.hostSocket = server;
      send(server, { t: "room", code });
      server.addEventListener("message", (e) => this.fromHost(e.data));
      server.addEventListener("close", () => this.hostGone());
      server.addEventListener("error", () => this.hostGone());
    } else {
      const id = this.nextId++;
      this.guests.set(id, server);
      send(server, { t: "hello", id });
      send(this.hostSocket, { t: "join", id });
      server.addEventListener("message", (e) => {
        if (typeof e.data !== "string" || e.data.length > BIGGEST_MESSAGE) return;
        send(this.hostSocket, { t: "msg", from: id, d: e.data });
      });
      const gone = () => {
        if (!this.guests.delete(id)) return;
        send(this.hostSocket, { t: "leave", id });
      };
      server.addEventListener("close", gone);
      server.addEventListener("error", gone);
    }
    return new Response(null, { status: 101, webSocket: client });
  }

  fromHost(data) {
    if (typeof data !== "string") return;
    let m;
    try { m = JSON.parse(data); } catch { return; }
    if (typeof m.d !== "string") return;
    const out = JSON.stringify({ t: "msg", d: m.d });
    if (m.to) { const g = this.guests.get(m.to); if (g) raw(g, out); }
    else for (const g of this.guests.values()) raw(g, out);
  }

  hostGone() {
    if (!this.hostSocket) return;
    this.hostSocket = null;
    for (const g of this.guests.values()) { send(g, { t: "closed" }); try { g.close(1000, "host left"); } catch {} }
    this.guests.clear();
  }
}

function send(socket, message) { raw(socket, JSON.stringify(message)); }
function raw(socket, text) { try { socket && socket.send(text); } catch {} }
