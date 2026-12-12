import sys, json, numpy as np, librosa, warnings
warnings.filterwarnings("ignore")
path, kind, out = sys.argv[1], sys.argv[2], sys.argv[3]
sr = 22050
y, _ = librosa.load(path, sr=sr, mono=True)
hop = 256
on = librosa.onset.onset_detect(y=y, sr=sr, hop_length=hop, backtrack=True, units="samples")
f0, vflag, vprob = librosa.pyin(y, fmin=70, fmax=1400, sr=sr, frame_length=2048, hop_length=hop)
rms = librosa.feature.rms(y=y, frame_length=2048, hop_length=hop)[0]
cands = []
for i, s in enumerate(on):
    e = on[i+1] if i+1 < len(on) else len(y)
    d = (e - s) / sr
    if d < 0.25: continue
    a, b = s // hop, e // hop
    seg = f0[a:b]; vp = vprob[a:b]
    k = max(3, int(len(seg) * (0.7 if kind == "pluck" else 0.85)))
    sub = seg[2:k]; v = sub[~np.isnan(sub)]
    if len(v) < 5: continue
    vf = len(v) / max(1, len(sub))
    midi = librosa.hz_to_midi(v)
    med = float(np.median(midi)); spread = float(np.std(midi - med) * 100)
    pr = float(np.nanmean(vp[2:k]))
    r = rms[a:b]; peak = float(r.max())
    # was the previous note still ringing? energy just before onset relative to peak
    pre = float(rms[max(0, a-4):a].mean()) / (peak + 1e-9) if a > 4 else 0
    cands.append(dict(t=round(s/sr, 3), dur=round(d, 3), midi=round(med, 2), spread=round(spread, 1),
                      vf=round(vf, 2), prob=round(pr, 2), peak=round(peak, 4), pre=round(pre, 2)))
json.dump(cands, open(out, "w"))
good = [c for c in cands if c["vf"] > 0.8 and c["spread"] < 40 and c["prob"] > 0.5]
print(path[-20:], "onsets", len(on), "cands", len(cands), "good", len(good))
from collections import Counter
print("  pitch hist (good):", sorted(Counter(round(c["midi"]) for c in good).items()))
