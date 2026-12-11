# Music Without Borders — VR Museum (Meta Quest)

A small Unity VR museum: a central hall with the **Build a Band** stage, three cultural rooms
(Kazakhstan, Korea, Vietnam) with 4 exhibits each, and a foyer. Plan: `Docs/Music Without Borders — VR Museum Final Plan.pdf`.

| Room | Hero (goes to the stage) | Exhibits | Historic sound object |
| --- | --- | --- | --- |
| Kazakhstan (west, teal pad, harmony) | Dombra | Kobyz, Sybyzgy | |
| Korea (north, red pad, rhythm) | **Eunggo** drum (lift it off its tiger frame) | **Geomungo**, **Haegeum** | Divine Bell of King Seongdeok (pull the log) |
| Vietnam (east, violet pad, melody) | Đàn bầu | Đàn tranh, Đàn nguyệt, Đàn nhị | Đông Sơn bronze drum (strike the star) |

## What you need

- **Unity 6 LTS** (any 6000.x LTS) installed through Unity Hub **with Android Build Support** (tick OpenJDK and Android SDK & NDK).
- Git with **Git LFS** (`git lfs install` once per computer). Models, textures, audio and the .blend are stored in LFS.
- A Meta Quest 2/3/3S in developer mode, or Quest Link / Air Link for testing in the editor.

## First time: clone and open

```bash
git lfs install
git clone https://github.com/Ba5bit/music-without-borders-vr.git
```

1. Unity Hub → **Add → Add project from disk** → pick the cloned folder → open with your Unity 6 LTS editor
   (if Hub asks for a version, choose your Unity 6 LTS).
2. A dialog asks to install the XR packages → **Install**. If Unity asks to enable the new Input System and restart → **Yes**.
3. Run the menu items in order (top menu **Music Without Borders**):
   1. *Install XR packages* (only if you skipped the dialog)
   2. *Import XR Starter Assets* (XR Origin rig with teleport + snap turn, from the XR Interaction Toolkit)
   3. *Configure for Meta Quest* (Android, IL2CPP ARM64, Vulkan, Linear, ASTC, OpenXR + Meta Quest feature + Touch controller profiles, URP tuned for Quest).
      Then open **Edit → Project Settings → XR Plug-in Management → Project Validation** and press **Fix All**.
   4. *Build Museum Scene* → creates `Assets/MusicWithoutBorders/Scenes/Museum.unity` and the room prefabs.
   5. *Bake Lighting for Quest* (optional, before the final build; makes the headset faster).
4. Test: **Play** with Quest Link, or **File → Build And Run** with the headset plugged in over USB.

After step 3–4 commit the generated `ProjectSettings/`, `Packages/`, `Assets/XR/`, scene and prefabs so teammates don't have to repeat it.

## How it's put together

```
Assets/MusicWithoutBorders/
  Models/        Hall_Stage_Foyer.fbx, Room_Kazakhstan.fbx, Room_Korea.fbx, Room_Vietnam.fbx (export from Blender/)
  Prefabs/       one prefab per room (made by step 4) → each person edits only their own room prefab
  Scenes/        Museum.unity
  Resources/     exhibits.json (all panel text: edit this, no scene changes needed), mwb_lights.json
  Textures/      Kazakh ornament textures (tus kiiz, syrmak rug, frieze) + Ornaments/ decals (white on transparent)
  Audio/         Stems/, Samples/, Performances/, Ambient/  ← put WAVs here
  Scripts/       Runtime (interactions), Editor (setup menu), Bootstrap (package installer)
Blender/         museum.blend + the Python that builds and exports it, renders, full GLB preview
Docs/            final plan
```

Scale is real-world: 1 unit = 1 m. All four FBX files import at the museum position, so they line up at (0,0,0).
Hall centre is the origin; Korea north, Kazakhstan west, Vietnam east, foyer south (player spawns in the foyer).

### Interactions (all from the plan)

| Feature | Built from |
| --- | --- |
| Moving | XRI Starter rig: teleport (right stick forward) + snap turn. Floors, carpets and the stage are Teleportation Areas; furniture blocks the ray. |
| Hero instruments | `XRGrabInteractable` + `HeroInstrument` (dropped somewhere else → falls, returns to its plinth after 10 s) + `MuseumInstrument` (pad id) |
| Side exhibits ("inspect") | `XRGrabInteractable` + `InspectReturn` (glides back to its vitrine when released) |
| Strings / drum heads | trigger colliders on the separate mesh parts + `TouchZone` → note + haptic pulse, louder when you hit harder |
| Historic objects | `XRSimpleInteractable` + `StrikeInteractable` (the bell log swings back and hits the bell) |
| Stage pads | `PadSocket` (an `XRSocketInteractor` that only accepts its own instrument; the ring blinks for a wrong one) |
| Build a Band | `StageBand`: 3 looping stems started with `PlayScheduled` on one clock, faded in per pad; all 3 → finale banner + "cousins" panel + hall lights rise |
| Info cards | `GazeInfo`: look at an exhibit for a moment → a card opens beside it with its story and a music player (play / pause, stop, from the start) |
| Playing | `InstrumentPlayer`: point along an instrument and pull the trigger (left click on desktop) → D E F# A B D'; hold and sweep to strum; bell and drum are struck |
| Button prompts | `Prompts` + `PromptSpot`: what to press, shown only near an exhibit, pad, story screen or the stage desk |
| To-do list | `MuseumQuest`: music passport with six tasks and a stamp per country (left **Y**, or **B** on desktop) |
| Story screens | `StoryKiosk`: one slideshow per country. Texts in `Resources/Stories/stories.json`, real photos next to it (made by `Blender/scripts/make_story_photos.py`; credits and sources in `Docs/PHOTO_CREDITS.md`) |
| Stage desk | `StageConsole`: play / pause / restart the band, mute an instrument or send it home |
| Look of the rooms | Editor scripts `MWBDecor*` (objects, ceilings, textures) and `MWBLighting` (lights, reflection probes, light bake). *4b. Rebuild Museum Scene* runs them all; hand edits in the scene are replaced by a rebuild, so put lasting changes in the scripts |
| Sound | `ExhibitAudio` on each exhibit (3D audio from the object) |

**Placeholder audio:** until real recordings exist, every exhibit and the stage use synthesised sounds in D major
pentatonic at 90 BPM (`ProceduralAudio.cs`), so the whole experience already works.
To use real audio, select the exhibit (e.g. `KZ_Dombra`) and drop clips into **ExhibitAudio → Sample / Performance / Note Clip**;
for the stage select `Hall` → **StageBand → Parts → Stem** (3 WAVs, 48 kHz, same length, 8 bars at 90 BPM: KR rhythm, KZ harmony, VN melody).

## Instrument models

The team's downloaded models are in the rooms: dombra and kobyz (Kazakhstan); eunggo, geomungo, haegeum
(Korea Heritage Service, Sketchfab, CC BY); đàn bầu, đàn tranh, đàn nguyệt, đàn nhị and the Đông Sơn drum (Vietnam).
The sybyzgy, Korkyt Ata model and the Divine Bell are still block-outs.

`Blender/models/*.glb` are Quest-ready copies made by `Blender/scripts/optimize_models.py` from the original downloads
(one mesh per instrument, 2K-16K triangles, 2K textures for the stage instruments and 1K for the rest; the eunggo drum is split off its frame so it
can be carried to the stage). The original downloads are not in git (too big); keep them in the shared drive. To update one:

```bash
cd Blender/scripts
python3 optimize_models.py -- "<folder that has 'All 3d models' and 'Vietnam Instuments'>" ../models KR_Haegeum
python3 build.py -- ../museum.blend   # then export as below
```

Strings, drum heads and the bronze drum's star stay as invisible block-out parts under each model: they are the
touch-to-play volumes. To swap a model by hand in Unity instead, select the exhibit in the Hierarchy and the model in the Project
window and use **Music Without Borders → Swap Placeholder With Model**.

## Kazakhstan room: ornaments

The ornament sheet (`Blender/textures/source/kazakh_ornament_sheet.png`) was traced into vector outlines
(`Blender/ornaments/motifs.json`, made by `scripts/ornaments.py`) and built as real 3D cast-gold ornaments on the yurt:
a big motif over the carved door with smaller knots down both door posts, a ring of shenber knots where the roof poles meet the
lattice, cast rosettes on the two chests, four motifs around the dombra plinth, and four pendants with red tassels hanging
from the shanyrak. Change sizes and positions in `kazakh_ornaments()` in `Blender/scripts/rooms.py`.

## Changing the 3D layout

Everything in `Blender/museum.blend` is generated by `Blender/scripts`:

```bash
pip install bpy scikit-image   # Blender as a Python module (Python 3.13 for bpy 5.x)
cd Blender/scripts
python3 build.py -- ../museum.blend
python3 export.py -- ../museum.blend ../../Assets/MusicWithoutBorders/Models
mv ../../Assets/MusicWithoutBorders/Models/lights.json ../../Assets/MusicWithoutBorders/Resources/mwb_lights.json
mv ../../Assets/MusicWithoutBorders/Models/VR_Museum_full.glb ../
```

Then in Unity run **4. Build Museum Scene → Rebuild prefabs**. Naming rule from the plan: `Country_Object_Part`
(e.g. `KR_Eunggo_Drum_HeadL`); keep interactive parts as separate meshes. 3D text is not exported (panel text is live UI).
Light positions travel as `LIGHT_<name>` / `LIGHTAIM_<name>` empties plus `mwb_lights.json`.

Performance budget (Quest 3): about 240k triangles for the whole museum, about 100k for the biggest room (budget 300k per view), textures ≤2k.

## Working together

- One person per room: edit **only your room prefab** (`Prefabs/Room_<Country>.prefab`) and commit it; avoid editing `Museum.unity`
  at the same time as someone else (scenes don't merge well). Pull before you start, commit small, push often.
- Branches: `main` always opens and plays. Work on `room/korea`, `room/vietnam`, `stage/music`… and open a pull request.
- Unity is set to **Force Text** serialization and **Visible Meta Files**. Always commit the `.meta` file together with its asset.
- Optional for nicer merges: add to your git config
  `[merge "unityyamlmerge"] driver = '<Unity install>/Editor/Data/Tools/UnityYAMLMerge.exe' merge -p %O %B %A %A`.
