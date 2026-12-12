define :wind do |secs|
  with_fx :reverb, room: 0.8, mix: 0.4 do
    with_fx :rlpf, cutoff: 70, res: 0.6, cutoff_slide: secs / 3.0 do |f|
      [:d2, :a2, :d3, :f3, :a3].each do |n|
        synth :hollow, note: n, amp: 0.6, attack: secs / 3.0, sustain: secs / 3.0, release: secs / 3.0
      end
      synth :bnoise, amp: 0.2, attack: secs / 3.0, sustain: secs / 3.0, release: secs / 3.0, cutoff: 90
      control f, cutoff: 95
      sleep secs / 3.0
      control f, cutoff: 75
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
