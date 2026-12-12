"""Makes Assets/Resources/Maps/rivers.bytes, the blue rivers of the map editor.

    python -I make_rivers.py <ne_10m_rivers_lake_centerlines, without extension> <rivers.bytes>

The lines come from Natural Earth's 1:10m rivers and lake centerlines (public domain). MapRivers.cs reads the result:
the number of lines, then for each line its rank (0 = biggest river), its number of points, and the points
as longitude / 180 and latitude / 90 times 32767.
"""
import struct
import sys

TOLERANCE = 0.01  # degrees a line may move


def ranks(path):
    data = open(path, 'rb').read()
    count, head, size = struct.unpack('<IHH', data[4:12])
    at, offset = 32, 1
    while data[at] != 13:
        if data[at:at + 11].split(b'\0')[0].decode().lower() == 'scalerank':
            place = offset, data[at + 16]
        offset += data[at + 16]
        at += 32
    result = []
    for i in range(count):
        start = head + i * size + place[0]
        result.append(min(12, int(float(data[start:start + place[1]].decode().strip('\0 ') or 12))))
    return result


def shapes(path):
    data = open(path, 'rb').read()
    at = 100
    while at < len(data):
        length = struct.unpack('>I', data[at + 4:at + 8])[0] * 2
        body = data[at + 8:at + 8 + length]
        at += 8 + length
        if struct.unpack('<i', body[:4])[0] == 0:
            yield []
            continue
        parts, points = struct.unpack('<2i', body[36:44])
        starts = list(struct.unpack(f'<{parts}i', body[44:44 + 4 * parts])) + [points]
        flat = struct.unpack_from(f'<{points * 2}d', body, 44 + 4 * parts)
        spots = list(zip(flat[::2], flat[1::2]))
        yield [spots[a:b] for a, b in zip(starts, starts[1:])]


def simplify(line):
    keep = {0, len(line) - 1}
    work = [(0, len(line) - 1)]
    while work:
        a, b = work.pop()
        (ax, ay), (bx, by) = line[a], line[b]
        dx, dy = bx - ax, by - ay
        square = dx * dx + dy * dy
        worst, where = TOLERANCE, None
        for i in range(a + 1, b):
            x, y = line[i]
            t = max(0, min(1, ((x - ax) * dx + (y - ay) * dy) / square)) if square else 0
            far = ((x - ax - t * dx) ** 2 + (y - ay - t * dy) ** 2) ** 0.5
            if far > worst:
                worst, where = far, i
        if where is not None:
            keep.add(where)
            work += [(a, where), (where, b)]
    return [line[i] for i in sorted(keep)]


def main(source, target):
    lines = []
    for rank, parts in zip(ranks(source + '.dbf'), shapes(source + '.shp')):
        lines += [(rank, simplify(p)) for p in parts if len(p) > 1]
    with open(target, 'wb') as f:
        f.write(struct.pack('<i', len(lines)))
        for rank, line in lines:
            f.write(struct.pack('<BH', rank, len(line)))
            for x, y in line:
                f.write(struct.pack('<2h', round(max(-1, min(1, x / 180)) * 32767), round(max(-1, min(1, y / 90)) * 32767)))
    print(len(lines), 'lines,', sum(len(l) for _, l in lines), 'points')


main(*sys.argv[1:3])
