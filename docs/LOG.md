# Decisions and work log

## Decisions
| Date | Decision | Reason |
| --- | --- | --- |
| 2026-12-27 | Unity 6000.7.1f1 with URP 17 (already installed) | Matches the brief; no new install. |
| 2026-12-27 | MPFB / MakeHuman CC0 head | Free for commercial use, on disk, rebuildable by script. |
| 2026-12-27 | Length map in a single top-down scalp projection is the source of truth | No seams, independent of render quality, easy to save and score. |
| 2026-12-27 | Cut tests run in 3D, not in map space | No stretching near neck and ears. |
| 2026-12-27 | GPU strands reading a structured buffer, plus scalp shading | Cutting costs a partial buffer upload; no mesh rebuilds. |
| 2026-12-27 | Own small shaders for skin, hair and everything else | Predictable mobile cost; key light from URP, fill and rim as constants. |
| 2026-12-27 | Scoop is a toggle whose effect grows with upward travel | Blending stays the player's skill; nothing auto-corrects. |

## Work log
### 2026-12-27
- Environment check: Unity 6000.7.1f1 (Windows and WebGL support only), Blender 5.3 with MPFB, Ryzen 5 5600, RX 7800 XT, 32 GB.
- Project, Git (with LFS), design documents.
- Head export, length field, undo, strand and scalp rendering, clipper with 11 guards and 3 lever positions, scoop, precision, mouse and touch gestures, practice interface, synthesised clipper sound, falling hair, iOS haptic hook, performance overlay.
- Automated test: scripted mid fade, cutting-rule checks, simulated touch and mouse.
- Bug fixed: triangles under the chin unwrapped across the whole map and removed hair from the crown.

- Refinement against real fade photos (`REFERENCES.md`): darker hair, fade tone now follows length evenly as the eye sees it, smoother scalp skin, locks on longer hair, soft strand edges, length map on a scale that separates short steps.

- Haircut targets (low, mid, high fade) with a rendered reference card, guide lines, scoring on the result only with 5 mm leeway, mistake view, and a T-blade trimmer.
- Second brief received (art identity, authenticity, monetization): `ART_DIRECTION.md`. Monetization is policy only.

- Station interface replaces the rounded-panel one; menu and left-handed layout covered by tests.

### Overnight 2026-12-27 to 28
- Original clipper (lever, comb guard that deepens with size) and T-blade trimmer modelled in code after looking at reference photos; no brand shapes or logos.
- Motor, blade, hair-crackle and lever-click sounds synthesised (`ToolSynth.cs`); sample in `progress/tool_sounds.wav`. Not yet judged by ear.
- Eyes: the clear cornea shell was drawing solid grey; removed. Blinking, small eye movements, a glance at the tool and closing near the forehead (`CustomerLife.cs`).
- Five customers (`Customers.cs`): own head, skin, eyes, hair colour, curl, density, hairline, usual cut and reactions. Skins and eyes are from the CC0 MakeHuman system asset pack already on this PC.
- Before-and-after view from the score panel.
- Cutting spread across CPU cores: about 30 ms a stroke down to about 8 ms (worst 175 to 44 ms).
- Phones draw 60% of the strands, slightly thicker. Untested on a device.

## Measured (Windows, RX 7800 XT, 1688x780)
- About 0.8 ms a frame with about 118,000 strands drawn.
- A full-length stroke costs about 33 ms of cutting in total, spread across the frames of the drag (worst, long top strokes: 117 ms).

## Not yet verified
- Anything on an iPhone: frame rate, memory, touch feel, finger offset, button sizes, sound, haptics. Needs the iOS module and a cloud build.
- How it feels in a person's hand. Tests use scripted and simulated input.
- Low and high fades: the same tools allow them, but only a mid fade has been scripted and looked at.

## Known weaknesses
- The step off bare skin still shows as a line unless blended with care.
- Lineups are trimmed freehand and are not part of the score yet.
- Grown-out hair on top (42 mm) looks soft and fluffy; long styles need clumped strands or cards.
- The clipper model is a placeholder and hides some of the area below the blade.
- Face realism is limited by the free skin texture and eyes; see `ASSETS.md`.
- Cutting runs on the main thread; move to Unity Jobs before the phone pass if it stutters.

### 2026-12-27, evening
- Two more briefs saved: `FADE_DISTRICT_ROADMAP.md` and `FADE_DISTRICT_CAREER_DESIGN.md`; audit and order of work in `AUDIT_AND_PLAN.md`.
- Heavier cutting sound, separate comb snap, haptic strength, clippings on cape and face, neck brush, brush camera view.
- Fixed: settings forgotten between customers; career job passable with another cut; safe area read once;
  Windows test build missing shaders after an iPhone export (`test.ps1` now names the Windows target).
- Automated test passes on Windows. The new sound, haptics and brush have not been tried by a person or on the phone.
