"""Makes Assets/Resources/Maps/provinces.bytes, the map editor's province map.

    python -I make_provinces.py <ne_10m_admin_1_states_provinces, without extension> <countries.json> <provinces.bytes>

The shapes come from Natural Earth's 1:10m states and provinces (public domain). Borders are simplified
once per shared piece, so neighbours still touch exactly. EditableMap.FromProvinces reads the result.
"""
import json
import math
import struct
import sys
from collections import defaultdict

TOLERANCE = 0.022    # degrees a border may move
SMALL_ISLAND = 0.004  # square degrees: smaller islands go, unless they are a province's largest land
SKIP = {'ATA'}
# Small places that belong to a country on this map.
JOIN = {'KAB': 'KAZ', 'USG': 'CUB', 'ESB': 'CYP', 'WSB': 'CYP', 'IOA': 'AUS', 'CSI': 'AUS', 'ATC': 'AUS', 'CLP': 'FRA', 'UMI': 'USA'}
# People and economy (million $), about 2019, for countries too small for countries.json.
FIGURES = {
    'SGP': (5704000, 376000), 'HKG': (7507000, 363000), 'MAC': (640000, 55000), 'BHR': (1641000, 38600), 'MLT': (503000, 15700),
    'MUS': (1266000, 14000), 'COM': (851000, 1170), 'CPV': (550000, 1980), 'MDV': (531000, 5600), 'STP': (215000, 430),
    'BRB': (287000, 5300), 'LCA': (183000, 2100), 'VCT': (111000, 825), 'GRD': (112000, 1210), 'DMA': (72000, 610),
    'ATG': (97000, 1660), 'KNA': (53000, 1050), 'AND': (77000, 3150), 'LIE': (38000, 6600), 'MCO': (39000, 7400), 'SMR': (34000, 1600),
    'VAT': (800, 0), 'SYC': (98000, 1700), 'WSM': (197000, 850), 'TON': (104000, 510), 'KIR': (118000, 195), 'TUV': (11600, 47),
    'NRU': (12600, 118), 'MHL': (59000, 239), 'PLW': (18000, 268), 'FSM': (114000, 414), 'CUW': (157000, 3100), 'ABW': (106000, 3200),
    'PYF': (279000, 6000), 'GUM': (167000, 6300), 'VIR': (107000, 4100), 'BMU': (64000, 7400), 'CYM': (65000, 5900), 'GIB': (34000, 3100),
    'IMN': (85000, 7300), 'JEY': (107000, 6100), 'GGY': (63000, 4300), 'FRO': (49000, 3300), 'ALD': (30000, 1600),
}


def read_table(path):
    data = open(path, 'rb').read()
    count, head, size = struct.unpack('<IHH', data[4:12])
    fields, at, offset = {}, 32, 1
    while data[at] != 13:
        fields[data[at:at + 11].split(b'\0')[0].decode()] = (offset, data[at + 16])
        offset += data[at + 16]
        at += 32

    def value(row, name):
        start, length = fields[name]
        start += head + row * size
        return data[start:start + length].decode('utf-8', 'replace').strip(' \0')
    return [{n: value(i, n) for n in ('adm0_a3', 'admin', 'name', 'name_en', 'iso_a2', 'adm1_code', 'type_en')} for i in range(count)]


def read_shapes(path):
    data = open(path, 'rb').read()
    at, shapes = 100, []
    while at < len(data):
        length = struct.unpack('>I', data[at + 4:at + 8])[0] * 2
        body = at + 8
        rings = []
        if struct.unpack('<i', data[body:body + 4])[0] == 5:
            parts, points = struct.unpack('<ii', data[body + 36:body + 44])
            starts = list(struct.unpack('<%di' % parts, data[body + 44:body + 44 + 4 * parts])) + [points]
            flat = struct.unpack('<%dd' % (points * 2), data[body + 44 + 4 * parts:body + 44 + 4 * parts + 16 * points])
            for a, b in zip(starts, starts[1:]):
                ring = []
                for i in range(a, b):
                    p = (round(flat[2 * i], 6), round(flat[2 * i + 1], 6))
                    if not ring or p != ring[-1]:
                        ring.append(p)
                if len(ring) > 1 and ring[0] == ring[-1]:
                    ring.pop()
                if len(ring) >= 3:
                    rings.append(ring)
        shapes.append(rings)
        at = body + length
    return shapes


def area(ring):  # positive when clockwise, as a shapefile's outer rings are
    return sum(a[1] * b[0] - a[0] * b[1] for a, b in zip(ring, ring[1:] + ring[:1])) / 2


def inside(p, ring):
    hit = False
    for (ax, ay), (bx, by) in zip(ring, ring[1:] + ring[:1]):
        if (ay > p[1]) != (by > p[1]) and p[0] < (bx - ax) * (p[1] - ay) / (by - ay) + ax:
            hit = not hit
    return hit


def offline(p, a, b, squash):
    dx, dy = (b[0] - a[0]) * squash, b[1] - a[1]
    px, py = (p[0] - a[0]) * squash, p[1] - a[1]
    whole = dx * dx + dy * dy
    t = max(0, min(1, (px * dx + py * dy) / whole)) if whole else 0
    return math.hypot(px - t * dx, py - t * dy)


def simplify(arc, keep_middle):
    """Douglas-Peucker. Distances east-west count less near the poles."""
    squash = max(0.2, math.cos(math.radians(arc[0][1])))
    length = sum(math.dist(a, b) for a, b in zip(arc, arc[1:]))
    tolerance = min(TOLERANCE, length * 0.06)  # tiny provinces keep their shape
    keep = {0, len(arc) - 1}
    stack = [(0, len(arc) - 1, keep_middle)]
    while stack:
        a, b, must = stack.pop()
        if b - a < 2:
            continue
        far, at = max((offline(arc[i], arc[a], arc[b], squash), i) for i in range(a + 1, b))
        if far > tolerance or must:
            keep.add(at)
            stack += [(a, at, False), (at, b, False)]
    return [arc[i] for i in sorted(keep)]


class Simplifier:
    def __init__(self, shapes):
        around = defaultdict(set)
        for rings in shapes:
            for ring in rings:
                for i, p in enumerate(ring):
                    around[p].update((ring[i - 1], ring[(i + 1) % len(ring)]))
        # Where three or more borders meet, the point must stay.
        self.corners = {p for p, near in around.items() if len(near) != 2}
        self.done = {}

    def ring(self, ring):
        cuts = [i for i, p in enumerate(ring) if p in self.corners]
        if len(cuts) < 2:  # an island or an enclave: cut it at the same two points whichever side asks
            first = cuts[0] if cuts else ring.index(min(ring))
            other = max(range(len(ring)), key=lambda i: (math.dist(ring[i], ring[first]), ring[i]))
            cuts = sorted((first, other))
        out = []
        for k, a in enumerate(cuts):
            b = cuts[(k + 1) % len(cuts)]
            arc = ring[a:b + 1] if b > a else ring[a:] + ring[:b + 1]
            out += self.arc(arc, len(cuts) == 2)[:-1]
        return out

    def arc(self, arc, keep_middle):
        turned = (arc[-1], arc[-2]) < (arc[0], arc[1])
        key = tuple(arc[::-1]) if turned else tuple(arc)
        if key not in self.done:
            self.done[key] = simplify(key, keep_middle)
        result = self.done[key]
        return result[::-1] if turned else result


def main(source, countries, target):
    rows, shapes = read_table(source + '.dbf'), read_shapes(source + '.shp')
    known = {f['properties']['ADM0_A3']: f['properties'] for f in json.load(open(countries, encoding='utf-8'))['features']}
    simplifier = Simplifier(shapes)

    nations, regions, points = {}, [], 0
    for row, rings in zip(rows, shapes):
        code = JOIN.get(row['adm0_a3'], row['adm0_a3'])
        if code in SKIP or not rings:
            continue
        outers = sorted((r for r in rings if area(r) > 0), key=area, reverse=True)
        holes = [r for r in rings if area(r) < 0]
        polygons = []
        for i, outer in enumerate(outers):
            touching = sum(p in simplifier.corners for p in outer) > 1
            if i > 0 and area(outer) < SMALL_ISLAND and not touching:
                continue
            shape = [simplifier.ring(outer)]
            shape += [simplifier.ring(h) for h in holes if area(h) < -0.0002 and inside(h[0], outer)]
            shape = [r for r in shape if len(r) >= 3 and abs(area(r)) > 1e-9] if len(shape[0]) >= 3 else []
            if shape:
                polygons.append(shape)
        if not polygons:
            print('left out:', row['admin'], row['name'])
            continue
        if code not in nations:
            p = known.get(code)
            iso = (p['ISO_A2_EH'] if p else row['iso_a2']).lower()
            people, money = (p['POP_EST'], p['GDP_MD']) if p else FIGURES.get(code, (0, 0))
            name = p['NAME'] if p else row['admin'].replace(' S.A.R.', '').replace(' S.A.R', '')
            nations[code] = (code, name, iso if len(iso) == 2 and iso.isalpha() else '', people, money)
        name = row['name_en'] or row['name'] or row['type_en'] or nations[code][1]
        regions.append((row['adm1_code'], name, code, polygons))
        points += sum(len(r) for s in polygons for r in s)

    order = sorted(nations)
    used = set()
    with open(target, 'wb') as out:
        def number(form, *values):
            out.write(struct.pack('<' + form, *values))

        def text(value):
            raw = value.encode('utf-8')
            n = len(raw)
            while n > 127:
                number('B', n & 127 | 128)
                n >>= 7
            number('B', n)
            out.write(raw)

        number('ii', 0x31525057, len(order))
        for code in order:
            ident, name, flag, people, money = nations[code]
            text(ident), text(name), text(flag)
            number('dd', people or 0, money or 0)
        number('i', len(regions))
        for ident, name, code, polygons in regions:
            while ident in used:
                ident += '+'
            used.add(ident)
            text(ident), text(name)
            number('ii', order.index(code), len(polygons))
            for shape in polygons:
                number('i', len(shape))
                for ring in shape:
                    number('i', len(ring))
                    for x, y in ring:
                        number('ff', x, y)
    print(len(order), 'countries,', len(regions), 'provinces,', points, 'points')


if __name__ == '__main__':
    main(*sys.argv[1:4])
