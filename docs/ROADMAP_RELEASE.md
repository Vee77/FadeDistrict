# Release roadmap (from brief 3)

Status 2026-12-28. Brief: `BRIEF_3_RELEASE.md`. Checkpoint before it: git tag `checkpoint-before-brief3`.

## Already there
| Area | State |
| --- | --- |
| Touch cutting, per-position removal, undo | Working (tested on PC only) |
| Clipper guards 0 to 8, lever, trimmer, scoop, precision | Working |
| Low, mid, high skin fades with reference pictures | Working |
| Head rotation and zoom | Working |
| Five customers: heads, skin, hairlines, density, straight and curly | Working |
| Scoring: accuracy, blend, symmetry, tip line, mistake view | Working |
| Walked in / Walking out (side and back) | Working |
| Tool sounds and haptics | Built, not judged by a person |
| Haircut saved when the app is put away | Added 12-28 |
| Safe areas, left-hand layout | Built, not tried on a phone |

## Missing
Scissors and comb, straight razor, beards, taper / buzz / crop / fringe requests, wavy hair as its own type,
badly-cut starting states, front view and camera sweep in the reveal, tips and money, share images and video,
career, unlocks, shops, Free Cut / Daily / Barber School modes, ambient and chair sounds, ads and purchases
(design only until approved), app icon, launch screen, privacy policy, store listing.

## Phases
**1. Cutting, fades, controls, performance**
1. Play on a real iPhone: frame rate, finger offset, button size, heat, battery. Everything else here depends on it.
2. Fade transition: the step from skin stubble to strands, especially on grey and on dark skin.
3. Taper and buzz cut styles.
4. Lineup scoring for the hairline.
5. Scissors and comb.
6. Graphics quality levels for older phones.

**2. Requests, scoring, audio, reveal**
Request list by difficulty; front view and camera sweep in the reveal; tip and satisfaction; save a results
picture; razor; beards (new geometry and new scoring: the largest single item); ambience.

**3. Career, cosmetics, modes**
Money and reputation save; five ranks; unlocks; Free Cut; Daily Challenge (seeded by date, works offline); Barber School.

**4. Money and submission**
Ad and purchase interfaces left switched off until approved; icon, screenshots, video, privacy policy, age
rating, signed build, TestFlight.

## Major risks
- **Never run on a phone.** 70,000 strands and 1024x1024 hair map may be too heavy for older iPhones.
- **Beards and scissors** need new systems, not settings.
- **Realism of faces.** MakeHuman heads are plain up close. Better ones may mean paid assets (needs approval).
- **Share videos** need native iOS code.
- **Solo testing.** No one other than the automated checks has played it closely.

## Expo / EAS
The game is Unity (C#). EAS Build is made for Expo and React Native apps, so using it would mean rewriting the
game. Kept: Unity export on Windows, compile on a GitHub Actions Mac (`iphone.ps1`, `ci/ios.yml`).
App Store submission will need the Apple Developer Program ($99 a year, not bought) and a signed build.

## Licensing
- Heads, skins, eyes: MakeHuman system assets, CC0.
- Sounds: synthesised in code. Clipper and trimmer models: built in code, original.
- Fonts: the device's own system fonts, none shipped.
- Unity: check the current Personal licence terms before release.
- No permissions, network calls or personal data in the game today.
