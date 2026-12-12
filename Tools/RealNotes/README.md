# Real circle notes cut from recordings

The dombra, kobyz, sybyzgy and dan nhi circle notes are single notes cut from real recordings
(see Assets/MusicWithoutBorders/Resources/Sounds/CREDITS.md). Needs `pip install librosa soundfile`.

1. `scan.py recording.mp3 pluck|bow out.json` finds note onsets and the pitch of each (librosa pyin).
2. `cut_*.py <folder with the mp3s> <Resources/Sounds>` cuts the chosen notes (start time, measured pitch)
   and tunes each to its circle note by resampling. The PLAN table in each file lists the picks.
3. `polish.py <folder with the cut notes> <Resources/Sounds>` removes rumble, evens out the loudness and,
   for bowed and blown notes, holds the note to 1.8 s with pitch-synchronous grains from its steady middle.

The mp3 file names in the scripts are the project library downloads; point them at your own copies.
