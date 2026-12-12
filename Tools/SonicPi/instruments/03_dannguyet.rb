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
# Dan nguyet note: a moon lute with two strings plucked by a plectrum: a plectrum click, a warm pluck
# with a short ring, the knock of the round wooden body, and, because the frets are very high, the
# player presses the string a little deeper while it rings, so the pitch sways.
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

perf_dannguyet
# notes_dannguyet
# note_dannguyet :d4
