# The same rooms as worker.js, on this computer, for testing: python local_relay.py [port]
# Only the Python standard library. ws://localhost:8787/room?host=1 or ?code=ABCD
import asyncio, base64, hashlib, json, random, struct, sys
from urllib.parse import urlparse, parse_qs

LETTERS = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"
rooms = {}  # code -> {"host": Conn, "guests": {id: Conn}, "next": 2}

class Conn:
    def __init__(self, reader, writer): self.r, self.w, self.open = reader, writer, True
    async def send(self, text):
        if not self.open: return
        data = text.encode()
        head = bytes([0x81])
        n = len(data)
        head += bytes([n]) if n < 126 else bytes([126]) + struct.pack(">H", n) if n < 65536 else bytes([127]) + struct.pack(">Q", n)
        try:
            self.w.write(head + data); await self.w.drain()
        except Exception: self.open = False
    async def recv(self):
        buf = b""
        while True:
            h = await self.r.readexactly(2)
            fin, op, masked, n = h[0] & 0x80, h[0] & 0x0F, h[1] & 0x80, h[1] & 0x7F
            if n == 126: n = struct.unpack(">H", await self.r.readexactly(2))[0]
            elif n == 127: n = struct.unpack(">Q", await self.r.readexactly(8))[0]
            mask = await self.r.readexactly(4) if masked else b"\0\0\0\0"
            data = bytearray(await self.r.readexactly(n))
            for i in range(n): data[i] ^= mask[i % 4]
            if op == 8: return None
            if op == 9: self.w.write(bytes([0x8A, 0])); continue
            if op in (1, 0, 2): buf += bytes(data)
            if fin and op != 9 and op != 10: return buf.decode(errors="replace")

async def handle(reader, writer):
    try:
        req = (await reader.readuntil(b"\r\n\r\n")).decode(errors="replace").split("\r\n")
    except Exception:
        writer.close(); return
    path = req[0].split(" ")[1]
    headers = {l.split(":", 1)[0].lower(): l.split(":", 1)[1].strip() for l in req[1:] if ":" in l}
    url = urlparse(path); q = parse_qs(url.query)
    if url.path != "/room" or "sec-websocket-key" not in headers:
        writer.write(b"HTTP/1.1 200 OK\r\nContent-Length: 24\r\nAccess-Control-Allow-Origin: *\r\n\r\nFlag Wars: Empire rooms\n"); await writer.drain(); writer.close(); return
    host = q.get("host", [""])[0] == "1"
    code = "".join(random.choice(LETTERS) for _ in range(5)) if host else q.get("code", [""])[0].upper()
    if not host and (code not in rooms or len(rooms[code]["guests"]) >= 7):
        writer.write(b"HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\n\r\n"); await writer.drain(); writer.close(); return
    accept = base64.b64encode(hashlib.sha1((headers["sec-websocket-key"] + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11").encode()).digest()).decode()
    writer.write(f"HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: {accept}\r\n\r\n".encode())
    await writer.drain()
    c = Conn(reader, writer)
    if host:
        room = rooms[code] = {"host": c, "guests": {}, "next": 2}
        await c.send(json.dumps({"t": "room", "code": code}))
        try:
            while (m := await c.recv()) is not None:
                try: m = json.loads(m)
                except Exception: continue
                out = json.dumps({"t": "msg", "d": m.get("d", "")})
                for gid, g in list(room["guests"].items()):
                    if not m.get("to") or m["to"] == gid: await g.send(out)
        except Exception: pass
        rooms.pop(code, None)
        for g in list(room["guests"].values()): await g.send(json.dumps({"t": "closed"}))
    else:
        room = rooms[code]; gid = room["next"]; room["next"] += 1; room["guests"][gid] = c
        await c.send(json.dumps({"t": "hello", "id": gid}))
        await room["host"].send(json.dumps({"t": "join", "id": gid}))
        try:
            while (m := await c.recv()) is not None:
                await room["host"].send(json.dumps({"t": "msg", "from": gid, "d": m}))
        except Exception: pass
        room["guests"].pop(gid, None)
        await room["host"].send(json.dumps({"t": "leave", "id": gid}))
    c.open = False
    try: writer.close()
    except Exception: pass

async def main():
    port = int(sys.argv[1]) if len(sys.argv) > 1 else 8787
    server = await asyncio.start_server(handle, "127.0.0.1", port)
    print("rooms on ws://127.0.0.1:%d/room" % port, flush=True)
    async with server: await server.serve_forever()

asyncio.run(main())
