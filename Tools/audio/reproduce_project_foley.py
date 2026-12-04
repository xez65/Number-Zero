# Derived from this project's 2026-10-27 procedural Foley generator.
# The original 13 output hashes were independently reproduced on 2026-11-14.
"""Prepare scene-specific voice timing and quiet synthetic Foley. No voice resampling."""
from pathlib import Path
import hashlib
import json
import shutil
import subprocess
import wave
import numpy as np

ROOT = Path(__file__).resolve().parent
import sys
OUT = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else ROOT / 'source-foley'
WORK = Path(__file__).resolve().parent
OUT.mkdir(parents=True, exist_ok=True)
SR = 48000
rng = np.random.default_rng(20261027)

def write(name, signal):
    signal = np.asarray(signal, dtype=np.float64)
    peak = float(np.max(np.abs(signal)))
    if peak > .65:
        signal *= .65 / peak
    with wave.open(str(OUT / name), 'wb') as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR)
        f.writeframes((signal * 32767).astype('<i2').tobytes())

def probe(path):
    with wave.open(str(path), 'rb') as f:
        info = dict(sampleRate=f.getframerate(), channels=f.getnchannels(), sampleWidth=f.getsampwidth(), frames=f.getnframes())
        raw = np.frombuffer(f.readframes(f.getnframes()), '<i2').astype(np.float64) / 32768
    info.update(durationSeconds=info['frames']/info['sampleRate'], peakNormalized=float(np.max(np.abs(raw))), rmsNormalized=float(np.sqrt(np.mean(raw**2))), clippedSamples=int(np.sum(np.abs(raw)>=32767/32768)), sha256=hashlib.sha256(path.read_bytes()).hexdigest())
    return info

def noise(seconds, smoothing=1):
    x = rng.normal(size=int(SR * seconds))
    if smoothing > 1:
        x = np.convolve(x, np.ones(smoothing)/smoothing, mode='same')
    return x

def hit(seconds, frequency, decay, level):
    t = np.arange(int(SR*seconds))/SR
    x = np.sin(2*np.pi*frequency*t)*np.exp(-t/decay)
    x += .3*np.sin(2*np.pi*frequency*2.73*t)*np.exp(-t/(decay*.65))
    x += .22*noise(seconds, 6)*np.exp(-t/.014)
    x *= np.minimum(1, t/.0015)
    return level*x

# All Foley below is newly synthesized; none is passed off as a field recording.
write('wood-knock.wav', hit(.5, 167, .065, .30))
write('wood-knock-soft.wav', hit(.5, 167, .075, .18))
write('cup-set.wav', hit(.7, 1120, .065, .11) + hit(.7, 236, .018, .07))
write('match-break.wav', hit(.25, 780, .012, .16))
t = np.arange(int(SR*.6))/SR
write('match-strike.wav', noise(.6, 2)*np.sin(np.pi*np.minimum(t/.55, 1))**2*np.exp(-t*4)*.15)
t = np.arange(int(SR*1.2))/SR
write('paper-rustle.wav', noise(1.2, 4)*np.sin(np.pi*t/1.2)**2*(.6+.4*np.sin(2*np.pi*8*t))*.04)
t = np.arange(int(SR*.7))/SR
write('pencil.wav', noise(.7, 2)*np.sin(np.pi*t/.7)**2*(.5+.5*np.sin(2*np.pi*19*t))*.025)
t = np.arange(int(SR*1.2))/SR
write('drawer.wav', noise(1.2, 18)*np.sin(np.pi*t/1.2)**2*.065 + np.sin(2*np.pi*(230*t+15*t*t))*np.sin(np.pi*t/1.2)**2*.006)
t = np.arange(int(SR*.65))/SR
write('blade-slide.wav', noise(.65, 3)*np.sin(np.pi*t/.65)**2*.035 + np.sin(2*np.pi*2340*t)*np.exp(-t/.13)*.008)
t = np.arange(int(SR*2))/SR
write('pour-water.wav', noise(2, 7)*np.sin(np.pi*t/2)**2*(.7+.3*np.sin(2*np.pi*13*t))*.07)
t = np.arange(SR*4)/SR
write('quiet-room.wav', noise(4, 120)*.012*np.minimum(t/.2,1)*np.minimum((4-t)/.2,1))
fire = noise(4, 15)*.017
for when, strength in [(0.3,.035),(1.1,.025),(1.9,.045),(2.8,.035),(3.5,.02)]:
    h = hit(.2, 430, .018, strength); start = int(when*SR); fire[start:start+len(h)] += h
write('low-fire.wav', fire)
write('stove-pop.wav', hit(.3, 290, .022, .09))
