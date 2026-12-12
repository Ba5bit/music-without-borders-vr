import sys, glob, numpy as np, librosa, soundfile as sf, warnings
warnings.filterwarnings("ignore")
SR = 48000; U, S = sys.argv[1], sys.argv[2]
ARI, PINK, BAU = "*geomungo_-*.mp3", "*Pink_Venom*.mp3", "*Dan_Bau*.mp3"
HS = "*Haegeum_Sanjo*.mp3"
PLAN = {
 "KR_Haegeum": [(72,HS,30.0,71.88,0.882),(74,HS,148.515,75.18,0.697),(76,HS,144.022,75.28,1.045),
                (79,HS,140.237,76.88,0.685),(81,HS,140.237,76.88,0.685),(84,HS,208.666,87.08,0.441)],
}
cache = {}
for ex, notes in PLAN.items():
    for i, (tgt, pat, t, m, d) in enumerate(notes):
        if pat not in cache: cache[pat] = librosa.load(glob.glob(f"{U}/{pat}")[0], sr=SR, mono=True)[0]
        y = cache[pat]
        x = y[int((t - 0.01) * SR): int((t + min(d - 0.03, 3.0)) * SR)].copy()
        x = librosa.resample(x, orig_sr=SR * 2 ** ((tgt - m) / 12), target_sr=SR, res_type="soxr_hq")
        fi, fo = int(0.005 * SR), int(0.12 * SR)
        x[:fi] *= np.linspace(0, 1, fi); x[-fo:] *= np.linspace(1, 0, fo)
        sf.write(f"{S}/{ex}/note{i}.wav", (0.5 * x / np.abs(x).max()).astype(np.float32), SR, subtype="PCM_16")
        f0, _, _ = librosa.pyin(x, fmin=60, fmax=1500, sr=SR, frame_length=4096)
        print(ex, i, f"target {tgt} shift {tgt-m:+.2f} -> measured {np.nanmedian(librosa.hz_to_midi(f0)):.2f} {len(x)/SR:.2f}s")
