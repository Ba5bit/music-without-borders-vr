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
define :note_dantranh do |n|
  use_bpm 60
  with_fx :reverb, room: 0.6, mix: 0.3 do
    with_fx :band_eq, freq: hz_to_midi(420), res: 0.6, db: 3 do
      phrase DANTRANH, [[n, 3, :p]]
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
