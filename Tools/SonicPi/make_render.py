"""Builds Tools/SonicPi/render_all.rb and render_manifest.json from Almas's per-instrument Sonic Pi scripts."""
import json, math, re, sys
from pathlib import Path

src = Path(sys.argv[1])
out = Path(sys.argv[2])
out.mkdir(parents=True, exist_ok=True)

HELPERS = {"clampc", "voice", "go", "phrase", "jg_hit", "eunggo_hit", "dongson_hit", "play_hits"}

def strip(text):
    """Drop shared helper defines and the trailing top-level calls."""
    lines = text.splitlines()
    res, skip = [], False
    for ln in lines:
        m = re.match(r"^define :(\w+)", ln)
        if m and m.group(1) in HELPERS:
            skip = True
            continue
        if skip:
            if ln == "end":
                skip = False
            continue
        if re.match(r"^(perf_\w+|# .*)$", ln.strip()) and not ln.startswith(" "):
            continue
        res.append(ln)
    return "\n".join(l for l in res if l.strip()) + "\n"

stage = (src / "00_stage_build_a_band.rb").read_text()
helpers = stage[: stage.index("DANBAU = ")]

# root object in the scene -> (script, note function, notes, note slot s, perf seconds)
N = lambda s: s.split()
INSTR = [
    ("KZ_Dombra",      "07_dombra",   "dombra",   N(":d3 :f3 :g3 :a3 :c4 :d4"), 5, 32),
    ("KZ_Kobyz",       "08_kobyz",    "kobyz",    N(":d4 :f4 :g4 :a4 :c5 :d5"), 6, 48),
    ("KZ_Sybyzgy",     "09_sybyzgy",  "sybyzgy",  N(":d4 :f4 :g4 :a4 :c5 :d5"), 6, 34),
    ("KR_Eunggo",      "11_eunggo",   "eunggo",   N(":C :S"), 4, 43),
    ("KR_Geomungo",    "05_geomungo", "geomungo", N(":c3 :d3 :e3 :g3 :a3 :c4"), 6, 35),
    ("KR_Haegeum",     "06_haegeum",  "haegeum",  N(":c5 :d5 :e5 :g5 :a5 :c6"), 6, 38),
    ("VN_DanBau",      "01_danbau",   "danbau",   N(":d4 :e4 :g4 :a4 :b4 :d5"), 6, 42),
    ("VN_DanTranh",    "02_dantranh", "dantranh", N(":d4 :e4 :g4 :a4 :b4 :d5"), 7, 45),
    ("VN_DanNguyet",   "03_dannguyet","dannguyet",N(":d4 :e4 :g4 :a4 :b4 :d5"), 5, 35),
    ("VN_DanNhi",      "04_dannhi",   "dannhi",   N(":d4 :e4 :g4 :a4 :b4 :d5"), 6, 32),
    ("VN_DongSonDrum", "12_dongson",  "dongson",  N(":C :E"), 5, 35),
]

body = [
    "# Music Without Borders: renders every instrument in ONE take.",
    "# Generated from the per-instrument scripts. Steps: press Rec, then Run, wait until it prints DONE,",
    "# press Rec again and save the WAV. Do not touch the timing: the cutter finds every clip by its time.",
    "",
    helpers.strip(),
    "",
]
for root, f, fn, notes, slot, secs in INSTR:
    body.append(f"# ---------------------------------------------------------------- {f}.rb")
    body.append(strip((src / f"{f}.rb").read_text()))
kork = strip((src / "13_korkyt.rb").read_text())
body.append("# ---------------------------------------------------------------- 13_korkyt.rb")
body.append(kork)

# the three Build a Band stems, as in 00_stage_build_a_band.rb, one 8-bar pass each
stage_consts = stage[stage.index("DANBAU = "): stage.index("use_bpm 90")]
body.append("# ---------------------------------------------------------------- stage stems (00_stage_build_a_band.rb)")
body.append(stage_consts.replace("DANBAU = ", "STAGE_DANBAU = ").strip())
body.append("""
define :stem_rhythm do
  use_bpm 90
  [JG_BAR, JG_BAR, JG_BAR, JG_FILL4, JG_BAR, JG_BAR, JG_BAR, JG_FILL8].each do |bar|
    play_hits :jg_hit, bar
  end
end
define :stem_harmony do
  use_bpm 90
  with_fx :band_eq, freq: hz_to_midi(258), res: 0.6, db: 6 do
    STAGE_CHORDS.each do |ch|
      STAGE_STRUM.each do |b|
        synth :pluck, note: ch[0], amp: 0.7, coef: 0.3, release: rt(0.6)
        synth :pluck, note: ch[1], amp: 0.6, coef: 0.3, release: rt(0.6)
        sleep b
      end
    end
  end
end
define :stem_melody do
  use_bpm 90
  use_synth_defaults vibrato_rate: 4.5, vibrato_depth: 0.3, vibrato_delay: 0.15, vibrato_onset: 0.15
  with_fx :reverb, room: 0.6, mix: 0.3 do
    phrase STAGE_DANBAU, STAGE_BAU
  end
end
""")

# ---- the schedule: everything at fixed seconds after the start beep
clips = []
t = 3.0
sched = ["use_bpm 60", "use_debug false", "use_sched_ahead_time 1", "",
         "# warm-up: load every synth, effect and drum sample first, so nothing has to load during the timed part",
         "load_samples :drum_tom_lo_soft, :drum_tom_lo_hard, :drum_tom_hi_hard, :drum_tom_hi_soft, :drum_bass_hard, :drum_cymbal_soft",
         "[:beep, :pluck, :blade, :dsaw, :tri, :sine, :bnoise, :hollow, :pretty_bell, :saw].each do |s|",
         "  synth s, note: 60, amp: 0",
         "  sleep 0.5",
         "end",
         "[:reverb, :band_eq, :distortion, :rlpf, :vowel].each do |fx|",
         "  with_fx fx do",
         "    synth :sine, note: 60, amp: 0",
         "  end",
         "  sleep 0.5",
         "end",
         "sleep 3",
         'puts "Warm-up done, recording starts now"',
         "",
         "# start beep: the cutter lines the recording up on it",
         "synth :beep, note: 100, amp: 1, attack: 0, sustain: 0.03, release: 0.02",
         "sleep 3"]

def add(name, call, length, kind, **extra):
    global t
    sched.append(f'puts "{name}"')
    sched.append(f"in_thread do\n  {call}\nend")
    sched.append(f"sleep {length}")
    clips.append(dict(name=name, start=t, length=length, kind=kind, **extra))
    t += length

for root, f, fn, notes, slot, secs in INSTR:
    add(f"{root}/perf", f"perf_{fn}", math.ceil(secs) + 7, "perf")
    for i, n in enumerate(notes):
        add(f"{root}/note{i}", f"note_{fn} {n}", slot, "note", note=n)
add("KZ_KorkytAta/perf", "perf_korkyt", 40, "perf")
add("KZ_KorkytAta/note0", "wind 7", 9, "note", note="wind")

# stems: three passes back to back, the middle one is a seamless loop (it carries the tail of the first)
bar_s = 60 / 90 * 32
for part in ("rhythm", "harmony", "melody"):
    sched.append(f'puts "Stems/{part}"')
    sched.append(f"in_thread do\n  3.times do\n    stem_{part}\n  end\nend")
    total = round(bar_s * 3 + 6, 3)
    sched.append(f"sleep {total}")
    clips.append(dict(name=f"Stems/{part}", start=t + bar_s, length=bar_s, kind="stem"))
    t += total

sched.append("synth :beep, note: 100, amp: 1, attack: 0, sustain: 0.03, release: 0.02")
sched.append('puts "DONE - stop the recording now"')
end_beep = t

body.append("# ================================================================ schedule")
body.append("\n".join(sched))
(out / "render_all.rb").write_text("\n".join(body) + "\n", encoding="utf-8")
(out / "render_manifest.json").write_text(json.dumps(dict(end_beep=end_beep, clips=clips), indent=1), encoding="utf-8")
print("clips", len(clips), "minutes %.1f" % (end_beep / 60))
