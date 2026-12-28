# Interface audit against the art direction (2026-12-27)

Target: `FADE_DISTRICT_ART_DIRECTION.md`. Checked against the automated test pictures (Windows build, 1688x780).

## How the interface is built now
All in code: `PracticeUI.cs`, `.Home.cs`, `.Splash.cs`, `StationGraphics.cs` (about 1,000 lines). Flat colour
blocks, thin outlines, hand-drawn line icons. Good for speed; nothing textured.

| Gap | Now | Target |
| --- | --- | --- |
| Theme | Colours declared in `PracticeUI`; splash has its own gold and black | One shared theme file |
| Palette | Charcoal, cream, copper, burnt orange | Matte black, antique gold, chrome, deep red |
| Type | Whatever condensed face the phone has (Bahnschrift is Windows only, so the iPhone differs from the test pictures) | One bundled bold face, plus a script face for the logo |
| Buttons and panels | Flat rectangles, 1 px line | Gold metal frames, textured fill, press animation |
| Motion | Coach pop text, splash fade | Page slides, button press, counting numbers, star pops |

## Screen by screen
| Screen | Now | To reach the reference | Needs first |
| --- | --- | --- | --- |
| Title | Flat left panel over a floating head (neck cut-off visible) | Barbershop picture, logo, angled gold buttons | Background art without words |
| Haircut | Sound layout: coach bar, guard rail, tools, references | Gold frames, guard buttons with comb icons, step checklist, live accuracy ring | Accuracy ring needs a cheap live score |
| Score panel | **Bug:** covers the job text and the guard rail, text shows through | Framed card with stars | Nothing |
| Mission completed | Matches | Rewards box | Money and reputation |
| Career | A list of 7 appointments | Dashboard: barber, cash, debt, reputation, objectives | Money, reputation, objectives (M3) |
| Equipment store | None | As reference | Money (M3) |
| Shop upgrades | None | As reference | Money and a 3D shop (M5) |

## Will not match
The reference haircut picture has a photographed-looking head, curled styled hair and a tattooed hand. The 3D
heads and hair will not reach that; the frames and controls around them can.

## Order
1. Theme file and reusable parts (framed panel, gold button, press animation); restyle existing screens with no
   layout or gameplay change; fix the score panel overlap.
2. Title screen.
3. Haircut screen: guard buttons, checklist from the coach's steps, accuracy ring.
4. With M3 (money): career dashboard, then the store, then rewards on Mission Completed.
5. With M5: shop upgrades.

Each step: run `test.ps1`, look at the pictures, check frame time, then try on the phone.

## Assets (nothing to buy)
- Fonts: free open-licence faces such as Oswald and Yellowtail. They need a download, so ask first.
- Frames, buttons and icons: drawn by script in `ArtSource/`.
- Backgrounds: pictures the owner makes with ChatGPT, without words or buttons.
- Memory: full-screen pictures should load only while their screen is open (the splash is always loaded now).
