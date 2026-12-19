"""Regenerate the race surface texture and original synthesized game audio."""
from array import array
import math
from pathlib import Path
import random
import wave
from PIL import Image

root = Path(__file__).resolve().parents[1] / 'Assets' / 'Switchback'
rng = random.Random(2044)
road = Image.new('RGB', (384, 384))
pixels = []
for y in range(384):
    for x in range(384):
        base = 160 + rng.randint(-24, 24) + int(5 * math.sin(x / 12.2))
        pebble = rng.randint(26, 57) if rng.random() < .027 else 0
        value = min(255, base + pebble)
        pixels.append((value, value, value))
road.putdata(pixels)
road.save(root / 'Art' / 'Asphalt.png')

rate = 44100


def write(name, data):
    samples = array('h', (int(max(-.96, min(.96, sample)) * 32767) for sample in data))
    with wave.open(str(root / 'Audio' / (name + '.wav')), 'wb') as wav:
        wav.setparams((1, 2, rate, 0, 'NONE', 'not compressed'))
        wav.writeframes(samples.tobytes())


def sample_mix(tones, duration):
    for i in range(int(rate * duration)):
        t = i / rate
        sample = 0.
        for start, hz, time, sweep, gain in tones:
            u = t - start
            if 0. <= u < time:
                env = min(1., u / .007, (time-u)/.068)
                phase = math.tau * (hz*u + .5*sweep*u*u)
                sample += env * gain * (math.sin(phase)+.21*math.sin(phase*2))
        yield sample


def engine_loop():
    for i in range(rate):
        t = i / rate
        crank = sum(math.sin(math.tau * harmonic * t) * amplitude
                    for harmonic, amplitude in ((42,.38),(84,.17),(126,.14),(168,.09),(293,.04),(377,.042)))
        yield crank * (.82 + .18 * math.cos(math.tau * 21 * t))


def impact():
    state = 0.
    for i in range(int(rate * .40)):
        t = i / rate
        state = .89*state + rng.uniform(-.11,.11)
        yield (.60*state + .72*math.sin(math.tau*(135*t - 136*t*t))) * math.exp(-17*t)


write('Engine', engine_loop())
write('Impact', impact())
write('Beep', sample_mix([(0,440,.18,0,.65)], .20))
write('Green', sample_mix([(0,537,.28,90,.44),(.08,814,.36,60,.37)], .46))
write('Lap', sample_mix([(0,542,.20,0,.37),(.10,727,.21,0,.35)], .33))
write('Finish', sample_mix([(0,393,.31,0,.23),(.09,522,.39,0,.22),(.18,655,.40,0,.28),(.24,785,.46,0,.19)], .71))
write('Recovery', sample_mix([(0,251,.20,-200,.5),(.065,142,.19,-80,.25)], .26))
