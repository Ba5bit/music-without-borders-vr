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
define :note_sybyzgy do |n|
  use_bpm 60
  use_synth_defaults vibrato_rate: 5.4, vibrato_depth: 0.1, vibrato_delay: 0.25, vibrato_onset: 0.15
  with_fx :reverb, room: 0.6, mix: 0.35 do
    with_fx :band_eq, freq: hz_to_midi(834), res: 0.6, db: 5 do
      with_fx :band_eq, freq: hz_to_midi(1561), res: 0.6, db: 5 do
        phrase SYBYZGY, [[n, 3, :p]]
      end
    end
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
