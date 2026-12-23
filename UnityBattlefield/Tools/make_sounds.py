"""Makes every sound effect of the game from scratch (no recordings, so no licences).

    python make_sounds.py            writes the .wav files to Assets/Resources/Sounds

Needs numpy. The result is always the same, because the noise has a fixed seed.
"""
import sys
import wave
from pathlib import Path

import numpy as np

RATE = 44100
OUT = Path(__file__).resolve().parent.parent / "Assets" / "Resources" / "Sounds"
rng = np.random.default_rng(7)

# FighterView.Walk takes .93 s and the feet land at 1/8, 3/8, 5/8 and 7/8 of it.
FOOTSTEPS = [.116, .349, .581, .814]
# FighterView.Attack gathers the magic for .42 s before letting it go.
RELEASE = .42


def seconds(length):
    return np.arange(int(length * RATE)) / RATE


def noise(length):
    return rng.uniform(-1, 1, int(length * RATE))


def curve(length, points):
    """Straight lines through (moment 0..1, value)."""
    moments, values = zip(*points)
    return np.interp(np.linspace(0, 1, int(length * RATE)), moments, values)


def decay(length, half_life):
    """Fades by half every half_life, and reaches silence at the end so that no click is heard."""
    t = seconds(length)
    return .5 ** (t / half_life) * np.minimum(1, (length - t) / (.25 * length))


def tone(frequency, length):
    """A sine. The frequency can be a number or a curve."""
    frequency = np.broadcast_to(frequency, int(length * RATE))
    return np.sin(2 * np.pi * np.cumsum(frequency) / RATE)


def band(signal, center, sharpness):
    """Band-pass filter (state variable) whose centre can move."""
    center = np.broadcast_to(center, len(signal))
    f = 2 * np.sin(np.pi * np.minimum(center, RATE / 6.5) / RATE)
    low = band_state = 0.0
    out = np.empty(len(signal))
    for i, (x, k) in enumerate(zip(signal.tolist(), f.tolist())):
        low += k * band_state
        band_state += k * (x - low - band_state / sharpness)
        out[i] = band_state
    return out / sharpness ** .5


def low(signal, cutoff):
    """Low-pass filter."""
    cutoff = np.broadcast_to(cutoff, len(signal))
    k = 1 - np.exp(-2 * np.pi * cutoff / RATE)
    state = 0.0
    out = np.empty(len(signal))
    for i, (x, a) in enumerate(zip(signal.tolist(), k.tolist())):
        state += a * (x - state)
        out[i] = state
    return out


def mix(*parts):
    """Adds (moment, volume, signal) parts."""
    end = max(int(moment * RATE) + len(signal) for moment, _, signal in parts)
    out = np.zeros(end)
    for moment, volume, signal in parts:
        start = int(moment * RATE)
        out[start:start + len(signal)] += volume * signal
    return out


def unit(signal):
    return signal / np.max(np.abs(signal))


def forest(signal, amount=.18, length=.5):
    """A short echo between the trees."""
    tail = noise(length) * decay(length, length / 7)
    tail = low(tail, 3200)
    size = len(signal) + len(tail)
    wet = np.fft.irfft(np.fft.rfft(signal, size) * np.fft.rfft(tail, size), size)
    dry = np.pad(signal, (0, size - len(signal)))
    return dry + amount * unit(wet) * np.max(np.abs(signal))


def whoosh(length, pitch, sharpness=2.2):
    """Air cut by a weapon."""
    air = band(noise(length), curve(length, pitch), sharpness)
    return unit(air * curve(length, [(0, 0), (.45, 1), (1, 0)]) ** 1.6)


def thud(start, end, length):
    """A heavy, dull blow."""
    body = tone(end + (start - end) * decay(length, length / 9), length) * decay(length, length / 5)
    click = low(noise(.02), 2500) * decay(.02, .005)
    return unit(mix((0, 1, body), (0, .9, click)))


def metal(partials, length, half_life):
    ring = sum(tone(f, length) * decay(length, half_life / (1 + i * .35)) / (1 + i * .4) for i, f in enumerate(partials))
    return unit(ring)


def bell(frequency, length):
    ring = tone(frequency, length) * decay(length, length / 5) + .35 * tone(frequency * 2.76, length) * decay(length, length / 12)
    return unit(ring * np.minimum(1, seconds(length) / .004))


def bubble(start, end, length):
    return tone(curve(length, [(0, start), (1, end)]), length) * curve(length, [(0, 0), (.15, 1), (1, 0)])


def crackle(length, count, low_pitch, high_pitch):
    """Small dry pops: embers, gravel or leaves."""
    parts = []
    for _ in range(count):
        size = rng.uniform(.006, .022)
        grain = band(noise(size), rng.uniform(low_pitch, high_pitch), 2) * decay(size, size / 4)
        parts.append((rng.uniform(0, length - size), rng.uniform(.3, 1), unit(grain)))
    return unit(mix((0, 0, np.zeros(int(length * RATE))), *parts))


def footstep(weight, brightness):
    leaves = low(noise(.13), brightness) * curve(.13, [(0, 0), (.08, 1), (.35, .5), (1, 0)])
    return mix((0, weight, thud(120, 62, .12)), (0, .8, unit(leaves)), (.02, .35, crackle(.12, 7, 1500, 4200)))


def attacks():
    yield "swing", whoosh(.28, [(0, 500), (.5, 2700), (1, 900)])
    yield "swing_heavy", whoosh(.38, [(0, 220), (.55, 950), (1, 300)], 1.8)

    crack = noise(.5) * decay(.5, .018)
    blast = low(noise(.9), curve(.9, [(0, 5200), (.25, 900), (1, 250)])) * decay(.9, .09)
    yield "shot", forest(np.tanh(2.2 * mix((0, 1, crack), (0, 1.3, unit(blast)), (0, .9, thud(150, 42, .45)))), .30, 1.0)

    # Magic: it gathers until RELEASE and then leaves the staff.
    gather = curve(RELEASE, [(0, 0), (.9, 1), (1, .7)])
    leave = curve(.55, [(0, 1), (.2, .8), (1, 0)])
    yield "fire", mix(
        (0, .55, unit(low(noise(RELEASE), curve(RELEASE, [(0, 250), (1, 1500)])) * gather)),
        (0, .30, crackle(RELEASE, 26, 1800, 5200)),
        (RELEASE, 1, unit(low(noise(.55), curve(.55, [(0, 2600), (1, 350)])) * leave)),
        (RELEASE, .45, crackle(.5, 22, 1500, 5000)))
    yield "earth", mix(
        (0, .7, unit(low(noise(RELEASE), 170) * gather)),
        (0, .40, crackle(RELEASE, 20, 300, 1300)),
        (RELEASE, 1, thud(140, 48, .4)),
        (RELEASE, .55, crackle(.45, 26, 350, 1800)))
    yield "air", mix(
        (0, .6, unit(band(noise(RELEASE), curve(RELEASE, [(0, 700), (1, 2300)]), 6) * gather)),
        (RELEASE, 1, unit(band(noise(.6), 1500 + 700 * np.sin(2 * np.pi * 7 * seconds(.6)), 5) * curve(.6, [(0, .8), (.2, 1), (1, 0)]))),
        (RELEASE, .25, unit(tone(curve(.6, [(0, 1250), (1, 820)]), .6) * curve(.6, [(0, 0), (.2, 1), (1, 0)]))))
    yield "water", mix(
        *[(i * .06, .30 + .07 * i, bubble(rng.uniform(260, 420), rng.uniform(700, 1150), .09)) for i in range(7)],
        (RELEASE, 1, unit(band(noise(.55), curve(.55, [(0, 2400), (1, 600)]), 1.2) * leave)),
        *[(RELEASE + .05 + i * .055, .35, bubble(rng.uniform(350, 600), rng.uniform(800, 1500), .08)) for i in range(6)])


def impacts():
    yield "blade_hit", forest(mix(
        (0, .9, metal([1180, 1930, 2870, 4120, 5630], .5, .07)),
        (0, .7, unit(band(noise(.10), 3600, 1.5) * decay(.10, .02))),
        (0, .6, thud(190, 85, .16))))
    yield "axe_hit", forest(mix(
        (0, 1, thud(170, 62, .30)),
        (0, .8, unit(band(noise(.09), 1300, 1.4) * decay(.09, .018))),
        (.004, .35, metal([760, 1240, 2010], .28, .04))))
    yield "hammer_hit", forest(np.tanh(1.6 * mix(
        (0, 1.2, thud(130, 36, .60)),
        (0, .5, metal([310, 520, 845], .4, .06)),
        (.01, .5, crackle(.32, 22, 300, 1700)))), .24, .7)
    yield "fist_hit", mix(
        (0, .8, thud(210, 80, .16)), (0, .5, unit(low(noise(.05), 1800) * decay(.05, .012))),
        (.10, 1, thud(180, 58, .24)), (.10, .7, unit(low(noise(.06), 1500) * decay(.06, .014))))
    yield "bullet_hit", mix(
        (0, 1, unit(band(noise(.08), 2100, 1.6) * decay(.08, .012))),
        (0, .8, thud(240, 90, .15)))
    yield "fire_hit", forest(np.tanh(1.5 * mix(
        (0, 1, unit(low(noise(.7), curve(.7, [(0, 3000), (1, 200)])) * decay(.7, .11))),
        (0, .8, thud(120, 45, .4)),
        (.05, .4, crackle(.6, 30, 1500, 5200)))), .2, .6)
    yield "earth_hit", forest(mix(
        (0, 1, thud(120, 40, .5)),
        (0, .8, crackle(.5, 46, 250, 1900))))
    yield "air_hit", forest(mix(
        (0, 1, unit(band(noise(.45), curve(.45, [(0, 3200), (1, 500)]), 2.5) * decay(.45, .09))),
        (0, .45, thud(260, 110, .15))))
    yield "water_hit", mix(
        (0, 1, unit(band(noise(.6), curve(.6, [(0, 3400), (.3, 1400), (1, 500)]), .9) * decay(.6, .1))),
        (0, .5, thud(200, 80, .18)),
        *[(.10 + i * .06, .28, bubble(rng.uniform(500, 900), rng.uniform(1100, 1900), .06)) for i in range(7)])
    # The weapon finds only air, and two falling notes say that the turn is gone.
    yield "miss", mix(
        (0, 1, whoosh(.30, [(0, 2600), (.4, 1700), (1, 380)])),
        (.20, .34, unit(tone(curve(.16, [(0, 330), (1, 300)]), .16) * curve(.16, [(0, 0), (.1, 1), (1, 0)]))),
        (.36, .38, unit(tone(curve(.34, [(0, 262), (1, 190)]), .34) * curve(.34, [(0, 0), (.08, 1), (1, 0)]))))


def healing():
    bite = lambda: mix((0, 1, crackle(.13, 17, 900, 3600)), (0, .5, unit(low(noise(.10), 1400) * decay(.10, .025))))
    yield "eat", mix((0, 1, bite()), (.24, .9, bite()), (.48, .8, bite()), (.76, .7, bubble(190, 95, .14)))
    yield "spell", forest(mix(
        *[(i * .11, .8, bell(f, .9)) for i, f in enumerate([523.3, 659.3, 784.0, 1046.5, 1318.5])],
        (.05, .16, unit(band(noise(1.1), curve(1.1, [(0, 2500), (1, 6200)]), 5) * curve(1.1, [(0, 0), (.6, 1), (1, 0)])))), .22, .8)
    yield "potion", mix(
        (0, .9, unit(tone(curve(.06, [(0, 420), (1, 1250)]), .06) * decay(.06, .015))),
        *[(.20 + i * .17, 1 - i * .1, bubble(170 + 28 * i, 430 + 45 * i, .12)) for i in range(4)],
        *[(.90 + i * .07, .28, bell(f, .45)) for i, f in enumerate([880, 1108.7, 1318.5])])
    breath_in = band(noise(.55), curve(.55, [(0, 260), (1, 520)]), 3) * (.55 + .45 * np.sign(np.sin(2 * np.pi * 27 * seconds(.55)))) * curve(.55, [(0, 0), (.7, 1), (1, 0)])
    breath_out = band(noise(.65), curve(.65, [(0, 900), (1, 380)]), 2) * curve(.65, [(0, 0), (.2, 1), (1, 0)])
    yield "sleep", mix(
        (0, .8, unit(low(breath_in, 1500))), (.60, .45, unit(breath_out)),
        (.10, .40, bell(392.0, .9)), (.45, .36, bell(329.6, .9)), (.80, .36, bell(261.6, 1.1)))


def moving():
    yield "advance", mix(*[(at, .65 + .12 * i, footstep(1, 3000)) for i, at in enumerate(FOOTSTEPS)])
    scrape = lambda: unit(low(noise(.17), 1100) * curve(.17, [(0, 0), (.3, 1), (1, 0)]))
    yield "retreat", mix(*[part for i, at in enumerate(FOOTSTEPS)
                           for part in ((at, 1 - .16 * i, footstep(.6, 1500)), (max(0, at - .07), .5 - .07 * i, scrape()))])


def save(name, signal, loudness):
    """Levels the loudest instant (50 ms) to the given decibels, never above the maximum of the file."""
    fade = int(.012 * RATE)
    signal = unit(signal)
    signal[-fade:] *= np.linspace(1, 0, fade)
    energy = np.convolve(signal ** 2, np.ones(RATE // 20) / (RATE // 20))
    volume = min(.89, 10 ** (loudness / 20) / np.sqrt(energy.max()))
    data = (signal * volume * 32767).astype("<i2")
    with wave.open(str(OUT / f"{name}.wav"), "wb") as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes(data.tobytes())


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    for group, loudness in ((attacks, -11), (impacts, -9), (healing, -13), (moving, -15)):
        for sound, samples in group():
            save(sound, samples, loudness)
            sys.stdout.write(f"{sound}: {len(samples) / RATE:.2f} s\n")
