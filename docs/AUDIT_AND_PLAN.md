# Audit and plan (2026-12-27)

Covers `FADE_DISTRICT_ROADMAP.md` (gameplay) and `FADE_DISTRICT_CAREER_DESIGN.md` (career, money, shop).

## What exists today
| Area | State |
| --- | --- |
| Cutting | Guards, lever, scoop, precision, trimmer, undo, finger interpolation, camera gestures that do not cut |
| Cuts | Low, mid, high skin fade and buzz |
| Coach | One level: steps, guide line, clipper stops at the line; can be switched off |
| Scoring | 100 points: length, blend, symmetry; mistake view; before and after; stars |
| Customers | 5, each with head, hair, usual cut and reactions |
| Career | 7 appointments, 3 stars opens the next |
| Sound and feel | Synthesised motor, crackle, lever; iPhone haptics; falling hair |
| Saving | Haircut in progress (versioned file); career stars in PlayerPrefs |
| Economy, shop, chairs, rooms, employees, events, achievements | **None** |

There is no 3D chair or room. The scene is a head, a cape and a dark backdrop.

No `DesignReferences` folder was found (project, GameDev, Desktop, Downloads, Pictures). The only reference picture
available is `references/roadmap_references.webp`.

## Done in this pass
- Heavier motor and grinding sound when ploughing through thick hair; comb guards snap differently from the lever.
- Haptics off, light or strong; stronger and quicker on heavy cuts; none over hair that is already cut.
- Cut hair takes the man's colour and length, lands on cape and face and stays; a neck brush sweeps it off.
- Fixed: settings were forgotten at each new customer; a career job could be passed with a different cut;
  the safe area was read only once; the Windows test build lost graphics shaders after an iPhone export.

## Still missing from the gameplay roadmap
Music (so no music slider yet), intermediate and expert coach levels, live inspection mode, seven new cuts,
25 to 30 appointments, personalities, ranks, daily challenge, portfolio, cosmetics, lineup and request scoring.

## Risks and limits
1. **Fade lines are height only.** Target, coach, line lock and guides all use one height all round the head.
   Taper, drop, burst and mohawk need a line that changes with the angle round the head. Do this once, then each is data.
2. **Long styles.** Hair is straight or curled strands up to about 42 mm. Flat top, pompadour-like crops, mullet and
   faux hawk need shaped, clumped hair: a separate, larger rendering job.
3. **Economy pacing.** At $15 to $35 a cut on 50% commission, $8,500 debt plus a $15,000 shop is roughly 1,500 cuts,
   far too many at a few minutes each. Prices, tips and the targets need to fit about 40 to 60 played cuts per chapter.
4. **Shop visuals are the expensive part**, not the money system. Every chair, floor and wall is modelling and texturing,
   and a room behind the head costs phone frame rate.
5. **Saving.** A versioned player profile is needed before any money exists, or early players lose progress on updates.
6. Cutting runs on the main thread; fine on the PC, watch it on older phones.
7. Five faces repeat quickly over 30 appointments. "Dre" is both a customer and an example employee: rename one.
8. The bare patch above the ear looks too neat. Lineups are not scored.

## Value against effort
| Cheap (data and existing parts) | Medium | Large |
| --- | --- | --- |
| Pay, tips, debt, day report, achievements | Taper, drop, burst (line shape) | Long hairstyles |
| Clipper, trimmer and cape colours and sounds | Coach levels, inspection mode | 3D shop with swappable parts |
| Employees as numbers, random events | Equipment store screens | Storefront, several locations |
| More appointments from the 5 customers | 3D chair with material variants | Competitions with presentation |

**Not realistic alone:** animated employees, free-placement building, a large library of hand-made furniture,
photo-real celebrity or crowd characters.

## Order of work
- [x] M1 Cutting feel (this pass): needs a try on the phone.
- [ ] M2 Line shapes: taper, drop, burst, with coach, preview and scoring for each.
- [ ] M3 First paycheck: versioned profile and haircut result, pay and tips, debt, Lou as the coach's voice,
      one clipper to buy, end-of-day sheet. Menus only, no new 3D.
- [ ] M4 Career: 25 appointments, personalities, ranks, coach levels.
- [ ] M5 Chair and shop backdrop, chair rental.
- [ ] Part 2: ownership, employees, events. Part 3: competitions, more shops.
