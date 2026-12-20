"""OutDrift - procedural sound effects (mono, 44.1 kHz, 16-bit WAV).
Short, punchy and clean so they sit under the music. Re-run any time:
  python make_sfx.py      (needs numpy; Blender's bundled Python has it)
Output: Assets/_Project/Audio/SFX/<Name>.wav (and two music placeholders).
The shipped game uses ElevenLabs effects and a Suno soundtrack for most slots; this
script only fills in files that do not exist yet (pass --force to overwrite)."""
import sys
import os
import wave
import numpy as np

SR = 44100
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, "..", "..", "Assets", "_Project", "Audio"))
rng = np.random.default_rng(7)


def t(sec):
    return np.arange(int(SR * sec)) / SR


def env(n, attack=0.005, decay=None, curve=4.0):
    """Fast attack, exponential decay envelope."""
    x = np.arange(n) / SR
    a = np.clip(x / max(attack, 1e-4), 0, 1)
    d = np.exp(-curve * x / (decay or x[-1] + 1e-6))
    return a * d


def sweep(f0, f1, sec, shape="sine"):
    x = t(sec)
    f = f0 * (f1 / f0) ** (x / sec)
    ph = 2 * np.pi * np.cumsum(f) / SR
    if shape == "square":
        return np.sign(np.sin(ph)) * 0.6
    if shape == "saw":
        return 2 * ((ph / (2 * np.pi)) % 1) - 1
    return np.sin(ph)


def noise(sec):
    return rng.uniform(-1, 1, int(SR * sec))


def lowpass(x, cutoff):
    a = np.exp(-2 * np.pi * cutoff / SR)
    y = np.zeros_like(x)
    acc = 0.0
    for i, v in enumerate(x):
        acc = (1 - a) * v + a * acc
        y[i] = acc
    return y


def tone(freq, sec, shape="sine"):
    return sweep(freq, freq * 1.0001, sec, shape)


def mix(*parts):
    n = max(len(p) for p in parts)
    out = np.zeros(n)
    for p in parts:
        out[:len(p)] += p
    return out


def delay(x, sec, gain):
    return mix(x, np.concatenate([np.zeros(int(SR * sec)), x * gain]))


def save(name, x, folder="SFX", peak=0.85):
    x = x / (np.max(np.abs(x)) + 1e-9) * peak
    fade = min(len(x), int(SR * 0.01))
    x[-fade:] *= np.linspace(1, 0, fade)
    path = os.path.join(OUT, folder, name + ".wav")
    if os.path.exists(path) and "--force" not in sys.argv:
        print("keep", name)
        return
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype(np.int16).tobytes())
    print("SFX", name, "%.2fs" % (len(x) / SR))


# ---------------------------------------------------------------- weapons
s = sweep(1800, 380, 0.16, "square") * env(int(SR * 0.16), decay=0.16, curve=5)
save("Blaster Shot", lowpass(s, 6000) + 0.15 * noise(0.16) * env(int(SR * .16), decay=0.05))

s = mix(sweep(600, 90, 0.22, "saw") * env(int(SR * .22), decay=.22, curve=4),
        lowpass(noise(0.22), 2500) * env(int(SR * .22), decay=.08) * 0.8)
save("Cannon Shot", s)

s = sweep(900, 250, 0.2, "saw") * env(int(SR * .2), decay=.2, curve=4)
save("Enemy Shot", lowpass(s, 3500))

s = mix(lowpass(noise(0.12), 4000) * env(int(SR * .12), decay=.12, curve=6),
        sweep(300, 120, 0.12) * env(int(SR * .12), decay=.12, curve=6))
save("Hit", s)

# ---------------------------------------------------------------- explosions
s = mix(lowpass(noise(0.6), 1800) * env(int(SR * .6), decay=.6, curve=5),
        sweep(140, 40, 0.6) * env(int(SR * .6), decay=.6, curve=5) * 0.8)
save("Explosion Small", s)

n = noise(1.6)
s = mix(lowpass(n, 900) * env(len(n), attack=0.01, decay=1.6, curve=4) * 1.2,
        lowpass(n, 4000) * env(len(n), decay=0.25, curve=5) * 0.5,
        sweep(90, 28, 1.6) * env(len(n), decay=1.6, curve=3))
save("Explosion Large", s)

# ---------------------------------------------------------------- pickups and abilities
notes = [880, 1108.7, 1318.5]
s = np.concatenate([tone(f, 0.08) * env(int(SR * .08), decay=.08, curve=3) for f in notes])
save("Pickup Chime", delay(s, 0.09, 0.35))

s = mix(sweep(220, 880, 0.45, "saw") * env(int(SR * .45), attack=0.02, decay=.45, curve=2.5) * 0.5,
        sweep(440, 1760, 0.45) * env(int(SR * .45), attack=0.02, decay=.45, curve=2.5))
save("Ability Activate", lowpass(s, 5000))

x = t(0.7)
s = np.sin(2 * np.pi * 330 * x + 3 * np.sin(2 * np.pi * 6 * x)) * env(len(x), attack=0.05, decay=.7, curve=2.5)
save("Shield Up", mix(s, tone(660, 0.7) * env(len(x), attack=0.1, decay=.7, curve=3) * 0.4))

n = noise(0.6)
s = lowpass(n, 1200) * np.sin(np.linspace(0, np.pi, len(n))) + sweep(120, 260, 0.6, "saw") * 0.3 * env(len(n), attack=0.1, decay=.6, curve=2)
save("Boost", s)

# ---------------------------------------------------------------- UI and match flow
save("Countdown Beep", tone(660, 0.18) * env(int(SR * .18), attack=0.003, decay=.18, curve=3))
save("Go", mix(tone(990, 0.45) * env(int(SR * .45), decay=.45, curve=2.5),
               tone(1485, 0.45) * env(int(SR * .45), decay=.45, curve=3) * 0.5))
save("UI Click", tone(1500, 0.04) * env(int(SR * .04), attack=0.001, decay=.04, curve=6))

x = t(1.2)
alarm = np.sign(np.sin(2 * np.pi * np.where((x % 0.3) < 0.15, 520, 390) * x)) * 0.5
save("Warning", lowpass(alarm, 3000) * env(len(x), attack=0.01, decay=1.2, curve=1.2))

chord = [523.3, 659.3, 784.0, 1046.5]
parts = []
for i, f in enumerate(chord):
    pad = np.zeros(int(SR * 0.09 * i))
    parts.append(np.concatenate([pad, tone(f, 1.0) * env(int(SR * 1.0), decay=1.0, curve=2.5)]))
save("Victory Sting", delay(mix(*parts), 0.12, 0.3))

# ---------------------------------------------------------------- music placeholders
# Simple loopable pads so the game has sound today. Swap with your own tracks
# (same file names) when they are ready; see the music brief in the guide.
def pad_loop(name, root, bpm, sec=16.0):
    x = t(sec)
    beat = 60 / bpm
    chords = [(0, 3, 7), (-4, 0, 3), (-2, 2, 5), (-5, -1, 2)]
    out = np.zeros_like(x)
    seg = sec / len(chords)
    for i, ch in enumerate(chords):
        m = (x >= i * seg) & (x < (i + 1) * seg)
        for st in ch:
            f = root * 2 ** (st / 12)
            out[m] += np.sin(2 * np.pi * f * x[m]) + 0.3 * np.sin(2 * np.pi * f * 2 * x[m])
    kick_env = np.exp(-((x % beat) / 0.08))
    out = out * 0.25 + np.sin(2 * np.pi * 55 * x) * kick_env * 0.6
    hat = noise(sec) * np.exp(-(((x + beat / 2) % beat) / 0.02)) * 0.15
    save(name, lowpass(out, 2500) + hat, folder="Music", peak=0.7)


pad_loop("Menu Theme", 220.0, 90)
pad_loop("Run Theme", 246.9, 120)
pad_loop("Boss Theme", 207.7, 140)
pad_loop("Duel Theme", 233.1, 128)
