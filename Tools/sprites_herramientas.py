# Genera los sprites (32x32, pixel art, paleta del juego) de las herramientas de la idea 4:
#   obj_anella.png        → anilla de hierro para el gancho de Nil ('O')
#   cova_caixa_metall.png → caja de metal que atrae el imán de Volt ('A')
# Uso: python Tools/sprites_herramientas.py   -> escribe los PNG en Assets/Art/Tiles/
# Después, en Unity: menú Entre Dos Mons > 3 (crea los tiles) y > 4 (crea los prefabs).
import os
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', 'Assets', 'Art', 'Tiles')
NIGHT, DEEP, SLATE, STEEL, SKY, MIST, INK, GOLD, ORANGE, GREEN = [
    tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,) for h in
    '071827 102B3A 173F55 4B6374 4B89A6 A8BDC7 F5F0D8 FFD34E EE6C2F 62B56B'.split()]
CLEAR = (0, 0, 0, 0)


def new():
    im = Image.new('RGBA', (32, 32), CLEAR)
    return im, ImageDraw.Draw(im)


def save(im, name):
    im.save(os.path.join(OUT, name + '.png'))
    print(name)


def ring():
    im, d = new()
    d.rectangle([13, 0, 18, 7], fill=STEEL, outline=NIGHT)        # perno clavado arriba
    d.ellipse([7, 6, 24, 23], outline=NIGHT, width=5)              # aro (borde oscuro)
    d.ellipse([8, 7, 23, 22], outline=MIST, width=3)               # aro (metal)
    d.arc([9, 8, 22, 21], 200, 300, fill=INK, width=1)             # brillo
    d.point([(11, 11), (12, 10)], fill=INK)
    save(im, 'obj_anella')


def metal_box():
    im, d = new()
    d.rectangle([0, 0, 31, 31], fill=NIGHT)
    d.rectangle([1, 1, 30, 30], fill=STEEL)
    d.rectangle([3, 3, 28, 28], fill=SLATE)
    d.line([4, 4, 27, 27], fill=STEEL, width=3)                    # refuerzo en X
    d.line([27, 4, 4, 27], fill=STEEL, width=3)
    for x, y in ((3, 3), (27, 3), (3, 27), (27, 27)):              # remaches
        d.rectangle([x, y, x + 1, y + 1], fill=MIST)
    d.line([2, 1, 29, 1], fill=MIST)                               # luz arriba
    d.rectangle([12, 12, 19, 19], fill=DEEP, outline=NIGHT)        # placa imantada en el centro
    d.rectangle([14, 14, 17, 17], fill=SKY)
    save(im, 'cova_caixa_metall')


if __name__ == '__main__':
    ring()
    metal_box()
