# Instrument sounds from the Sonic Pi scripts

`render_all.rb` plays every instrument's performance, each note of its note circles and the three
Build a Band loops, one after another at fixed times (about 18 minutes). It is built from the
per-instrument Sonic Pi scripts. `cut_take.py` cuts that one recording into clips, and the game picks them up.

## Record (once)

1. Install Sonic Pi (free) from https://sonic-pi.net and open it.
2. In an empty buffer, type this one line (use your real path, with forward slashes):
   `run_file "C:/Users/progr/Desktop/music-no-borders/MusicWithoutBorders_Unity/Tools/SonicPi/render_all.rb"`
3. Press **Rec**, then **Run**. Leave the PC alone; the log shows each clip's name as it plays.
4. When the log says `DONE - stop the recording now`, press **Rec** again and save the WAV.

## Cut and use

```
pip install numpy scipy
python Tools/SonicPi/cut_take.py "C:/path/to/the/recording.wav"
```

It checks the start and end beeps (so a recording that was stopped early is caught) and writes
`Assets/MusicWithoutBorders/Resources/Sounds/<exhibit>/perf.wav, note0.wav ...` and `Sounds/Stems/*.wav`.
Switch to Unity and press Play: the instruments, panel buttons and stage use the recordings.
Without them everything still plays the synthesised placeholder sounds.

Each instrument plays its own country's scale: Kazakhstan D F G A C, Korea C D E G A, Vietnam D E G A B
(`Scripts/Runtime/InstrumentSounds.cs`). The Divine Bell has no script and keeps its synthesised sound.

## Changing a sound

The instrument scripts live in `instruments/` (one file per instrument; each runs on its own in Sonic Pi,
playing its performance). Edit one, listen to it in Sonic Pi, then make a short take of only what changed:

```
python Tools/SonicPi/make_render.py KZ_Dombra KZ_Kobyz KZ_Sybyzgy harmony
```

That writes `render_part.rb` (record it the same way, with `render_part.rb` in the `run_file` line) and
`render_part_manifest.json`. Cut it with
`python Tools/SonicPi/cut_take.py "C:/path/to/part.wav" Tools/SonicPi/render_part_manifest.json`;
only those clips are replaced. Names are the exhibit names (KZ_Dombra, VN_DanBau ...) and the stage stems
(rhythm, harmony, melody). With no names it rebuilds the full `render_all.rb`.
