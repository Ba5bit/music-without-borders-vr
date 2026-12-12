# The Korkyt Ata monument "sings" when the steppe wind blows through its organ-like tubes: each pipe
# speaks on its own when a gust catches it and fades out again, over a bed of wind noise whose
# colour rises and falls with the gusts.
define :wind do |secs|
  use_random_seed 21
  with_fx :reverb, room: 0.9, mix: 0.45 do
    with_fx :rlpf, cutoff: 70, res: 0.5, cutoff_slide: secs / 3.0 do |f|
      synth :bnoise, amp: 0.22, attack: secs / 3.0, sustain: secs / 3.0, release: secs / 3.0, cutoff: 90
      [:d2, :a2, :d3, :f3, :a3].each do |n|
        at = rrand(0, secs * 0.25)
        len = secs - at
        in_thread do
          sleep at
          synth :hollow, note: n, amp: 0.55, attack: len * 0.35, sustain: len * 0.25, release: len * 0.4
          synth :sine, note: n, amp: 0.08, attack: len * 0.4, sustain: len * 0.2, release: len * 0.4
        end
      end
      control f, cutoff: 95
      sleep secs / 3.0
      control f, cutoff: 78
      sleep secs * 2 / 3.0
    end
  end
end
define :perf_korkyt do
  use_bpm 60
  3.times do
    wind 12
  end
end

perf_korkyt
