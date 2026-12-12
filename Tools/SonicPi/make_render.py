"""Builds the one-take Sonic Pi script and its manifest from the per-instrument scripts in instruments/.

    python Tools/SonicPi/make_render.py                 -> render_all.rb + render_manifest.json (everything)
    python Tools/SonicPi/make_render.py KZ_Dombra KZ_Kobyz harmony
                                                        -> render_part.rb + render_part_manifest.json (only those;
                                                           "rhythm", "harmony", "melody" pick stage stems)
    python Tools/SonicPi/make_render.py --notes         -> render_notes.rb + render_notes_manifest.json (only the
                                                           single notes of the circles: no performances, no stems)
"""
import json, math, re, sys
from pathlib import Path

here = Path(__file__).resolve().parent
src = here / "instruments"
out = here
notes_only = "--notes" in sys.argv
only = [a for a in sys.argv[1:] if a != "--notes"]
tag = "notes" if notes_only else ("part" if only else "all")

HELPERS = {"nv_vib", "clampc", "voice", "go", "phrase", "jg_hit", "eunggo_hit", "dongson_hit", "play_hits"}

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

# these performances are real recordings now (Resources/Sounds/CREDITS.md): never render or cut over them
# these circle notes are cut from the real recordings: never render or cut over them either
REAL_NOTES = {"KZ_Dombra", "KZ_Kobyz", "KZ_Sybyzgy", "VN_DanNhi", "KR_Geomungo", "VN_DanBau", "KR_Haegeum"}
# these stage stems are built from real notes by Tools/RealNotes/stage_stems.py
REAL_STEMS = {"harmony", "melody"}
REAL_PERF = {"KR_Haegeum", "KR_Geomungo", "VN_DanBau", "KZ_Dombra", "KZ_Kobyz", "KZ_Sybyzgy", "VN_DanTranh", "VN_DanNhi", "VN_DanNguyet"}

# root object in the scene -> (script, note function, notes, note slot s, perf seconds)
N = lambda s: s.split()
INSTR = [
    ("KZ_Dombra",      "07_dombra",   "dombra",   N(":d3 :f3 :g3 :a3 :c4 :d4"), 5, 32),
    ("KZ_Kobyz",       "08_kobyz",    "kobyz",    N(":d4 :f4 :g4 :a4 :c5 :d5"), 6, 48),
    ("KZ_Sybyzgy",     "09_sybyzgy",  "sybyzgy",  N(":d4 :f4 :g4 :a4 :c5 :d5"), 6, 34),
    ("KR_Eunggo",      "11_eunggo",   "eunggo",   N(":C :S"), 5, 43),
    ("KR_Geomungo",    "05_geomungo", "geomungo", N(":c3 :d3 :e3 :g3 :a3 :c4"), 6, 35),
    ("KR_Haegeum",     "06_haegeum",  "haegeum",  N(":c5 :d5 :e5 :g5 :a5 :c6"), 6, 38),
    ("VN_DanBau",      "01_danbau",   "danbau",   N(":d4 :e4 :g4 :a4 :b4 :d5"), 6, 42),
    ("VN_DanTranh",    "02_dantranh", "dantranh", N(":d4 :e4 :g4 :a4 :b4 :d5"), 7, 45),
    ("VN_DanNguyet",   "03_dannguyet","dannguyet",N(":d4 :e4 :g4 :a4 :b4 :d5"), 5, 35),
    ("VN_DanNhi",      "04_dannhi",   "dannhi",   N(":d4 :e4 :g4 :a4 :b4 :d5"), 6, 32),
    ("VN_DongSonDrum", "12_dongson",  "dongson",  N(":C :E"), 7, 35),
]

body = [
    "# Music Without Borders: renders every instrument in ONE take.",
    "# Generated from the per-instrument scripts. Steps: press Rec, then Run, wait until it prints DONE,",
    "# press Rec again and save the WAV. Do not touch the timing: the cutter finds every clip by its time.",
    "",
    helpers.strip(),
    "",
    (src / "01_danbau.rb").read_text()[: (src / "01_danbau.rb").read_text().index("define :clampc")].strip(),
    "",
]
if only:
    INSTR = [i for i in INSTR if i[0] in only]
    if "harmony" in only and not any(i[0] == "KZ_Dombra" for i in INSTR):
        sys.exit("The harmony stem uses the dombra voice: add KZ_Dombra too.")
for root, f, fn, notes, slot, secs in INSTR:
    body.append(f"# ---------------------------------------------------------------- {f}.rb")
    body.append(strip((src / f"{f}.rb").read_text()))

# the three Build a Band stems, as in 00_stage_build_a_band.rb, one 8-bar pass each
if notes_only:
    only = ["notes"]  # no stems below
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
  # the dombra strumming both strings, with the voice from 07_dombra.rb: down on the beat, up between
  use_bpm 90
  use_random_seed 5
  with_fx :lpf, cutoff: 106 do
    with_fx :band_eq, freq: hz_to_midi(1100), res: 0.6, db: 3 do
      with_fx :band_eq, freq: hz_to_midi(258), res: 0.6, db: 5 do
        STAGE_CHORDS.each do |ch|
          pos = 0.0
          STAGE_STRUM.each do |b|
            up = (pos % 1) != 0
            pair = up ? ch.reverse : ch
            pair.each_with_index do |m, i|
              time_warp rt(0.011 * i) do
                dombra_string m, (up ? 0.6 : 0.9) * (i == 0 ? 1.0 : 0.8), up
              end
            end
            synth :sine, note: :d2, amp: 0.2, attack: 0, sustain: 0, release: rt(0.07) unless up
            sleep b
            pos += b
          end
        end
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
         "load_samples :drum_heavy_kick",
         "[:beep, :pluck, :blade, :dsaw, :tri, :sine, :bnoise, :noise, :hollow, :pretty_bell, :saw].each do |s|",
         "  synth s, note: 60, amp: 0",
         "  sleep 0.5",
         "end",
         "[:reverb, :band_eq, :distortion, :rlpf, :vowel, :lpf].each do |fx|",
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
    if not notes_only and root not in REAL_PERF:
        add(f"{root}/perf", f"perf_{fn}", math.ceil(secs) + 7, "perf")
    for i, n in enumerate(notes if root not in REAL_NOTES else []):
        add(f"{root}/note{i}", f"note_{fn} {n}", slot, "note", note=n)
# (no Korkyt Ata: it is not in the scene)

# stems: three passes back to back, the middle one is a seamless loop (it carries the tail of the first)
bar_s = 60 / 90 * 32
for part in [p for p in ("rhythm", "harmony", "melody") if (not only or p in only) and p not in REAL_STEMS]:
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
(out / f"render_{tag}.rb").write_text("\n".join(body) + "\n", encoding="utf-8")
(out / ("render_manifest.json" if tag == "all" else f"render_{tag}_manifest.json")).write_text(json.dumps(dict(end_beep=end_beep, clips=clips), indent=1), encoding="utf-8")
print("clips", len(clips), "minutes %.1f" % (end_beep / 60))
