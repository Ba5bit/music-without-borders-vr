import sys, numpy as np, librosa, soundfile as sf, warnings
warnings.filterwarnings("ignore")
SR = 48000
D = sys.argv[1]; S = sys.argv[2]
PLAN = {
 "KZ_Sybyzgy": ("zx27li", [(74,125.306,73.28,0.813),(77,52.013,75.48,0.906),(79,29.025,80.38,1.184),
                           (81,114.01,80.38,1.173),(84,29.025,80.38,1.184),(86,114.01,80.38,1.173)]),
 "VN_DanNhi":  ("pnyvsr", [(62,53.731,61.68,0.511),(64,177.598,63.78,0.453),(67,246.445,66.48,0.731),
                           (69,131.204,68.58,0.476),(71,39.753,70.68,0.488),(74,60.662,73.68,0.58)]),
}
import glob
for ex, (fid, notes) in PLAN.items():
    y, _ = librosa.load(glob.glob(f"{D}/*-{fid}.mp3")[0], sr=SR, mono=True)
    clips = []
    for tgt, t, m, d in notes:
        a = int((t - 0.01) * SR); b = int((t + min(d, 2.0) - 0.03) * SR)
        x = y[a:b].copy()
        st = tgt - m; ratio = 2 ** (st / 12)
        x = librosa.resample(x, orig_sr=SR * ratio, target_sr=SR, res_type="soxr_hq")
        fi, fo = int(0.005 * SR), int(0.07 * SR)
        x[:fi] *= np.linspace(0, 1, fi); x[-fo:] *= np.linspace(1, 0, fo)
        clips.append((tgt, st, x))
    g = 0.9 / max(np.abs(x).max() for _, _, x in clips)
    for i, (tgt, st, x) in enumerate(clips):
        sf.write(f"{S}/{ex}/note{i}.wav", (x * g).astype(np.float32), SR, subtype="PCM_16")
        f0, v, p = librosa.pyin(x[: int(0.8 * len(x))], fmin=150, fmax=1400, sr=SR, frame_length=4096)
        got = np.nanmedian(librosa.hz_to_midi(f0))
        print(ex, f"note{i}", f"target {tgt} shift {st:+.2f} st -> measured {got:.2f}  {len(x)/SR:.2f}s")
