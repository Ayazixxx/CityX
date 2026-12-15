# THE LASER GUNS' SHOT, made from scratch (owner, 2026-12-14): a bright tone falling fast from high to low, its edge roughened by an octave
# over it, with a click on its front and a soft thump under it so it has a body and not only a chirp. The rifle plays the same one higher.
#   python laser_sound.py          (any Python 3; Blender's will do: blender --background --python laser_sound.py)
import math
import os
import random
import struct
import wave

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.abspath(os.path.join(HERE, "..", "..", "Assets", "CityX", "Weapons", "Audio", "laser_shot.wav"))
RATE = 44100
SECONDS = 0.26

noise = random.Random(5)
samples = []
phase = thump = 0.0
for i in range(int(RATE * SECONDS)):
    t = i / RATE
    pitch = 240.0 + 2500.0 * math.exp(-t * 24.0)
    phase += 2.0 * math.pi * pitch / RATE
    thump += 2.0 * math.pi * (70.0 + 110.0 * math.exp(-t * 30.0)) / RATE
    tone = math.sin(phase + 0.9 * math.sin(phase * 2.0)) * 0.62 + math.sin(phase * 2.02) * 0.2
    value = tone * math.exp(-t * 15.0) * min(1.0, t / 0.0015)
    value += math.sin(thump) * 0.5 * math.exp(-t * 22.0)
    value += (noise.random() * 2.0 - 1.0) * 0.5 * math.exp(-t * 240.0)
    value *= min(1.0, (SECONDS - t) / 0.02)                       # no click where it ends
    samples.append(math.tanh(value * 1.35))
loudest = max(abs(s) for s in samples)
with wave.open(OUT, "wb") as f:
    f.setnchannels(1)
    f.setsampwidth(2)
    f.setframerate(RATE)
    f.writeframes(b"".join(struct.pack("<h", int(s / loudest * 0.82 * 32767)) for s in samples))
print("wrote", OUT, len(samples) / RATE, "s")
