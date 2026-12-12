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
# Dan tranh note: a steel string plucked with a metal fingerpick: a sharp click, a very bright pluck
# that rings for seconds, high metallic partials that die away first, and the left hand pressing the
# string behind the bridge after the pluck for a gentle vibrato.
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

perf_dantranh
# notes_dantranh
# note_dantranh :a4
