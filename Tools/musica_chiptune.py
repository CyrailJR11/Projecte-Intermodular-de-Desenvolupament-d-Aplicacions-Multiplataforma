#!/usr/bin/env python3
# Genera la música 8-bit del juego (bucles WAV) en Assets/Resources/Audio:
#   musica_bosque   → el bosque de Nil (tranquila, en Do mayor)
#   musica_cumbre   → la cresta, las minas y la cima (más aire y más ritmo)
#   musica_estacion → la estación de Volt y el observatorio (misteriosa)
#   musica_nucleo   → el Nucli (rápida y tensa)
# Uso: python3 Tools/musica_chiptune.py   (no necesita nada instalado, solo Python 3)
# Si algún día tenéis música hecha por vosotros, basta con poner un archivo con el mismo nombre.
import math
import os
import random
import struct
import wave

RATE = 16000
OUT = os.path.join(os.path.dirname(__file__), '..', 'Assets', 'Resources', 'Audio')

NOTE = {'C': 0, 'C#': 1, 'D': 2, 'D#': 3, 'E': 4, 'F': 5, 'F#': 6, 'G': 7, 'G#': 8, 'A': 9, 'A#': 10, 'B': 11}


def freq(midi):
    return 440.0 * 2 ** ((midi - 69) / 12)


def square(phase, duty):
    return 1.0 if (phase % 1.0) < duty else -1.0


def triangle(phase):
    p = phase % 1.0
    return 4 * p - 1 if p < 0.5 else 3 - 4 * p


def chord(root_name, kind, octave=4):
    root = 12 * (octave + 1) + NOTE[root_name]
    steps = {'M': (0, 4, 7), 'm': (0, 3, 7), 'sus': (0, 5, 7), 'dim': (0, 3, 6)}[kind]
    return [root + s for s in steps]


def song(name, bpm, progression, seed, duty=0.25, lead_oct=5, density=0.6, drums=False, arp=True):
    rnd = random.Random(seed)
    beat = 60.0 / bpm
    sixteenth = beat / 4
    bars = len(progression) * 2          # la progresión dos veces: frase A y frase A' (variada)
    total = int(bars * 4 * beat * RATE)
    buf = [0.0] * total

    def add(start, dur, f, wave_fn, vol, env_decay=3.0):
        s0 = int(start * RATE)
        n = int(dur * RATE)
        ph = 0.0
        inc = f / RATE
        for i in range(n):
            if s0 + i >= total:
                break
            t = i / RATE
            env = math.exp(-env_decay * t) * min(1.0, i / 40.0) * min(1.0, (n - i) / 80.0)
            buf[s0 + i] += wave_fn(ph) * vol * env
            ph += inc

    # Melodía: frase de 2 compases por acorde; la segunda vez cambia algunas notas.
    phrase = []
    for ci, (root, kind) in enumerate(progression):
        tones = chord(root, kind, lead_oct)
        scale = tones + [t + 12 for t in tones]
        idx = rnd.randrange(len(tones))
        for step in range(32):            # 2 compases de semicorcheas
            if step % 2 == 0 and rnd.random() < density:
                idx = max(0, min(len(scale) - 1, idx + rnd.choice((-2, -1, 1, 1, 2))))
                length = rnd.choice((2, 2, 4, 4, 6))
                phrase.append((ci * 32 + step, length, scale[idx]))
    for rep in range(2):
        for (st, ln, n) in phrase:
            if rep == 1 and rnd.random() < 0.25:
                n += rnd.choice((-3, 2, 5))
            start = (rep * len(progression) * 32 + st) * sixteenth
            add(start, ln * sixteenth, freq(n), lambda p: square(p, duty), 0.16, 2.5)

    for rep in range(2):
        for ci, (root, kind) in enumerate(progression):
            base = (rep * len(progression) + ci) * 32
            tones = chord(root, kind, 3)
            # Bajo (triangular): negras con la tónica y la quinta.
            for q in range(8):
                n = tones[0] - 12 if q % 2 == 0 else tones[2] - 12
                add((base + q * 4) * sixteenth, 3.5 * sixteenth, freq(n), triangle, 0.32, 1.5)
            # Arpegio suave (pulso estrecho).
            if arp:
                for s in range(32):
                    n = tones[s % 3] + 12
                    add((base + s) * sixteenth, sixteenth * 0.9, freq(n), lambda p: square(p, 0.125), 0.05, 6.0)
            # Percusión de ruido.
            if drums:
                for s in range(32):
                    if s % 4 == 2 or (s % 8 == 7 and rnd.random() < 0.5):
                        s0 = int((base + s) * sixteenth * RATE)
                        for i in range(int(0.04 * RATE)):
                            if s0 + i < total:
                                buf[s0 + i] += (rnd.random() * 2 - 1) * 0.08 * math.exp(-60 * i / RATE)
                    if s % 8 == 0:
                        add((base + s) * sixteenth, 0.12, 60.0, lambda p: math.sin(2 * math.pi * p), 0.35, 25.0)

    peak = max(1e-6, max(abs(v) for v in buf))
    path = os.path.join(OUT, name + '.wav')
    with wave.open(path, 'wb') as w:
        w.setnchannels(1)
        w.setsampwidth(1)          # 8 bits (sonido de consola antigua y archivo pequeño)
        w.setframerate(RATE)
        w.writeframes(bytes(int(128 + 110 * v / peak) for v in buf))
    print('Escrito', os.path.normpath(path), f'({total / RATE:.1f} s)')


if __name__ == '__main__':
    song('musica_bosque', 96, [('C', 'M'), ('A', 'm'), ('F', 'M'), ('G', 'M')], seed=11, duty=0.25, density=0.55)
    song('musica_cumbre', 116, [('D', 'm'), ('C', 'M'), ('G', 'sus'), ('A', 'm')], seed=23, duty=0.5, density=0.65, drums=True)
    song('musica_estacion', 84, [('E', 'm'), ('C', 'M'), ('A', 'm'), ('B', 'dim')], seed=37, duty=0.125, lead_oct=4, density=0.35)
    song('musica_nucleo', 132, [('A', 'm'), ('A#', 'M'), ('A', 'm'), ('G', 'M')], seed=41, duty=0.25, density=0.7, drums=True)
