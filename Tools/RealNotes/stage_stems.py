"""Rebuild the Build a Band harmony (dombra) and melody (dan bau) stems from real recorded notes,
following 00_stage_build_a_band.rb exactly: D major, 90 BPM, 8 bars, 1,024,000 samples, seamless loop."""
import sys, glob, numpy as np, librosa, soundfile as sf, warnings
warnings.filterwarnings("ignore")
SR = 48000; BEAT = 60 / 90; N = 1_024_000
DOMBRA_MP3, SOUNDS = sys.argv[1], sys.argv[2]
rng = np.random.default_rng(9)
note = lambda s: librosa.note_to_midi(s.replace("s", "#").upper())

# dombra: single notes in "dombyra notes.mp3" (start s, measured midi)
DSRC = [(7.686, 51.98), (11.122, 52.98), (15.314, 54.98), (19.215, 56.98), (67.396, 58.98), (70.31, 59.98), (73.421, 61.98)]
y, _ = librosa.load(DOMBRA_MP3, sr=SR, mono=True)
def dombra(m, length):
    t, src = min(DSRC, key=lambda s: abs(s[1] - m))
    x = y[int((t - 0.005) * SR): int((t + length / 2 ** ((m - src) / 12) + 0.05) * SR)].copy()
    x = librosa.resample(x, orig_sr=SR * 2 ** ((m - src) / 12), target_sr=SR, res_type="soxr_hq")[: int(length * SR)]
    f = min(len(x), int(0.04 * SR)); x[-f:] *= np.linspace(1, 0, f)
    return x / (np.sqrt(np.mean(x[: int(0.3 * SR)] ** 2)) + 1e-9)

def place(buf, x, at):
    i = int(at * SR)
    for k in range(len(x)):  # wrap around so the loop is seamless
        pass
    idx = (np.arange(len(x)) + i) % N
    np.add.at(buf, idx, x)

# harmony: dombra strumming, the bass voices an octave up where the real dombra cannot go
CHORDS = [["d3", "a3"], ["fs3", "b3"], ["d3", "a3"], ["e3", "a3"], ["d3", "a3"], ["fs3", "b3"], ["e3", "b3"], ["e3", "a3"]]
STRUM = [1, 0.5, 0.5, 1, 0.5, 0.5]
harm = np.zeros(N); t = 0.0
for ch in CHORDS:
    pos = 0.0
    for b in STRUM:
        up = (pos % 1) != 0
        pair = list(reversed(ch)) if up else ch
        jitter = rng.uniform(0, 0.008)
        for i, n in enumerate(pair):
            v = (0.6 if up else 0.9) * (1.0 if i == 0 else 0.8) * rng.uniform(0.9, 1.0)
            place(harm, v * dombra(note(n), b * BEAT + 0.06), t + jitter + 0.011 * i)
        t += b * BEAT; pos += b

# melody: the tuned dan bau circle notes (D E G A B D'), F#4 made from G4
BAU = {62: 0, 64: 1, 67: 2, 69: 3, 71: 4, 74: 5}
bau = {m: sf.read(f"{SOUNDS}/VN_DanBau/note{i}.wav")[0] for m, i in BAU.items()}
bau[66] = librosa.resample(bau[67], orig_sr=SR * 2 ** (-1 / 12), target_sr=SR, res_type="soxr_hq")
MEL = [("a4",1.5),("b4",0.5),("a4",1),("fs4",1),("b4",2),("d5",1),("b4",1),("a4",1),("fs4",1),("d4",1.5),("e4",0.5),("e4",3),
       ("fs4",1),("a4",1.5),("b4",0.5),("d5",1),("b4",1),("fs4",1),("a4",1),("b4",2),("b4",1),("a4",0.5),("b4",0.5),("e4",2),
       ("a4",2),("e4",1),("fs4",1)]
assert abs(sum(b for _, b in MEL) - 32) < 1e-9 and abs(t - 32 * BEAT) < 1e-6
mel = np.zeros(N); t = 0.0
for n, b in MEL:
    x = bau[note(n)][: int((b * BEAT + 0.15) * SR)].copy()
    f = min(len(x), int(0.15 * SR)); x[-f:] *= np.linspace(1, 0, f)
    place(mel, 0.8 * x, t); t += b * BEAT

# match the loudness of the stems they replace, so the stage balance stays the same
for name, x in (("harmony", harm), ("melody", mel)):
    old = sf.read(f"{SOUNDS}/Stems/{name}.wav")[0]
    x = x * np.sqrt(np.mean(old ** 2)) / np.sqrt(np.mean(x ** 2))
    x = x * min(1.0, 0.95 / np.abs(x).max())
    sf.write(f"{SOUNDS}/Stems/{name}.wav", x.astype(np.float32), SR, subtype="PCM_16")
    print(name, len(x), "samples", f"rms {20*np.log10(np.sqrt(np.mean(x**2))):.1f} dB (old {20*np.log10(np.sqrt(np.mean(old**2))):.1f})", f"peak {np.abs(x).max():.2f}")
