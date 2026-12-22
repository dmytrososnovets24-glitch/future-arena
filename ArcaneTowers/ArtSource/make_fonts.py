"""
Робить зі змінного шрифту (variable font) звичайні шрифти потрібної товщини.

Навіщо: старий компонент Text в Unity показує змінний шрифт лише в товщині «за замовчуванням»
(у Rubik[wght].ttf це 300 — тонкий). У демо текст набрано Rubik 500 і 700, тож для гри
робимо дві статичні копії: Rubik-Medium.ttf (500) і Rubik-Bold.ttf (700).

Як працює: у змінному шрифті контури зберігаються для найтоншого варіанта, а таблиця gvar
містить зсуви точок для інших товщин. Скрипт додає ці зсуви з потрібною вагою, перераховує
ширини літер і записує звичайний TrueType-шрифт без таблиць варіацій.

Запуск:  python -I make_fonts.py <змінний.ttf> <папка-результату>
Підтримує TrueType-шрифти з однією віссю wght (як Rubik[wght].ttf з Google Fonts).
Ліцензія шрифту (SIL OFL 1.1) дозволяє такі похідні шрифти.
"""
import math
import os
import struct
import sys

# Які шрифти робимо: (файл, товщина, сімейство, накреслення, повна назва, PostScript-назва, жирний?)
INSTANCES = [
    ("Rubik-Medium.ttf", 500, "Rubik Medium", "Regular", "Rubik Medium", "Rubik-Medium", False),
    ("Rubik-Bold.ttf", 700, "Rubik", "Bold", "Rubik Bold", "Rubik-Bold", True),
]

# Таблиці варіацій (і кернінг GPOS з варіаційними зсувами) у статичному шрифті не потрібні.
DROP_TABLES = {"fvar", "gvar", "avar", "HVAR", "MVAR", "STAT", "GDEF", "GPOS"}


def u16(b, o): return struct.unpack_from(">H", b, o)[0]
def i16(b, o): return struct.unpack_from(">h", b, o)[0]
def u32(b, o): return struct.unpack_from(">I", b, o)[0]
def f2dot14(v): return v / 16384.0
def ot_round(v): return int(math.floor(v + 0.5))


def read_tables(data):
    tables = {}
    for i in range(u16(data, 4)):
        tag, _, offset, length = struct.unpack_from(">4sIII", data, 12 + 16 * i)
        tables[tag.decode("latin1")] = data[offset:offset + length]
    return tables


# ---------- Координата на осі товщини ----------

def normalized_weight(tables, weight):
    """Товщина (300..900) → нормалізована координата -1..1 з урахуванням таблиці avar."""
    fvar = tables["fvar"]
    axes_offset, axis_count = u16(fvar, 4), u16(fvar, 8)
    if axis_count != 1:
        raise SystemExit("Підтримується лише шрифт з однією віссю")
    tag, lo, default, hi = struct.unpack_from(">4siii", fvar, axes_offset)
    lo, default, hi = lo / 65536, default / 65536, hi / 65536
    v = min(max(weight, lo), hi)
    if v < default:
        n = -(default - v) / (default - lo)
    elif v > default:
        n = (v - default) / (hi - default)
    else:
        n = 0.0

    if "avar" in tables:  # кусково-лінійне перетворення координати
        avar = tables["avar"]
        count = u16(avar, 8)
        pairs = [(f2dot14(i16(avar, 10 + 4 * k)), f2dot14(i16(avar, 12 + 4 * k))) for k in range(count)]
        for (a0, b0), (a1, b1) in zip(pairs, pairs[1:]):
            if n <= a1:
                n = b0 if a1 == a0 else b0 + (n - a0) * (b1 - b0) / (a1 - a0)
                break
    return round(n * 16384) / 16384  # точність F2DOT14, як у шрифтових рушіях


def tuple_scalar(coord, peak, start=None, end=None):
    """Наскільки один набір зсувів діє при цій координаті (0..1)."""
    if peak == 0:
        return 1.0
    if coord == 0:
        return 0.0
    if start is not None:
        if coord < start or coord > end:
            return 0.0
        if coord < peak:
            return 1.0 if peak == start else (coord - start) / (peak - start)
        if coord > peak:
            return 1.0 if end == peak else (end - coord) / (end - peak)
        return 1.0
    if coord < min(0.0, peak) or coord > max(0.0, peak):
        return 0.0
    return coord / peak


# ---------- Гліфи (таблиця glyf) ----------

class Glyph:
    def __init__(self):
        self.kind = "empty"   # empty | simple | composite
        self.coords = []      # точки контурів (simple) або зсуви компонентів (composite)
        self.flags = []
        self.end_pts = []
        self.instructions = b""
        self.components = []
        self.header_xmin = 0


def parse_glyph(data):
    g = Glyph()
    if not data:
        return g
    contours = i16(data, 0)
    g.header_xmin = i16(data, 2)
    if contours >= 0:
        g.kind = "simple"
        g.end_pts = [u16(data, 10 + 2 * k) for k in range(contours)]
        pos = 10 + 2 * contours
        length = u16(data, pos)
        pos += 2
        g.instructions = data[pos:pos + length]
        pos += length
        count = g.end_pts[-1] + 1 if g.end_pts else 0
        flags = []
        while len(flags) < count:
            f = data[pos]
            pos += 1
            flags.append(f)
            if f & 0x08:  # повтор прапорця
                flags.extend([f] * data[pos])
                pos += 1
        xs, v = [], 0
        for f in flags:
            if f & 0x02:
                v += data[pos] if f & 0x10 else -data[pos]
                pos += 1
            elif not f & 0x10:
                v += i16(data, pos)
                pos += 2
            xs.append(v)
        ys, v = [], 0
        for f in flags:
            if f & 0x04:
                v += data[pos] if f & 0x20 else -data[pos]
                pos += 1
            elif not f & 0x20:
                v += i16(data, pos)
                pos += 2
            ys.append(v)
        g.flags = [f & 0x41 for f in flags]  # точка на кривій + прапорець перекриття
        g.coords = list(zip(xs, ys))
    else:
        g.kind = "composite"
        pos = 10
        while True:
            flags, gid = u16(data, pos), u16(data, pos + 2)
            pos += 4
            if flags & 0x0001:
                fmt = ">hh" if flags & 0x0002 else ">HH"
                args = struct.unpack_from(fmt, data, pos)
                pos += 4
            else:
                fmt = ">bb" if flags & 0x0002 else ">BB"
                args = struct.unpack_from(fmt, data, pos)
                pos += 2
            size = 2 if flags & 0x0008 else 4 if flags & 0x0040 else 8 if flags & 0x0080 else 0
            g.components.append({"flags": flags, "gid": gid, "args": args, "transform": data[pos:pos + size]})
            pos += size
            if not flags & 0x0020:
                break
        if g.components[-1]["flags"] & 0x0100:
            length = u16(data, pos)
            g.instructions = data[pos + 2:pos + 2 + length]
        g.coords = [c["args"] if c["flags"] & 0x0002 else (0, 0) for c in g.components]
    return g


def matrix(component):
    t, flags = component["transform"], component["flags"]
    if flags & 0x0008:
        s = f2dot14(i16(t, 0))
        return s, 0.0, 0.0, s
    if flags & 0x0040:
        return f2dot14(i16(t, 0)), 0.0, 0.0, f2dot14(i16(t, 2))
    if flags & 0x0080:
        return tuple(f2dot14(i16(t, 2 * k)) for k in range(4))
    return 1.0, 0.0, 0.0, 1.0


# ---------- Зсуви точок (таблиця gvar) ----------

def read_points(data, pos):
    """Упаковані номери точок. None — зсуви для всіх точок."""
    count = data[pos]
    pos += 1
    if count == 0:
        return None, pos
    if count & 0x80:
        count = ((count & 0x7F) << 8) | data[pos]
        pos += 1
    points, last = [], 0
    while len(points) < count:
        control = data[pos]
        pos += 1
        for _ in range((control & 0x7F) + 1):
            if control & 0x80:
                last += u16(data, pos)
                pos += 2
            else:
                last += data[pos]
                pos += 1
            points.append(last)
    return points, pos


def read_deltas(data, pos, count):
    out = []
    while len(out) < count:
        control = data[pos]
        pos += 1
        run = (control & 0x3F) + 1
        kind = control & 0xC0
        if kind == 0x80:
            out.extend([0] * run)
        elif kind == 0x40:
            out.extend(struct.unpack_from(">%dh" % run, data, pos))
            pos += 2 * run
        elif kind == 0xC0:
            out.extend(struct.unpack_from(">%di" % run, data, pos))
            pos += 4 * run
        else:
            out.extend(struct.unpack_from(">%db" % run, data, pos))
            pos += run
    return out[:count], pos


def iup_segment(coords, c1, d1, c2, d2):
    """Зсуви точок між двома зсунутими точками контуру — інтерполяцією за їхнім положенням."""
    result = [[0.0, 0.0] for _ in coords]
    for j in (0, 1):
        x1, x2, a, b = c1[j], c2[j], d1[j], d2[j]
        if x1 == x2:
            for r in result:
                r[j] = a if a == b else 0.0
            continue
        if x1 > x2:
            x1, x2, a, b = x2, x1, b, a
        scale = (b - a) / (x2 - x1)
        for r, point in zip(result, coords):
            x = point[j]
            r[j] = a if x <= x1 else b if x >= x2 else a + (x - x1) * scale
    return [tuple(r) for r in result]


def iup_contour(deltas, coords):
    n = len(deltas)
    touched = [i for i, d in enumerate(deltas) if d is not None]
    if not touched:
        return [(0.0, 0.0)] * n
    out = []
    start = touched[0]
    if start != 0:
        out.extend(iup_segment(coords[:start], coords[start], deltas[start], coords[touched[-1]], deltas[touched[-1]]))
    out.append(deltas[start])
    for end in touched[1:]:
        if end - start > 1:
            out.extend(iup_segment(coords[start + 1:end], coords[start], deltas[start], coords[end], deltas[end]))
        out.append(deltas[end])
        start = end
    if start != n - 1:
        out.extend(iup_segment(coords[start + 1:], coords[start], deltas[start], coords[touched[0]], deltas[touched[0]]))
    return out


def glyph_deltas(gvar_info, gid, glyph, base, coord):
    """Сумарні зсуви всіх точок гліфа (разом із чотирма «фантомними» точками ширини)."""
    gvar, axis_count, shared, data_offset, offsets = gvar_info
    n = len(base)
    total = [[0.0, 0.0] for _ in range(n)]
    start, end = offsets[gid], offsets[gid + 1]
    if end <= start:
        return total
    gv = gvar[data_offset + start:data_offset + end]
    count, data_pos = u16(gv, 0), u16(gv, 2)
    shared_points_flag = count & 0x8000
    count &= 0x0FFF

    headers, pos = [], 4
    for _ in range(count):
        size, index = u16(gv, pos), u16(gv, pos + 2)
        pos += 4
        if index & 0x8000:
            peak = [f2dot14(i16(gv, pos + 2 * a)) for a in range(axis_count)]
            pos += 2 * axis_count
        else:
            peak = shared[index & 0x0FFF]
        region = None
        if index & 0x4000:
            lo = [f2dot14(i16(gv, pos + 2 * a)) for a in range(axis_count)]
            hi = [f2dot14(i16(gv, pos + 2 * a + 2 * axis_count)) for a in range(axis_count)]
            pos += 4 * axis_count
            region = (lo[0], hi[0])
        headers.append((size, index, peak[0], region))

    shared_points = None
    if shared_points_flag:
        shared_points, data_pos = read_points(gv, data_pos)

    for size, index, peak, region in headers:
        tuple_start = data_pos
        data_pos += size
        scalar = tuple_scalar(coord, peak, *(region or (None, None)))
        if scalar == 0:
            continue
        p = tuple_start
        points = shared_points
        if index & 0x2000:
            points, p = read_points(gv, p)
        k = n if points is None else len(points)
        dx, p = read_deltas(gv, p, k)
        dy, p = read_deltas(gv, p, k)
        if points is None:
            deltas = list(zip(dx, dy))
        else:
            deltas = [None] * n
            for i, point in enumerate(points):
                if point < n:
                    deltas[point] = (dx[i], dy[i])
            if glyph.kind == "simple":  # незачеплені точки контуру — інтерполяцією
                full, first = [], 0
                for last in glyph.end_pts:
                    full.extend(iup_contour(deltas[first:last + 1], base[first:last + 1]))
                    first = last + 1
                full.extend(d if d is not None else (0.0, 0.0) for d in deltas[first:])
                deltas = full
            else:
                deltas = [d if d is not None else (0.0, 0.0) for d in deltas]
        for t, d in zip(total, deltas):
            t[0] += d[0] * scalar
            t[1] += d[1] * scalar
    return total


# ---------- Запис шрифту ----------

def encode_simple(glyph, coords):
    xs, ys = [x for x, _ in coords], [y for _, y in coords]
    bbox = (min(xs), min(ys), max(xs), max(ys))
    out = bytearray(struct.pack(">hhhhh", len(glyph.end_pts), *bbox))
    for e in glyph.end_pts:
        out += struct.pack(">H", e)
    out += struct.pack(">H", len(glyph.instructions)) + glyph.instructions
    flags, xb, yb = [], bytearray(), bytearray()
    px = py = 0
    for (x, y), f0 in zip(coords, glyph.flags):
        f, dx, dy = f0, x - px, y - py
        px, py = x, y
        if dx == 0:
            f |= 0x10
        elif -255 <= dx <= 255:
            f |= 0x02 | (0x10 if dx > 0 else 0)
            xb.append(abs(dx))
        else:
            xb += struct.pack(">h", dx)
        if dy == 0:
            f |= 0x20
        elif -255 <= dy <= 255:
            f |= 0x04 | (0x20 if dy > 0 else 0)
            yb.append(abs(dy))
        else:
            yb += struct.pack(">h", dy)
        flags.append(f)
    k = 0
    while k < len(flags):
        repeat = 0
        while k + repeat + 1 < len(flags) and flags[k + repeat + 1] == flags[k] and repeat < 255:
            repeat += 1
        out += bytes([flags[k] | 0x08, repeat]) if repeat else bytes([flags[k]])
        k += repeat + 1
    out += xb + yb
    return bytes(out), bbox


def encode_composite(glyph, offsets, bbox):
    out = bytearray(struct.pack(">hhhhh", -1, *bbox))
    last = len(glyph.components) - 1
    for k, c in enumerate(glyph.components):
        flags = (c["flags"] | 0x0001) & ~0x0120 & 0xFFFF  # аргументи завжди 16-бітні
        if k < last:
            flags |= 0x0020
        elif glyph.instructions:
            flags |= 0x0100
        out += struct.pack(">HH", flags, c["gid"])
        if flags & 0x0002:
            out += struct.pack(">hh", *offsets[k])
        else:
            out += struct.pack(">HH", *c["args"])
        out += c["transform"]
    if glyph.instructions:
        out += struct.pack(">H", len(glyph.instructions)) + glyph.instructions
    return bytes(out)


def checksum(data):
    data = data + b"\0" * (-len(data) % 4)
    return sum(struct.unpack(">%dI" % (len(data) // 4), data)) & 0xFFFFFFFF


def build_name_table(original, family, subfamily, full_name, ps_name, typo):
    keep = {}
    count, strings_offset = u16(original, 2), u16(original, 4)
    for k in range(count):
        pid, eid, lid, nid, length, offset = struct.unpack_from(">HHHHHH", original, 6 + 12 * k)
        if (pid, eid, lid) == (3, 1, 0x409) and nid in (0, 5, 7, 8, 9, 11, 12, 13, 14):
            keep[nid] = original[strings_offset + offset:strings_offset + offset + length].decode("utf-16-be")
    keep.update({1: family, 2: subfamily, 3: ps_name, 4: full_name, 6: ps_name})
    if typo:
        keep[16], keep[17] = typo
    records, strings = bytearray(), bytearray()
    for nid in sorted(keep):
        raw = keep[nid].encode("utf-16-be")
        records += struct.pack(">HHHHHH", 3, 1, 0x409, nid, len(raw), len(strings))
        strings += raw
    return struct.pack(">HHH", 0, len(keep), 6 + 12 * len(keep)) + bytes(records) + bytes(strings)


def build_font(tables):
    tags = sorted(tables)
    num = len(tags)
    power = 2 ** int(math.log2(num))
    out = bytearray(struct.pack(">IHHHH", 0x00010000, num, power * 16, int(math.log2(power)), num * 16 - power * 16))
    offset = 12 + 16 * num
    body, head_offset = bytearray(), 0
    for tag in tags:
        data = tables[tag]
        if tag == "head":
            head_offset = offset + len(body)
        out += struct.pack(">4sIII", tag.encode("latin1"), checksum(data), offset + len(body), len(data))
        body += data + b"\0" * (-len(data) % 4)
    out += body
    struct.pack_into(">I", out, head_offset + 8, (0xB1B0AFBA - checksum(bytes(out))) & 0xFFFFFFFF)
    return bytes(out)


def make_instance(source, weight, family, subfamily, full_name, ps_name, bold):
    tables = read_tables(source)
    coord = normalized_weight(tables, weight)

    head, maxp, hhea = tables["head"], tables["maxp"], tables["hhea"]
    num_glyphs = u16(maxp, 4)
    long_loca = i16(head, 50) == 1
    loca_table = tables["loca"]
    if long_loca:
        loca = [u32(loca_table, 4 * k) for k in range(num_glyphs + 1)]
    else:
        loca = [u16(loca_table, 2 * k) * 2 for k in range(num_glyphs + 1)]
    glyf = tables["glyf"]
    glyphs = [parse_glyph(glyf[loca[k]:loca[k + 1]]) for k in range(num_glyphs)]

    metrics_count = u16(hhea, 34)
    hmtx_table = tables["hmtx"]
    hmtx = []
    for k in range(num_glyphs):
        if k < metrics_count:
            hmtx.append((u16(hmtx_table, 4 * k), i16(hmtx_table, 4 * k + 2)))
        else:
            hmtx.append((hmtx[-1][0], i16(hmtx_table, 4 * metrics_count + 2 * (k - metrics_count))))

    gvar = tables["gvar"]
    axis_count, shared_count, shared_offset = u16(gvar, 4), u16(gvar, 6), u32(gvar, 8)
    long_offsets = u16(gvar, 14) & 1
    data_offset = u32(gvar, 16)
    if long_offsets:
        offsets = [u32(gvar, 20 + 4 * k) for k in range(num_glyphs + 1)]
    else:
        offsets = [u16(gvar, 20 + 2 * k) * 2 for k in range(num_glyphs + 1)]
    shared = [[f2dot14(i16(gvar, shared_offset + 2 * (t * axis_count + a))) for a in range(axis_count)]
              for t in range(shared_count)]
    gvar_info = (gvar, axis_count, shared, data_offset, offsets)

    # 1) Нові координати точок і ширини літер.
    advances = []
    for gid, g in enumerate(glyphs):
        advance, lsb = hmtx[gid]
        left = (g.header_xmin if g.kind != "empty" else 0) - lsb
        base = list(g.coords) + [(left, 0), (left + advance, 0), (0, 0), (0, 0)]
        deltas = glyph_deltas(gvar_info, gid, g, base, coord)
        moved = [(b[0] + d[0], b[1] + d[1]) for b, d in zip(base, deltas)]
        left_x, right_x = moved[-4][0], moved[-3][0]
        advances.append(max(0, ot_round(right_x - left_x)))
        # Початок літери лишається в x = 0 (так вимагає прапорець у таблиці head).
        g.new_coords = [(ot_round(x - left_x), ot_round(y)) for x, y in moved[:-4]]

    # 2) Межі складених гліфів — за контурами їхніх частин.
    cache = {}

    def points_of(gid):
        if gid in cache:
            return cache[gid]
        g = glyphs[gid]
        if g.kind == "simple":
            pts = g.new_coords
        elif g.kind == "empty":
            pts = []
        else:
            pts = []
            for c, (dx, dy) in zip(g.components, g.new_coords):
                a, b, cc, d = matrix(c)
                if not c["flags"] & 0x0002:
                    dx = dy = 0
                pts.extend((a * x + cc * y + dx, b * x + d * y + dy) for x, y in points_of(c["gid"]))
        cache[gid] = pts
        return pts

    # 3) Запис glyf, loca, hmtx.
    new_glyf, new_loca, new_hmtx = bytearray(), [], bytearray()
    bounds = []
    for gid, g in enumerate(glyphs):
        new_loca.append(len(new_glyf))
        bbox = None
        if g.kind == "simple" and g.new_coords:
            data, bbox = encode_simple(g, g.new_coords)
        elif g.kind == "composite":
            pts = points_of(gid)
            bbox = (ot_round(min(p[0] for p in pts)), ot_round(min(p[1] for p in pts)),
                    ot_round(max(p[0] for p in pts)), ot_round(max(p[1] for p in pts))) if pts else (0, 0, 0, 0)
            data = encode_composite(g, g.new_coords, bbox)
        else:
            data = b""
        new_glyf += data + b"\0" * (-len(data) % 4)
        lsb = bbox[0] if bbox else 0
        new_hmtx += struct.pack(">Hh", advances[gid], lsb)
        if bbox:
            bounds.append((bbox, advances[gid]))
    new_loca.append(len(new_glyf))

    tables["glyf"] = bytes(new_glyf)
    tables["loca"] = struct.pack(">%dI" % len(new_loca), *new_loca)
    tables["hmtx"] = bytes(new_hmtx)

    head = bytearray(head)
    struct.pack_into(">I", head, 8, 0)  # checkSumAdjustment рахується наприкінці
    struct.pack_into(">hhhh", head, 36, min(b[0][0] for b in bounds), min(b[0][1] for b in bounds),
                     max(b[0][2] for b in bounds), max(b[0][3] for b in bounds))
    mac_style = u16(head, 44) & ~0x0001
    struct.pack_into(">H", head, 44, mac_style | (0x0001 if bold else 0))
    struct.pack_into(">h", head, 50, 1)  # loca з 32-бітними зсувами
    tables["head"] = bytes(head)

    hhea = bytearray(hhea)
    struct.pack_into(">H", hhea, 10, max(advances))
    struct.pack_into(">h", hhea, 12, min(b[0][0] for b in bounds))
    struct.pack_into(">h", hhea, 14, min(adv - b[2] for b, adv in bounds))
    struct.pack_into(">h", hhea, 16, max(b[2] for b, _ in bounds))
    struct.pack_into(">H", hhea, 34, num_glyphs)
    tables["hhea"] = bytes(hhea)

    os2 = bytearray(tables["OS/2"])
    struct.pack_into(">H", os2, 4, weight)
    selection = u16(os2, 62) & ~(0x0020 | 0x0040)
    struct.pack_into(">H", os2, 62, selection | (0x0020 if bold else 0x0040))
    tables["OS/2"] = bytes(os2)

    typo = None if bold else ("Rubik", "Medium")
    tables["name"] = build_name_table(tables["name"], family, subfamily, full_name, ps_name, typo)

    for tag in DROP_TABLES:
        tables.pop(tag, None)
    return build_font(tables)


def main():
    if len(sys.argv) != 3:
        raise SystemExit(__doc__)
    source_path, out_dir = sys.argv[1], sys.argv[2]
    source = open(source_path, "rb").read()
    os.makedirs(out_dir, exist_ok=True)
    for file_name, weight, family, subfamily, full_name, ps_name, bold in INSTANCES:
        data = make_instance(source, weight, family, subfamily, full_name, ps_name, bold)
        with open(os.path.join(out_dir, file_name), "wb") as f:
            f.write(data)
        print(f"{file_name}: товщина {weight}, {len(data) // 1024} КБ")


if __name__ == "__main__":
    main()
