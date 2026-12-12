PLACED = { vn: true, kz: true, kr: true }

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
define :jg_hit do |h|
  sample :drum_tom_lo_hard, rate: 0.75, amp: 1.2 if h == :K || h == :B
  sample :drum_tom_hi_hard, rate: 1.35, amp: 0.7 if h == :D || h == :B
  if h == :R
    5.times do |i|
      sample :drum_tom_hi_soft, rate: 1.4, amp: 0.3 + 0.1 * i
      sleep 0.045
    end
  end
end
define :eunggo_hit do |h|
  a = (h == :S) ? 0.45 : 1.0
  sample :drum_bass_hard, rate: 0.7, amp: 1.2 * a
  sample :drum_tom_lo_hard, rate: 0.55, amp: 0.8 * a
end
define :dongson_hit do |h|
  if h == :E
    synth :pretty_bell, note: :a3, amp: 0.5, release: 1.5
    sample :drum_cymbal_soft, rate: 0.5, amp: 0.25
  else
    synth :pretty_bell, note: :d2, amp: 0.7, release: 3.5
    synth :pretty_bell, note: :g2, amp: 0.25, release: 2.5
    sample :drum_bass_hard, rate: 0.6, amp: 1.0
  end
end
define :play_hits do |fn, ev|
  ev.each do |h, b|
    unless h == :r
      jg_hit h if fn == :jg_hit
      eunggo_hit h if fn == :eunggo_hit
      dongson_hit h if fn == :dongson_hit
    end
    sleep b
  end
end

DANBAU = { syn: :blade, amp: 0.55, att: 0.005, dec: 0.25, sus_level: 0.55, rel: 0.9, slide: 0.15, bend: 2, cut: 2,
  layers: [[0, 1], [12, 0.95], [19, 0.05]] }
STAGE_BAU = [
  [:a4, 1.5, :p], [:b4, 0.5, :p], [:a4, 1, :p], [:fs4, 1, :p], [:b4, 2, :p], [:d5, 1, :p],
  [:b4, 1, :p], [:a4, 1, :p], [:fs4, 1, :p], [:d4, 1.5, :p], [:e4, 0.5, :l], [:e4, 3, :p],
  [:fs4, 1, :p], [:a4, 1.5, :p], [:b4, 0.5, :p], [:d5, 1, :p], [:b4, 1, :p], [:fs4, 1, :p],
  [:a4, 1, :l], [:b4, 2, :p], [:b4, 1, :p], [:a4, 0.5, :p], [:b4, 0.5, :l], [:e4, 2, :f],
  [:a4, 2, :p], [:e4, 1, :p], [:fs4, 1, :p]
]
STAGE_CHORDS = [[:d3, :a3], [:b2, :fs3], [:d3, :a3], [:a2, :e3], [:d3, :a3], [:b2, :fs3], [:e3, :b3], [:a2, :e3]]
STAGE_STRUM = [1, 0.5, 0.5, 1, 0.5, 0.5]
JG_BAR = [
  [:B, 1], [:D, 0.5], [:D, 0.5], [:K, 1], [:D, 1]
]
JG_FILL4 = [
  [:B, 1], [:D, 0.5], [:D, 0.5], [:K, 0.5], [:K, 0.5], [:D, 0.5], [:D, 0.5]
]
JG_FILL8 = [
  [:K, 0.5], [:D, 0.5], [:K, 0.5], [:D, 0.5], [:B, 0.5], [:D, 0.5], [:B, 1]
]

use_bpm 90
live_loop :clock do
  sleep 32
end
live_loop :st_janggu, sync: :clock do
  if PLACED[:kr]
    [JG_BAR, JG_BAR, JG_BAR, JG_FILL4, JG_BAR, JG_BAR, JG_BAR, JG_FILL8].each do |bar|
      play_hits :jg_hit, bar
    end
  else
    sleep 32
  end
end
live_loop :st_dombra, sync: :clock do
  if PLACED[:kz]
    with_fx :band_eq, freq: hz_to_midi(258), res: 0.6, db: 6 do
      STAGE_CHORDS.each do |ch|
        STAGE_STRUM.each do |b|
          synth :pluck, note: ch[0], amp: 0.7, coef: 0.3, release: rt(0.6)
          synth :pluck, note: ch[1], amp: 0.6, coef: 0.3, release: rt(0.6)
          sleep b
        end
      end
    end
  else
    sleep 32
  end
end
live_loop :st_danbau, sync: :clock do
  if PLACED[:vn]
    use_synth_defaults vibrato_rate: 4.5, vibrato_depth: 0.3, vibrato_delay: 0.15, vibrato_onset: 0.15
    with_fx :reverb, room: 0.6, mix: 0.3 do
      phrase DANBAU, STAGE_BAU
    end
  else
    sleep 32
  end
end
