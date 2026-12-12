# Kyl-kobyz (Kazakhstan): two strings of horsehair, bowed with a horsehair bow, on an open bowl covered with skin.
# What makes it sound like a kobyz, and how each part is coded:
#  1. Horsehair on horsehair is rough: a detuned saw (:dsaw) for the string plus band-passed noise for the
#     bow hair scraping (:bnoise), kept loud enough to hear the grain.
#  2. Thick overtones ("growl"): a quiet layer an octave up, mild distortion, and two skin-and-bowl
#     resonances (band_eq near 630 Hz and 1.2 kHz).
#  3. The second string sounds as a drone under the melody (D3), with its own slow bow.
#  4. Pitch is never still: notes slide in from below, the vibrato is wide, slow and uneven (kobyz_vibrato).
#  5. Bow pressure breathes: the tremolo fx makes the loudness swell gently; every bow change scratches.

define :kobyz_vibrato do |nodes, n, beats, depth|
  # uneven vibrato, starting after the note has settled: nodes slide around n by +-depth semitones
  in_thread do
    sleep [beats * 0.3, 0.4].min
    t = beats * 0.7
    while t > 0.12
      d = depth * rrand(0.6, 1.2)
      nodes.each { |nd, off| control nd, note: note(n) + off + d }
      sleep 0.06
      nodes.each { |nd, off| control nd, note: note(n) + off - d }
      sleep 0.06
      t -= 0.12
    end
    nodes.each { |nd, off| control nd, note: note(n) + off }
  end
end

# one bow stroke of the melody string; from: slide in from this many semitones below
define :kobyz_note do |n, beats, from = 0|
  start = note(n) - from
  nodes = []
  nodes << [synth(:dsaw, note: start, detune: 0.15, amp: 0.32, attack: rt(0.15), sustain: beats, release: rt(0.35),
    cutoff: 95, note_slide: rt(0.06)), 0]
  nodes << [synth(:saw, note: start + 12, amp: 0.05, attack: rt(0.25), sustain: beats, release: rt(0.3),
    cutoff: 105, note_slide: rt(0.06)), 12]
  synth :bnoise, amp: 0.14, attack: rt(0.05), sustain: beats, release: rt(0.3), cutoff: [note(n) + 40, 130].min, res: 0.4  # bow hair
  synth :bnoise, amp: 0.3, attack: 0, sustain: 0, release: rt(0.07), cutoff: 120                                           # bow change scratch
  if from > 0
    in_thread do
      sleep [beats * 0.25, 0.35].min
      nodes.each { |nd, off| control nd, note: note(n) + off, note_slide: rt(0.18) }
    end
  end
  kobyz_vibrato nodes, n, beats, 0.3
end

define :kobyz_drone do |beats|
  synth :dsaw, note: :d3, detune: 0.1, amp: 0.13, attack: rt(1.2), sustain: beats, release: rt(1.5), cutoff: 80
  synth :bnoise, amp: 0.04, attack: rt(1), sustain: beats, release: rt(1), cutoff: 95, res: 0.3
end

# [note, beats, kind]: :p bow, :u slide up into it, :l / :n / :f played as plain bow strokes
define :kobyz_play do |ev|
  ev.each do |e|
    n, b, k = e[0], e[1], e[2]
    kobyz_note n, b, (k == :u ? 2 : (k == :l ? 0.5 : 0)) unless n == :r
    sleep b
  end
end

MEL_KOBYZ = [
  [:d4, 2, :p], [:f4, 1, :l], [:g4, 1, :p], [:a4, 3, :p], [:g4, 0.5, :p], [:f4, 0.5, :l],
  [:d4, 2, :p], [:c4, 1, :u], [:d4, 2, :p], [:f4, 1, :p], [:a4, 1, :l], [:c5, 2, :u],
  [:a4, 1, :l], [:g4, 1, :p], [:f4, 1, :l], [:d4, 3, :u]
]
NOTES_KOBYZ = [:d4, :f4, :g4, :a4, :c5, :d5, :f5, :g5, :a5, :c6]

define :notes_kobyz do
  use_bpm 60
  with_fx :reverb, room: 0.6, mix: 0.3 do
    with_fx :distortion, distort: 0.35, mix: 0.35 do
      with_fx :band_eq, freq: hz_to_midi(630), res: 0.5, db: 6 do
        with_fx :band_eq, freq: hz_to_midi(1195), res: 0.5, db: 5 do
          NOTES_KOBYZ.each do |n|
            kobyz_note n, 2.5, 1
            sleep 4
          end
        end
      end
    end
  end
end
# one note for the note circles
define :note_kobyz do |n|
  use_bpm 60
  use_random_seed 3
  with_fx :reverb, room: 0.6, mix: 0.3 do
    with_fx :distortion, distort: 0.35, mix: 0.35 do
      with_fx :band_eq, freq: hz_to_midi(630), res: 0.5, db: 6 do
        with_fx :band_eq, freq: hz_to_midi(1195), res: 0.5, db: 5 do
          kobyz_note n, 2.5, 1
        end
      end
    end
  end
end
define :perf_kobyz do
  use_bpm 58
  use_random_seed 2
  with_fx :reverb, room: 0.7, mix: 0.35 do
    with_fx :tremolo, phase: 1.6, depth: 0.18, wave: 3 do
      with_fx :distortion, distort: 0.35, mix: 0.35 do
        with_fx :band_eq, freq: hz_to_midi(630), res: 0.5, db: 6 do
          with_fx :band_eq, freq: hz_to_midi(1195), res: 0.5, db: 5 do
            in_thread do
              kobyz_drone 2 * MEL_KOBYZ.map { |e| e[1] }.sum
            end
            2.times do
              kobyz_play MEL_KOBYZ
            end
          end
        end
      end
    end
  end
end

perf_kobyz
# notes_kobyz
# note_kobyz :a4
