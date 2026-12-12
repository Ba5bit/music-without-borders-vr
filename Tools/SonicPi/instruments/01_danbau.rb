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
# Dan bau note: the player rests the palm on a node of the single string and plucks, so it sounds a
# harmonic: a soft tick, then an almost pure, long tone. The flexible rod pulls the pitch up into the
# note and then gives the slow, wide vibrato that makes a dan bau recognisable.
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

perf_danbau
# notes_danbau
# note_danbau :a4
