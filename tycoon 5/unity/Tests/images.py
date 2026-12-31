"""Compare deux dossiers d'images PNG (web et Unity) sans dépendance.

  python3 Tests/images.py <web> <unity> [<planche.png> nom...]

Affiche, pour chaque image commune, l'écart moyen par canal (0 à 255) et la part de pixels qui diffèrent de plus de 32.
Avec un nom de planche, met les images nommées côte à côte : web à gauche, Unity à droite."""
import struct, sys, zlib
from pathlib import Path


def lire(p):
    d = Path(p).read_bytes(); i = 8; z = b""
    while i < len(d):
        n, t = struct.unpack(">I4s", d[i:i + 8]); c = d[i + 8:i + 8 + n]; i += 12 + n
        if t == b"IHDR": w, h, _, genre = struct.unpack(">IIBB", c[:10])
        elif t == b"IDAT": z += c
    k = {2: 3, 6: 4}[genre]; b = zlib.decompress(z); pas = w * k; avant = bytearray(pas); lignes = []
    for y in range(h):
        f = b[y * (pas + 1)]; l = bytearray(b[y * (pas + 1) + 1:(y + 1) * (pas + 1)])
        if f == 1:
            for x in range(k, pas): l[x] = (l[x] + l[x - k]) & 255
        elif f == 2: l = bytearray((a + o) & 255 for a, o in zip(l, avant))
        elif f == 3:
            for x in range(pas): l[x] = (l[x] + ((l[x - k] if x >= k else 0) + avant[x] >> 1)) & 255
        elif f == 4:
            for x in range(pas):
                a = l[x - k] if x >= k else 0; o = avant[x]; c = avant[x - k] if x >= k else 0; q = a + o - c
                u, v, s = abs(q - a), abs(q - o), abs(q - c); l[x] = (l[x] + (a if u <= v and u <= s else o if v <= s else c)) & 255
        avant = l
        if k == 4: l = bytearray(b"".join((l[0::4], b"")) and [v for x in range(0, pas, 4) for v in l[x:x + 3]])
        lignes.append(bytes(l))
    return w, h, lignes


def ecrire(p, w, h, lignes):
    m = lambda t, c: struct.pack(">I", len(c)) + t + c + struct.pack(">I", zlib.crc32(t + c))
    Path(p).write_bytes(b"\x89PNG\r\n\x1a\n" + m(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)) + m(b"IDAT", zlib.compress(b"".join(b"\0" + l for l in lignes), 6)) + m(b"IEND", b""))


if __name__ == "__main__":
    web, unity = Path(sys.argv[1]), Path(sys.argv[2])
    if len(sys.argv) > 3:
        rang = [t for n in sys.argv[4:] for t in (lire(web / f"{n}.png"), lire(unity / f"{n}.png"))]; h = max(t[1] for t in rang)
        ecrire(sys.argv[3], sum(t[0] for t in rang), h, [b"".join(t[2][y] if y < t[1] else bytes(t[0] * 3) for t in rang) for y in range(h)])
    else:
        for p in sorted(web.glob("*.png")):
            if not (unity / p.name).exists(): print(p.stem, "absente"); continue
            a, b = lire(p), lire(unity / p.name)
            if a[:2] != b[:2]: print(p.stem, "tailles différentes", a[:2], b[:2]); continue
            s = g = n = 0
            for u, v in zip(a[2][::2], b[2][::2]):
                for x, y in zip(u, v): e = abs(x - y); s += e; g += e > 32; n += 1
            print(f"{p.stem:26} écart moyen {s / n:5.1f}   au-delà de 32 : {g / n * 100:4.1f} %", flush=True)
