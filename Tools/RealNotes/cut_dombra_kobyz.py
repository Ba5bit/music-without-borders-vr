import sys, numpy as np, librosa, soundfile as sf, warnings
warnings.filterwarnings("ignore")
SR = 48000
D = sys.argv[1]; S = sys.argv[2]
PLAN = {
 "KZ_Dombra": ("xtq7zg", [(50,7.686,51.98,3.437),(53,11.122,52.98,4.191),(55,15.314,54.98,3.901),
                          (57,19.215,56.98,5.166),(60,70.31,59.98,3.111),(62,73.421,61.98,4.528)]),
 "KZ_Kobyz":  ("63deiw", [(50,27.759,52.88,2.926),(53,41.958,52.98,1.184),(55,27.759,52.88,2.926),
                          (57,17.833,59.68,1.057),(60,17.833,59.68,1.057),(62,17.833,59.68,1.057)]),
}
import glob
for ex, (fid, notes) in PLAN.items():
    y, _ = librosa.load(glob.glob(f"{D}/*-{fid}.mp3")[0], sr=SR, mono=True)
    clips = []
    for tgt, t, m, d in notes:
        a = int((t - 0.01) * SR); b = int((t + min(d - 0.05, 3.0)) * SR)
        x = y[a:b].copy()
        st = tgt - m; ratio = 2 ** (st / 12)
        x = librosa.resample(x, orig_sr=SR * ratio, target_sr=SR, res_type="soxr_hq")
        fi, fo = int(0.005 * SR), int(0.25 * SR)
        x[:fi] *= np.linspace(0, 1, fi); x[-fo:] *= np.linspace(1, 0, fo)
        clips.append((tgt, st, x))
    g = 0.9 / max(np.abs(x).max() for _, _, x in clips)
    for i, (tgt, st, x) in enumerate(clips):
        sf.write(f"{S}/{ex}/note{i}.wav", (x * g).astype(np.float32), SR, subtype="PCM_16")
        f0, v, p = librosa.pyin(x[: int(0.8 * len(x))], fmin=80, fmax=1400, sr=SR, frame_length=4096)
        got = np.nanmedian(librosa.hz_to_midi(f0))
        print(ex, f"note{i}", f"target {tgt} shift {st:+.2f} st -> measured {got:.2f}  {len(x)/SR:.2f}s")
