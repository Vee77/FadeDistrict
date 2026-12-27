# Architecture

## Layers

The haircut is **data**. Everything else either edits it or draws it.

```
 Input (mouse / touch)  ->  Tools (clipper, later trimmer, scissors)
                                   |  stamps in 3D
                                   v
                          HairField  (length + density maps, undo)
                                   |  dirty rows uploaded to the GPU
                                   v
                Strand renderer  +  Scalp shader      Scoring (later)
```

## Folders (`Unity/Assets/FadeDistrict`)

| Folder | Contents |
| --- | --- |
| `Scripts/Hair` | `ScalpMap` (head to 2D mapping), `HairField` (length data, cutting, undo), `HairRenderer` (strands) |
| `Scripts/Tools` | `ClipperSettings` (guards, lever), `ClipperTool` (stroke to stamps) |
| `Scripts/App` | bootstrap, camera orbit, input gestures, feedback (sound, falling hair) |
| `Scripts/UI` | practice interface |
| `Scripts/Diagnostics` | performance overlay, automated fade test |
| `Shaders` | skin/scalp, hair strands |
| `Art/Head` | head mesh and textures exported from `ArtSource` |
| `Editor` | scene setup and command-line builds |

`ArtSource/` holds the Blender scripts that generate the art, so every asset can be rebuilt.

## Rules

1. `HairField` knows nothing about rendering, input or UI. It can be unit tested and saved to disk.
2. A tool never writes a length longer than what is there.
3. Nothing changes the haircut except a tool the player is holding, Undo and Reset. No auto-correction.
4. Hair quality settings (strand count, segments) change the picture only, never the haircut data.

## Later phases

- **Heads:** each head is a mesh + scalp mapping + hairline mask. The field and tools do not change.
- **Tools:** each new tool is a new stamp rule (T-blade writes length near zero in a narrow footprint; scissors cut by distance from the root along a finger-held section).
- **Long styles** (mullet, pompadour, afro): guide strands with clumping, or hair cards, driven by the same length field. See `HAIR_SIMULATION.md`.
- **Scoring:** compare the player's length map with a target length map, with tolerance bands, measured per region (hairline, weight line, blend gradient, left/right symmetry).
- **Career, shop, monetisation:** separate modules that only read results. Not started.
