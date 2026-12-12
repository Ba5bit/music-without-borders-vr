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
define :note_haegeum do |n|
  use_bpm 60
  use_synth_defaults vibrato_rate: 4, vibrato_depth: 0.14, vibrato_delay: 0.2, vibrato_onset: 0.15
  with_fx :reverb, room: 0.5, mix: 0.3 do
    with_fx :distortion, distort: 0.15, mix: 0.25 do
      with_fx :band_eq, freq: hz_to_midi(1520), res: 0.5, db: 9 do
        with_fx :band_eq, freq: hz_to_midi(3000), res: 0.5, db: 7 do
          phrase HAEGEUM, [[n, 3, :p]]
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
