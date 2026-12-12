import sys, numpy as np, soundfile as sf
SRC, DST = sys.argv[1], sys.argv[2]
SETS = {"KZ_Dombra": ("pluck", [50,53,55,57,60,62]), "KZ_Kobyz": ("sustain", [50,53,55,57,60,62]),
        "KZ_Sybyzgy": ("sustain", [74,77,79,81,84,86]), "VN_DanNhi": ("sustain", [62,64,67,69,71,74])}
LEN = 1.8          # sustained notes are stretched to this many seconds
rng = np.random.default_rng(4)
def hpf(x, sr, fc=55):
    X = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1/sr)
    X *= 1 / np.sqrt(1 + (fc / np.maximum(f, 1e-3)) ** 4)    # gentle 2nd-order-like high-pass, removes rumble
    return np.fft.irfft(X, len(x))
def extend(x, sr, hz):
    """Hold a bowed or blown note longer: after its steady middle, keep adding grains taken from that middle,
    each started a whole number of pitch periods from the same point so they stay in phase, Hann cross-faded."""
    n = len(x); T = sr / hz
    a, b = int(0.3 * n), int(0.8 * n)
    C = int(round(0.1 * sr / T) * T)              # grain: a whole number of periods, about 0.1 s
    hop = C // 2; w = np.hanning(C)
    total = int(LEN * sr)
    if n >= total: return x
    ref = np.sqrt(np.mean(x[a:b] ** 2))
    cut = int(0.6 * n)                            # where the original hands over to the held part
    out = np.zeros(total + C)
    out[:cut + hop] = x[:cut + hop]
    fade = np.linspace(1, 0, hop); out[cut:cut + hop] *= fade
    pos = cut
    while pos < total:
        k = rng.integers(0, max(1, int((b - a - C) / T)))
        s = int(a + k * T)
        g = x[s:s + C]
        if len(g) < C: g = np.pad(g, (0, C - len(g)))
        g = g * (ref / (np.sqrt(np.mean(g ** 2)) + 1e-9))   # every grain at the same level: no flutter
        if pos == cut: g = g * np.concatenate([1 - fade, np.ones(C - hop)])  * np.concatenate([np.ones(hop), np.hanning(2*(C-hop))[C-hop:]]) if False else g * w
        out[pos:pos + C] += g * (w if pos != cut else 1)
        pos += hop
    return out[:total]
for ex, (kind, notes) in SETS.items():
    for i, m in enumerate(notes):
        x, sr = sf.read(f"{SRC}/{ex}/note{i}.wav")
        hz = 440 * 2 ** ((m - 69) / 12)
        x = hpf(x, sr, 55 if m < 60 else 90)
        if kind == "sustain":
            x = extend(x, sr, hz)
            fo = int(0.35 * sr)
        else:
            fo = int(0.25 * sr)
        x[-fo:] *= np.linspace(1, 0, fo) ** 2
        fi = int(0.004 * sr); x[:fi] *= np.linspace(0, 1, fi)
        # even loudness: measure the first second (the body of the note), then limit the peak
        body = x[: min(len(x), sr)]
        target = -20.0 if kind == "pluck" else -16.0
        g = 10 ** (target / 20) / (np.sqrt(np.mean(body ** 2)) + 1e-9)
        g = min(g, 0.95 / np.abs(x).max())
        x = x * g
        sf.write(f"{DST}/{ex}/note{i}.wav", x.astype(np.float32), sr, subtype="PCM_16")
        jump = np.abs(np.diff(x)).max()
        print(ex, i, f"{len(x)/sr:.2f}s rms(body) {20*np.log10(np.sqrt(np.mean(x[:sr]**2))):.1f} peak {np.abs(x).max():.2f} maxstep {jump:.3f}")
