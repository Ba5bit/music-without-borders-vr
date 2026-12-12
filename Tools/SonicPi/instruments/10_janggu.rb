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

MEL_JANGGU = [
  [:B, 3], [:D, 2], [:D, 1], [:K, 3], [:D, 2], [:K, 1], [:B, 3], [:D, 2],
  [:D, 1], [:K, 2], [:R, 1], [:D, 3], [:B, 3], [:D, 2], [:D, 1], [:K, 3],
  [:D, 2], [:K, 1], [:B, 3], [:R, 1], [:D, 1], [:D, 1], [:B, 3], [:r, 3]
]

define :notes_janggu do
  use_bpm 60
  [:K, :D, :B, :R].each do |h|
    jg_hit h
    sleep 2
  end
end
define :note_janggu do |h|
  jg_hit h
end
define :perf_janggu do
  use_bpm 240
  with_fx :reverb, room: 0.6, mix: 0.3 do
    3.times do
      play_hits :jg_hit, MEL_JANGGU
    end
  end
end

perf_janggu
# notes_janggu
# note_janggu :K
