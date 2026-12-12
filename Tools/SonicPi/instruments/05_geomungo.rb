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
  with_fx :reverb, room: 0.6, mix: 0.3 do
    with_fx :band_eq, freq: hz_to_midi(382), res: 0.6, db: 5 do
      phrase GEOMUNGO, [[n, 3, :p]]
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

perf_geomungo
# notes_geomungo
# note_geomungo :d3
