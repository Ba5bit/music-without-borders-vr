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

# Sybyzgy: an end-blown flute; the player hums a drone in the throat while playing (SYBYZGY_HUM),
# and the tone is very breathy (breath noise) with a soft chiff when a note starts.
SYBYZGY_HUM = true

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
# Sybyzgy note: an end-blown open flute, no mouthpiece, so it is very breathy: a puff of air ("chiff")
# when the note starts, loud breath noise around the pitch, a nearly pure tone that settles up into
# the note, a light late vibrato, and the low throat hum the player sings while blowing (SYBYZGY_HUM).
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

perf_sybyzgy
# notes_sybyzgy
# note_sybyzgy :a4
