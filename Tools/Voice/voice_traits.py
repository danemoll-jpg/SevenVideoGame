"""QF69 (27): robust voice traits for comparing voices without listening: median f0 by YIN (numpy, 40 ms frames), the f0 spread
(how sing-song / theatrical), the speaking rate (voiced segments per second) and the spectral centroid (bright / thin vs dark).
Usage (repo root): python Tools/Voice/voice_traits.py <mp3> [<mp3> ...]
"""
import subprocess, sys
import numpy as np


def load(mp3, sr=16000):
    raw = subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-i", mp3, "-f", "s16le", "-ac", "1", "-ar", str(sr), "-"],
                         capture_output=True).stdout
    return np.frombuffer(raw[:len(raw) // 2 * 2], dtype="<i2").astype(np.float32) / 32768.0, sr


def yin(frame, sr, fmin=60, fmax=450, th=0.15):
    n = len(frame); tmax = sr // fmin; tmin = sr // fmax
    d = np.array([np.sum((frame[:n - tmax] - frame[t:t + n - tmax]) ** 2) for t in range(tmax + 1)])
    cm = np.ones_like(d); cs = np.cumsum(d[1:]); cm[1:] = d[1:] * np.arange(1, len(d)) / np.maximum(cs, 1e-12)
    for t in range(tmin, tmax):
        if cm[t] < th:
            while t + 1 < tmax and cm[t + 1] < cm[t]: t += 1
            return sr / t
    return 0.0


def traits(mp3):
    x, sr = load(mp3); n = 1024; hop = 320
    f0, voiced, cent = [], [], []
    for i in range(0, len(x) - n, hop):
        fr = x[i:i + n]; e = float(np.sqrt(np.mean(fr * fr)))
        if e < 0.02: voiced.append(0); continue
        f = yin(fr, sr); voiced.append(1 if f else 0)
        if f: f0.append(f)
        sp = np.abs(np.fft.rfft(fr * np.hanning(n))); fr_hz = np.fft.rfftfreq(n, 1 / sr); cent.append(float(np.sum(sp * fr_hz) / max(np.sum(sp), 1e-9)))
    f0 = np.array(f0); segs = int(np.sum(np.diff(np.array([0] + voiced)) == 1)); dur = len(x) / sr
    med = float(np.median(f0)) if len(f0) else 0.0
    spread = float(np.std(12 * np.log2(f0 / med))) if len(f0) else 0.0
    return {"f0": round(med), "spread_semitones": round(spread, 1), "rate": round(segs / dur, 2), "centroid": round(float(np.median(cent)) if cent else 0), "sec": round(dur, 1)}


if __name__ == "__main__":
    for f in sys.argv[1:]: print(f, traits(f))
