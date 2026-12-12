# Music Without Borders — VR Museum (Meta Quest)

A small Unity VR museum about traditional music from three countries. A central hall holds the **Build a Band** stage,
and around it are three country rooms (Kazakhstan, Korea, Vietnam) and a foyer where you start.

| Room | Stage instrument | Other exhibits | Historic object |
| --- | --- | --- | --- |
| Kazakhstan (west, teal pad, harmony) | Dombra | Kobyz, sybyzgy | |
| Korea (north, red pad, rhythm) | Eunggo drum (lift it off its tiger frame) | Geomungo, haegeum | Divine Bell of King Seongdeok (pull the log) |
| Vietnam (east, violet pad, melody) | Đàn bầu | Đàn tranh, đàn nguyệt, đàn nhị | Đông Sơn bronze drum (strike the star) |

Each room also has a **story screen**: a slideshow with photos about that country's music.

## Team setup: from GitHub to the Quest

Everything is in the repository, including the finished scene, the light bake and all sounds, so you don't need to build
or bake anything first.

### 1. Download and open (about 270 MB, plus the Unity install)

1. Install [Git LFS](https://git-lfs.com) and **Unity 6000.3.23f1** through Unity Hub. Tick **Android Build Support** with
   **OpenJDK** and **Android SDK & NDK Tools**. Another 6000.3 version works too, but then don't commit the files it upgrades.
2. Clone the project. Don't use GitHub's "Download ZIP": it leaves out the models, pictures and sounds.
   ```bash
   git lfs install
   git clone https://github.com/Ba5bit/music-without-borders-vr.git
   ```
3. Unity Hub → **Add → Add project from disk** → pick the folder. The first opening takes several minutes.
4. Open `Assets/MusicWithoutBorders/Scenes/Museum.unity`. Unity may show an empty scene at first; that is normal.

If models, pictures or sounds are missing, LFS was not installed when you cloned: run `git lfs install`, then `git lfs pull`.

You don't need the **Music Without Borders** menu items 2 to 5. Items *4 / 4b* rebuild the scene from the scripts and
replace any hand edits.

### 2. Try it without a headset

Press **Play**. The keyboard simulator is on by default.

| Key | What it does |
| --- | --- |
| W A S D | walk |
| Hold right mouse button | look around |
| Left click | play a note, press a button |
| Hold G | pick up; let go to drop |
| Tab | switch which controller the mouse moves (`[` left, `]` right, `H` the head) |
| B | to-do list |
| F1 | the simulator's own key list |

The simulator moves one controller at a time, so only one hand follows the mouse. On a real Quest both hands move.

### 3. Try it on a Quest

Turn on **developer mode** once: Meta Horizon phone app → your headset → Developer mode (Meta asks for a free developer account).

**A. Through the PC (quick test, Windows only).**
1. In Unity: **Music Without Borders → 7. Play without a headset (simulator on-off)**, so the Console says *Simulator OFF*.
   **This matters: while the simulator is on, it disconnects the real headset.** Don't commit this setting.
2. Install Meta's PC Link app. In its settings, under **General**, set it as the active **OpenXR Runtime**.
3. Connect the Quest by USB (Link) or Wi-Fi (Air Link) and start Link in the headset.
4. Press **Play** in Unity.

**B. Installed on the headset (the real thing).**
1. Connect the Quest by USB and accept **Allow USB debugging** inside the headset.
2. **File → Build Profiles → Android → Switch Platform**, pick your Quest under **Run Device**, then **Build And Run**.
   The first build is slow.
3. Later, find it in the headset's library under **Unknown Sources**.

### 4. Quest controls

| Button | What it does |
| --- | --- |
| Left stick | walk |
| Right stick forward, then let go | teleport |
| Right stick left / right | turn 45° |
| Right stick back | turn around |
| Trigger (either hand) | play the note you point at; hold and sweep to strum; strike the bell or drum; press buttons on cards and screens |
| Grip (either hand), hold | pick up an instrument; let go over its stage pad to place it |
| Trigger while holding an instrument | play the next note |
| Touch a string or drum head with the controller | play it (harder hit = louder) |
| Left Y | to-do list |
| Right A | jump (came with the starter rig) |
| Look at an instrument for about a second | open its description card |

X, B and the menu button do nothing; the Meta button is the headset's own. Hand tracking isn't supported, so use the controllers.

## What the visitor does

- **Description cards.** Look at an exhibit and a card opens beside it with its story, its notes to tap and a player for
  a real performance (play / pause, stop, from the start). Closing the card with × or walking away stops the music;
  only looking away keeps it playing.
- **Playing.** Every instrument plays its own real notes, and the card lists their names.
- **Build a Band.** Carry the dombra, eunggo drum and đàn bầu to their coloured pads on the stage. Each one adds its part
  of the band (harmony, rhythm, melody). With all three, the finale starts. The stage desk can pause, restart and mute.
- **To-do list.** A music passport with six tasks and a stamp per country, including watching the three story screens.

## Sounds

All sounds are in `Assets/MusicWithoutBorders/Resources/Sounds/<exhibit>/`:
`perf.wav` is the performance and `note0.wav`, `note1.wav`… are the single notes. The stage band is in `Sounds/Stems/`
(three loops of 8 bars at 90 BPM: rhythm, harmony, melody). The game loads them by folder name, so to change a sound,
replace the WAV (48 kHz) and keep the name.

- **Performances** are real recordings, used for an educational, non-commercial university project.
- **Notes** are cut from real recordings for the dombra, kobyz, sybyzgy, geomungo, haegeum, đàn bầu, đàn nhị and the
  Divine Bell. The others (eunggo, đàn tranh, đàn nguyệt, Đông Sơn drum) are made in Sonic Pi.
- **Stage band**: harmony and melody are built from the real dombra and đàn bầu notes; the rhythm is made in Sonic Pi.

Every source and its licence is listed in `Resources/Sounds/CREDITS.md`. The photos on the story screens are credited in
`Docs/PHOTO_CREDITS.md`. Keep both lists if you change a file.

The tools that made the sounds are in `Tools/` (Unity ignores this folder): `Tools/SonicPi` for the Sonic Pi notes
and `Tools/RealNotes` for cutting notes out of recordings. Each has its own README.

## How it's put together

```
Assets/MusicWithoutBorders/
  Models/        Hall_Stage_Foyer.fbx and the three room FBX files, with their textures
  Prefabs/       one prefab per room → each person edits only their own room prefab
  Scenes/        Museum.unity and its light bake
  Resources/     exhibits.json (all card text: edit this, no scene changes needed), Stories/ (story screens),
                 Sounds/ (all audio), mwb_lights.json
  Generated/     meshes and materials made by the editor scripts (committed, so a fresh clone works)
  Textures/      room textures and pictures
  Scripts/       Runtime (everything the visitor does), Editor (the Music Without Borders menu), Bootstrap (package installer)
Docs/            photo credits
Tools/           sound-making scripts (not part of the game)
```

Scale is real-world: 1 unit = 1 m. Hall centre is the origin; Korea north, Kazakhstan west, Vietnam east,
foyer south (the player starts in the foyer).

| Feature | Built from |
| --- | --- |
| Moving | XRI Starter rig: walk (left stick), teleport (right stick forward) + snap turn. Floors, carpets and the stage are Teleportation Areas; furniture blocks the ray. |
| Stage instruments | `XRGrabInteractable` + `HeroInstrument` (dropped somewhere else → falls, returns to its plinth after 10 s) + `MuseumInstrument` (pad id) |
| Other exhibits | `XRGrabInteractable` + `InspectReturn` (glides back to its stand when released) |
| Strings / drum heads | trigger colliders on separate mesh parts + `TouchZone` → note + vibration, louder when you hit harder |
| Historic objects | `XRSimpleInteractable` + `StrikeInteractable` (the bell log swings back and hits the bell) |
| Stage pads | `PadSocket` (an `XRSocketInteractor` that only accepts its own instrument; the ring blinks for a wrong one) |
| Build a Band | `StageBand`: 3 looping stems started with `PlayScheduled` on one clock, faded in per pad; all 3 → finale |
| Description cards | `GazeInfo` |
| Sound | `ExhibitAudio` on each exhibit (3D sound from the object); note names and pitches in `InstrumentSounds.cs` |
| Playing | `InstrumentPlayer`: point and pull the trigger; hold and sweep to strum |
| Button prompts | `Prompts` + `PromptSpot`: what to press, shown only near an exhibit, pad, story screen or the stage desk |
| To-do list | `MuseumQuest` |
| Story screens | `StoryKiosk`: texts in `Resources/Stories/stories.json`, photos next to it |
| Stage desk | `StageConsole` |
| Look of the rooms | Editor scripts `MWBDecor*` and `MWBLighting`. *4b. Rebuild Museum Scene* runs them all; hand edits in the scene are replaced by a rebuild, so put lasting changes in the scripts |

The instrument models are the team's downloads (Korea Heritage Service on Sketchfab, CC BY, and others), reduced for the
Quest and built into the room FBX files. The Blender source files that made those FBX files are no longer in the
repository; they are in its history (before December 13, 2026) if anyone needs them again.

Performance budget (Quest 3): about 240k triangles for the whole museum, about 100k for the biggest room, textures ≤2k.

## Working together

- One person per room: edit **only your room prefab** (`Prefabs/Room_<Country>.prefab`) and commit it; avoid editing
  `Museum.unity` at the same time as someone else (scenes don't merge well). Pull before you start, commit small, push often.
- Unity is set to **Force Text** serialization and **Visible Meta Files**. Always commit the `.meta` file together with its asset.
- Optional for nicer merges: add to your git config
  `[merge "unityyamlmerge"] driver = '<Unity install>/Editor/Data/Tools/UnityYAMLMerge.exe' merge -p %O %B %A %A`.

**Not tested on a real headset yet.** Check first: comfort and frame rate, reading distance of cards, teleport, picking up
and placing all three stage instruments, left Y, vibration.
