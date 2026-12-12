import sys, glob, numpy as np, librosa, soundfile as sf, warnings
warnings.filterwarnings("ignore")
SR = 48000; U, S = sys.argv[1], sys.argv[2]
ARI, PINK, BAU = "*geomungo_-*.mp3", "*Pink_Venom*.mp3", "*Dan_Bau*.mp3"
PLAN = {
 "KR_Geomungo": [(48,PINK,9.764,47.98,1.393),(50,ARI,16.022,50.68,0.697),(52,ARI,23.824,53.38,0.615),
                 (55,ARI,7.221,54.88,0.546),(57,PINK,19.331,55.98,0.708),(60,PINK,20.701,60.08,0.668)],
 "VN_DanBau":   [(62,BAU,44.733,60.28,0.639),(64,BAU,29.768,65.38,0.894),(67,BAU,45.987,67.38,0.604),
                 (69,BAU,46.672,70.58,0.673),(71,BAU,46.672,70.58,0.673),(74,BAU,11.041,72.38,1.207)],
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
