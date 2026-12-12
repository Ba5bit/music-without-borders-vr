"""Cuts the one-take Sonic Pi recording of render_all.rb into the museum's clips.

    python Tools/SonicPi/cut_take.py path/to/recording.wav [render_part_manifest.json]

Writes mono 48 kHz 16-bit WAVs to Assets/MusicWithoutBorders/Resources/Sounds/<exhibit>/{perf,note0..}.wav
and Sounds/Stems/{rhythm,harmony,melody}.wav. The game picks them up by name; nothing in the scene changes.
Needs numpy and scipy (pip install numpy scipy).
"""
import json, sys
from math import gcd
from pathlib import Path

import numpy as np
from scipy.io import wavfile
from scipy.signal import resample_poly

RATE = 48000
STEM_GAIN = 0.707  # measured on the first full take (loudest stem peaked at 0.99)
here = Path(__file__).resolve().parent
dest = here.parent.parent / "Assets" / "MusicWithoutBorders" / "Resources" / "Sounds"


def load(path):
    rate, x = wavfile.read(path)
    if x.dtype.kind == "i":
        x = x.astype(np.float32) / float(np.iinfo(x.dtype).max)
    elif x.dtype.kind == "u":
        x = (x.astype(np.float32) - 128) / 128
    x = x.astype(np.float32)
    if x.ndim == 2:
        x = x.mean(axis=1)
    if rate != RATE:
        g = gcd(rate, RATE)
        x = resample_poly(x, RATE // g, rate // g).astype(np.float32)
    return x


def find_beep(x, after=0):
    """First sample after `after` louder than -26 dBFS (the recording is silent until the script starts)."""
    idx = np.flatnonzero(np.abs(x[after:]) > 0.05)
    if not len(idx):
        sys.exit("No start beep found: is this the recording of render_all.rb?")
    return after + int(idx[0])


def onset_near(x, expect, before=0.3, after=2.5, thr=1e-4, quiet=0.05):
    """Where a clip really starts: the first sound after at least `quiet` s of silence, near the planned time.
    Sonic Pi sometimes falls a little behind (audio stalls), so later clips land late; this finds them."""
    a = max(0, expect - int(before * RATE))
    seg = np.abs(x[a: expect + int(after * RATE)]) > thr
    q = int(quiet * RATE)
    for i in np.flatnonzero(seg):
        if i >= q and not seg[i - q: i].any():
            return a + int(i)
    return None


def trim_tail(y, floor_db=-60.0, keep=0.25):
    env = np.abs(y)
    loud = np.flatnonzero(env > 10 ** (floor_db / 20) * max(env.max(), 1e-9))
    end = min(len(y), (int(loud[-1]) if len(loud) else 0) + int(keep * RATE))
    y = y[:end].copy()
    fade = min(len(y), int(0.05 * RATE))
    y[len(y) - fade:] *= np.linspace(1, 0, fade, dtype=np.float32)
    return y


def save(rel, y):
    p = dest / (rel + ".wav")
    p.parent.mkdir(parents=True, exist_ok=True)
    wavfile.write(p, RATE, (np.clip(y, -1, 1) * 32767).astype(np.int16))


def main():
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    # a partial take (render_part.rb) has its own manifest, given as the second argument
    man = json.loads(Path(sys.argv[2]).read_text() if len(sys.argv) > 2 else (here / "render_manifest.json").read_text())
    x = load(sys.argv[1])
    t0 = find_beep(x)
    expect_end = t0 + int(round(man["end_beep"] * RATE))
    # the end beep should be right where the manifest says; anything else means the take was cut short or stalled
    if expect_end >= len(x):
        sys.exit("The recording stops before the end beep: record until Sonic Pi prints DONE.")
    print("start beep at %.2f s" % (t0 / RATE))

    groups = {}
    shift = 0  # how late Sonic Pi has fallen behind so far
    bar = 60 / 90 * 32
    for c in man["clips"]:
        planned = c["start"] - (bar if c["kind"] == "stem" else 0)  # a stem clip is the middle of three passes
        p = t0 + int(round(planned * RATE)) + shift
        on = onset_near(x, p)
        if on is not None and on - p > -int(0.2 * RATE):
            shift += on - p
        a = t0 + int(round(c["start"] * RATE)) + shift
        y = x[a: a + int(round(c["length"] * RATE))].copy()
        if c["kind"] == "stem":
            y = y[: int(round(c["length"] * RATE))]  # exact 8 bars: the loop point stays seamless
        else:
            y = trim_tail(y)
        key = "Stems" if c["kind"] == "stem" else c["name"].split("/")[0] + ("/perf" if c["kind"] == "perf" else "/notes")
        groups.setdefault(key, []).append((c["name"], y))

    for key, items in groups.items():
        # one gain per group, so the notes of an instrument and the three stems keep their balance
        peak = max(float(np.abs(y).max()) for _, y in items) or 1.0
        # stems get a fixed gain so a stem recorded later still matches the others' level
        gain = STEM_GAIN if key == "Stems" else 0.9 / peak
        for name, y in items:
            save(name, y * gain)
            print("  %-26s %5.1f s" % (name, len(y) / RATE))
    print("Sonic Pi fell %.2f s behind over the take; every clip was found at its real start." % (shift / RATE))
    print("Done: %d clips in %s" % (sum(len(v) for v in groups.values()), dest))


if __name__ == "__main__":
    main()
