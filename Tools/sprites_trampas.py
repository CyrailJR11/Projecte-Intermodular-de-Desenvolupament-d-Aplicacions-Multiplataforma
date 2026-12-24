# Genera los sprites (32x32, pixel art, paleta del juego) de las trampas, enemigos y muelles.
# Uso: python Tools/sprites_trampas.py   -> escribe los PNG en Assets/Art/Tiles/
# Unity los importa solo como sprites de 32 px (Assets/Editor/EntreDosMonsTileImporter.cs).
import math, os
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', 'Assets', 'Art', 'Tiles')
NIGHT, DEEP, SLATE, STEEL, SKY, MIST, INK, GOLD, ORANGE, GREEN = [
    tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,) for h in
    '071827 102B3A 173F55 4B6374 4B89A6 A8BDC7 F5F0D8 FFD34E EE6C2F 62B56B'.split()]
RED = (200, 50, 40, 255)
CLEAR = (0, 0, 0, 0)


def new():
    im = Image.new('RGBA', (32, 32), CLEAR)
    return im, ImageDraw.Draw(im)


def save(im, name):
    im.save(os.path.join(OUT, name + '.png'))
    print(name)


def saw(name, phase):
    im, d = new()
    cx = cy = 15.5
    for y in range(32):
        for x in range(32):
            a = math.atan2(y - cy, x - cx) + phase
            r = math.hypot(x - cx, y - cy)
            tooth = 12.5 + 2.5 * ((a / (2 * math.pi) * 12) % 1)   # dientes de sierra
            if r <= tooth:
                c = MIST if r > 9 else STEEL if r > 4 else NIGHT
                if r > tooth - 1.2:
                    c = INK
                im.putpixel((x, y), c)
    d.ellipse([12, 12, 19, 19], outline=NIGHT)
    for k in range(3):
        a = phase + k * 2.094
        d.line([cx, cy, cx + 8 * math.cos(a), cy + 8 * math.sin(a)], fill=SLATE)
    save(im, name)


def laser_emitter():
    im, d = new()
    d.rectangle([4, 0, 27, 20], fill=STEEL, outline=NIGHT)
    d.rectangle([6, 2, 25, 6], fill=SLATE)
    for x in range(6, 26, 4):
        d.rectangle([x, 8, x + 1, 9], fill=GOLD)
    d.rectangle([11, 14, 20, 23], fill=NIGHT)
    d.rectangle([13, 16, 18, 23], fill=RED)
    d.rectangle([14, 17, 17, 19], fill=ORANGE)
    save(im, 'trampa_laser_emissor')


def laser_beam():
    im, d = new()
    d.rectangle([11, 0, 20, 31], fill=ORANGE[:3] + (110,))
    d.rectangle([13, 0, 18, 31], fill=ORANGE)
    d.rectangle([15, 0, 16, 31], fill=INK)
    save(im, 'trampa_laser_raig')


def crusher():
    im, d = new()
    d.rectangle([1, 0, 30, 24], fill=STEEL, outline=NIGHT)
    for k in range(-32, 32, 8):   # franjas de peligro
        d.polygon([(k + 2, 1), (k + 6, 1), (k + 12, 7), (k + 8, 7)], fill=GOLD)
    d.rectangle([2, 1, 29, 7], outline=NIGHT)
    d.rectangle([4, 10, 27, 20], fill=SLATE)
    for x in (6, 25):
        d.rectangle([x, 12, x + 1, 13], fill=MIST)
    for x in range(1, 30, 6):     # dientes de abajo
        d.polygon([(x, 24), (x + 6, 24), (x + 3, 31)], fill=MIST, outline=NIGHT)
    save(im, 'trampa_premsa')
    im, d = new()
    d.rectangle([12, 0, 19, 31], fill=MIST, outline=NIGHT)
    d.line([15, 0, 15, 31], fill=INK)
    save(im, 'trampa_premsa_barra')


def fire_vent():
    im, d = new()
    d.rectangle([3, 22, 28, 31], fill=STEEL, outline=NIGHT)
    d.rectangle([7, 22, 24, 25], fill=NIGHT)
    for x in range(8, 24, 3):
        d.line([x, 22, x, 25], fill=ORANGE)
    d.rectangle([3, 28, 28, 29], fill=SLATE)
    save(im, 'trampa_foc_bec')


def flame(name, wob):
    im, d = new()
    for y in range(32):
        t = y / 31.0                      # 0 arriba, 1 abajo
        half = (1 - (1 - t) ** 1.6) * 13 + 1
        off = math.sin(t * 6 + wob) * 2 * (1 - t)
        for x in range(32):
            dx = abs(x - 15.5 - off)
            if dx <= half:
                k = dx / half
                c = INK if k < 0.25 and t > 0.35 else GOLD if k < 0.55 else ORANGE if k < 0.85 else RED
                im.putpixel((x, y), c)
    save(im, name)


def beetle(name, frame):
    im, d = new()
    legs = [(8, 26), (14, 27), (20, 26)] if frame == 0 else [(10, 27), (16, 26), (22, 27)]
    for lx, ly in legs:
        d.line([lx, 22, lx - 2, ly + 3], fill=NIGHT, width=2)
    d.ellipse([3, 12, 26, 28], fill=GREEN, outline=NIGHT)
    d.line([14, 13, 14, 27], fill=(60, 120, 70, 255))
    d.ellipse([7, 15, 11, 18], fill=(150, 220, 150, 255))
    d.ellipse([22, 15, 31, 25], fill=DEEP, outline=NIGHT)     # cabeza
    d.rectangle([27, 17, 28, 18], fill=RED)
    d.line([29, 15, 31, 11], fill=NIGHT)
    save(im, name)


def drone(name, frame):
    im, d = new()
    w = 12 if frame == 0 else 5
    d.line([15 - w, 3, 15 + w, 3], fill=MIST, width=2)
    d.rectangle([14, 4, 17, 9], fill=STEEL)
    d.ellipse([4, 8, 27, 27], fill=STEEL, outline=NIGHT)
    d.ellipse([7, 10, 24, 14], fill=SLATE)
    d.ellipse([10, 14, 21, 24], fill=NIGHT)
    d.ellipse([13, 16, 18, 21], fill=RED)
    d.rectangle([14, 17, 15, 18], fill=ORANGE)
    d.line([6, 26, 3, 30], fill=NIGHT, width=2)
    d.line([25, 26, 28, 30], fill=NIGHT, width=2)
    save(im, name)


def spring(name, pressed):
    im, d = new()
    top = 22 if pressed else 10
    d.rectangle([4, 28, 27, 31], fill=STEEL, outline=NIGHT)
    n = 4
    ys = [28 - (28 - top - 3) * k / n for k in range(n + 1)]
    for k in range(n):
        d.line([7 if k % 2 == 0 else 24, ys[k], 24 if k % 2 == 0 else 7, ys[k + 1]], fill=MIST, width=2)
    d.rectangle([3, top - 3, 28, top], fill=GOLD, outline=NIGHT)
    d.rectangle([5, top - 2, 26, top - 2], fill=INK)
    save(im, name)


if __name__ == '__main__':
    saw('trampa_serra', 0)
    laser_emitter(); laser_beam(); crusher(); fire_vent()
    flame('trampa_foc_flama', 0); flame('trampa_foc_flama_1', 2.5)
    beetle('enemic_escarabat_0', 0); beetle('enemic_escarabat_1', 1)
    drone('enemic_dron_0', 0); drone('enemic_dron_1', 1)
    spring('obj_molla', False); spring('obj_molla_premuda', True)
