"""Makes the extra sounds, the music loop and the soft particle texture. Usage: make_extra_audio.py <Assets/Switchback>"""
import os, sys, wave
import numpy as np
from PIL import Image
root = sys.argv[1]
sr = 44100
rng = np.random.default_rng(11)

def save(name, x, peak, rate=sr):
    x = x / np.abs(x).max() * peak
    with wave.open(os.path.join(root, 'Audio', name + '.wav'), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(rate)
        w.writeframes((x * 32000).astype('<i2').tobytes())

def t(d, rate=sr): return np.arange(int(d * rate)) / rate
def tone(freqs, d, decay): return sum(np.sin(2*np.pi*f*t(d)) for f in freqs) * np.exp(-t(d)*decay) * np.minimum(1, t(d)*300)

save('Pickup', np.concatenate([tone([784, 1568], .08, 14), tone([1175, 2350], .22, 13)]), .6)
save('Repair', np.concatenate([tone([523], .09, 10), tone([659], .09, 10), tone([784, 1046], .3, 9)]), .6)
d = t(.55); noise = np.convolve(rng.standard_normal(len(d)), np.ones(14)/14, 'same')
save('BoostPad', (noise*.8 + .4*np.sin(2*np.pi*np.cumsum(np.linspace(140, 900, len(d)))/sr)) * np.sin(np.pi*d/d[-1])**.6, .7)
d = t(.6); noise = rng.standard_normal(len(d)); wob = 620 + 90*np.sin(2*np.pi*9*d)
save('Oil', (np.sin(2*np.pi*np.cumsum(wob)/sr)*.6 + np.convolve(noise, np.ones(8)/8, 'same')*.5) * np.exp(-d*4.5), .5)

# Music: an 8-bar, 132 BPM driving loop with kick, hats, bass and a lead line.
r = 22050; beat = 60/132; n = int(round(32*beat*r)); mix = np.zeros(n)
def put(at, x):
    i = (int(at*beat*r) + np.arange(len(x))) % n   # wraps around, so the loop has no gap
    np.add.at(mix, i, x)
k = t(.22, r); kick = np.sin(2*np.pi*np.cumsum(45 + 110*np.exp(-k*32))/r) * np.exp(-k*13)
h = t(.05, r); s = t(.16, r)
roots = [45, 45, 41, 41, 43, 43, 40, 40]; lead = [0, 7, 12, 7, 15, 12, 7, 3]
hz = lambda m: 440*2**((m-69)/12)
for bar, root_note in enumerate(roots):
    for b in range(4):
        put(bar*4+b, kick*.9)
        if b % 2: put(bar*4+b, rng.standard_normal(len(s))*np.exp(-s*26)*.28)
        for e in (0, .5): put(bar*4+b+e, np.diff(rng.standard_normal(len(h)+1))*np.exp(-h*90)*.09)
        for e in range(4):
            g = t(beat/4*.95, r); ph = hz(root_note)*g
            put(bar*4+b+e/4, (2*(ph % 1)-1)*np.exp(-g*9)*.26)
    for i, step in enumerate(lead):
        g = t(beat*.48, r)
        put(bar*4+i*.5, np.sign(np.sin(2*np.pi*hz(root_note+24+step)*g))*np.exp(-g*8)*.065)
save('Music', np.convolve(mix, np.ones(3)/3, 'same'), .55, r)

y, x = np.mgrid[-1:1:64j, -1:1:64j]
alpha = np.clip(1-np.hypot(x, y), 0, 1)**1.4
img = np.full((64, 64, 4), 255, np.uint8); img[..., 3] = (alpha*255).astype(np.uint8)
Image.fromarray(img).save(os.path.join(root, 'Art', 'SoftDot.png'))
