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
# Haegeum note: two silk strings with no fingerboard, bowed with the hair between them, the hand
# pulling the strings to set the pitch: a nasal, raspy, "crying" tone, rough bow noise, a clear slide
# up into every note, and a wide, slow vibrato.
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

perf_haegeum
# notes_haegeum
# note_haegeum :d5
