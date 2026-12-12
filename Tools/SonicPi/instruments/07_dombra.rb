# Dombra (Kazakhstan): two nylon strings a fourth apart (D3 and G3), struck with the fingers (tokpe style).
# What makes it sound like a dombra, and how each part is coded:
#  1. Every stroke hits BOTH strings: the melody note plus the other string ringing open (dombra_hit).
#  2. Down strokes hit the low string first, up strokes the high one first, a few ms apart (time_warp).
#     Up strokes are lighter and brighter.
#  3. Nylon is soft: :pluck with a fairly high coef (duller) and a short release; no metallic ring.
#  4. The wooden body: a tiny low "knock" on down strokes, the fingernail: a very short noise click.
#  5. The body resonances: band_eq boosts near 260 Hz (air) and 1.1 kHz (top), lpf removes synth fizz.
#  6. Galloping rhythm: long-short-short, accents on the beat, small random timing and loudness.

DOMBRA_LOW = :d3   # lower string
DOMBRA_HIGH = :g3  # upper string

define :dombra_string do |n, vel, bright|
  synth :pluck, note: n, amp: 0.75 * vel, coef: bright ? 0.28 : 0.4, noise_amp: 0.8,
    release: rt(0.85), pan: rrand(-0.1, 0.1)
end

# one tokpe stroke: melody note n, with the other string open
define :dombra_hit do |n, vel = 1.0, up = false, both = true|
  vel = vel * rrand(0.85, 1.0)
  pair = if !both then [n]
         elsif note(n) >= note(DOMBRA_HIGH) then [DOMBRA_LOW, n]   # melody on the upper string, low string open
         else [n, DOMBRA_HIGH] end                                # melody on the lower string, upper string open
  pair = pair.reverse if up
  pair.each_with_index do |m, i|
    a = (i == 0 || !both) ? 1.0 : 0.7                             # the drone string a little softer
    time_warp rt(0.011 * i) do
      dombra_string m, vel * a * (up ? 0.7 : 1.0), up
    end
  end
  synth :noise, amp: 0.05 * vel, attack: 0, sustain: 0, release: rt(0.012), cutoff: 118   # fingernail
  synth :sine, note: :d2, amp: 0.22 * vel, attack: 0, sustain: 0, release: rt(0.07) unless up   # wooden body knock
end

# plays [note, beats] events as strokes: on the beat = down, between beats = up
define :dombra_play do |ev|
  pos = 0.0
  ev.each do |e|
    n, b = e[0], e[1]
    unless n == :r
      up = (pos % 0.5) != 0
      accent = (pos % 2) == 0 ? 1.0 : 0.85
      time_warp rrand(0, 0.008) do
        dombra_hit n, accent, up
      end
    end
    sleep b
    pos += b
  end
end

MEL_DOMBRA = [
  [:a3, 0.5], [:a3, 0.25], [:a3, 0.25], [:c4, 0.5], [:a3, 0.5], [:g3, 0.5],
  [:g3, 0.25], [:g3, 0.25], [:a3, 1], [:d4, 0.5], [:d4, 0.25], [:c4, 0.25],
  [:a3, 0.5], [:g3, 0.5], [:f3, 0.5], [:f3, 0.25], [:g3, 0.25], [:a3, 1],
  [:a3, 0.5], [:a3, 0.25], [:a3, 0.25], [:c4, 0.5], [:d4, 0.5], [:f4, 0.5],
  [:d4, 0.25], [:c4, 0.25], [:a3, 1], [:g3, 0.5], [:f3, 0.25], [:g3, 0.25],
  [:a3, 0.5], [:g3, 0.5], [:f3, 0.5], [:d3, 0.25], [:d3, 0.25], [:d3, 1]
]
NOTES_DOMBRA = [:d3, :e3, :f3, :g3, :a3, :c4, :d4, :e4, :f4, :g4]

define :notes_dombra do
  use_bpm 60
  with_fx :reverb, room: 0.35, mix: 0.15 do
    with_fx :lpf, cutoff: 106 do
      with_fx :band_eq, freq: hz_to_midi(1100), res: 0.6, db: 3 do
        with_fx :band_eq, freq: hz_to_midi(258), res: 0.6, db: 5 do
        NOTES_DOMBRA.each do |n|
          dombra_hit n, 1.0, false, false
          sleep 3
        end
        end
      end
    end
  end
end
# one note for the note circles: a single string, no drone
define :note_dombra do |n|
  use_bpm 60
  use_random_seed 7
  with_fx :reverb, room: 0.35, mix: 0.15 do
    with_fx :lpf, cutoff: 106 do
      with_fx :band_eq, freq: hz_to_midi(1100), res: 0.6, db: 3 do
        with_fx :band_eq, freq: hz_to_midi(258), res: 0.6, db: 5 do
        dombra_hit n, 1.0, false, false
        end
      end
    end
  end
end
define :perf_dombra do
  use_bpm 150
  use_random_seed 1
  with_fx :reverb, room: 0.35, mix: 0.15 do
    with_fx :lpf, cutoff: 106 do
      with_fx :band_eq, freq: hz_to_midi(1100), res: 0.6, db: 3 do
        with_fx :band_eq, freq: hz_to_midi(258), res: 0.6, db: 5 do
        5.times do
          dombra_play MEL_DOMBRA
        end
        end
      end
    end
  end
end

perf_dombra
# notes_dombra
# note_dombra :a3
