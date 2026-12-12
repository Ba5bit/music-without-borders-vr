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

MEL_EUNGGO = [
  [:C, 2], [:S, 1], [:S, 1], [:C, 2], [:r, 2], [:C, 1], [:S, 1], [:C, 2]
]

define :notes_eunggo do
  use_bpm 60
  [:C, :S].each do |h|
    eunggo_hit h
    sleep 2
  end
end
# Eunggo note: a large barrel drum hung in a frame, struck with a padded mallet: a soft thud, then a
# deep boom whose pitch sinks as the skin relaxes, with a second skin mode above it and a long ring
# in the hall. :C is a full stroke in the centre, :S a lighter stroke nearer the rim (higher, shorter).
define :note_eunggo do |h|
  use_bpm 60
  soft = (h == :S)
  a = soft ? 0.55 : 1.0
  b = hz_to_midi(soft ? 105 : 68)
  with_fx :reverb, room: 0.85, mix: 0.35 do
    with_fx :lpf, cutoff: 100 do
      synth :noise, amp: 0.2 * a, attack: 0, sustain: 0, release: 0.05, cutoff: 80
      sample :drum_heavy_kick, rate: soft ? 1.0 : 0.75, amp: 0.6 * a
      s1 = synth :sine, note: b + 4, amp: 0.9 * a, attack: 0.002, sustain: 0, release: soft ? 1.2 : 2.8, note_slide: 0.3
      s2 = synth :sine, note: b + 8.03 + 3, amp: 0.3 * a, attack: 0.002, sustain: 0, release: soft ? 0.6 : 1.3, note_slide: 0.3
      synth :bnoise, amp: 0.08 * a, attack: 0.005, sustain: 0, release: 0.5, cutoff: 70
      sleep 0.01
      control s1, note: b
      control s2, note: b + 8.03
    end
  end
end
define :perf_eunggo do
  use_bpm 50
  with_fx :reverb, room: 0.6, mix: 0.3 do
    3.times do
      play_hits :eunggo_hit, MEL_EUNGGO
    end
  end
end

perf_eunggo
# notes_eunggo
# note_eunggo :C
