# python3 arte/som.py tiro.wav
import sys
import wave
import numpy as np

F = 44100
t = np.arange(int(0.35 * F)) / F
sorte = np.random.default_rng(3)                        # semente fixa: o som sai sempre igual

estalo = sorte.standard_normal(len(t)) * np.exp(-t * 45)                      # ruído que morre rápido
corpo = np.sin(2 * np.pi * (90 * t + 3 * (1 - np.exp(-t * 60)))) * np.exp(-t * 22)  # grave que escorrega
x = np.tanh(3 * (0.6 * estalo + corpo))                                      # satura, como um alto-falante forçado
x[-400:] *= np.linspace(1, 0, 400)                                           # sem clique no fim
x = x / np.abs(x).max() * 0.7

with wave.open(sys.argv[1], "wb") as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(F)
    w.writeframes((x * 32767).astype("<i2").tobytes())
