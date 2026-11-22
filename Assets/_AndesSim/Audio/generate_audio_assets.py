"""ANDES-SIM Studio-Quality Music & Office Audio Generator (NumPy DSP).

Generates seamless, crack-free, warm polyphonic background music tracks and
a clean, noise-free office room cushion without white/pink static or aliasing.
"""

import math
import os
import random
import re
import struct
import wave

import numpy as np

SAMPLE_RATE = 44100


def note_freq(name: str) -> float:
    """Convert scientific pitch notation (e.g. 'C4', 'F#3', 'Bb2') to Hz."""
    m = re.fullmatch(r"([A-Ga-g])([#b]?)(-?\d+)", name.strip())
    if not m:
        raise ValueError(f"Invalid note name: {name}")
    letter, accidental, octave_str = m.groups()
    semitones = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}[letter.upper()]
    if accidental == "#":
        semitones += 1
    elif accidental == "b":
        semitones -= 1
    midi = (int(octave_str) + 1) * 12 + semitones
    return 440.0 * (2.0 ** ((midi - 69) / 12.0))


def write_wav_float(filename: str, stereo_or_mono: np.ndarray, sample_rate: int = SAMPLE_RATE):
    """Write shape (2, N) stereo or (N,) mono float buffer [-1..1] to 16-bit PCM WAV."""
    os.makedirs(os.path.dirname(filename), exist_ok=True)
    arr = np.asarray(stereo_or_mono, dtype=np.float64)
    if arr.ndim == 2:
        num_channels = arr.shape[0]
        frames = arr.shape[1]
        interleaved = arr.T.reshape(-1)
    else:
        num_channels = 1
        frames = arr.shape[0]
        interleaved = arr

    clipped = np.clip(interleaved, -1.0, 1.0)
    pcm = np.round(clipped * 32767.0).astype("<i2")

    with wave.open(filename, "wb") as wf:
        wf.setnchannels(num_channels)
        wf.setsampwidth(2)
        wf.setframerate(sample_rate)
        wf.writeframes(pcm.tobytes())

    dur = frames / float(sample_rate)
    pk = float(np.max(np.abs(clipped)))
    rms = float(np.sqrt(np.mean(clipped ** 2)))
    if arr.ndim == 2:
        seam_jump = float(np.max(np.abs(arr[:, -1] - arr[:, 0])))
    else:
        seam_jump = float(abs(arr[-1] - arr[0]))
    print(f"Generated: {filename} | {num_channels}ch {sample_rate}Hz {dur:.2f}s peak={pk:.3f} rms={rms:.3f} seam_diff={seam_jump:.6f}")


def _circular_add(mix: np.ndarray, start_sec: float, stereo_note: np.ndarray):
    """Add stereo note buffer (2, M) into periodic circular buffer mix (2, N)."""
    n_total = mix.shape[1]
    n_note = stereo_note.shape[1]
    if n_note == 0:
        return
    start_frame = int(round(start_sec * SAMPLE_RATE)) % n_total
    if n_note >= n_total:
        stereo_note = stereo_note[:, :n_total]
        n_note = n_total
    end_frame = start_frame + n_note
    if end_frame <= n_total:
        mix[:, start_frame:end_frame] += stereo_note
    else:
        first = n_total - start_frame
        mix[:, start_frame:n_total] += stereo_note[:, :first]
        mix[:, :n_note - first] += stereo_note[:, first:]


def _pan_gains(pan: float):
    """Equal-power stereo panning (-1 left .. +1 right)."""
    p = max(-1.0, min(1.0, pan))
    angle = (p + 1.0) * 0.25 * math.pi
    return math.cos(angle), math.sin(angle)


def _soft_tail_window(n: int, attack_s: float = 0.008, release_s: float = 0.06) -> np.ndarray:
    """Guarantee exact zero amplitude at start and end frames of any note buffer."""
    env = np.ones(n, dtype=np.float64)
    a_frames = min(n // 2, max(2, int(attack_s * SAMPLE_RATE)))
    r_frames = min(n - a_frames, max(2, int(release_s * SAMPLE_RATE)))
    if a_frames > 0:
        t_a = np.linspace(0.0, math.pi * 0.5, a_frames, endpoint=True)
        env[:a_frames] *= np.sin(t_a) ** 2
    if r_frames > 0:
        t_r = np.linspace(0.0, math.pi * 0.5, r_frames, endpoint=True)
        env[n - r_frames:] *= np.cos(t_r) ** 2
    env[0] = 0.0
    env[-1] = 0.0
    return env


def add_rhodes_note(mix: np.ndarray, start_s: float, pitch: str, dur_s: float, vel: float = 0.65, pan: float = 0.0):
    """Warm Rhodes electric piano tone (rich singing body + clear tine sparkle, zero harshness)."""
    freq = note_freq(pitch)
    total_s = dur_s + 0.55
    n = max(16, int(total_s * SAMPLE_RATE))
    t = np.arange(n, dtype=np.float64) / SAMPLE_RATE

    w = 2.0 * math.pi * freq
    # Fundamental + rich warm harmonic presence
    body = (
        0.72 * np.sin(w * t) * np.exp(-1.10 * t)
        + 0.34 * np.sin(2.0 * w * t + 0.25) * np.exp(-2.1 * t)
        + 0.16 * np.sin(3.0 * w * t) * np.exp(-3.6 * t)
    )
    # Expressive bell tine shimmer (strictly band-limited below 6 kHz)
    tine = np.zeros_like(t)
    for h, amp, dec in ((4.0, 0.16, 8.5), (5.0, 0.08, 12.0), (7.0, 0.04, 18.0)):
        if freq * h < 6000.0:
            tine += amp * np.sin(h * w * t) * np.exp(-dec * t)

    damper = np.ones_like(t)
    rel_idx = int(dur_s * SAMPLE_RATE)
    if rel_idx < n:
        damper[rel_idx:] = np.exp(-8.5 * (t[rel_idx:] - dur_s))

    sig = (body + tine) * damper * _soft_tail_window(n, attack_s=0.006, release_s=0.14) * vel
    gl, gr = _pan_gains(pan)
    detune_r = 0.05 * np.sin(2.0 * math.pi * (freq * 1.0014) * t) * np.exp(-1.4 * t) * damper * _soft_tail_window(n, 0.007, 0.14) * vel
    buf = np.vstack([sig * gl, (sig + detune_r) * gr])
    _circular_add(mix, start_s, buf)


def add_rhodes_chord(mix: np.ndarray, start_s: float, notes, dur_s: float, vel: float = 0.55, roll_s: float = 0.022, pan: float = 0.0):
    """Add softly rolled Rhodes chord across notes with delicate stereo spread."""
    count = len(notes)
    for idx, n_name in enumerate(notes):
        frac = (idx / max(1, count - 1)) - 0.5
        n_pan = max(-0.85, min(0.85, pan + frac * 0.36))
        add_rhodes_note(mix, start_s + idx * roll_s, n_name, dur_s, vel=vel * (0.95 - 0.04 * idx), pan=n_pan)


def add_felt_piano(mix: np.ndarray, start_s: float, pitch: str, dur_s: float, vel: float = 0.60, pan: float = 0.0):
    """Intimate warm piano (velvet hammer with clear acoustic string presence)."""
    freq = note_freq(pitch)
    total_s = dur_s + 0.65
    n = max(16, int(total_s * SAMPLE_RATE))
    t = np.arange(n, dtype=np.float64) / SAMPLE_RATE
    w = 2.0 * math.pi * freq

    wave_sum = np.sin(w * t) * np.exp(-1.00 * t)
    for h, amp in ((2, 0.42), (3, 0.22), (4, 0.11), (5, 0.055), (6, 0.025)):
        if freq * h < 5800.0:
            wave_sum += amp * np.sin(h * w * t) * np.exp(-(0.95 + 0.55 * h) * t)

    damper = np.ones_like(t)
    rel_idx = int(dur_s * SAMPLE_RATE)
    if rel_idx < n:
        damper[rel_idx:] = np.exp(-7.5 * (t[rel_idx:] - dur_s))

    sig = wave_sum * damper * _soft_tail_window(n, attack_s=0.011, release_s=0.16) * vel * 0.85
    gl, gr = _pan_gains(pan)
    _circular_add(mix, start_s, np.vstack([sig * gl, sig * gr]))


def add_harp_melody(mix: np.ndarray, start_s: float, pitch: str, dur_s: float, vel: float = 0.45, pan: float = 0.0):
    """Crystalline acoustic harp / celesta melody with shimmering singing highs."""
    freq = note_freq(pitch)
    total_s = dur_s + 0.55
    n = max(16, int(total_s * SAMPLE_RATE))
    t = np.arange(n, dtype=np.float64) / SAMPLE_RATE
    w = 2.0 * math.pi * freq

    sig = 0.72 * np.sin(w * t) * np.exp(-1.9 * t)
    for h, amp, dec in ((2.0, 0.40, 3.2), (3.0, 0.20, 5.0), (4.0, 0.11, 7.2), (5.0, 0.055, 11.0)):
        if freq * h < 6200.0:
            sig += amp * np.sin(h * w * t) * np.exp(-dec * t)

    sig = sig * _soft_tail_window(n, attack_s=0.004, release_s=0.12) * vel * 1.18
    gl, gr = _pan_gains(pan)
    _circular_add(mix, start_s, np.vstack([sig * gl, sig * gr]))


def add_velvet_pad(mix: np.ndarray, start_s: float, notes, dur_s: float, overlap_s: float = 0.90, vel: float = 0.24):
    """Warm, wide stereo string/analog pad with smooth raised-cosine overlap."""
    total_s = dur_s + overlap_s
    n = max(64, int(total_s * SAMPLE_RATE))
    t = np.arange(n, dtype=np.float64) / SAMPLE_RATE

    # Raised-cosine overlap envelope so chords crossfade with zero seam dip
    env = np.ones(n, dtype=np.float64)
    ov = min(n // 2, int(overlap_s * SAMPLE_RATE))
    if ov > 0:
        phi = np.linspace(0.0, math.pi * 0.5, ov, endpoint=True)
        env[:ov] = np.sin(phi) ** 2
        env[n - ov:] = np.cos(phi) ** 2
    env[0] = 0.0
    env[-1] = 0.0

    # Gentle breathing expression modulation
    breath = 0.88 + 0.12 * np.sin(2.0 * math.pi * t / max(1.0, total_s))
    left = np.zeros(n, dtype=np.float64)
    right = np.zeros(n, dtype=np.float64)
    scale = 0.65 / max(1.0, math.sqrt(len(notes)))

    for idx, n_name in enumerate(notes):
        f = note_freq(n_name)
        w = 2.0 * math.pi * f
        ph = idx * 0.7
        c_mid = np.sin(w * t + ph)
        if f * 2.0 < 3800.0:
            c_mid += 0.24 * np.sin(2.0 * w * t + ph)
        if f * 3.0 < 3800.0:
            c_mid += 0.09 * np.sin(3.0 * w * t + ph)

        c_l = np.sin(w * 0.9968 * t + ph + 0.3) * 0.45
        c_r = np.sin(w * 1.0032 * t + ph + 1.1) * 0.45

        left += (c_mid * 0.65 + c_l) * scale
        right += (c_mid * 0.65 + c_r) * scale

    buf = np.vstack([left * env * breath * vel, right * env * breath * vel])
    _circular_add(mix, start_s, buf)


def add_warm_bass(mix: np.ndarray, start_s: float, pitch: str, dur_s: float, vel: float = 0.34):
    """Focused, warm bass audible cleanly on both mobile speakers and headphones without sub-mud."""
    freq = note_freq(pitch)
    total_s = dur_s + 0.18
    n = max(16, int(total_s * SAMPLE_RATE))
    t = np.arange(n, dtype=np.float64) / SAMPLE_RATE
    w = 2.0 * math.pi * freq

    sig = (
        0.58 * np.sin(w * t) * np.exp(-0.65 * t)
        + 0.42 * np.sin(2.0 * w * t) * np.exp(-1.10 * t)
        + 0.14 * np.sin(3.0 * w * t) * np.exp(-2.20 * t)
    )
    damper = np.ones_like(t)
    rel_idx = int(dur_s * SAMPLE_RATE)
    if rel_idx < n:
        damper[rel_idx:] = np.exp(-12.0 * (t[rel_idx:] - dur_s))

    sig = sig * damper * _soft_tail_window(n, attack_s=0.022, release_s=0.09) * vel * 0.72
    _circular_add(mix, start_s, np.vstack([sig, sig]))


def add_soft_pulse(mix: np.ndarray, start_s: float, vel: float = 0.24):
    """Gentle muted lo-fi heartbeat kick (pure sine pitch envelope, zero static)."""
    n = int(0.24 * SAMPLE_RATE)
    t = np.arange(n, dtype=np.float64) / SAMPLE_RATE
    # Smooth exponential pitch drop 92Hz -> 46Hz by integrating frequency cleanly
    tau = 0.028
    phase = 2.0 * math.pi * (46.0 * t + (92.0 - 46.0) * tau * (1.0 - np.exp(-t / tau)))
    sig = np.sin(phase) * np.exp(-t / 0.065) * _soft_tail_window(n, attack_s=0.005, release_s=0.05) * vel
    _circular_add(mix, start_s, np.vstack([sig, sig]))


def circular_velvet_reverb(dry: np.ndarray, wet_mix: float = 0.25, decay_s: float = 0.42, seed: int = 101) -> np.ndarray:
    """Apply seamless periodic FFT plate reverb so the tail wraps cleanly around the loop."""
    n_total = dry.shape[1]
    ir_len = min(n_total, int(1.8 * SAMPLE_RATE))
    rng = np.random.default_rng(seed)

    t = np.arange(ir_len, dtype=np.float64) / SAMPLE_RATE
    env = np.exp(-t / decay_s)
    # Smooth attack ramp on IR after 16ms predelay to keep transients clear
    predelay = int(0.016 * SAMPLE_RATE)
    env[:predelay] = 0.0
    ramp = int(0.025 * SAMPLE_RATE)
    env[predelay:predelay + ramp] *= np.linspace(0.0, 1.0, ramp)

    wet = np.zeros_like(dry)
    freqs = np.fft.rfftfreq(n_total, 1.0 / SAMPLE_RATE)
    # Warm concert-hall shimmer roll-off above 4.2 kHz (clean sparkle, zero fizz/static)
    warm_tilt = np.exp(-((freqs / 4200.0) ** 2)) * (1.0 - np.exp(-((freqs / 110.0) ** 2)))

    for ch in range(2):
        noise = rng.standard_normal(ir_len) * env
        ir_pad = np.zeros(n_total, dtype=np.float64)
        ir_pad[:ir_len] = noise
        ir_spec = np.fft.rfft(ir_pad) * warm_tilt
        # Normalize IR power cleanly before convolving
        ir_time = np.fft.irfft(ir_spec, n=n_total)
        norm = math.sqrt(float(np.sum(ir_time ** 2)) + 1e-12)
        ir_spec_norm = ir_spec / norm

        dry_spec = np.fft.rfft(dry[ch])
        wet[ch] = np.fft.irfft(dry_spec * ir_spec_norm, n=n_total)

    return dry * (1.0 - wet_mix * 0.25) + wet * wet_mix


def master_periodic_music(mix: np.ndarray, target_peak: float = 0.72) -> np.ndarray:
    """Polish stereo music: bright warm clarity, clean low-end (<75Hz tamed for phones), zero clipping."""
    n_total = mix.shape[1]
    freqs = np.fft.rfftfreq(n_total, 1.0 / SAMPLE_RATE)
    # Gentle presence shelf around 1.8 kHz + clean rolloff above 8.5 kHz & sub-45Hz cleanup
    presence = 1.0 + 0.45 * np.exp(-0.5 * ((freqs - 1900.0) / 1100.0) ** 2)
    polish_filter = presence * np.exp(-((freqs / 8600.0) ** 4)) * (1.0 - 0.55 * np.exp(-((freqs / 65.0) ** 2)))

    polished = np.zeros_like(mix)
    for ch in range(2):
        spec = np.fft.rfft(mix[ch]) * polish_filter
        chan = np.fft.irfft(spec, n=n_total)
        chan -= np.mean(chan)
        polished[ch] = chan

    # Gentle analog warmth saturation + controlled headroom peak
    polished = np.tanh(polished * 1.10) / 1.10
    pk = float(np.max(np.abs(polished)))
    if pk > 1e-9:
        polished *= (target_peak / pk)
    return polished


# ---------------------------------------------------------------------------
# COMPOSITIONS (16 bars @ 2.0s/bar = 32.0s seamless loops)
# ---------------------------------------------------------------------------

def generate_menu_music(out_path: str):
    """32s serene welcoming lounge piano + Rhodes + velvet pad (Cmaj9/Am9)."""
    duration = 32.0
    total_frames = int(SAMPLE_RATE * duration)
    mix = np.zeros((2, total_frames), dtype=np.float64)

    chords = [
        (["C4", "E4", "G4", "B4", "D5"], "C2", ["C4", "G4", "D5", "E5"]),
        (["B3", "D4", "E4", "G4"], "E2", ["E4", "B4", "G5", "E5"]),
        (["C4", "E4", "G4", "B4"], "A2", ["A4", "E5", "B5", "C5"]),
        (["A3", "C4", "E4", "G4"], "F2", ["F4", "C5", "G5", "E5"]),
        (["C4", "E4", "G4", "B4", "D5"], "G2", ["G4", "D5", "B5", "G5"]),
        (["C4", "D4", "F4", "A4", "E5"], "D3", ["D4", "A4", "E5", "F5"]),
        (["A3", "C4", "E4", "G4"], "F2", ["F4", "C5", "A5", "G5"]),
        (["A3", "B3", "D4", "G4"], "G2", ["G4", "D5", "B5", "D5"]),
        (["C4", "E4", "G4", "B4", "D5"], "C3", ["C4", "G4", "E5", "B4"]),
        (["B3", "D4", "G4", "B4"], "B2", ["G4", "D5", "B5", "G5"]),
        (["C4", "E4", "G4", "B4"], "A2", ["A4", "E5", "C5", "B4"]),
        (["B3", "D4", "E4", "G4"], "G2", ["E4", "B4", "G5", "D5"]),
        (["A3", "C4", "E4", "G4", "B4"], "F2", ["F4", "C5", "G5", "A5"]),
        (["G3", "C4", "E4", "G4"], "E2", ["E4", "C5", "G5", "E5"]),
        (["C4", "D4", "F4", "A4"], "D2", ["D4", "A4", "F5", "E5"]),
        (["A3", "B3", "D4", "G4"], "G2", ["G4", "D5", "A5", "B4"]),
    ]

    melody = [
        (0.50, "E5", 1.1, 0.34, 0.25), (1.50, "G5", 0.9, 0.32, 0.30),
        (2.00, "E5", 1.4, 0.36, 0.20), (3.50, "D5", 0.7, 0.30, 0.15),
        (4.00, "E5", 1.4, 0.36, -0.20), (5.50, "B4", 0.8, 0.28, -0.25),
        (6.00, "C5", 1.5, 0.35, 0.10),
        (8.50, "D5", 1.0, 0.33, 0.25), (9.50, "G5", 1.1, 0.36, 0.30),
        (10.50, "F5", 0.9, 0.32, -0.15), (11.50, "E5", 0.9, 0.31, -0.20),
        (12.00, "C5", 1.3, 0.35, 0.15), (14.50, "D5", 1.3, 0.33, 0.20),
        (16.50, "E5", 1.0, 0.36, 0.25), (17.50, "G5", 1.0, 0.38, 0.30),
        (18.00, "B5", 1.4, 0.34, 0.15), (19.50, "G5", 0.8, 0.30, 0.20),
        (20.00, "A5", 1.5, 0.36, -0.20), (21.50, "G5", 0.8, 0.31, -0.15),
        (22.00, "E5", 1.4, 0.35, 0.10),
        (24.50, "C5", 1.0, 0.34, -0.25), (25.50, "E5", 1.0, 0.36, 0.20),
        (26.50, "G5", 1.1, 0.35, 0.25), (28.00, "F5", 1.2, 0.34, -0.15),
        (29.50, "E5", 0.9, 0.32, 0.10), (30.50, "D5", 1.4, 0.33, 0.20),
    ]

    for bar_idx, (pad_notes, bass_n, arp) in enumerate(chords):
        t0 = bar_idx * 2.0
        add_velvet_pad(mix, t0, pad_notes[:4], 2.0, overlap_s=0.95, vel=0.22)
        add_warm_bass(mix, t0, bass_n, 1.82, vel=0.42)
        add_rhodes_chord(mix, t0, pad_notes[:4], 1.55, vel=0.38, roll_s=0.028, pan=-0.12)
        for step_i, n_name in enumerate(arp):
            add_felt_piano(mix, t0 + step_i * 0.50, n_name, 0.70, vel=0.32 if step_i % 2 == 0 else 0.26, pan=0.18 if step_i % 2 == 0 else -0.10)

    for start_s, n_name, dur_s, vel, pan in melody:
        add_harp_melody(mix, start_s, n_name, dur_s, vel=vel, pan=pan)

    wet = circular_velvet_reverb(mix, wet_mix=0.28, decay_s=0.48, seed=11)
    final = master_periodic_music(wet, target_peak=0.70)
    write_wav_float(out_path, final)


def generate_investigation_music(out_path: str):
    """32s warm sophisticated cyber-forensic lo-fi ambient groove (Am9 / Dorian)."""
    duration = 32.0
    total_frames = int(SAMPLE_RATE * duration)
    mix = np.zeros((2, total_frames), dtype=np.float64)

    chords = [
        (["C4", "E4", "G4", "B4"], "A2", ["A4", "E5", "C5", "B4"]),
        (["A3", "C4", "E4", "G4"], "F2", ["F4", "C5", "A4", "G4"]),
        (["C4", "D4", "F4", "A4"], "D3", ["D4", "A4", "F5", "E5"]),
        (["B3", "D4", "E4", "G4"], "E2", ["E4", "B4", "G5", "D5"]),
        (["C4", "E4", "G4", "B4"], "A2", ["A4", "C5", "E5", "G5"]),
        (["E4", "G4", "B4", "D5"], "C3", ["C5", "G5", "E5", "B4"]),
        (["C4", "D4", "F4", "A4"], "D3", ["D4", "F4", "A4", "C5"]),
        (["B3", "D4", "G4", "A4"], "G2", ["G4", "D5", "B4", "A4"]),
        (["A3", "C4", "E4", "G4"], "F2", ["A4", "E5", "C5", "G4"]),
        (["B3", "D4", "G4", "B4"], "G2", ["G4", "D5", "B5", "A5"]),
        (["B3", "D4", "E4", "G4"], "E2", ["E4", "B4", "G5", "E5"]),
        (["C4", "E4", "G4", "B4"], "A2", ["A4", "E5", "C5", "B4"]),
        (["C4", "D4", "F4", "A4"], "D3", ["D4", "A4", "F5", "D5"]),
        (["B3", "D4", "E4", "G4"], "E2", ["E4", "B4", "G5", "D5"]),
        (["A3", "C4", "E4", "G4"], "F2", ["F4", "C5", "E5", "A5"]),
        (["B3", "D4", "G4", "A4"], "G2", ["G4", "D5", "B4", "G4"]),
    ]

    for bar_idx, (c_notes, bass_n, motif) in enumerate(chords):
        t0 = bar_idx * 2.0
        add_velvet_pad(mix, t0, c_notes, 2.0, overlap_s=0.90, vel=0.20)
        add_warm_bass(mix, t0, bass_n, 1.30, vel=0.45)
        add_warm_bass(mix, t0 + 1.50, bass_n, 0.42, vel=0.30)

        # Gentle Rhodes chill-groove chords
        add_rhodes_chord(mix, t0, c_notes, 0.90, vel=0.40, roll_s=0.020, pan=-0.18)
        add_rhodes_chord(mix, t0 + 1.00, c_notes, 0.85, vel=0.33, roll_s=0.018, pan=0.14)

        # Soft muted heartbeat pulse on beats 1 and 3
        add_soft_pulse(mix, t0, vel=0.24)
        add_soft_pulse(mix, t0 + 1.00, vel=0.18)

        # Gentle marimba/harp investigative counter-motif
        for k_idx, m_note in enumerate(motif):
            pan = -0.35 if k_idx % 2 == 0 else 0.35
            add_harp_melody(mix, t0 + 0.25 + k_idx * 0.50, m_note, 0.55, vel=0.30, pan=pan)

    wet = circular_velvet_reverb(mix, wet_mix=0.25, decay_s=0.40, seed=23)
    final = master_periodic_music(wet, target_peak=0.72)
    write_wav_float(out_path, final)


def generate_attack_music(out_path: str):
    """32s sleek modern thriller piano ostinato + warm minor strings (Dm, NO harsh buzz)."""
    duration = 32.0
    total_frames = int(SAMPLE_RATE * duration)
    mix = np.zeros((2, total_frames), dtype=np.float64)

    chords = [
        (["D4", "F4", "A4", "E5"], "D2", ["D4", "A4", "F5", "A4"]),
        (["D4", "F4", "A4", "E5"], "D2", ["D4", "A4", "E5", "A4"]),
        (["Bb3", "D4", "F4", "A4"], "Bb2", ["Bb3", "F4", "D5", "F4"]),
        (["Bb3", "D4", "F4", "A4"], "Bb2", ["Bb3", "F4", "C5", "F4"]),
        (["G3", "Bb3", "D4", "A4"], "G2", ["G3", "D4", "Bb4", "D4"]),
        (["G3", "Bb3", "D4", "A4"], "G2", ["G3", "D4", "A4", "D4"]),
        (["A3", "C4", "E4", "G4"], "A2", ["A3", "E4", "C5", "E4"]),
        (["A3", "D4", "E4", "A4"], "A2", ["A3", "E4", "D5", "E4"]),
        (["D4", "F4", "A4", "E5"], "D2", ["D4", "A4", "F5", "E5"]),
        (["C4", "E4", "G4", "A4"], "C2", ["C4", "G4", "E5", "D5"]),
        (["Bb3", "D4", "F4", "A4"], "Bb2", ["Bb3", "F4", "D5", "C5"]),
        (["A3", "C4", "E4", "G4"], "A2", ["A3", "E4", "C5", "B4"]),
        (["G3", "Bb3", "D4", "F4"], "G2", ["G3", "D4", "Bb4", "A4"]),
        (["F3", "A3", "C4", "E4"], "F2", ["F3", "C4", "A4", "G4"]),
        (["G3", "Bb3", "D4", "F4"], "G2", ["G3", "D4", "Bb4", "F4"]),
        (["A3", "C4", "E4", "G4"], "A2", ["A3", "E4", "A4", "E4"]),
    ]

    for bar_idx, (c_notes, bass_n, ost) in enumerate(chords):
        t0 = bar_idx * 2.0
        add_velvet_pad(mix, t0, c_notes, 2.0, overlap_s=0.80, vel=0.23)
        add_warm_bass(mix, t0, bass_n, 0.90, vel=0.48)
        add_warm_bass(mix, t0 + 1.0, bass_n, 0.90, vel=0.42)

        # Crisp, warm expressive piano ostinato (8th notes = 0.25s)
        for step in range(8):
            note_n = ost[step % len(ost)]
            accent = 0.42 if step % 4 == 0 else (0.34 if step % 2 == 0 else 0.26)
            add_felt_piano(mix, t0 + step * 0.25, note_n, 0.34, vel=accent, pan=(-0.22 if step % 2 == 0 else 0.22))

        # Soft steady tension heartbeat on every quarter note in B section (and 1 & 3 in A)
        beats = (0.0, 0.5, 1.0, 1.5) if bar_idx >= 8 else (0.0, 1.0)
        for b in beats:
            add_soft_pulse(mix, t0 + b, vel=0.24 if b == 0.0 else 0.17)

    wet = circular_velvet_reverb(mix, wet_mix=0.24, decay_s=0.38, seed=37)
    final = master_periodic_music(wet, target_peak=0.72)
    write_wav_float(out_path, final)


def generate_defense_music(out_path: str):
    """32s inspiring, hopeful, crystal-clean Defense Mode theme (Gmaj9 / Em9 / Cmaj9)."""
    duration = 32.0
    total_frames = int(SAMPLE_RATE * duration)
    mix = np.zeros((2, total_frames), dtype=np.float64)

    chords = [
        (["G3", "B3", "D4", "F#4", "A4"], "G2", ["G4", "D5", "F#5", "D5"]),
        (["F#3", "A3", "D4", "F#4"], "D2", ["A4", "D5", "F#5", "A5"]),
        (["G3", "B3", "D4", "E4", "G4"], "E2", ["E4", "B4", "G5", "D5"]),
        (["G3", "C4", "D4", "E4", "G4"], "C3", ["C4", "G4", "E5", "D5"]),
        (["G3", "B3", "D4", "F#4"], "G2", ["G4", "D5", "B5", "A5"]),
        (["A3", "B3", "D4", "F#4"], "B2", ["B4", "F#5", "D5", "B4"]),
        (["A3", "C4", "E4", "G4", "B4"], "A2", ["A4", "E5", "C5", "G5"]),
        (["A3", "D4", "E4", "G4"], "D2", ["D4", "A4", "E5", "F#5"]),
        (["G3", "C4", "E4", "G4", "B4"], "C3", ["C5", "G5", "E5", "B4"]),
        (["A3", "D4", "F#4", "A4"], "D3", ["D5", "A5", "F#5", "D5"]),
        (["A3", "B3", "D4", "F#4"], "B2", ["B4", "F#5", "D5", "A4"]),
        (["G3", "B3", "D4", "E4"], "E2", ["E4", "B4", "G5", "E5"]),
        (["A3", "C4", "E4", "G4"], "A2", ["A4", "E5", "C5", "B4"]),
        (["G3", "B3", "D4", "G4"], "G2", ["G4", "D5", "B5", "G5"]),
        (["G3", "C4", "D4", "E4", "B4"], "C3", ["E4", "C5", "G5", "E5"]),
        (["A3", "D4", "F#4", "A4"], "D2", ["D4", "A4", "F#5", "D5"]),
    ]

    melody = [
        (0.50, "D5", 1.1, 0.35, 0.20), (1.50, "G5", 1.0, 0.37, 0.25),
        (2.00, "F#5", 1.4, 0.36, -0.15), (3.50, "D5", 0.8, 0.30, -0.10),
        (4.00, "E5", 1.2, 0.36, 0.20), (5.50, "B4", 0.9, 0.30, 0.15),
        (6.00, "C5", 1.5, 0.36, -0.20),
        (8.50, "D5", 1.0, 0.35, 0.20), (9.50, "A5", 1.1, 0.38, 0.30),
        (10.50, "G5", 0.9, 0.34, -0.10), (11.50, "F#5", 0.9, 0.33, -0.15),
        (12.00, "E5", 1.4, 0.36, 0.20), (14.50, "F#5", 1.4, 0.35, 0.15),
        (16.50, "G5", 1.0, 0.38, 0.25), (17.50, "B5", 1.0, 0.36, 0.30),
        (18.00, "A5", 1.4, 0.38, -0.20), (19.50, "F#5", 0.8, 0.32, -0.15),
        (20.00, "G5", 1.4, 0.37, 0.15), (22.00, "E5", 1.4, 0.35, -0.15),
        (24.50, "C5", 0.9, 0.33, -0.20), (25.50, "E5", 0.9, 0.35, 0.10),
        (26.50, "G5", 1.0, 0.36, 0.25), (28.00, "F#5", 1.3, 0.35, -0.10),
        (29.50, "E5", 0.9, 0.32, 0.15), (30.50, "D5", 1.4, 0.34, 0.20),
    ]

    for bar_idx, (c_notes, bass_n, arp) in enumerate(chords):
        t0 = bar_idx * 2.0
        add_velvet_pad(mix, t0, c_notes[:4], 2.0, overlap_s=0.95, vel=0.21)
        add_warm_bass(mix, t0, bass_n, 1.80, vel=0.44)
        add_rhodes_chord(mix, t0, c_notes[:4], 1.45, vel=0.38, roll_s=0.025, pan=-0.14)
        add_soft_pulse(mix, t0, vel=0.20)
        add_soft_pulse(mix, t0 + 1.00, vel=0.15)
        for s_idx, a_note in enumerate(arp):
            add_harp_melody(mix, t0 + s_idx * 0.50, a_note, 0.65, vel=0.28, pan=(0.24 if s_idx % 2 == 0 else -0.24))

    for start_s, n_name, dur_s, vel, pan in melody:
        add_felt_piano(mix, start_s, n_name, dur_s, vel=vel * 0.95, pan=pan)

    wet = circular_velvet_reverb(mix, wet_mix=0.26, decay_s=0.44, seed=53)
    final = master_periodic_music(wet, target_peak=0.72)
    write_wav_float(out_path, final)


def generate_room_ambience(out_path: str):
    """12s ultra-clean, zero-hiss warm room air cushion (no static/60Hz electrical buzz)."""
    duration = 12.0
    total_frames = int(SAMPLE_RATE * duration)
    t = np.arange(total_frames, dtype=np.float64) / SAMPLE_RATE

    # Exact integer-cycle frequencies over 12s so frame N-1 flows seamlessly into frame 0
    f1 = round(110.0 * duration) / duration
    f2 = round(165.0 * duration) / duration
    lfo = 0.72 + 0.28 * np.sin(2.0 * math.pi * (1.0 / duration) * t)

    left = (0.018 * np.sin(2.0 * math.pi * f1 * t) + 0.010 * np.sin(2.0 * math.pi * f2 * t)) * lfo
    right = (0.018 * np.sin(2.0 * math.pi * f1 * t + 0.35) + 0.010 * np.sin(2.0 * math.pi * f2 * t + 0.25)) * lfo
    write_wav_float(out_path, np.vstack([left, right]))


# ---------------------------------------------------------------------------
# Existing SFX helpers retained for project completeness
# ---------------------------------------------------------------------------

def _synth_sine(freq, t):
    return math.sin(2.0 * math.pi * freq * t)


def generate_phone_ring(out_path: str):
    duration = 3.2
    total_frames = int(SAMPLE_RATE * duration)
    samples = np.zeros(total_frames, dtype=np.float64)
    for f in range(total_frames):
        t = f / SAMPLE_RATE
        if (t < 1.0) or (1.4 <= t < 2.4):
            ring_mod = 0.8 + 0.2 * math.sin(2.0 * math.pi * 20.0 * t)
            samples[f] = (_synth_sine(440.0, t) + _synth_sine(480.0, t)) * 0.3 * ring_mod
    write_wav_float(out_path, samples)


def generate_keyboard_typing(out_path: str):
    duration = 1.2
    total_frames = int(SAMPLE_RATE * duration)
    samples = np.zeros(total_frames, dtype=np.float64)
    strokes = [0.05, 0.16, 0.28, 0.45, 0.58, 0.72, 0.88, 1.02]
    rng = random.Random(42)
    for f in range(total_frames):
        t = f / SAMPLE_RATE
        val = 0.0
        for st in strokes:
            dt = t - st
            if 0 <= dt < 0.06:
                click_fq = 2800.0 + rng.uniform(-300, 300)
                val += (
                    _synth_sine(click_fq, dt) * math.exp(-dt * 150.0) * 0.45
                    + _synth_sine(350.0, dt) * math.exp(-dt * 80.0) * 0.35
                )
        samples[f] = max(-1.0, min(1.0, val))
    write_wav_float(out_path, samples)


def generate_switch_toggle(out_path: str):
    duration = 0.35
    total_frames = int(SAMPLE_RATE * duration)
    samples = np.zeros(total_frames, dtype=np.float64)
    for f in range(total_frames):
        t = f / SAMPLE_RATE
        val = 0.0
        if t < 0.03:
            val = _synth_sine(400.0, t) * math.exp(-t * 100.0) * 0.3
        elif t >= 0.035:
            dt = t - 0.035
            val = (
                _synth_sine(2200.0, dt) * math.exp(-dt * 90.0) * 0.45
                + _synth_sine(3600.0, dt) * math.exp(-dt * 150.0) * 0.25
                + _synth_sine(180.0, dt) * math.exp(-dt * 45.0) * 0.40
            )
        samples[f] = max(-1.0, min(1.0, val))
    write_wav_float(out_path, samples)


def generate_laser_scan(out_path: str):
    duration = 1.4
    total_frames = int(SAMPLE_RATE * duration)
    samples = np.zeros(total_frames, dtype=np.float64)
    phase = 0.0
    for f in range(total_frames):
        t = f / SAMPLE_RATE
        p = t / duration
        freq = 320.0 + 720.0 * math.sin(math.pi * p)
        phase += 2.0 * math.pi * freq / SAMPLE_RATE
        env = math.sin(math.pi * p) ** 0.6
        samples[f] = (math.sin(phase) * 0.32 + math.sin(phase * 2.0) * 0.08) * env
    write_wav_float(out_path, samples)


def generate_teleport_whoosh(out_path: str):
    duration = 0.55
    total_frames = int(SAMPLE_RATE * duration)
    samples = np.zeros(total_frames, dtype=np.float64)
    phase = 0.0
    for f in range(total_frames):
        t = f / SAMPLE_RATE
        p = t / duration
        env = math.sin(math.pi * p)
        freq = 140.0 - 75.0 * p
        phase += 2.0 * math.pi * freq / SAMPLE_RATE
        samples[f] = (math.sin(phase) * 0.38 + math.sin(phase * 2.0) * 0.12) * env
    write_wav_float(out_path, samples)


if __name__ == "__main__":
    base_dir = os.path.join("Assets", "_AndesSim", "Audio")
    print("Generating Studio Warm Background Music & Clean Room Ambience...")
    generate_menu_music(os.path.join(base_dir, "Music", "Music_VrStartMenu_Intro.wav"))
    generate_investigation_music(os.path.join(base_dir, "Music", "Music_CyberInvestigation_Theme.wav"))
    generate_attack_music(os.path.join(base_dir, "Music", "Music_AttackTension_Theme.wav"))
    generate_defense_music(os.path.join(base_dir, "Music", "Music_DefenseVictory_Theme.wav"))
    generate_room_ambience(os.path.join(base_dir, "Ambience", "SFX_Office_Atmosphere_Loop.wav"))
    print("Music & ambience generation complete!")
