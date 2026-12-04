"""Compose and synthesize 4 Cyber-Chang'an Lo-Fi / Synthwave x New Chinese BGM tracks.

Produces 48 kHz 16-bit PCM stereo WAVs with deterministic wrap-around mixing and
circular stereo reverb so loop seams stay sample-continuous.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import math
import wave
from pathlib import Path

import numpy as np
from scipy.signal import butter, sosfilt

RATE = 48000


def midi_to_hz(midi: float) -> float:
    return 440.0 * (2.0 ** ((midi - 69.0) / 12.0))


def make_rng(key: str) -> np.random.Generator:
    digest = hashlib.sha256(key.encode("utf-8")).digest()
    return np.random.default_rng(int.from_bytes(digest[:8], "little"))


def smooth_envelope(n: int, attack_s: float, release_s: float) -> np.ndarray:
    t = np.arange(n, dtype=np.float64) / RATE
    dur = n / RATE
    att_n = max(1, round(min(attack_s, dur * 0.45) * RATE))
    rel_n = max(1, round(min(release_s, dur * 0.45) * RATE))
    env = np.ones(n, dtype=np.float64)
    env[:att_n] = 0.5 - 0.5 * np.cos(np.pi * np.arange(att_n) / att_n)
    env[-rel_n:] = 0.5 + 0.5 * np.cos(np.pi * np.arange(rel_n) / rel_n)
    return env


def lp_filter(x: np.ndarray, cutoff_hz: float, order: int = 2) -> np.ndarray:
    cutoff = min(max(cutoff_hz, 40.0), RATE * 0.45)
    sos = butter(order, cutoff, btype="low", fs=RATE, output="sos")
    return sosfilt(sos, x)


def bp_filter(x: np.ndarray, low_hz: float, high_hz: float, order: int = 2) -> np.ndarray:
    lo = max(30.0, low_hz)
    hi = min(RATE * 0.45, max(lo + 40.0, high_hz))
    sos = butter(order, [lo, hi], btype="bandpass", fs=RATE, output="sos")
    return sosfilt(sos, x)


def stereo_pan(mono: np.ndarray, pan: float) -> np.ndarray:
    pan = max(-1.0, min(1.0, pan))
    angle = (pan + 1.0) * (math.pi * 0.25)
    return np.column_stack((mono * math.cos(angle), mono * math.sin(angle)))


def synth_rhodes(midi: float, dur_s: float, gain: float, pan: float, vel: float = 0.8) -> np.ndarray:
    n = max(64, round((dur_s + 0.35) * RATE))
    t = np.arange(n, dtype=np.float64) / RATE
    f = midi_to_hz(midi)
    tine_env = np.exp(-t / 0.028)
    tine = 0.38 * vel * tine_env * np.sin(2.0 * math.pi * (f * 7.0) * t)
    body = (
        np.sin(2.0 * math.pi * f * t + tine)
        + 0.19 * vel * np.sin(2.0 * math.pi * (f * 2.0) * t) * np.exp(-t / max(0.35, dur_s * 0.5))
        + 0.05 * np.sin(2.0 * math.pi * (f * 3.0) * t) * np.exp(-t / 0.22)
    )
    decay = np.exp(-t / max(0.85, dur_s * 0.92))
    env = smooth_envelope(n, 0.004, min(0.28, dur_s * 0.35))
    x = np.tanh(body * decay * 1.15) / 1.15
    x = lp_filter(x, 4200.0 + 1400.0 * vel, order=2)
    trem = 1.0 - 0.07 * (0.5 - 0.5 * np.cos(2.0 * math.pi * 2.6 * t))
    x *= env * trem * gain
    st = stereo_pan(x, pan)
    # Subtle Haas stereo shimmer for warm electric piano width
    st[:, 1] = np.roll(st[:, 1], int(0.00045 * RATE))
    return st


def synth_pluck(
    midi: float,
    dur_s: float,
    gain: float,
    pan: float,
    kind: str,
    rng: np.random.Generator,
) -> np.ndarray:
    tail_s = 1.35 if kind == "guzheng" else 0.72
    n = max(128, round((dur_s + tail_s) * RATE))
    f = midi_to_hz(midi)
    # Compensate half-sample averaging delay of Karplus-Strong loop filter
    exact_delay = max(4.0, (RATE / f) - 0.5)
    d0 = int(math.floor(exact_delay))
    frac = exact_delay - d0
    exc_len = d0 + 2

    noise = rng.normal(0.0, 1.0, exc_len)
    noise = lp_filter(noise, 2900.0 if kind == "guzheng" else 3900.0, order=2)
    te = np.arange(exc_len, dtype=np.float64) / RATE
    exc = noise * 0.85 + 0.35 * np.sin(2.0 * math.pi * f * te)
    exc *= smooth_envelope(exc_len, 0.001, 0.002)

    decay_tau = 1.65 if kind == "guzheng" else 0.78
    g = min(0.9965, math.exp(-1.0 / max(1.0, f * decay_tau)))
    w0 = 0.56 if kind == "guzheng" else 0.66
    w1 = 1.0 - w0

    buf = np.zeros(n + exc_len + 4, dtype=np.float64)
    buf[:exc_len] = exc
    out = np.zeros(n, dtype=np.float64)
    prev = 0.0
    offset = exc_len
    for i in range(n):
        idx_a = offset + i - d0
        idx_b = idx_a - 1
        sample = (1.0 - frac) * buf[idx_a] + frac * buf[idx_b]
        lp = w0 * sample + w1 * prev
        prev = sample
        val = lp * g
        buf[offset + i] = buf[offset + i] + val if offset + i < len(buf) else val
        out[i] = val

    out -= np.mean(out)
    # Hollow wood body resonance + balanced RMS pluck body so Guzheng/Pipa sing clearly in the mix
    body = bp_filter(out, 210.0, 780.0, order=2) * 0.28
    sig = out + body
    sig *= smooth_envelope(n, 0.002, 0.30 if kind == "guzheng" else 0.16)
    sig = lp_filter(sig, 5200.0 if kind == "guzheng" else 6000.0, order=2)
    head = sig[:min(n, round(0.35 * RATE))]
    rms = math.sqrt(float(np.mean(head ** 2))) or 1e-6
    sig = np.tanh((sig / (rms * 3.8)) * 1.1) / 1.1 * gain
    return stereo_pan(sig, pan)


def synth_xiao(
    midi: float,
    dur_s: float,
    gain: float,
    pan: float,
    rng: np.random.Generator,
    scoop_semis: float = -0.35,
) -> np.ndarray:
    n = max(128, round((dur_s + 0.18) * RATE))
    t = np.arange(n, dtype=np.float64) / RATE
    f0 = midi_to_hz(midi)

    # Pitch scoop at note onset + delayed expressive vibrato
    scoop = scoop_semis * np.exp(-t / 0.036)
    vib_ramp = np.clip((t - 0.20) / 0.44, 0.0, 1.0)
    vib = 0.12 * vib_ramp * np.sin(2.0 * math.pi * 5.0 * t)
    inst_freq = f0 * (2.0 ** ((scoop + vib) / 12.0))
    phase = 2.0 * math.pi * np.cumsum(inst_freq) / RATE

    harmonics = (
        1.0 * np.sin(phase)
        + 0.09 * np.sin(2.0 * phase)
        + 0.03 * np.sin(3.0 * phase)
    )
    breath_raw = rng.normal(0.0, 1.0, n)
    breath_sus = bp_filter(breath_raw, max(420.0, f0 * 0.8), min(3600.0, f0 * 2.8), order=2) * 0.075
    chiff = bp_filter(rng.normal(0.0, 1.0, n), 750.0, 2900.0, order=2) * np.exp(-t / 0.045) * 0.13
    env = smooth_envelope(n, min(0.09, dur_s * 0.28), 0.16)
    # Gentle expression swell
    swell = 0.86 + 0.14 * np.sin(np.pi * np.clip(t / max(dur_s, 0.2), 0.0, 1.0))
    sig = (harmonics * swell + breath_sus + chiff) * env * (gain * 0.82)
    sig = lp_filter(sig, 3800.0, order=2)
    return stereo_pan(sig, pan)


def synth_pad(midi: float, dur_s: float, gain: float, cutoff: float = 1250.0) -> np.ndarray:
    n = max(256, round((dur_s + 1.0) * RATE))
    t = np.arange(n, dtype=np.float64) / RATE
    f0 = midi_to_hz(midi)

    def warm_wave(detune_cents: float) -> np.ndarray:
        f = f0 * (2.0 ** (detune_cents / 1200.0))
        sig = np.zeros(n, dtype=np.float64)
        k = 1
        while f * k < 3400.0 and k <= 10:
            amp = (1.0 / k) * (0.65 if k % 2 == 0 else 1.0) * math.exp(-0.18 * (k - 1))
            sig += amp * np.sin(2.0 * math.pi * (f * k) * t)
            k += 1
        return sig

    left_voice = 0.65 * warm_wave(-6.5) + 0.35 * warm_wave(0.0)
    right_voice = 0.65 * warm_wave(+6.5) + 0.35 * warm_wave(0.0)
    lfo = 0.90 + 0.10 * np.sin(2.0 * math.pi * 0.19 * t)
    env = smooth_envelope(n, min(0.65, dur_s * 0.4), min(0.95, dur_s * 0.45))

    left = lp_filter(left_voice, cutoff, order=2) * lfo * env * gain * 0.55
    right = lp_filter(right_voice, cutoff, order=2) * lfo * env * gain * 0.55
    return np.column_stack((left, right))


def synth_bass(midi: float, dur_s: float, gain: float) -> np.ndarray:
    n = max(64, round((dur_s + 0.14) * RATE))
    t = np.arange(n, dtype=np.float64) / RATE
    f = midi_to_hz(midi)
    tone = (
        1.0 * np.sin(2.0 * math.pi * f * t)
        + 0.34 * np.sin(2.0 * math.pi * (f * 2.0) * t) * np.exp(-t / max(0.25, dur_s * 0.65))
        + 0.12 * np.sin(2.0 * math.pi * (f * 3.0) * t) * np.exp(-t / 0.18)
    )
    tone = lp_filter(np.tanh(tone * 1.15) / 1.15, 520.0, order=2)
    env = smooth_envelope(n, 0.008, min(0.12, dur_s * 0.28)) * np.exp(-t / max(0.75, dur_s * 1.15))
    return stereo_pan(tone * env * gain, 0.0)


def synth_arp_bell(midi: float, dur_s: float, gain: float, pan: float) -> np.ndarray:
    n = max(64, round((dur_s + 0.75) * RATE))
    t = np.arange(n, dtype=np.float64) / RATE
    f = midi_to_hz(midi)
    mod = 0.75 * np.exp(-t / 0.16) * np.sin(2.0 * math.pi * (f * 3.0) * t)
    bell = (
        np.sin(2.0 * math.pi * f * t + mod) * np.exp(-t / 0.55)
        + 0.24 * np.sin(2.0 * math.pi * (f * 2.0) * t) * np.exp(-t / 0.32)
    )
    bell *= smooth_envelope(n, 0.003, 0.12)
    return stereo_pan(lp_filter(bell, 5800.0, order=2) * gain, pan)


def synth_drum(kind: str, gain: float, rng: np.random.Generator) -> np.ndarray:
    if kind == "kick":
        dur = 0.32
        n = round(dur * RATE)
        t = np.arange(n, dtype=np.float64) / RATE
        freq = 46.0 + 78.0 * np.exp(-t / 0.022)
        phase = 2.0 * math.pi * np.cumsum(freq) / RATE
        click = bp_filter(rng.normal(0.0, 1.0, n), 120.0, 1200.0, order=2) * np.exp(-t / 0.006) * 0.22
        body = (np.sin(phase) + click) * np.exp(-t / 0.135)
        body = lp_filter(np.tanh(body * 1.2) / 1.2, 1600.0, order=2)
        body *= smooth_envelope(n, 0.002, 0.04)
        return stereo_pan(body * gain, 0.0)
    if kind == "rim":
        dur = 0.22
        n = round(dur * RATE)
        t = np.arange(n, dtype=np.float64) / RATE
        wood = (
            0.75 * np.sin(2.0 * math.pi * 410.0 * t) * np.exp(-t / 0.022)
            + 0.35 * np.sin(2.0 * math.pi * 920.0 * t) * np.exp(-t / 0.012)
        )
        brush = bp_filter(rng.normal(0.0, 1.0, n), 1100.0, 4400.0, order=2) * np.exp(-t / 0.055) * 0.52
        sig = (wood + brush) * smooth_envelope(n, 0.001, 0.03) * gain
        return stereo_pan(sig, -0.08)
    if kind in ("hat_c", "hat_o"):
        dur = 0.08 if kind == "hat_c" else 0.28
        tau = 0.022 if kind == "hat_c" else 0.13
        n = round(dur * RATE)
        t = np.arange(n, dtype=np.float64) / RATE
        sig = bp_filter(rng.normal(0.0, 1.0, n), 5400.0, 10800.0, order=2) * np.exp(-t / tau)
        sig *= smooth_envelope(n, 0.001, 0.02) * gain
        return stereo_pan(sig, 0.22)
    # soft shaker
    dur = 0.10
    n = round(dur * RATE)
    t = np.arange(n, dtype=np.float64) / RATE
    sig = bp_filter(rng.normal(0.0, 1.0, n), 3800.0, 8200.0, order=2) * np.exp(-t / 0.036)
    sig *= smooth_envelope(n, 0.004, 0.025) * gain
    return stereo_pan(sig, -0.24)


def circular_rain_bed(n: int, key: str, level: float) -> np.ndarray:
    rng = make_rng("bed:" + key)
    freqs = np.fft.rfftfreq(n, 1.0 / RATE)
    mag = (1.0 / np.maximum(freqs, 90.0) ** 0.55) * np.exp(-((freqs / 3200.0) ** 2))
    mag[0] = 0.0
    mag[freqs < 120.0] *= 0.2
    cols = []
    for _ in range(2):
        phases = rng.uniform(0.0, 2.0 * math.pi, len(freqs))
        x = np.fft.irfft(mag * np.exp(1j * phases), n=n)
        x /= np.std(x) or 1.0
        cols.append(x * level)
    return np.column_stack(cols)


def mix_wrap(buf: np.ndarray, part: np.ndarray, start_sample: int) -> None:
    n = len(buf)
    m = len(part)
    pos = start_sample % n
    first = min(m, n - pos)
    buf[pos:pos + first] += part[:first]
    rem = m - first
    if rem > 0:
        # Handle arbitrary wrap even if part exceeds buffer length
        idx = 0
        cur = 0
        while idx < rem:
            chunk = min(n, rem - idx)
            buf[cur:cur + chunk] += part[first + idx:first + idx + chunk]
            idx += chunk


def circular_stereo_reverb(dry_wet_send: np.ndarray, mix: float = 0.30) -> np.ndarray:
    n = len(dry_wet_send)
    # Circular frequency-domain band shaping keeps loop endpoints 100% continuous
    freqs = np.fft.rfftfreq(n, 1.0 / RATE)
    shape = np.exp(-((freqs / 4200.0) ** 2)) * (1.0 - np.exp(-((freqs / 160.0) ** 2)))
    shape[0] = 0.0

    filtered = np.zeros_like(dry_wet_send)
    for ch in range(2):
        spec = np.fft.rfft(dry_wet_send[:, ch]) * shape
        filtered[:, ch] = np.fft.irfft(spec, n=n)

    taps_ms = [
        (31.0, 0.34, False),
        (47.0, 0.29, True),
        (67.0, 0.25, False),
        (97.0, 0.21, True),
        (137.0, 0.17, False),
        (181.0, 0.13, True),
        (241.0, 0.09, False),
        (313.0, 0.06, True),
    ]
    wet = np.zeros_like(dry_wet_send)
    for ms, tap_g, swap in taps_ms:
        shift = round(ms * 0.001 * RATE)
        tap = np.roll(filtered, shift, axis=0)
        if swap:
            tap = tap[:, ::-1]
        wet += tap * tap_g
    return wet * mix


def circular_fft_highpass(sig: np.ndarray, cutoff_hz: float = 28.0) -> np.ndarray:
    n = len(sig)
    freqs = np.fft.rfftfreq(n, 1.0 / RATE)
    hp = 1.0 - np.exp(-((freqs / cutoff_hz) ** 4))
    hp[0] = 0.0
    out = np.zeros_like(sig)
    for ch in range(2):
        out[:, ch] = np.fft.irfft(np.fft.rfft(sig[:, ch]) * hp, n=n)
    return out


# ---------------------------------------------------------------------------
# Musical Score Builders
# ---------------------------------------------------------------------------

def add_chord_pad(events, at_beat: float, beats: float, notes: list[int], gain: float, cutoff: float = 1250.0):
    per = gain / math.sqrt(max(1, len(notes)))
    for m in notes:
        events.append({"inst": "pad", "at": at_beat, "beats": beats, "midi": m, "gain": per, "cutoff": cutoff})


def add_rhodes_chord(events, at_beat: float, beats: float, notes: list[int], gain: float, vel: float = 0.72, stagger: float = 0.0):
    per = gain / math.sqrt(max(1, len(notes)))
    for i, m in enumerate(notes):
        events.append({
            "inst": "rhodes",
            "at": at_beat + i * stagger,
            "beats": max(0.25, beats - i * stagger),
            "midi": m,
            "gain": per,
            "pan": -0.18 + 0.12 * i,
            "vel": vel,
        })


def add_guzheng_gliss(events, end_beat: float, scale_notes: list[int], gain: float, pan_start: float = -0.35, pan_end: float = 0.45):
    step = 0.085
    start = end_beat - (len(scale_notes) - 1) * step
    for i, m in enumerate(scale_notes):
        frac = i / max(1, len(scale_notes) - 1)
        events.append({
            "inst": "guzheng",
            "at": max(0.0, start + i * step),
            "beats": 1.1,
            "midi": m,
            "gain": gain * (0.65 + 0.35 * frac),
            "pan": pan_start + (pan_end - pan_start) * frac,
        })


def add_guzheng_arp(events, start_beat: float, pattern: list[tuple[float, int, float]], gain: float, pan_center: float = 0.25):
    for offset, midi, vel in pattern:
        events.append({
            "inst": "guzheng",
            "at": start_beat + offset,
            "beats": 0.9,
            "midi": midi,
            "gain": gain * vel,
            "pan": max(-0.85, min(0.85, pan_center + ((midi % 5) - 2) * 0.08)),
        })


def add_lofi_drums(events, bar: int, swing: float = 0.56, kick_gain: float = 0.34, rim_gain: float = 0.21, hat_gain: float = 0.11, hats: bool = True, fill: bool = False):
    b = bar * 4.0
    sw = swing - 0.5  # positive pushes off-beats gently
    events.append({"inst": "kick", "at": b + 0.0, "gain": kick_gain})
    events.append({"inst": "kick", "at": b + 2.5 + sw * 0.5, "gain": kick_gain * 0.85})
    if bar % 2 == 1:
        events.append({"inst": "kick", "at": b + 1.75 + sw * 0.4, "gain": kick_gain * 0.65})
    events.append({"inst": "rim", "at": b + 1.0, "gain": rim_gain})
    events.append({"inst": "rim", "at": b + 3.0, "gain": rim_gain * 0.95})
    if hats:
        for i in range(8):
            pos = b + i * 0.5 + (sw * 0.5 if i % 2 == 1 else 0.0)
            vel = 1.0 if i % 2 == 0 else 0.58
            kind = "hat_o" if (i == 7 and bar % 4 == 3) else "hat_c"
            events.append({"inst": kind, "at": pos, "gain": hat_gain * vel})
    if fill:
        for step, vel in [(3.5, 0.55), (3.75 + sw * 0.4, 0.72)]:
            events.append({"inst": "rim", "at": b + step, "gain": rim_gain * vel})


def compose_title_track() -> dict:
    """《霓虹茶舍 · 终南雨夜》 - Title screen, D Dorian / Dm9, 80 BPM, 20 bars (60.00s)."""
    bpm, bars = 80.0, 20
    events: list[dict] = []

    # 4-bar chord cycle x5 (bars 0..19)
    chords_a = [
        (38, [50, 57, 60, 64], [53, 57, 60, 64]),  # Dm9
        (46, [50, 57, 60, 62], [53, 57, 60, 62]),  # Bbmaj9
        (43, [50, 53, 58, 62], [53, 55, 58, 62]),  # Gm9 / Gm7
        (45, [55, 57, 62, 64], [55, 57, 61, 64]),  # A7sus4 -> A7 color
    ]
    chords_b = [
        (46, [53, 57, 60, 62], [53, 57, 60, 62]),  # Bbmaj9
        (48, [55, 57, 62, 64], [55, 57, 62, 64]),  # C6/9
        (45, [55, 60, 64, 67], [55, 60, 64, 67]),  # Am7
        (38, [50, 57, 60, 64], [53, 57, 60, 64]),  # Dm9
    ]

    for bar in range(bars):
        b = bar * 4.0
        if 12 <= bar < 16:
            bass_m, pad_v, rho_v = chords_b[bar - 12]
        else:
            bass_m, pad_v, rho_v = chords_a[bar % 4]

        # Pad across every bar, brighter in B section
        cutoff = 1480.0 if 12 <= bar < 16 else (1180.0 if bar >= 4 else 920.0)
        add_chord_pad(events, b, 3.85, pad_v, 0.25 if bar < 16 else 0.21, cutoff=cutoff)

        # Rhodes warm comping (intro bars 0..3 sparse rolled chords, then fuller)
        if bar < 4:
            add_rhodes_chord(events, b, 3.5, rho_v, 0.24, vel=0.58, stagger=0.04)
        else:
            add_rhodes_chord(events, b, 2.2, rho_v, 0.27, vel=0.72, stagger=0.025)
            add_rhodes_chord(events, b + 2.5, 1.35, rho_v, 0.20, vel=0.60, stagger=0.02)

        # Warm analog bass enters bar 2
        if bar >= 2:
            events.append({"inst": "bass", "at": b + 0.0, "beats": 2.2, "midi": bass_m, "gain": 0.30})
            events.append({"inst": "bass", "at": b + 2.5, "beats": 1.3, "midi": bass_m + (7 if bar % 4 != 3 else 0), "gain": 0.24})

        # Guzheng flowing pentatonic water-arpeggio (D F G A C D F A)
        if bar % 2 == 0 or bar >= 12:
            if bar % 4 == 0:
                pat = [(0.0, 62, 0.85), (0.5, 65, 0.78), (1.0, 69, 0.92), (1.5, 72, 0.85), (2.0, 74, 0.95), (3.0, 69, 0.75)]
            elif bar % 4 == 1:
                pat = [(0.0, 65, 0.85), (0.5, 69, 0.80), (1.0, 72, 0.90), (2.0, 74, 0.82), (2.5, 72, 0.72), (3.0, 69, 0.76)]
            elif bar % 4 == 2:
                pat = [(0.0, 62, 0.86), (0.5, 67, 0.80), (1.0, 70, 0.88), (2.0, 74, 0.92), (3.0, 72, 0.74)]
            else:
                pat = [(0.0, 64, 0.82), (0.5, 69, 0.85), (1.5, 74, 0.88), (2.5, 76, 0.82), (3.5, 72, 0.68)]
            add_guzheng_arp(events, b, pat, 0.21, pan_center=0.30)
        if bar in (3, 11, 15):
            add_guzheng_gliss(events, b + 3.85, [62, 65, 67, 69, 72, 74], 0.16)

        # Lo-Fi drums enter bar 4, strip down gently in bar 18..19 outro
        if 4 <= bar <= 17:
            add_lofi_drums(events, bar, swing=0.55, kick_gain=0.30, rim_gain=0.19, hat_gain=0.095, hats=(bar >= 6), fill=(bar in (7, 11, 15)))
        elif bar == 18:
            add_lofi_drums(events, bar, swing=0.55, kick_gain=0.22, rim_gain=0.13, hat_gain=0.06, hats=False)

        # Synthwave Arp Bells in B section (bars 12..15)
        if 12 <= bar < 16:
            bell_notes = [74, 77, 81, 84, 81, 77, 74, 72] if bar % 2 == 0 else [76, 79, 81, 86, 81, 79, 76, 74]
            for idx, m in enumerate(bell_notes):
                events.append({
                    "inst": "arp_bell",
                    "at": b + idx * 0.5,
                    "beats": 0.45,
                    "midi": m,
                    "gain": 0.085,
                    "pan": -0.35 if idx % 2 == 0 else 0.35,
                })

    # Iconic Expressive Xiao Motif (Bars 4..11 A-section, Bars 12..15 B-section echo, Bars 16..18 resolution)
    xiao_phrases = [
        # Bar 4..7 (Main motif)
        (16.0, 1.5, 74, 0.25), (17.5, 0.5, 76, 0.22), (18.0, 1.5, 77, 0.26), (19.5, 0.5, 74, 0.22),
        (20.0, 2.0, 72, 0.25), (22.0, 1.0, 69, 0.22), (23.0, 1.0, 72, 0.23),
        (24.0, 1.5, 74, 0.26), (25.5, 0.5, 77, 0.24), (26.0, 2.0, 79, 0.27),
        (28.0, 2.5, 76, 0.25), (30.5, 1.0, 74, 0.21),
        # Bar 8..11 (Answering phrase climbing to A5)
        (32.0, 1.5, 77, 0.26), (33.5, 0.5, 79, 0.24), (34.0, 1.5, 81, 0.28), (35.5, 0.5, 79, 0.23),
        (36.0, 1.5, 77, 0.26), (37.5, 0.5, 74, 0.22), (38.0, 2.0, 72, 0.24),
        (40.0, 1.5, 70, 0.24), (41.5, 0.5, 72, 0.22), (42.0, 1.5, 74, 0.25), (43.5, 0.5, 76, 0.22),
        (44.0, 3.0, 74, 0.24),
        # Bar 12..15 B-section soaring counter-line
        (48.0, 1.5, 81, 0.26), (49.5, 0.5, 79, 0.23), (50.0, 2.0, 77, 0.26),
        (52.0, 1.5, 79, 0.26), (53.5, 0.5, 81, 0.25), (54.0, 2.0, 84, 0.27),
        (56.0, 1.5, 81, 0.26), (57.5, 0.5, 79, 0.23), (58.0, 2.0, 76, 0.25),
        (60.0, 3.2, 74, 0.24),
        # Bar 16..18 Soft tail callback
        (64.0, 1.5, 69, 0.21), (65.5, 0.5, 72, 0.20), (66.0, 2.5, 74, 0.22),
    ]
    for at, dur, m, g in xiao_phrases:
        events.append({"inst": "xiao", "at": at, "beats": dur, "midi": m, "gain": g, "pan": -0.14})

    return {
        "id": "music.title",
        "file": "music-title.wav",
        "title": "霓虹茶舍 · 终南雨夜",
        "scene": "标题主界面（Title Screen）",
        "key": "D Dorian / Dm9",
        "bpm": bpm,
        "bars": bars,
        "rain_bed": 0.0045,
        "reverb_mix": 0.34,
        "events": events,
    }


def compose_brewing_track() -> dict:
    """《炉火与霓虹 · 慢火点茶》 - Tea brewing City-Pop Lo-Fi, E minor, 92 BPM, 24 bars (62.61s)."""
    bpm, bars = 92.0, 24
    events: list[dict] = []
    sw = 0.06  # gentle 16th swing feel

    chords_a = [
        (40, [55, 59, 62, 66]),  # Em9
        (48, [52, 55, 59, 62]),  # Cmaj9
        (45, [55, 59, 60, 64]),  # Am9 (root bass 45)
        (47, [57, 59, 64, 66]),  # B7sus4
    ]
    chords_b = [
        (48, [52, 55, 59, 62]),  # Cmaj9
        (50, [54, 57, 60, 64]),  # D13
        (47, [54, 57, 59, 62]),  # Bm7
        (40, [55, 59, 62, 66]),  # Em9
    ]

    for bar in range(bars):
        b = bar * 4.0
        bass_m, rho_v = chords_b[bar - 16] if 16 <= bar < 20 else chords_a[bar % 4]

        # Warm City-Pop Rhodes syncopation
        add_rhodes_chord(events, b + 0.0, 1.35, rho_v, 0.25, vel=0.78, stagger=0.015)
        add_rhodes_chord(events, b + 1.5 + sw, 0.9, rho_v, 0.21, vel=0.66, stagger=0.012)
        add_rhodes_chord(events, b + 2.75 + sw * 0.5, 1.0, rho_v, 0.22, vel=0.70, stagger=0.015)

        # Pad swell enters bars 8..23
        if bar >= 8:
            add_chord_pad(events, b, 3.85, rho_v, 0.19 if bar < 16 else 0.23, cutoff=(1550.0 if 16 <= bar < 20 else 1180.0))

        # Groovy Synth Bass line
        bass_line = [
            (0.0, 1.3, bass_m, 0.30),
            (1.5 + sw, 0.45, bass_m + 12, 0.23),
            (2.0, 0.7, bass_m + 7, 0.26),
            (3.0, 0.85, bass_m + (5 if bar % 4 != 3 else 7), 0.24),
        ]
        for at, dur, m, g in bass_line:
            events.append({"inst": "bass", "at": b + at, "beats": dur, "midi": m, "gain": g})

        # Crisp Pipa syncopated counter-groove (plays throughout with variations!)
        if bar % 2 == 0:
            pipa_pat = [
                (0.5 + sw, 71, 0.85), (1.0, 74, 0.95), (1.5 + sw, 76, 0.80),
                (2.5 + sw, 74, 0.88), (3.0, 71, 0.90), (3.5 + sw, 67, 0.78),
            ]
        else:
            pipa_pat = [
                (0.5 + sw, 74, 0.88), (1.25, 76, 0.82), (2.0, 79, 0.95),
                (2.5 + sw, 76, 0.84), (3.0, 74, 0.88),
            ]
        for off, m, vel in pipa_pat:
            events.append({"inst": "pipa", "at": b + off, "beats": 0.45, "midi": m, "gain": 0.19 * vel, "pan": -0.28})

        # Guzheng sparkling fills at bar 3, 7, 15, 19, 23
        if bar % 4 == 3:
            run = [(2.5, 67, 0.72), (2.75, 71, 0.78), (3.0, 74, 0.86), (3.25, 76, 0.90), (3.5, 79, 0.95)]
            add_guzheng_arp(events, b, run, 0.20, pan_center=0.32)

        # Cozy pocket drums (kick/rim/hat + shaker)
        add_lofi_drums(events, bar, swing=0.56, kick_gain=0.32, rim_gain=0.22, hat_gain=0.105, hats=(bar >= 2), fill=(bar in (7, 15, 23)))
        if bar >= 4:
            for s in range(4):
                events.append({"inst": "shaker", "at": b + s + 0.5 + sw, "gain": 0.06})

        # Shimmering FM Bell hook on Bars 8..15 & 16..23
        if 8 <= bar < 16:
            hook = [79, 76, 74, 71, 74, 76] if bar % 2 == 0 else [76, 74, 71, 67, 71, 74]
            for i, m in enumerate(hook):
                events.append({"inst": "arp_bell", "at": b + i * 0.5, "beats": 0.45, "midi": m, "gain": 0.09, "pan": 0.34 if i % 2 == 0 else -0.24})

    # Xiao playful & warm lead in Bars 12..21
    xiao_notes = [
        (48.0, 1.0, 76, 0.22), (49.0, 0.5, 79, 0.20), (49.5 + sw, 1.5, 83, 0.24), (51.5, 0.5, 79, 0.20),
        (52.0, 1.5, 76, 0.22), (53.5 + sw, 0.5, 74, 0.19), (54.0, 2.0, 71, 0.21),
        (64.0, 1.0, 79, 0.23), (65.0, 0.5, 83, 0.23), (65.5 + sw, 1.5, 86, 0.25), (67.5, 0.5, 83, 0.21),
        (68.0, 1.5, 81, 0.23), (69.5 + sw, 0.5, 79, 0.21), (70.0, 2.0, 78, 0.22),
        (72.0, 1.5, 79, 0.23), (73.5 + sw, 0.5, 76, 0.20), (74.0, 2.0, 74, 0.22),
        (76.0, 3.0, 76, 0.22),
    ]
    for at, dur, m, g in xiao_notes:
        events.append({"inst": "xiao", "at": at, "beats": dur, "midi": m, "gain": g, "pan": 0.12})

    return {
        "id": "music.brewing",
        "file": "music-brewing.wav",
        "title": "炉火与霓虹 · 慢火点茶",
        "scene": "调茶操作阶段（Tea Brewing Phase）",
        "key": "E Minor / G Major City-Pop",
        "bpm": bpm,
        "bars": bars,
        "rain_bed": 0.0025,
        "reverb_mix": 0.28,
        "events": events,
    }


def compose_day2_mist_track() -> dict:
    """《雾色旧路 · 纸灯微明》 - Day 2 night mist & quiet narrative, F# minor, 74 BPM, 16 bars (51.89s)."""
    bpm, bars = 74.0, 16
    events: list[dict] = []

    chords = [
        (42, [57, 61, 64, 68], [57, 61, 64, 68]),  # F#m9
        (38, [54, 57, 61, 64], [54, 57, 61, 64]),  # Dmaj9
        (47, [54, 57, 61, 66], [54, 57, 61, 66]),  # Bm9
        (49, [56, 59, 64, 68], [56, 59, 64]),      # C#m7
    ]
    chords_b = [
        (38, [54, 57, 61, 64], [54, 57, 61, 64]),  # Dmaj9
        (40, [56, 59, 61, 64], [56, 59, 61, 64]),  # E6
        (49, [56, 59, 64],     [56, 59, 64]),      # C#m7
        (42, [57, 61, 64, 68], [57, 61, 64, 68]),  # F#m9
    ]

    for bar in range(bars):
        b = bar * 4.0
        bass_m, pad_v, rho_v = chords_b[bar - 8] if 8 <= bar < 12 else chords[bar % 4]

        add_chord_pad(events, b, 3.85, pad_v, 0.19, cutoff=(860.0 if bar < 8 else 1080.0))
        add_rhodes_chord(events, b + 0.0, 3.4, rho_v, 0.21, vel=0.46, stagger=0.065)
        if bar >= 4:
            events.append({"inst": "bass", "at": b + 0.0, "beats": 3.4, "midi": bass_m, "gain": 0.24})

        # Prominent delicate Guzheng mist drops over soft night rain
        g_pat = [(0.5, 73, 0.80), (1.0, 76, 0.88), (2.0, 81, 0.84), (3.0, 78, 0.72)] if bar % 2 == 0 else [(0.5, 76, 0.82), (1.5, 73, 0.84), (2.5, 69, 0.78), (3.5, 66, 0.70)]
        add_guzheng_arp(events, b, g_pat, 0.21, pan_center=-0.28)
        if bar % 4 == 3:
            add_guzheng_gliss(events, b + 3.85, [61, 64, 66, 69, 73], 0.14, pan_start=0.35, pan_end=-0.35)

        # Ultra-soft muted heartbeat pulse + distant misty rain chimes
        if 4 <= bar <= 13:
            events.append({"inst": "kick", "at": b + 0.0, "gain": 0.18})
            events.append({"inst": "kick", "at": b + 2.5, "gain": 0.12})
            events.append({"inst": "rim", "at": b + 2.0, "gain": 0.10})
        if bar % 2 == 1 and 2 <= bar <= 13:
            for i in range(3):
                events.append({"inst": "arp_bell", "at": b + 1.0 + i * 1.0, "beats": 0.9, "midi": pad_v[i % len(pad_v)] + 12, "gain": 0.075, "pan": 0.36 if i % 2 == 0 else -0.36})

    # Intimate lower-register Bamboo Xiao meditation in F# minor
    xiao_notes = [
        (16.0, 2.0, 66, 0.23), (18.0, 1.5, 69, 0.24), (19.5, 0.5, 71, 0.21),
        (20.0, 2.5, 73, 0.25), (22.5, 1.5, 69, 0.22),
        (24.0, 2.0, 71, 0.23), (26.0, 2.0, 66, 0.22),
        (28.0, 3.2, 64, 0.21),
        (32.0, 2.0, 69, 0.24), (34.0, 1.5, 71, 0.24), (35.5, 0.5, 73, 0.23),
        (36.0, 2.5, 76, 0.25), (38.5, 1.5, 73, 0.23),
        (40.0, 2.0, 71, 0.23), (42.0, 2.0, 69, 0.22),
        (44.0, 3.4, 66, 0.21),
    ]
    for at, dur, m, g in xiao_notes:
        events.append({"inst": "xiao", "at": at, "beats": dur, "midi": m, "gain": g, "pan": 0.10})

    return {
        "id": "music.day2-mist",
        "file": "music-day2-mist.wav",
        "title": "雾色旧路 · 纸灯微明",
        "scene": "第二夜茶馆与雨雾叙事（Day 2 Narrative）",
        "key": "F# Minor / A Major Pentatonic",
        "bpm": bpm,
        "bars": bars,
        "rain_bed": 0.0085,
        "reverb_mix": 0.40,
        "events": events,
    }


def compose_ending_track() -> dict:
    """《留灯与归途 · 下一杯茶》 - Ending finale resolution, A major, 72 BPM, 20 bars (66.67s)."""
    bpm, bars = 72.0, 20
    events: list[dict] = []

    chords_a = [
        (45, [52, 56, 59, 61]),  # Amaj9
        (42, [54, 57, 61, 64]),  # F#m9
        (38, [54, 57, 61, 64]),  # Dmaj9
        (40, [56, 59, 61, 64]),  # E6
    ]
    chords_b = [
        (38, [54, 57, 61, 64]),  # Dmaj9
        (40, [56, 59, 62, 64]),  # E7
        (49, [56, 59, 64, 68]),  # C#m7
        (42, [54, 57, 61, 64]),  # F#m9
    ]

    for bar in range(bars):
        b = bar * 4.0
        bass_m, rho_v = chords_b[bar - 12] if 12 <= bar < 16 else chords_a[bar % 4]
        cutoff = 1650.0 if 12 <= bar < 16 else (1280.0 if bar >= 4 else 980.0)
        add_chord_pad(events, b, 3.85, rho_v, 0.25 if bar >= 4 else 0.20, cutoff=cutoff)
        add_rhodes_chord(events, b, 3.5, rho_v, 0.26, vel=0.68 if bar >= 4 else 0.54, stagger=0.045)
        if bar >= 8 and bar < 16:
            add_rhodes_chord(events, b + 2.5, 1.3, rho_v, 0.18, vel=0.58, stagger=0.025)
        if bar >= 2:
            events.append({"inst": "bass", "at": b + 0.0, "beats": 3.5, "midi": bass_m, "gain": 0.28})

        # Warm rolling Guzheng accompaniment + golden dawn glissandos at turnarounds
        g_pat = [(0.0, 69, 0.82), (0.5, 73, 0.78), (1.0, 76, 0.88), (2.0, 81, 0.90), (2.5, 76, 0.72), (3.0, 73, 0.74)] if bar % 2 == 0 else [(0.0, 66, 0.80), (0.5, 69, 0.78), (1.5, 73, 0.85), (2.0, 76, 0.86), (3.0, 74, 0.74)]
        add_guzheng_arp(events, b, g_pat, 0.21, pan_center=0.28)
        if bar in (3, 11, 15):
            add_guzheng_gliss(events, b + 3.85, [64, 66, 69, 73, 76, 81], 0.17)

        if 4 <= bar <= 16:
            add_lofi_drums(events, bar, swing=0.54, kick_gain=0.24, rim_gain=0.14, hat_gain=0.075, hats=(8 <= bar <= 15), fill=(bar == 11 or bar == 15))

        if 12 <= bar < 16:
            # Dawn shimmer bells
            for i, m in enumerate([76, 81, 85, 88, 85, 81]):
                events.append({"inst": "arp_bell", "at": b + i * 0.66, "beats": 0.6, "midi": m, "gain": 0.085, "pan": -0.32 if i % 2 == 0 else 0.32})

    # Bittersweet major-key callback to the Title motif (in A major: E-F#-A-B-C#-E)
    xiao_phrases = [
        (16.0, 1.5, 76, 0.24), (17.5, 0.5, 78, 0.22), (18.0, 1.5, 81, 0.26), (19.5, 0.5, 76, 0.22),
        (20.0, 2.0, 73, 0.24), (22.0, 2.0, 76, 0.23),
        (24.0, 1.5, 78, 0.25), (25.5, 0.5, 81, 0.24), (26.0, 2.0, 83, 0.26),
        (28.0, 3.0, 80, 0.24),
        (32.0, 1.5, 81, 0.26), (33.5, 0.5, 83, 0.25), (34.0, 1.5, 85, 0.28), (35.5, 0.5, 83, 0.24),
        (36.0, 2.0, 81, 0.26), (38.0, 2.0, 76, 0.23),
        (40.0, 1.5, 74, 0.24), (41.5, 0.5, 76, 0.22), (42.0, 2.0, 78, 0.25),
        (44.0, 3.2, 76, 0.23),
        # Dawn climax bars 12..15
        (48.0, 1.5, 81, 0.26), (49.5, 0.5, 85, 0.26), (50.0, 2.0, 88, 0.28),
        (52.0, 1.5, 85, 0.26), (53.5, 0.5, 83, 0.24), (54.0, 2.0, 81, 0.26),
        (56.0, 1.5, 80, 0.25), (57.5, 0.5, 81, 0.24), (58.0, 2.0, 83, 0.26),
        (60.0, 3.2, 81, 0.24),
        # Gentle cadence bars 16..18
        (64.0, 1.5, 73, 0.20), (65.5, 0.5, 76, 0.20), (66.0, 3.0, 81, 0.21),
    ]
    for at, dur, m, g in xiao_phrases:
        events.append({"inst": "xiao", "at": at, "beats": dur, "midi": m, "gain": g, "pan": -0.10})

    return {
        "id": "music.ending",
        "file": "music-ending.wav",
        "title": "留灯与归途 · 下一杯茶",
        "scene": "结局终幕（Ending Epilogue / Finale）",
        "key": "A Major / F#m9",
        "bpm": bpm,
        "bars": bars,
        "rain_bed": 0.0030,
        "reverb_mix": 0.35,
        "events": events,
    }


def render_track(track: dict, output_dir: Path, mode: str = "audition") -> dict:
    bpm = track["bpm"]
    total_beats = track["bars"] * 4.0
    n = round(total_beats * 60.0 / bpm * RATE)
    dry = np.zeros((n, 2), dtype=np.float64)
    reverb_send = np.zeros((n, 2), dtype=np.float64)

    for idx, ev in enumerate(track["events"]):
        inst = ev["inst"]
        rng = make_rng(f"{track['id']}:{idx}:{inst}")
        gain = ev["gain"]
        pan = ev.get("pan", 0.0)
        if inst == "rhodes":
            part = synth_rhodes(ev["midi"], ev["beats"] * 60.0 / bpm, gain, pan, ev.get("vel", 0.72))
            send_amt = 0.55
        elif inst in ("guzheng", "pipa"):
            part = synth_pluck(ev["midi"], ev["beats"] * 60.0 / bpm, gain, pan, inst, rng)
            send_amt = 0.72 if inst == "guzheng" else 0.45
        elif inst == "xiao":
            part = synth_xiao(ev["midi"], ev["beats"] * 60.0 / bpm, gain, pan, rng)
            send_amt = 0.78
        elif inst == "pad":
            part = synth_pad(ev["midi"], ev["beats"] * 60.0 / bpm, gain, ev.get("cutoff", 1250.0))
            send_amt = 0.45
        elif inst == "bass":
            part = synth_bass(ev["midi"], ev["beats"] * 60.0 / bpm, gain)
            send_amt = 0.05
        elif inst == "arp_bell":
            part = synth_arp_bell(ev["midi"], ev["beats"] * 60.0 / bpm, gain, pan)
            send_amt = 0.80
        else:
            part = synth_drum(inst, gain, rng)
            send_amt = 0.25 if inst == "rim" else (0.18 if inst in ("hat_c", "hat_o", "shaker") else 0.04)

        start_sample = round(ev["at"] * 60.0 / bpm * RATE)
        mix_wrap(dry, part, start_sample)
        if send_amt > 0.0:
            mix_wrap(reverb_send, part * send_amt, start_sample)

    wet = circular_stereo_reverb(reverb_send, mix=track.get("reverb_mix", 0.32))
    bed = circular_rain_bed(n, track["id"], track.get("rain_bed", 0.003))
    mixed = circular_fft_highpass(dry + wet + bed, cutoff_hz=28.0)

    # Mastering: remove DC, shape glue, then scale to audition (-1.5 dBFS ceiling) or unity (0.18 peak ceiling)
    mixed -= mixed.mean(axis=0, keepdims=True)
    rms = math.sqrt(float(np.mean(mixed ** 2))) or 1e-9
    target_rms = 10.0 ** (-17.5 / 20.0)
    mixed *= target_rms / rms
    mixed = np.tanh(mixed * 0.95) / 0.95
    peak = float(np.max(np.abs(mixed))) or 1e-9
    if mode == "unity":
        mixed *= 0.18 / peak
    else:
        peak_ceiling = 10.0 ** (-1.5 / 20.0)  # ~0.841
        if peak > peak_ceiling:
            mixed *= peak_ceiling / peak

    pcm = np.rint(np.clip(mixed * 32767.0, -32766.0, 32766.0)).astype("<i2")
    out_path = output_dir / track["file"]
    with wave.open(str(out_path), "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(pcm.tobytes())

    measured = pcm.astype(np.float64) / 32768.0
    delta = np.abs(np.diff(measured, axis=0))
    ordinary_p99 = float(np.quantile(delta, 0.99))
    boundary_diff = float(np.max(np.abs(measured[0] - measured[-1])))
    rms_db = float(20.0 * math.log10(max(math.sqrt(float(np.mean(measured ** 2))), 1e-12)))
    peak_db = float(20.0 * math.log10(max(float(np.max(np.abs(measured))), 1e-12)))
    clipped = int(np.sum(np.abs(pcm.astype(np.int32)) >= 32767))

    return {
        "id": track["id"],
        "file": track["file"],
        "title": track["title"],
        "scene": track["scene"],
        "key": track["key"],
        "bpm": bpm,
        "bars": track["bars"],
        "sampleRate": RATE,
        "channels": 2,
        "frames": n,
        "durationSeconds": (n / RATE) if mode == "unity" else round(n / RATE, 3),
        "peakDbfs": rms_db if False else (peak_db if mode == "unity" else round(peak_db, 2)),
        "rmsDbfs": rms_db if mode == "unity" else round(rms_db, 2),
        "clippedSamples": clipped,
        "loopBoundaryDifference": boundary_diff if mode == "unity" else round(boundary_diff, 6),
        "ordinarySampleDifferenceP99": ordinary_p99 if mode == "unity" else round(ordinary_p99, 6),
        "sha256": hashlib.sha256(out_path.read_bytes()).hexdigest(),
    }


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--output", type=Path, required=True)
    ap.add_argument("--mode", choices=["audition", "unity"], default="audition")
    args = ap.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)

    tracks = [
        compose_title_track(),
        compose_brewing_track(),
        compose_day2_mist_track(),
        compose_ending_track(),
    ]
    rows = []
    for tr in tracks:
        row = render_track(tr, args.output, mode=args.mode)
        rows.append(row)
        print(
            f"Rendered [{args.mode}] {row['file']} | {row['durationSeconds']:.3f}s | RMS={row['rmsDbfs']:.2f} dBFS | Peak={row['peakDbfs']:.2f} dBFS | seam={row['loopBoundaryDifference']:.6f}",
            flush=True,
        )

    manifest = {
        "version": 1,
        "purpose": "audition-pack-before-unity-integration" if args.mode == "audition" else "unity-production-candidates",
        "unityIntegrationNote": "Pending user approval. When integrating into ProductionAudioCueCatalog, apply unity peak headroom (~ -14.9 dBFS) matching existing catalog tracks.",
        "tracks": rows,
    }
    (args.output / "audition-manifest.json").write_text(
        json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
    )
    print(f"Wrote manifest with {len(rows)} tracks ({args.mode}) to {args.output}")


if __name__ == "__main__":
    main()
