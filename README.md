# Fade District (working title)

Mobile barbershop simulator. Current stage: **Phase 1, haircut prototype**.

## Play it on this PC
Run `Builds\Windows\FadeDistrict.exe`.

| Action | Mouse | Touch |
| --- | --- | --- |
| Cut | Left drag on the head | One finger on the head (cuts where you touch) |
| Turn | Left drag off the head, or right drag | One finger off the head |
| Zoom | Wheel | Pinch |
| Undo | Z or the button | Button |

## Home screen
**Continue** the man in the chair, **Career** (seven clients, starting with an easy buzz; 3 stars opens the next), **Practice** (buzz, low, mid or high fade with the barber calling each step), **Free cut** and **Settings**. **Menu, Home** brings it back.

## Cutting a mid skin fade
1. Guard 5 over the whole head.
2. Work down the sides and back, each line a little under a finger-width below the last: guard 3, 2, 1½, 1, then no guard with the lever open, half, and closed (bare skin).
3. Blend from the bottom line up: take the setting of the *shorter* side of a line, turn **Scoop** on, start just under the line and flick upwards through it.
4. Check with **Length map**: colours show true length, so steps you missed stand out.

## Targets and scoring
Tap the request at the top right (or **Menu**, **Next cut**) to cycle low, mid, high fade and free practice (a new target starts on a fresh head; Undo brings the old one back). Tap a reference picture to enlarge and spin it. **Guides** turns the coach on: one step at a time it picks the guard, draws that line in yellow with a label, colours the hair still to cut orange, and stops the clipper at the line. Arrows at the top step back and forward. **Score** judges length, blend and symmetry, and **Show mistakes** paints long red, short blue, right green. **Trimmer** cuts a narrow line to the skin for lineups.

## Customers and tools
**Menu, Next customer** seats one of five men, each with his own head, hair and usual cut. Customers blink and glance at the tool. After **Score**, **Before & After** shows how he walked in and how he leaves.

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
