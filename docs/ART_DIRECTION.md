# Art direction
Source: `BRIEF_2_ART_AND_MONETIZATION.md`. An independent Arizona barbershop: streetwear and skate culture, industrial interior. Mature, warm, deliberate.

## Palette (starting values, to be confirmed on screen)
| Name | Hex | Use |
| --- | --- | --- |
| Charcoal | #171514 | Backgrounds, panels |
| Cream | #EDE4D3 | Text, paper notes |
| Muted copper | #B0714A | Selected tool, metal accents |
| Burnt orange | #C4561F | One action at a time, never decoration |
| Warm wood | #5A3B26 | Shop surfaces |
| Gunmetal | #6E6A66 | Tool metal, inactive marks |

## Interface rules
- The head comes first: tools sit at the screen edges, the middle stays clear.
- Visual language of barber gear: stamped metal, dial marks, guard-comb teeth, printed labels.
- Square or clipped corners, thin rules. No rounded-card dashboard, gradients, glow, badges or reward-screen effects.
- Condensed uppercase type for tool names, plain type for reading, handwritten only for appointment notes.
- Original icons drawn for this game. No real brands, artwork or music without permission.

## Chosen interface: Station (2026-12-27)
Dark tool metal; guards on a comb-tooth rail; clipped copper-edged tool plate; plain text actions; icons drawn in code (`StationGraphics.cs`). Sample B (paper ticket) was not chosen. Type is a system face (Bahnschrift on Windows, DIN Condensed on iOS) until a licensed font is approved.

## Where the prototype stands against the eight goals
| Goal | State |
| --- | --- |
| Semi-realistic character | Early: one free-licence head, plain skin and eyes, no expressions |
| Localised shortening | Working, covered by automated tests |
| Smooth fades | Good; bottom step still shows unless blended |
| Believable tools | Cutting rules good; clipper and trimmer models are placeholders |
| Audio and haptics | Basic synthesised sound; haptics untested |
| Touch controls | Tested with simulated fingers only |
| Mobile performance | Not measured (no iPhone build yet) |
| Distinctive look | Started: Station interface built; shop, lighting and characters not yet |

## Monetization (policy only, nothing built)
Free to play; full haircutting and career without paying. Optional rewarded ads (never during a cut), one-time cosmetics, possible $9.99 supporter pack. No subscriptions, energy limits, paid random boxes or pay-to-win. Values stay in configuration; nothing goes live without the owner's approval.

## Licences
Tracked in `ASSETS.md`. Fonts and icons must be checked for commercial app use before they are added.
