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
# Dan nhi note: a two-string fiddle with a python-skin drum, bowed with the hair between the strings:
# a nasal, singing tone (vowel formant), audible bow hair, a small slide into the note when the bow
# starts, and a vibrato that comes in after the note settles.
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

perf_dannhi
# notes_dannhi
# note_dannhi :a4
