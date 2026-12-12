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

MEL_DONGSON = [
  [:C, 2], [:E, 1], [:E, 1], [:C, 2], [:r, 2], [:C, 1], [:E, 0.5], [:E, 0.5],
  [:E, 1], [:C, 3]
]

define :notes_dongson do
  use_bpm 60
  [:C, :E].each do |h|
    dongson_hit h
    sleep 2
  end
end
# Dong Son drum note: a bronze drum, its flat bronze top struck with a wooden beater: a dull thud, then
# a metallic ring made of out-of-tune partials (a struck plate is not harmonic) where the high ones die
# first and each partial beats slowly against a twin. :C is the centre (deep), :E the edge (bright).
define :bronze_ring do |hz, amp, len|
  [[1.0, 1.0, 1.0], [1.59, 0.55, 0.7], [2.14, 0.45, 0.55], [2.65, 0.35, 0.45], [3.16, 0.25, 0.35],
   [3.65, 0.18, 0.3], [4.06, 0.12, 0.25], [5.4, 0.08, 0.18]].each do |r, a, d|
    synth :sine, note: hz_to_midi(hz * r), amp: amp * a, attack: 0.002, sustain: 0, release: len * d, pan: rrand(-0.2, 0.2)
    synth :sine, note: hz_to_midi(hz * r + 0.7), amp: amp * a * 0.35, attack: 0.002, sustain: 0, release: len * d * 0.8
  end
end
define :note_dongson do |h|
  use_bpm 60
  use_random_seed 20
  with_fx :reverb, room: 0.7, mix: 0.3 do
    if h == :E
      synth :noise, amp: 0.15, attack: 0, sustain: 0, release: 0.02, cutoff: 120
      bronze_ring 220, 0.32, 3.2
    else
      synth :sine, note: hz_to_midi(58), amp: 0.5, attack: 0, sustain: 0, release: 0.15
      synth :noise, amp: 0.12, attack: 0, sustain: 0, release: 0.03, cutoff: 95
      bronze_ring 82.41, 0.45, 5.0
    end
  end
end
define :perf_dongson do
  use_bpm 72
  with_fx :reverb, room: 0.6, mix: 0.3 do
    3.times do
      play_hits :dongson_hit, MEL_DONGSON
    end
  end
end

perf_dongson
# notes_dongson
# note_dongson :C
