# -*- coding: utf-8 -*-
"""
Sonidos de reserva para las ideas nuevas (gancho, imán, error, derrumbe, temblor), hechos por código.
Ya no se usan en el juego: los 5 sonidos son de ElevenLabs. Este script los rehace como copia de reserva (sobrescribe los WAV de Resources/Audio).
Uso: python3 Tools/sonidos_sinteticos.py   (necesita numpy)
"""
import os, wave
import numpy as np

SR = 44100
OUT = os.path.join(os.path.dirname(__file__), '..', 'Assets', 'Resources', 'Audio')
rng = np.random.default_rng(7)


def t(sec): return np.arange(int(SR * sec)) / SR


def env(n, attack=0.005, release=0.1):
    e = np.ones(n)
    a, r = int(SR * attack), int(SR * release)
    if a: e[:a] = np.linspace(0, 1, a)
    if r: e[-r:] *= np.linspace(1, 0, r)
    return e


def lowpass(x, k):
    k = max(1, int(k))
    return np.convolve(x, np.ones(k) / k, mode='same')


def save(name, x, gain=0.8):
    x = x / (np.max(np.abs(x)) + 1e-9) * gain
    data = (x * 32767).astype(np.int16)
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(data.tobytes())
    print('escrito', name, round(len(x) / SR, 2), 's')


def gancho():
    # zumbido de la cuerda que sale disparada + clinc metálico al engancharse
    a = t(0.22)
    sweep = np.sin(2 * np.pi * (300 + 1800 * a / a[-1]) * a) * 0.25
    whoosh = lowpass(rng.normal(0, 1, len(a)), 6) * np.linspace(0.2, 1, len(a)) * 0.6
    b = t(0.35)
    clink = sum(np.sin(2 * np.pi * f * b) * np.exp(-b * d) for f, d in ((2350, 18), (3720, 24), (5100, 30))) * 0.7
    return np.concatenate([(sweep + whoosh) * env(len(a), 0.01, 0.03), clink * env(len(b), 0.001, 0.05)])


def iman():
    # zumbido eléctrico que sube, con chispazos
    a = t(0.9)
    f = 90 + 140 * (a / a[-1]) ** 1.5
    phase = 2 * np.pi * np.cumsum(f) / SR
    hum = np.sign(np.sin(phase)) * 0.25 + np.sin(phase * 2) * 0.3 + np.sin(phase * 3.01) * 0.15
    sparks = (rng.random(len(a)) > 0.9985) * rng.normal(0, 1, len(a))
    sparks = np.convolve(sparks, np.exp(-np.arange(300) / 40), mode='same') * 0.6
    return lowpass(hum, 3) * env(len(a), 0.05, 0.15) + sparks


def error():
    # dos pitidos graves (no se puede)
    a = t(0.12); s = np.zeros(int(SR * 0.05))
    beep = lambda fr: (np.sign(np.sin(2 * np.pi * fr * a)) * 0.5 + np.sin(2 * np.pi * fr * a) * 0.5) * env(len(a), 0.003, 0.03)
    return np.concatenate([beep(220), s, beep(165)])


def rumble(sec, crash):
    a = t(sec)
    noise = rng.normal(0, 1, len(a))
    low = lowpass(lowpass(noise, 120), 60)
    wob = 1 + 0.5 * np.sin(2 * np.pi * 7 * a) * np.sin(2 * np.pi * 1.3 * a)
    x = low * wob * 3
    if crash:
        # golpes de piedras que caen
        for _ in range(14):
            i = int(rng.random() * len(a) * 0.8)
            n = int(SR * 0.08)
            hit = lowpass(rng.normal(0, 1, n), 8) * np.exp(-np.arange(n) / (SR * 0.02)) * rng.uniform(0.3, 0.9)
            x[i:i + n] += hit[:len(x) - i]
    return x * env(len(a), 0.05, sec * 0.5)


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    save('gancho', gancho())
    save('iman', iman(), 0.7)
    save('error', error(), 0.6)
    save('derrumbe', rumble(1.6, True), 0.9)
    save('temblor', rumble(0.8, False), 0.7)
