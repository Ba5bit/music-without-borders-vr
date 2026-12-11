# Music Without Borders — development status

Updated 11 December 2026. Target: Meta Quest 3 / 3S standalone.

## Current source of truth

Use this Unity project and its `Blender/scripts`, rather than the older sibling
`VR_Museum_3D_Kit`. The December 4 PDF describes the earlier instrument selection.
The current README and exhibit JSON describe the newer selection:

| Room | Stage instrument | Other exhibits |
| --- | --- | --- |
| Kazakhstan | Dombra — harmony | Kobyz, sybyzgy, Korkyt Ata memorial |
| Korea | Eunggo drum — rhythm | Geomungo, haegeum, Divine Bell |
| Vietnam | Dan bau — melody | Dan tranh, dan nguyet, dan nhi, Dong Son drum |

The Vietnam room therefore exceeds the PDF's four-exhibit template. Keep this
intentional content difference visible when preparing the presentation.

## Repairs completed

- Split MuseumInstrument, HeroInstrument, InspectReturn, StrikeInteractable,
  PadSocket and HandToucher into correctly named Unity script assets. Repaired
  serialized component references and rebuilt the museum.
- Fixed extensionless packed-image filenames in Blender's FBX export. Exported
  44 JPG textures and restored 31 textured material slots across the four FBXs.
- Resolved per-object material overrides on shared ornament meshes before FBX
  export. The export no longer reports invalid ornament material indices.
- Kept existing prefab GUIDs during rebuilds; removed the automatic deletion of
  extracted materials. This avoids breaking references in other scenes.
- Added `Music Without Borders > 6. Validate Museum`, which writes a diagnostic
  report to `Temp/MWB_Diagnostics/audit.txt`.

## Verification performed

- Unity 6000.3.23f1 compiled and rebuilt the scene without the previous prefab
  data-layout warnings.
- Loaded scene: zero missing scripts, meshes, material slots or non-URP mesh shaders.
- Three hero instruments, three stage sockets and two controller touch components
  are present. Room bounds remain upright at the intended museum locations.
- Play Mode startup and exit completed without Console errors or warnings.
- No headset interaction, Android build, or on-device performance test has been
  completed. Startup alone does not verify grabbing, teleportation or socket feel.

The installed Blender is 5.2.1; the source file was saved by 5.3. The source blend
was not resaved. Unity room bounds and material references were checked after
export; review detailed geometry in the headset before final delivery.

## Next development milestones

1. **Headset interaction pass:** build to Quest; check foyer height, teleport and
   snap turn; grab each hero, drop and wait for its return; inspect side exhibits;
   touch strings/drum heads; test wrong and correct stage sockets and all-three finale.
2. **Readable museum content:** check native-script font coverage on Android,
   panel orientation, size, contrast and ray/poke buttons at normal viewing distance.
   Current panels use legacy Unity UI Text, despite the earlier TMP plan.
3. **Music and sound:** replace procedural placeholders with credited recordings,
   matched-length 90 BPM stems, and subtle room ambience. Test quick placement and
   removal of instruments for smooth fades and uninterrupted sync.
4. **Quest performance:** bake room lighting, verify moving instruments remain lit,
   profile draw calls and GPU time on device, and optimize meshes/material batches
   to meet the plan's 72 FPS goal. Do not treat desktop FPS as a Quest measurement.
5. **Presentation polish:** refine the sybyzgy, memorial and bell block-outs;
   verify model/audio credits; run a visitor playtest and capture the walkthrough.

## Re-exporting safely

Export into a temporary directory first using `Blender/scripts/export.py`.
Copy the four FBXs **and the generated Textures directory** to
`Assets/MusicWithoutBorders/Models`, retaining existing `.meta` files. Copy updated
light data to Resources only when lighting changes. Then rebuild room prefabs and
run Validate Museum. A rebuild replaces manual room-prefab edits, so preserve those
before rebuilding. Keep the scene, prefabs, scripts and `.meta` files together in Git.

Pre-repair source, scene, prefab and model copies from this session are under
`Temp/MWB_Repair_Backup`; this is temporary recovery data, not a durable backup.
