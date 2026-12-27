# Roadmap

## Phase 1: haircut prototype (now)
1. Head, scalp map, length field, cutting, undo, reset
2. Strand and scalp rendering
3. Guards, lever, scoop, precision
4. Mouse and touch controls, left/right hand
5. Practice interface, sound, falling hair, performance overlay
6. Automated fade test with screenshots
7. **Gate:** you cut a low, mid and high fade and they look convincing and feel good
8. iPhone build and performance pass

Nothing below starts before the gate at step 7.

## Phase 2: depth
Hair textures (straight, wavy, curly, coily), more heads and skin tones, T-blade, foil, scissors, combs, lineups, beard, scoring.

## Phase 3: the business
Customers, requests, reactions, tips, shop, career, upgrades, customisation.

## Phase 4: modes and money
Daily and timed challenges, creative mode, fix-a-bad-cut, competitions, achievements. Purchases only after you approve pricing.

## Phase 5: release
Device performance, App Store and Play materials, privacy details, submission.

## iPhone builds from Windows
Windows can export the Xcode project but cannot compile it: that needs macOS.

| Route | Notes |
| --- | --- |
| **Export on this PC, compile on a GitHub Actions Mac** (recommended first) | No Unity licence needed on the Mac. Private repos get a limited number of free Mac minutes. |
| Unity Build Automation | Simplest setup. Has a limited free Mac allowance, then pay per minute. |
| Codemagic | Free personal allowance; building Unity itself there may need a paid Unity licence, so use it only to compile the exported Xcode project. |

Needed for any route:
- **iOS Build Support** module added to Unity (free, added through Unity Hub or the Unity download site).
- To install on your iPhone properly (TestFlight): **Apple Developer Program, US$99 a year**. Not purchased; your call.
- Without it: an unsigned build sideloaded from Windows with a free Apple ID, which expires every 7 days.

Free allowances change often and were not confirmed on the providers' own pricing pages; check before relying on them.
