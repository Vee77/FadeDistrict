# Fade District (working title)

Mobile barbershop simulator. Current stage: **Phase 1, haircut prototype**.

## Play it on this PC
Run `Builds\Windows\FadeDistrict.exe`.

| Action | Mouse | Touch |
| --- | --- | --- |
| Cut | Left drag on the head | One finger on the head (blade sits above the finger) |
| Turn | Left drag off the head, or right drag | One finger off the head |
| Zoom | Wheel | Pinch |
| Undo | Z or the button | Button |

## Cutting a mid fade
1. Guard 5 over the whole head.
2. Guard 2 up to just above the temples, then guard 1 lower, guard ½ lower again, then `0` along the bottom. Each line sits a finger-width under the last.
3. Blend: take the setting of the *shorter* side of a line, turn **Scoop** on, start just under the line and flick upwards through it. Work from the bottom line up.
4. Check with **Length map**: colours show true length, so steps you missed stand out.

## Build and test
```
powershell -ExecutionPolicy Bypass -File test.ps1
```
Builds the Windows app, cuts a mid fade automatically, simulates touch and mouse, and writes screenshots and `report.txt` to `TestOutput\`.

Rebuild the head (only after editing `ArtSource/make_head.py`; needs Blender with the MPFB add-on):
```
blender -b -P ArtSource/make_head.py
```

## Documents
[Architecture](docs/ARCHITECTURE.md) · [How the hair works](docs/HAIR_SIMULATION.md) · [Roadmap and iPhone builds](docs/ROADMAP.md) · [Assets](docs/ASSETS.md) · [Decisions and work log](docs/LOG.md) · [Brief](docs/BRIEF.md)
