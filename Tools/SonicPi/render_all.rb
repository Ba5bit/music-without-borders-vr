# Music Without Borders: renders every instrument in ONE take.
# Generated from the per-instrument scripts. Steps: press Rec, then Run, wait until it prints DONE,
# press Rec again and save the WAV. Do not touch the timing: the cutter finds every clip by its time.

PLACED = { vn: true, kz: true, kr: true }

define :clampc do |x|
  [[x, 20].max, 130].min
end

define :voice do |o, n, len|
  nodes = []
  if o[:pluck]
    synth :pluck, note: n, amp: o[:amp], coef: o[:coef], noise_amp: o[:noise], release: rt(o[:rel])
    sample :drum_tom_lo_soft, rate: 1.5, amp: o[:knock] if o[:knock]
    o[:tail_layers].each do |off, a|
      nodes << [synth(o[:tail], note: note(n) + off, amp: o[:amp] * a, attack: 0.005, sustain: 0,
        release: [len, rt(o[:rel])].max + rt(0.3), note_slide: rt(o[:slide])), off]
    end
  else
    if o[:breath]
      synth :bnoise, amp: o[:breath], attack: rt(0.05), sustain: len, release: rt(0.15),
        cutoff: clampc(note(n) + 24), res: 0.2
    end
    (o[:layers] || [[0, 1]]).each do |off, a|
      nodes << [synth(o[:syn], note: note(n) + off, amp: o[:amp] * a, attack: rt(o[:att]), decay: rt(o[:dec]),
        decay_level: 1, sustain_level: o[:sus_level], sustain: len, release: rt(o[:rel]),
        note_slide: rt(o[:slide]), cutoff: clampc(note(n) + off + o[:cut])), off]
    end
  end
  nodes
end

define :go do |nodes, p|
  nodes.each do |nd, off|
    control nd, note: note(p) + off
  end
end

define :phrase do |o, ev|
  s = nil
  ev.each_with_index do |e, i|
    n = e[0]
    b = e[1]
    t = e[2] || :p
    if n == :r
      sleep b
    elsif t == :l && s
      go s, n
      sleep b
    elsif t == :t
      (b / 0.125).to_i.times do
        voice o, n, 0.125
        sleep 0.125
      end
    else
      len = b
      j = i + 1
      while j < ev.length && ev[j][2] == :l
        len += ev[j][1]
        j += 1
      end
      if t == :u
        s = voice o, note(n) - 1.5, len
        sleep 0.02
        go s, n
        sleep b - 0.02
      else
        s = voice o, n, len
        if t == :n
          sleep b * 0.3
          go s, note(n) + o[:bend]
          sleep b * 0.35
          go s, n
          sleep b * 0.35
        elsif t == :f
          sleep b * 0.6
          go s, note(n) - 2
          sleep b * 0.4
        else
          sleep b
        end
      end
    end
  end
end
define :jg_hit do |h|
  sample :drum_tom_lo_hard, rate: 0.75, amp: 1.2 if h == :K || h == :B
  sample :drum_tom_hi_hard, rate: 1.35, amp: 0.7 if h == :D || h == :B
  if h == :R
    5.times do |i|
      sample :drum_tom_hi_soft, rate: 1.4, amp: 0.3 + 0.1 * i
      sleep 0.045
    end
  end
end
define :eunggo_hit do |h|
  a = (h == :S) ? 0.45 : 1.0
  sample :drum_bass_hard, rate: 0.7, amp: 1.2 * a
  sample :drum_tom_lo_hard, rate: 0.55, amp: 0.8 * a
end
define :dongson_hit do |h|
  if h == :E
    synth :pretty_bell, note: :a3, amp: 0.5, release: 1.5
    sample :drum_cymbal_soft, rate: 0.5, amp: 0.25
  else
    synth :pretty_bell, note: :d2, amp: 0.7, release: 3.5
    synth :pretty_bell, note: :g2, amp: 0.25, release: 2.5
    sample :drum_bass_hard, rate: 0.6, amp: 1.0
  end
end
define :play_hits do |fn, ev|
  ev.each do |h, b|
    unless h == :r
      jg_hit h if fn == :jg_hit
      eunggo_hit h if fn == :eunggo_hit
      dongson_hit h if fn == :dongson_hit
    end
    sleep b
  end
end

# vibrato on running synth nodes: after `delay` seconds the pitch swings +-depth semitones around n,
# growing in over the first few swings and slightly uneven, as a player's hand is (shared by the note voices)
define :nv_vib do |nodes, n, secs, depth, rate = 5.0, delay = 0.3|
  in_thread do
    sleep delay
    half = 0.5 / rate
    t = secs - delay
    k = 0
    while t > half
      d = depth * [1.0, (k + 1) * 0.25].min * rrand(0.85, 1.1)
      nodes.each { |nd, off| control nd, note: note(n) + off + (k.even? ? d : -d), note_slide: half }
      sleep half
      t -= half
      k += 1
    end
  end
end

# ---------------------------------------------------------------- 07_dombra.rb
DOMBRA_LOW = :d3   # lower string
DOMBRA_HIGH = :g3  # upper string
define :dombra_string do |n, vel, bright|
  synth :pluck, note: n, amp: 0.75 * vel, coef: bright ? 0.28 : 0.4, noise_amp: 0.8,
    release: rt(0.85), pan: rrand(-0.1, 0.1)
end
define :dombra_hit do |n, vel = 1.0, up = false, both = true|
  vel = vel * rrand(0.85, 1.0)
  pair = if !both then [n]
         elsif note(n) >= note(DOMBRA_HIGH) then [DOMBRA_LOW, n]   # melody on the upper string, low string open
         else [n, DOMBRA_HIGH] end                                # melody on the lower string, upper string open
  pair = pair.reverse if up
  pair.each_with_index do |m, i|
    a = (i == 0 || !both) ? 1.0 : 0.7                             # the drone string a little softer
    time_warp rt(0.011 * i) do
      dombra_string m, vel * a * (up ? 0.7 : 1.0), up
    end
  end
  synth :noise, amp: 0.05 * vel, attack: 0, sustain: 0, release: rt(0.012), cutoff: 118   # fingernail
  synth :sine, note: :d2, amp: 0.22 * vel, attack: 0, sustain: 0, release: rt(0.07) unless up   # wooden body knock
end
define :dombra_play do |ev|
  pos = 0.0
  ev.each do |e|
    n, b = e[0], e[1]
    unless n == :r
      up = (pos % 0.5) != 0
      accent = (pos % 2) == 0 ? 1.0 : 0.85
      time_warp rrand(0, 0.008) do
        dombra_hit n, accent, up
      end
    end
    sleep b
    pos += b
  end
end
MEL_DOMBRA = [
  [:a3, 0.5], [:a3, 0.25], [:a3, 0.25], [:c4, 0.5], [:a3, 0.5], [:g3, 0.5],
  [:g3, 0.25], [:g3, 0.25], [:a3, 1], [:d4, 0.5], [:d4, 0.25], [:c4, 0.25],
  [:a3, 0.5], [:g3, 0.5], [:f3, 0.5], [:f3, 0.25], [:g3, 0.25], [:a3, 1],
  [:a3, 0.5], [:a3, 0.25], [:a3, 0.25], [:c4, 0.5], [:d4, 0.5], [:f4, 0.5],
  [:d4, 0.25], [:c4, 0.25], [:a3, 1], [:g3, 0.5], [:f3, 0.25], [:g3, 0.25],
  [:a3, 0.5], [:g3, 0.5], [:f3, 0.5], [:d3, 0.25], [:d3, 0.25], [:d3, 1]
]
NOTES_DOMBRA = [:d3, :e3, :f3, :g3, :a3, :c4, :d4, :e4, :f4, :g4]
define :notes_dombra do
  use_bpm 60
  with_fx :reverb, room: 0.35, mix: 0.15 do
    with_fx :lpf, cutoff: 106 do
      with_fx :band_eq, freq: hz_to_midi(1100), res: 0.6, db: 3 do
        with_fx :band_eq, freq: hz_to_midi(258), res: 0.6, db: 5 do
        NOTES_DOMBRA.each do |n|
          dombra_hit n, 1.0, false, false
          sleep 3
        end
        end
      end
    end
  end
end
define :note_dombra do |n|
  use_bpm 60
  use_random_seed 7
  with_fx :reverb, room: 0.35, mix: 0.15 do
    with_fx :lpf, cutoff: 106 do
      with_fx :band_eq, freq: hz_to_midi(1100), res: 0.6, db: 3 do
        with_fx :band_eq, freq: hz_to_midi(258), res: 0.6, db: 5 do
        dombra_hit n, 1.0, false, false
        end
      end
    end
  end
end
define :perf_dombra do
  use_bpm 150
  use_random_seed 1
  with_fx :reverb, room: 0.35, mix: 0.15 do
    with_fx :lpf, cutoff: 106 do
      with_fx :band_eq, freq: hz_to_midi(1100), res: 0.6, db: 3 do
        with_fx :band_eq, freq: hz_to_midi(258), res: 0.6, db: 5 do
        5.times do
          dombra_play MEL_DOMBRA
        end
        end
      end
    end
  end
end

# ---------------------------------------------------------------- 08_kobyz.rb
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

# ---------------------------------------------------------------- 09_sybyzgy.rb
SYBYZGY_HUM = true
SYBYZGY = { syn: :blade, amp: 0.55, att: 0.06, dec: 0, sus_level: 1, rel: 0.15, slide: 0.08, bend: 2, cut: 18, breath: 0.34 }
MEL_SYBYZGY = [
  [:a4, 1.5, :u], [:g4, 0.5, :l], [:a4, 1, :p], [:c5, 2, :p], [:a4, 1, :p], [:g4, 1, :l],
  [:f4, 1, :p], [:d4, 3, :p], [:r, 1], [:f4, 1, :p], [:g4, 1, :l], [:a4, 2, :p],
  [:c5, 1, :p], [:a4, 1, :l], [:g4, 1, :p], [:d4, 4, :f]
]
NOTES_SYBYZGY = [:d4, :f4, :g4, :a4, :c5, :d5, :f5, :g5]
define :notes_sybyzgy do
  use_bpm 60
  use_synth_defaults vibrato_rate: 5.4, vibrato_depth: 0.1, vibrato_delay: 0.25, vibrato_onset: 0.15
  with_fx :reverb, room: 0.6, mix: 0.35 do
    with_fx :band_eq, freq: hz_to_midi(834), res: 0.6, db: 5 do
      with_fx :band_eq, freq: hz_to_midi(1561), res: 0.6, db: 5 do
        NOTES_SYBYZGY.each do |n|
          phrase SYBYZGY, [[n, 3, :p]]
          sleep 1
        end
      end
    end
  end
end
define :note_sybyzgy do |n|
  use_bpm 60
  use_random_seed 19
  with_fx :reverb, room: 0.6, mix: 0.35 do
    m = note(n)
    synth :bnoise, amp: 0.25, attack: 0.005, sustain: 0, release: 0.08, cutoff: [m + 40, 130].min, res: 0.5
    synth :bnoise, amp: 0.15, attack: 0.08, sustain: 2.4, release: 0.3, cutoff: [m + 30, 130].min, res: 0.7
    synth :hollow, note: m, amp: 0.5, attack: 0.08, sustain: 2.4, release: 0.3
    nodes = []
    nodes << [synth(:sine, note: m - 0.4, amp: 0.4, attack: 0.07, sustain: 2.4, release: 0.25, note_slide: 0.08), 0]
    nodes << [synth(:sine, note: m + 11.6, amp: 0.06, attack: 0.1, sustain: 2.3, release: 0.2, note_slide: 0.08), 12]
    nodes << [synth(:sine, note: m + 18.6, amp: 0.025, attack: 0.1, sustain: 2.3, release: 0.2, note_slide: 0.08), 19]
    synth :saw, note: :d3, amp: 0.05, cutoff: 70, attack: 0.3, sustain: 2.3, release: 0.4 if SYBYZGY_HUM
    sleep 0.04
    nodes.each { |nd, off| control nd, note: m + off }
    nv_vib nodes, n, 2.8, 0.12, 5.2, 0.8
  end
end
define :perf_sybyzgy do
  use_bpm 80
  use_synth_defaults vibrato_rate: 5.4, vibrato_depth: 0.1, vibrato_delay: 0.25, vibrato_onset: 0.15
  with_fx :reverb, room: 0.6, mix: 0.35 do
    with_fx :band_eq, freq: hz_to_midi(834), res: 0.6, db: 5 do
      with_fx :band_eq, freq: hz_to_midi(1561), res: 0.6, db: 5 do
        if SYBYZGY_HUM
          in_thread do
            with_fx :vowel, vowel_sound: 1 do
              synth :saw, note: :d3, amp: 0.11, cutoff: 72, attack: 1, sustain: 2 * MEL_SYBYZGY.map { |e| e[1] }.sum, release: 2
            end
          end
        end
        2.times do
          phrase SYBYZGY, MEL_SYBYZGY
        end
      end
    end
  end
end

# ---------------------------------------------------------------- 11_eunggo.rb
MEL_EUNGGO = [
  [:C, 2], [:S, 1], [:S, 1], [:C, 2], [:r, 2], [:C, 1], [:S, 1], [:C, 2]
]
define :notes_eunggo do
  use_bpm 60
  [:C, :S].each do |h|
    eunggo_hit h
    sleep 2
  end
end
define :note_eunggo do |h|
  use_bpm 60
  soft = (h == :S)
  a = soft ? 0.55 : 1.0
  b = hz_to_midi(soft ? 105 : 68)
  with_fx :reverb, room: 0.85, mix: 0.35 do
    with_fx :lpf, cutoff: 100 do
      synth :noise, amp: 0.2 * a, attack: 0, sustain: 0, release: 0.05, cutoff: 80
      sample :drum_heavy_kick, rate: soft ? 1.0 : 0.75, amp: 0.6 * a
      s1 = synth :sine, note: b + 4, amp: 0.9 * a, attack: 0.002, sustain: 0, release: soft ? 1.2 : 2.8, note_slide: 0.3
      s2 = synth :sine, note: b + 8.03 + 3, amp: 0.3 * a, attack: 0.002, sustain: 0, release: soft ? 0.6 : 1.3, note_slide: 0.3
      synth :bnoise, amp: 0.08 * a, attack: 0.005, sustain: 0, release: 0.5, cutoff: 70
      sleep 0.01
      control s1, note: b
      control s2, note: b + 8.03
    end
  end
end
define :perf_eunggo do
  use_bpm 50
  with_fx :reverb, room: 0.6, mix: 0.3 do
    3.times do
      play_hits :eunggo_hit, MEL_EUNGGO
    end
  end
end

# ---------------------------------------------------------------- 05_geomungo.rb
GEOMUNGO = { pluck: true, amp: 1.0, coef: 0.5, noise: 0.95, rel: 0.8, tail: :sine, tail_layers: [[0, 0.4], [12, 0.35]], slide: 0.26, bend: 2, knock: 0.35 }
MEL_GEOMUNGO = [
  [:g2, 2, :p], [:c3, 1, :u], [:d3, 1, :p], [:e3, 2, :n], [:d3, 1, :p], [:c3, 0.5, :p],
  [:a2, 0.5, :l], [:g2, 2, :p], [:r, 1], [:d3, 1, :p], [:c3, 1, :f], [:a2, 1, :p],
  [:g2, 3, :p]
]
NOTES_GEOMUNGO = [:e2, :g2, :a2, :c3, :d3, :e3, :g3, :a3]
define :notes_geomungo do
  use_bpm 60
  with_fx :reverb, room: 0.6, mix: 0.3 do
    with_fx :band_eq, freq: hz_to_midi(382), res: 0.6, db: 5 do
      NOTES_GEOMUNGO.each do |n|
        phrase GEOMUNGO, [[n, 3, :p]]
        sleep 1
      end
    end
  end
end
define :note_geomungo do |n|
  use_bpm 60
  use_random_seed 15
  with_fx :reverb, room: 0.6, mix: 0.3 do
    with_fx :distortion, distort: 0.2, mix: 0.3 do
      with_fx :band_eq, freq: hz_to_midi(382), res: 0.6, db: 5 do
        m = note(n)
        synth :noise, amp: 0.35, attack: 0, sustain: 0, release: 0.025, cutoff: 110
        sample :drum_tom_lo_soft, rate: 1.8, amp: 0.4
        synth :pluck, note: m, amp: 1.0, coef: 0.55, noise_amp: 1.0, release: 1.8
        nodes = []
        nodes << [synth(:tri, note: m, amp: 0.3, attack: 0.005, decay: 0.15, decay_level: 0.5,
          sustain_level: 0.25, sustain: 1.2, release: 1.5, cutoff: 90, note_slide: 0.25), 0]
        nodes << [synth(:sine, note: m - 12, amp: 0.18, attack: 0.005, sustain: 0.6, release: 1.2, note_slide: 0.25), -12]
        nv_vib nodes, n, 3.0, 0.6, 3.0, 0.5
      end
    end
  end
end
define :perf_geomungo do
  use_bpm 58
  with_fx :reverb, room: 0.6, mix: 0.3 do
    with_fx :band_eq, freq: hz_to_midi(382), res: 0.6, db: 5 do
      2.times do
        phrase GEOMUNGO, MEL_GEOMUNGO
      end
    end
  end
end

# ---------------------------------------------------------------- 06_haegeum.rb
HAEGEUM = { syn: :blade, amp: 0.55, att: 0.05, dec: 0, sus_level: 1, rel: 0.2, slide: 0.16, bend: 2.5, cut: 30 }
MEL_HAEGEUM = [
  [:a5, 1.5, :p], [:c6, 0.5, :l], [:d6, 2, :n], [:e6, 1, :u], [:d6, 0.5, :p], [:c6, 0.5, :l],
  [:a5, 2, :f], [:g5, 1, :u], [:a5, 1, :l], [:c6, 1, :p], [:d6, 1, :n], [:a5, 3, :f]
]
NOTES_HAEGEUM = [:g4, :a4, :c5, :d5, :e5, :g5, :a5, :c6, :d6, :e6]
define :notes_haegeum do
  use_bpm 60
  use_synth_defaults vibrato_rate: 4, vibrato_depth: 0.14, vibrato_delay: 0.2, vibrato_onset: 0.15
  with_fx :reverb, room: 0.5, mix: 0.3 do
    with_fx :distortion, distort: 0.15, mix: 0.25 do
      with_fx :band_eq, freq: hz_to_midi(1520), res: 0.5, db: 9 do
        with_fx :band_eq, freq: hz_to_midi(3000), res: 0.5, db: 7 do
          NOTES_HAEGEUM.each do |n|
            phrase HAEGEUM, [[n, 3, :p]]
            sleep 1
          end
        end
      end
    end
  end
end
define :note_haegeum do |n|
  use_bpm 60
  use_random_seed 16
  with_fx :reverb, room: 0.5, mix: 0.3 do
    with_fx :distortion, distort: 0.25, mix: 0.3 do
      with_fx :vowel, vowel_sound: 1, voice: 2, mix: 0.45 do
        with_fx :band_eq, freq: hz_to_midi(1520), res: 0.5, db: 7 do
          m = note(n)
          nodes = []
          nodes << [synth(:saw, note: m - 1, amp: 0.3, attack: 0.1, decay: 0.3, decay_level: 1,
            sustain_level: 0.8, sustain: 2.3, release: 0.3, cutoff: 105, note_slide: 0.2), 0]
          nodes << [synth(:dsaw, note: m - 1, detune: 0.12, amp: 0.12, attack: 0.12, sustain: 2.3, release: 0.3,
            cutoff: 95, note_slide: 0.2), 0]
          synth :bnoise, amp: 0.11, attack: 0.04, sustain: 2.4, release: 0.3, cutoff: [m + 30, 130].min, res: 0.4
          synth :bnoise, amp: 0.16, attack: 0, sustain: 0, release: 0.06, cutoff: 118
          sleep 0.05
          nodes.each { |nd, off| control nd, note: m + off }
          nv_vib nodes, n, 2.7, 0.45, 4.5, 0.6
        end
      end
    end
  end
end
define :perf_haegeum do
  use_bpm 96
  use_synth_defaults vibrato_rate: 4, vibrato_depth: 0.14, vibrato_delay: 0.2, vibrato_onset: 0.15
  with_fx :reverb, room: 0.5, mix: 0.3 do
    with_fx :distortion, distort: 0.15, mix: 0.25 do
      with_fx :band_eq, freq: hz_to_midi(1520), res: 0.5, db: 9 do
        with_fx :band_eq, freq: hz_to_midi(3000), res: 0.5, db: 7 do
          4.times do
            phrase HAEGEUM, MEL_HAEGEUM
          end
        end
      end
    end
  end
end

# ---------------------------------------------------------------- 01_danbau.rb
DANBAU = { syn: :blade, amp: 0.55, att: 0.005, dec: 0.25, sus_level: 0.55, rel: 0.9, slide: 0.15, bend: 2, cut: 2,
  layers: [[0, 1], [12, 0.95], [19, 0.05]] }
MEL_DANBAU = [
  [:d5, 1, :u], [:a4, 0.5, :p], [:b4, 0.5, :l], [:d5, 2, :p], [:e5, 1, :n], [:d5, 0.5, :p],
  [:b4, 0.5, :l], [:a4, 2, :p], [:r, 0.5], [:g4, 0.5, :p], [:a4, 1, :l], [:b4, 1, :p],
  [:a4, 0.5, :p], [:g4, 0.5, :l], [:e4, 2, :f], [:r, 0.5], [:d4, 0.5, :p], [:e4, 0.5, :p],
  [:g4, 0.5, :l], [:a4, 1, :n], [:b4, 1, :p], [:d5, 1.5, :p], [:b4, 0.5, :l], [:a4, 1, :p],
  [:g4, 0.5, :p], [:e4, 0.5, :l], [:d4, 3, :p]
]
NOTES_DANBAU = [:d4, :e4, :fs4, :g4, :a4, :b4, :d5, :e5, :fs5, :g5, :a5, :b5, :d6]
define :notes_danbau do
  use_bpm 60
  use_synth_defaults vibrato_rate: 4.5, vibrato_depth: 0.3, vibrato_delay: 0.15, vibrato_onset: 0.15
  with_fx :reverb, room: 0.6, mix: 0.35 do
    NOTES_DANBAU.each do |n|
      phrase DANBAU, [[n, 3, :p]]
      sleep 1
    end
  end
end
define :note_danbau do |n|
  use_bpm 60
  use_random_seed 11
  with_fx :reverb, room: 0.6, mix: 0.35 do
    with_fx :lpf, cutoff: 112 do
      m = note(n)
      synth :pluck, note: m + 12, amp: 0.12, coef: 0.6, noise_amp: 0.5, release: 0.2
      synth :noise, amp: 0.04, attack: 0, sustain: 0, release: 0.015, cutoff: 115
      nodes = []
      nodes << [synth(:sine, note: m - 0.7, amp: 0.55, attack: 0.008, decay: 0.4, decay_level: 0.6,
        sustain_level: 0.3, sustain: 1.8, release: 1.4, note_slide: 0.14), 0]
      nodes << [synth(:tri, note: m - 0.7, amp: 0.12, attack: 0.008, decay: 0.3, decay_level: 0.5,
        sustain_level: 0.2, sustain: 1.6, release: 1.2, cutoff: 100, note_slide: 0.14), 0]
      nodes << [synth(:sine, note: m + 11.3, amp: 0.05, attack: 0.008, sustain: 0, release: 1.2, note_slide: 0.14), 12]
      sleep 0.03
      nodes.each { |nd, off| control nd, note: m + off }
      nv_vib nodes, n, 3.6, 0.35, 4.5, 0.7
    end
  end
end
define :perf_danbau do
  use_bpm 72
  use_synth_defaults vibrato_rate: 4.5, vibrato_depth: 0.3, vibrato_delay: 0.15, vibrato_onset: 0.15
  with_fx :reverb, room: 0.6, mix: 0.35 do
    2.times do
      phrase DANBAU, MEL_DANBAU
    end
  end
end

# ---------------------------------------------------------------- 02_dantranh.rb
DANTRANH = { pluck: true, amp: 0.8, coef: 0.08, noise: 0.6, rel: 2.5, tail: :tri, tail_layers: [[0, 0.25]], slide: 0.08, bend: 2 }
MEL_DANTRANH = [
  [:d4, 0.125, :p], [:e4, 0.125, :p], [:g4, 0.125, :p], [:a4, 0.125, :p], [:b4, 0.125, :p], [:d5, 0.125, :p],
  [:e5, 0.125, :p], [:g5, 0.125, :p], [:a5, 1, :p], [:g5, 0.5, :p], [:e5, 0.5, :p], [:d5, 1, :n],
  [:b4, 0.5, :p], [:a4, 0.5, :p], [:g4, 1, :p], [:e4, 0.5, :p], [:g4, 0.5, :p], [:a4, 1, :n],
  [:d5, 1, :p], [:g5, 0.125, :p], [:e5, 0.125, :p], [:d5, 0.125, :p], [:b4, 0.125, :p], [:a4, 0.125, :p],
  [:g4, 0.125, :p], [:e4, 0.125, :p], [:d4, 0.125, :p], [:e4, 0.5, :p], [:g4, 0.5, :p], [:a4, 1, :n],
  [:b4, 0.5, :p], [:a4, 0.5, :p], [:g4, 1, :p], [:e4, 0.5, :p], [:d4, 0.5, :p], [:e4, 1, :n],
  [:d4, 3, :p]
]
NOTES_DANTRANH = [:d4, :e4, :g4, :a4, :b4, :d5, :e5, :g5, :a5, :b5, :d6]
define :notes_dantranh do
  use_bpm 60
  with_fx :reverb, room: 0.6, mix: 0.3 do
    with_fx :band_eq, freq: hz_to_midi(420), res: 0.6, db: 3 do
      NOTES_DANTRANH.each do |n|
        phrase DANTRANH, [[n, 3, :p]]
        sleep 1
      end
    end
  end
end
define :note_dantranh do |n|
  use_bpm 60
  use_random_seed 12
  with_fx :reverb, room: 0.6, mix: 0.3 do
    with_fx :band_eq, freq: hz_to_midi(420), res: 0.6, db: 3 do
      m = note(n)
      synth :noise, amp: 0.07, attack: 0, sustain: 0, release: 0.01, cutoff: 125
      synth :pluck, note: m, amp: 0.85, coef: 0.03, noise_amp: 0.45, release: 3.5
      synth :sine, note: m + 19.03, amp: 0.05, attack: 0.002, sustain: 0, release: 0.7
      synth :sine, note: m + 24.1, amp: 0.035, attack: 0.002, sustain: 0, release: 0.45
      synth :sine, note: m + 28.05, amp: 0.02, attack: 0.002, sustain: 0, release: 0.3
      nodes = [[synth(:tri, note: m, amp: 0.14, attack: 0.01, sustain: 0.4, release: 3.0, cutoff: 105, note_slide: 0.1), 0]]
      nv_vib nodes, n, 3.2, 0.25, 5.5, 0.8
    end
  end
end
define :perf_dantranh do
  use_bpm 76
  with_fx :reverb, room: 0.6, mix: 0.3 do
    with_fx :band_eq, freq: hz_to_midi(420), res: 0.6, db: 3 do
      3.times do
        phrase DANTRANH, MEL_DANTRANH
      end
    end
  end
end

# ---------------------------------------------------------------- 03_dannguyet.rb
DANNGUYET = { pluck: true, amp: 0.9, coef: 0.12, noise: 0.75, rel: 0.55, tail: :tri, tail_layers: [[0, 0.3]], slide: 0.06, bend: 2.5 }
MEL_DANNGUYET = [
  [:a3, 0.5, :p], [:b3, 0.5, :p], [:d4, 0.5, :p], [:e4, 0.5, :p], [:d4, 1, :n], [:b3, 0.5, :p],
  [:a3, 0.5, :p], [:g3, 0.5, :p], [:a3, 0.5, :p], [:b3, 1, :p], [:a3, 1, :t], [:d4, 0.5, :p],
  [:d4, 0.5, :p], [:e4, 0.5, :p], [:g4, 0.5, :p], [:e4, 1, :n], [:d4, 0.5, :p], [:b3, 0.5, :p],
  [:a3, 1, :p], [:b3, 0.5, :p], [:d4, 0.5, :p], [:a3, 2, :t]
]
NOTES_DANNGUYET = [:d3, :e3, :g3, :a3, :b3, :d4, :e4, :g4, :a4]
define :notes_dannguyet do
  use_bpm 60
  with_fx :reverb, room: 0.4, mix: 0.25 do
    with_fx :band_eq, freq: hz_to_midi(333), res: 0.6, db: 5 do
      with_fx :band_eq, freq: hz_to_midi(866), res: 0.6, db: 4 do
        NOTES_DANNGUYET.each do |n|
          phrase DANNGUYET, [[n, 2, :p]]
          sleep 1
        end
      end
    end
  end
end
define :note_dannguyet do |n|
  use_bpm 60
  use_random_seed 13
  with_fx :reverb, room: 0.4, mix: 0.25 do
    with_fx :band_eq, freq: hz_to_midi(333), res: 0.6, db: 5 do
      with_fx :band_eq, freq: hz_to_midi(866), res: 0.6, db: 4 do
        m = note(n)
        synth :noise, amp: 0.08, attack: 0, sustain: 0, release: 0.012, cutoff: 118
        synth :pluck, note: m, amp: 0.9, coef: 0.22, noise_amp: 0.7, release: 1.5
        synth :sine, note: hz_to_midi(165), amp: 0.16, attack: 0, sustain: 0, release: 0.07
        nodes = [[synth(:tri, note: m, amp: 0.18, attack: 0.005, sustain: 0.15, release: 1.4, cutoff: 95, note_slide: 0.15), 0]]
        nv_vib nodes, n, 1.8, 0.3, 4.0, 0.45
      end
    end
  end
end
define :perf_dannguyet do
  use_bpm 130
  with_fx :reverb, room: 0.4, mix: 0.25 do
    with_fx :band_eq, freq: hz_to_midi(333), res: 0.6, db: 5 do
      with_fx :band_eq, freq: hz_to_midi(866), res: 0.6, db: 4 do
        5.times do
          phrase DANNGUYET, MEL_DANNGUYET
        end
      end
    end
  end
end

# ---------------------------------------------------------------- 04_dannhi.rb
DANNHI = { syn: :blade, amp: 0.6, att: 0.08, dec: 0, sus_level: 1, rel: 0.2, slide: 0.1, bend: 2, cut: 40 }
MEL_DANNHI = [
  [:a4, 1.5, :p], [:b4, 0.5, :l], [:a4, 0.5, :l], [:g4, 0.5, :p], [:e4, 2, :p], [:g4, 0.5, :u],
  [:a4, 0.5, :l], [:d5, 2, :p], [:b4, 0.5, :l], [:a4, 0.5, :l], [:g4, 1, :p], [:e4, 0.5, :p],
  [:g4, 0.5, :l], [:a4, 1, :n], [:g4, 0.5, :p], [:e4, 0.5, :l], [:d4, 3, :f]
]
NOTES_DANNHI = [:d4, :e4, :g4, :a4, :b4, :d5, :e5, :g5, :a5]
define :notes_dannhi do
  use_bpm 60
  use_synth_defaults vibrato_rate: 5, vibrato_depth: 0.14, vibrato_delay: 0.2, vibrato_onset: 0.15
  with_fx :reverb, room: 0.5, mix: 0.3 do
    with_fx :band_eq, freq: hz_to_midi(1760), res: 0.5, db: 8 do
      with_fx :band_eq, freq: hz_to_midi(543), res: 0.6, db: 4 do
        NOTES_DANNHI.each do |n|
          phrase DANNHI, [[n, 3, :p]]
          sleep 1
        end
      end
    end
  end
end
define :note_dannhi do |n|
  use_bpm 60
  use_random_seed 14
  with_fx :reverb, room: 0.5, mix: 0.3 do
    with_fx :vowel, vowel_sound: 2, voice: 1, mix: 0.5 do
      with_fx :band_eq, freq: hz_to_midi(1760), res: 0.5, db: 6 do
        with_fx :band_eq, freq: hz_to_midi(543), res: 0.6, db: 3 do
          m = note(n)
          nodes = []
          nodes << [synth(:saw, note: m - 0.5, amp: 0.32, attack: 0.12, decay: 0.3, decay_level: 1,
            sustain_level: 0.85, sustain: 2.2, release: 0.35, cutoff: 100, note_slide: 0.1), 0]
          nodes << [synth(:dsaw, note: m - 0.5, detune: 0.08, amp: 0.1, attack: 0.15, sustain: 2.2, release: 0.35,
            cutoff: 90, note_slide: 0.1), 0]
          synth :bnoise, amp: 0.07, attack: 0.05, sustain: 2.3, release: 0.3, cutoff: [m + 36, 130].min, res: 0.5
          synth :bnoise, amp: 0.12, attack: 0, sustain: 0, release: 0.05, cutoff: 115
          sleep 0.04
          nodes.each { |nd, off| control nd, note: m + off }
          nv_vib nodes, n, 2.6, 0.22, 5.5, 0.5
        end
      end
    end
  end
end
define :perf_dannhi do
  use_bpm 60
  use_synth_defaults vibrato_rate: 5, vibrato_depth: 0.14, vibrato_delay: 0.2, vibrato_onset: 0.15
  with_fx :reverb, room: 0.5, mix: 0.3 do
    with_fx :band_eq, freq: hz_to_midi(1760), res: 0.5, db: 8 do
      with_fx :band_eq, freq: hz_to_midi(543), res: 0.6, db: 4 do
        2.times do
          phrase DANNHI, MEL_DANNHI
        end
      end
    end
  end
end

# ---------------------------------------------------------------- 12_dongson.rb
MEL_DONGSON = [
  [:C, 2], [:E, 1], [:E, 1], [:C, 2], [:r, 2], [:C, 1], [:E, 0.5], [:E, 0.5],
  [:E, 1], [:C, 3]
]
define :notes_dongson do
  use_bpm 60
  [:C, :E].each do |h|
    dongson_hit h
    sleep 2
  end
end
define :bronze_ring do |hz, amp, len|
  [[1.0, 1.0, 1.0], [1.59, 0.55, 0.7], [2.14, 0.45, 0.55], [2.65, 0.35, 0.45], [3.16, 0.25, 0.35],
   [3.65, 0.18, 0.3], [4.06, 0.12, 0.25], [5.4, 0.08, 0.18]].each do |r, a, d|
    synth :sine, note: hz_to_midi(hz * r), amp: amp * a, attack: 0.002, sustain: 0, release: len * d, pan: rrand(-0.2, 0.2)
    synth :sine, note: hz_to_midi(hz * r + 0.7), amp: amp * a * 0.35, attack: 0.002, sustain: 0, release: len * d * 0.8
  end
end
define :note_dongson do |h|
  use_bpm 60
  use_random_seed 20
  with_fx :reverb, room: 0.7, mix: 0.3 do
    if h == :E
      synth :noise, amp: 0.15, attack: 0, sustain: 0, release: 0.02, cutoff: 120
      bronze_ring 220, 0.32, 3.2
    else
      synth :sine, note: hz_to_midi(58), amp: 0.5, attack: 0, sustain: 0, release: 0.15
      synth :noise, amp: 0.12, attack: 0, sustain: 0, release: 0.03, cutoff: 95
      bronze_ring 82.41, 0.45, 5.0
    end
  end
end
define :perf_dongson do
  use_bpm 72
  with_fx :reverb, room: 0.6, mix: 0.3 do
    3.times do
      play_hits :dongson_hit, MEL_DONGSON
    end
  end
end

# ---------------------------------------------------------------- 13_korkyt.rb
define :wind do |secs|
  use_random_seed 21
  with_fx :reverb, room: 0.9, mix: 0.45 do
    with_fx :rlpf, cutoff: 70, res: 0.5, cutoff_slide: secs / 3.0 do |f|
      synth :bnoise, amp: 0.22, attack: secs / 3.0, sustain: secs / 3.0, release: secs / 3.0, cutoff: 90
      [:d2, :a2, :d3, :f3, :a3].each do |n|
        at = rrand(0, secs * 0.25)
        len = secs - at
        in_thread do
          sleep at
          synth :hollow, note: n, amp: 0.55, attack: len * 0.35, sustain: len * 0.25, release: len * 0.4
          synth :sine, note: n, amp: 0.08, attack: len * 0.4, sustain: len * 0.2, release: len * 0.4
        end
      end
      control f, cutoff: 95
      sleep secs / 3.0
      control f, cutoff: 78
      sleep secs * 2 / 3.0
    end
  end
end
define :perf_korkyt do
  use_bpm 60
  3.times do
    wind 12
  end
end

# ---------------------------------------------------------------- stage stems (00_stage_build_a_band.rb)
STAGE_DANBAU = { syn: :blade, amp: 0.55, att: 0.005, dec: 0.25, sus_level: 0.55, rel: 0.9, slide: 0.15, bend: 2, cut: 2,
  layers: [[0, 1], [12, 0.95], [19, 0.05]] }
STAGE_BAU = [
  [:a4, 1.5, :p], [:b4, 0.5, :p], [:a4, 1, :p], [:fs4, 1, :p], [:b4, 2, :p], [:d5, 1, :p],
  [:b4, 1, :p], [:a4, 1, :p], [:fs4, 1, :p], [:d4, 1.5, :p], [:e4, 0.5, :l], [:e4, 3, :p],
  [:fs4, 1, :p], [:a4, 1.5, :p], [:b4, 0.5, :p], [:d5, 1, :p], [:b4, 1, :p], [:fs4, 1, :p],
  [:a4, 1, :l], [:b4, 2, :p], [:b4, 1, :p], [:a4, 0.5, :p], [:b4, 0.5, :l], [:e4, 2, :f],
  [:a4, 2, :p], [:e4, 1, :p], [:fs4, 1, :p]
]
STAGE_CHORDS = [[:d3, :a3], [:b2, :fs3], [:d3, :a3], [:a2, :e3], [:d3, :a3], [:b2, :fs3], [:e3, :b3], [:a2, :e3]]
STAGE_STRUM = [1, 0.5, 0.5, 1, 0.5, 0.5]
JG_BAR = [
  [:B, 1], [:D, 0.5], [:D, 0.5], [:K, 1], [:D, 1]
]
JG_FILL4 = [
  [:B, 1], [:D, 0.5], [:D, 0.5], [:K, 0.5], [:K, 0.5], [:D, 0.5], [:D, 0.5]
]
JG_FILL8 = [
  [:K, 0.5], [:D, 0.5], [:K, 0.5], [:D, 0.5], [:B, 0.5], [:D, 0.5], [:B, 1]
]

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

# ================================================================ schedule
use_bpm 60
use_debug false
use_sched_ahead_time 1

# warm-up: load every synth, effect and drum sample first, so nothing has to load during the timed part
load_samples :drum_tom_lo_soft, :drum_tom_lo_hard, :drum_tom_hi_hard, :drum_tom_hi_soft, :drum_bass_hard, :drum_cymbal_soft
load_samples :drum_heavy_kick
[:beep, :pluck, :blade, :dsaw, :tri, :sine, :bnoise, :noise, :hollow, :pretty_bell, :saw].each do |s|
  synth s, note: 60, amp: 0
  sleep 0.5
end
[:reverb, :band_eq, :distortion, :rlpf, :vowel, :lpf].each do |fx|
  with_fx fx do
    synth :sine, note: 60, amp: 0
  end
  sleep 0.5
end
sleep 3
puts "Warm-up done, recording starts now"

# start beep: the cutter lines the recording up on it
synth :beep, note: 100, amp: 1, attack: 0, sustain: 0.03, release: 0.02
sleep 3
puts "KZ_Dombra/note0"
in_thread do
  note_dombra :d3
end
sleep 5
puts "KZ_Dombra/note1"
in_thread do
  note_dombra :f3
end
sleep 5
puts "KZ_Dombra/note2"
in_thread do
  note_dombra :g3
end
sleep 5
puts "KZ_Dombra/note3"
in_thread do
  note_dombra :a3
end
sleep 5
puts "KZ_Dombra/note4"
in_thread do
  note_dombra :c4
end
sleep 5
puts "KZ_Dombra/note5"
in_thread do
  note_dombra :d4
end
sleep 5
puts "KZ_Kobyz/note0"
in_thread do
  note_kobyz :d4
end
sleep 6
puts "KZ_Kobyz/note1"
in_thread do
  note_kobyz :f4
end
sleep 6
puts "KZ_Kobyz/note2"
in_thread do
  note_kobyz :g4
end
sleep 6
puts "KZ_Kobyz/note3"
in_thread do
  note_kobyz :a4
end
sleep 6
puts "KZ_Kobyz/note4"
in_thread do
  note_kobyz :c5
end
sleep 6
puts "KZ_Kobyz/note5"
in_thread do
  note_kobyz :d5
end
sleep 6
puts "KZ_Sybyzgy/note0"
in_thread do
  note_sybyzgy :d4
end
sleep 6
puts "KZ_Sybyzgy/note1"
in_thread do
  note_sybyzgy :f4
end
sleep 6
puts "KZ_Sybyzgy/note2"
in_thread do
  note_sybyzgy :g4
end
sleep 6
puts "KZ_Sybyzgy/note3"
in_thread do
  note_sybyzgy :a4
end
sleep 6
puts "KZ_Sybyzgy/note4"
in_thread do
  note_sybyzgy :c5
end
sleep 6
puts "KZ_Sybyzgy/note5"
in_thread do
  note_sybyzgy :d5
end
sleep 6
puts "KR_Eunggo/perf"
in_thread do
  perf_eunggo
end
sleep 50
puts "KR_Eunggo/note0"
in_thread do
  note_eunggo :C
end
sleep 5
puts "KR_Eunggo/note1"
in_thread do
  note_eunggo :S
end
sleep 5
puts "KR_Geomungo/perf"
in_thread do
  perf_geomungo
end
sleep 42
puts "KR_Geomungo/note0"
in_thread do
  note_geomungo :c3
end
sleep 6
puts "KR_Geomungo/note1"
in_thread do
  note_geomungo :d3
end
sleep 6
puts "KR_Geomungo/note2"
in_thread do
  note_geomungo :e3
end
sleep 6
puts "KR_Geomungo/note3"
in_thread do
  note_geomungo :g3
end
sleep 6
puts "KR_Geomungo/note4"
in_thread do
  note_geomungo :a3
end
sleep 6
puts "KR_Geomungo/note5"
in_thread do
  note_geomungo :c4
end
sleep 6
puts "KR_Haegeum/perf"
in_thread do
  perf_haegeum
end
sleep 45
puts "KR_Haegeum/note0"
in_thread do
  note_haegeum :c5
end
sleep 6
puts "KR_Haegeum/note1"
in_thread do
  note_haegeum :d5
end
sleep 6
puts "KR_Haegeum/note2"
in_thread do
  note_haegeum :e5
end
sleep 6
puts "KR_Haegeum/note3"
in_thread do
  note_haegeum :g5
end
sleep 6
puts "KR_Haegeum/note4"
in_thread do
  note_haegeum :a5
end
sleep 6
puts "KR_Haegeum/note5"
in_thread do
  note_haegeum :c6
end
sleep 6
puts "VN_DanBau/perf"
in_thread do
  perf_danbau
end
sleep 49
puts "VN_DanBau/note0"
in_thread do
  note_danbau :d4
end
sleep 6
puts "VN_DanBau/note1"
in_thread do
  note_danbau :e4
end
sleep 6
puts "VN_DanBau/note2"
in_thread do
  note_danbau :g4
end
sleep 6
puts "VN_DanBau/note3"
in_thread do
  note_danbau :a4
end
sleep 6
puts "VN_DanBau/note4"
in_thread do
  note_danbau :b4
end
sleep 6
puts "VN_DanBau/note5"
in_thread do
  note_danbau :d5
end
sleep 6
puts "VN_DanTranh/note0"
in_thread do
  note_dantranh :d4
end
sleep 7
puts "VN_DanTranh/note1"
in_thread do
  note_dantranh :e4
end
sleep 7
puts "VN_DanTranh/note2"
in_thread do
  note_dantranh :g4
end
sleep 7
puts "VN_DanTranh/note3"
in_thread do
  note_dantranh :a4
end
sleep 7
puts "VN_DanTranh/note4"
in_thread do
  note_dantranh :b4
end
sleep 7
puts "VN_DanTranh/note5"
in_thread do
  note_dantranh :d5
end
sleep 7
puts "VN_DanNguyet/note0"
in_thread do
  note_dannguyet :d4
end
sleep 5
puts "VN_DanNguyet/note1"
in_thread do
  note_dannguyet :e4
end
sleep 5
puts "VN_DanNguyet/note2"
in_thread do
  note_dannguyet :g4
end
sleep 5
puts "VN_DanNguyet/note3"
in_thread do
  note_dannguyet :a4
end
sleep 5
puts "VN_DanNguyet/note4"
in_thread do
  note_dannguyet :b4
end
sleep 5
puts "VN_DanNguyet/note5"
in_thread do
  note_dannguyet :d5
end
sleep 5
puts "VN_DanNhi/note0"
in_thread do
  note_dannhi :d4
end
sleep 6
puts "VN_DanNhi/note1"
in_thread do
  note_dannhi :e4
end
sleep 6
puts "VN_DanNhi/note2"
in_thread do
  note_dannhi :g4
end
sleep 6
puts "VN_DanNhi/note3"
in_thread do
  note_dannhi :a4
end
sleep 6
puts "VN_DanNhi/note4"
in_thread do
  note_dannhi :b4
end
sleep 6
puts "VN_DanNhi/note5"
in_thread do
  note_dannhi :d5
end
sleep 6
puts "VN_DongSonDrum/perf"
in_thread do
  perf_dongson
end
sleep 42
puts "VN_DongSonDrum/note0"
in_thread do
  note_dongson :C
end
sleep 7
puts "VN_DongSonDrum/note1"
in_thread do
  note_dongson :E
end
sleep 7
puts "KZ_KorkytAta/note0"
in_thread do
  wind 7
end
sleep 9
puts "Stems/rhythm"
in_thread do
  3.times do
    stem_rhythm
  end
end
sleep 70.0
puts "Stems/harmony"
in_thread do
  3.times do
    stem_harmony
  end
end
sleep 70.0
puts "Stems/melody"
in_thread do
  3.times do
    stem_melody
  end
end
sleep 70.0
synth :beep, note: 100, amp: 1, attack: 0, sustain: 0.03, release: 0.02
puts "DONE - stop the recording now"
