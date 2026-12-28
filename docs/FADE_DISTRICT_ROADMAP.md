<!-- Master plan, pasted 2026-12-27. Saved word for word. Reference pictures: references/roadmap_references.webp
     (inspiration only, other people's photos: never ship them or copy them directly). -->

Fade District — Development Roadmap and Gameplay Improvements
Act as a senior Unity game developer, mobile game designer, UX designer and barber simulation specialist. Help me turn Fade District into a polished, satisfying, commercially viable iPhone game.
Review the attached reference images for haircut shapes, fade placement, interface layout and future barbershop environments. Use them as visual inspiration rather than copying them directly.
Development Rules

* Inspect the existing project, scripts, scenes, shaders and assets before making changes.
* Preserve everything that currently works.
* Reuse existing systems wherever possible.
* Do not unnecessarily rewrite working code.
* No paid assets, subscriptions, external APIs or online dependencies.
* Prioritize landscape iPhone gameplay.
* Optimize for mobile performance, memory usage, battery consumption and touch responsiveness.
* Maintain a realistic, professional visual style rather than a cartoonish hypercasual appearance.
* Work through development in phases, testing each system before proceeding.
* Do not introduce placeholder features that appear functional but aren't.

Phase 1 — Improve the Cutting Experience
The most important goal is making cutting hair extremely satisfying.
Implement or improve:

* Dynamic clipper audio that changes depending on how much hair is being removed.
* Distinct idle, active cutting and heavy cutting sounds.
* Separate trimmer sounds.
* Subtle iOS haptic feedback when removing hair.
* No cutting vibration when passing over already-cut areas.
* Satisfying guard attachment and lever adjustment sounds.
* Lightweight falling hair particles that correspond to the amount of hair removed.
* Hair clippings accumulating visually on the cape, if practical.
* A barber brush tool for cleaning loose hair from the customer.
* Smooth cutting during fast finger movements through touch-position interpolation.
* Responsive clipper positioning and orientation.
* Clear visual differences between guard lengths.
* Natural-looking fade transitions without obvious artificial bands.
* Smooth head rotation and camera zoom.
* Prevention of accidental cutting during camera movement.

Make every interaction feel tactile, responsive and intentional.
Include settings for sound effects, music, haptic intensity and left-handed controls.
Phase 2 — Expand the Haircut Library
Preserve the existing buzz cut, low fade, mid fade and high fade.
Add the following hairstyles in priority order:

1. Taper fade: Localized fading around the temples and neckline.
2. Drop fade: Curved fade that drops behind the ear.
3. Burst fade: Radial fade around the ears.
4. Crew cut: Graduated lengths across the top with shorter sides.
5. High and tight: Very short sides with a distinct longer top.
6. Mohawk fade: Short sides with a preserved central strip.
7. Hard part fade: A precise shaved part created using the trimmer.

Future hairstyles:

* Flat top
* Edgar cut
* French crop
* Caesar cut
* Faux hawk
* Modern mullet
* Temple fade
* South of France haircut
* Custom freestyle designs
* Lightning bolts, stripes and geometric shaved patterns

Use the attached hairstyle reference photos to understand realistic haircut geometry.
Each haircut must have its own:

* Target hair-length distribution
* Guideline shapes
* Recommended guard sequence
* Lever positions
* Protected hair regions
* Barber coach instructions
* Scoring criteria
* Reference preview
* Difficulty rating

Do not simply rename existing fades. Each haircut should feel mechanically and visually different.
Prioritize the first four additions before attempting hairstyles that require significant changes to the existing hair-rendering system.
Phase 3 — Barber Coach Improvements
Make the coaching system useful for both beginners and experienced players.
Introduce three assistance levels:
Beginner

* Full visible guidelines
* Recommended guard and lever position
* Automatic clipper stopping
* Step-by-step instructions
* Completion feedback

Intermediate

* Guidelines available
* Guard recommendations
* No automatic clipper stopping
* Optional hints

Expert

* Customer reference image and request only
* No automatic stopping
* No visible guidelines unless manually requested
* Player independently determines the cutting sequence

Add an optional inspection mode that highlights:

* Uneven hair lengths
* Harsh fade transitions
* Missed patches
* Asymmetrical areas
* Overcut areas

Make the coach educational enough that players gradually learn actual barbering concepts.
Phase 4 — Career Mode Expansion
Expand the current seven-client career into approximately 25–30 appointments, provided the existing systems support this without excessive development effort.
Reuse existing customer models with different starting hair lengths, haircut requests, personalities and difficulty settings.
Introduce career ranks:

* Apprentice
* Junior Barber
* Professional Barber
* Master Barber
* Fade Legend

Players earn experience, stars, achievements and equipment unlocks.
Introduce customer personalities:

* The Regular: Requests the same haircut on repeat visits.
* The Perfectionist: Values symmetry and precision.
* The Nervous Customer: Doesn't want too much removed.
* The Old-School Customer: Requests traditional haircuts.
* The Trendsetter: Requests modern fades and creative designs.
* The Disaster Recovery Customer: Arrives with a badly cut hairstyle that needs repairing.
* The Indecisive Customer: Gives a general description rather than a specific haircut name.
* The Special Occasion Customer: Wants an especially clean haircut for a wedding, date or job interview.

Use short, believable dialogue to give each appointment personality. Avoid complex dialogue trees and expensive voice acting.
Example requests:

* "Give me a low taper, but leave the top alone."
* "I need this looking clean for my interview tomorrow."
* "My friend tried cutting my hair. Can you fix it?"
* "Keep the fade low. Last barber took it way too high."
* "Give me a burst fade and keep some length in the back."
* "Same thing you gave me last time."

Phase 5 — Replayability and Unlockables
Create reasons for players to return after completing Career mode.
Implement inexpensive, reusable systems:

* Offline daily haircut challenges using a date-based random seed.
* Corrective haircut challenges.
* Randomized customer requests.
* Personal best scores for each haircut.
* Career achievements.
* Haircut completion statistics.
* A personal haircut portfolio.
* Before-and-after screenshots.
* Unlockable clipper skins.
* Unlockable trimmer skins.
* Unlockable barber capes.
* Optional expert challenges.

Equipment cosmetic themes could include:

* Matte black
* Brushed chrome
* Gold
* Transparent retro plastic
* Woodgrain
* Carbon fiber
* Vintage red
* Midnight blue
* Black and gold

Cosmetics should not unfairly affect scoring or force players to grind.
Phase 6 — Improve the Scoring and Haircut Reveal
Keep the existing 100-point scoring system but make it more informative.
Display relevant categories such as:

* Length accuracy
* Blend quality
* Symmetry
* Hairline precision
* Customer request accuracy

Only score categories that are relevant to the requested haircut.
Show players exactly why they lost points.
When a haircut is completed:

1. Hide the gameplay interface.
2. Smoothly rotate the customer.
3. Present the finished haircut under attractive lighting.
4. Show a before-and-after comparison.
5. Reveal the individual scoring categories.
6. Display the final score and star rating.
7. Show experience earned and any unlocks.

Include simple customer reactions based on the results.
Make completing a haircut feel like an accomplishment.
Phase 7 — Interface and Visual Identity
Use the attached landscape interface mockup as inspiration, not a strict requirement.
The interface should feel like a premium professional barber simulator.
Visual direction:

* Charcoal and matte black backgrounds
* Warm gold or brass accents
* Clean modern typography
* Subtle metallic textures
* Professional barber equipment
* Warm barbershop lighting
* Minimal visual clutter

Keep the customer's head as the main focal point.
Place frequently used controls within comfortable thumb reach.
Include:

* Guard selector
* Lever position selector
* Clipper and trimmer selection
* Scoop and precision modes
* Undo
* Inspection mode
* Head rotation
* Zoom
* Coach instructions
* Current haircut progress
* Finish button

Support iPhone safe areas and different landscape screen dimensions.
Avoid making the interface resemble a generic mobile app. It should feel like a video game with its own recognizable identity.
Phase 8 — Prepare for Future Barbershop Management
Do not build the complete management simulation yet.
However, organize the existing architecture so Part 2 can be added without rewriting the haircut simulation.
Use ScriptableObjects or equivalent data-driven structures where appropriate:

* HaircutDefinition
* CustomerDefinition
* ToolDefinition
* AppointmentDefinition
* HaircutResult
* PlayerProfile
* EquipmentDefinition
* CareerProgression
* SaveManager

Create versioned local save data.
Keep haircut simulation, career progression, UI and future economic systems independent.
A completed haircut should produce a result that other systems can consume, including a future economy system.
Prepare optional data fields for:

* Service price
* Customer tips
* Shop reputation
* Barber experience
* Customer satisfaction
* Equipment ownership
* Employee statistics

Do not activate an unnecessary economy during Part 1.
Future Part 2 — Own the District
The long-term goal is to allow players to own and operate a barbershop.
The gameplay loop will be:
Cut hair → Earn money and tips → Upgrade equipment → Improve the shop → Hire employees → Attract more customers → Expand the business.
Three initial shop tiers:
The Neighborhood Shop

* One barber chair
* Basic equipment
* Modest interior
* Player handles every appointment

The District

* Multiple barber chairs
* Improved furniture and equipment
* First employees
* Higher customer traffic
* Better-paying appointments

The Premier Lounge

* Luxury interior
* Premium equipment
* Multiple skilled employees
* VIP customers
* Higher service prices

Use the attached barbershop interior references as inspiration for future environments.
Employees should have different:

* Skill levels
* Wages
* Cutting speed
* Customer satisfaction ratings
* Experience
* Revenue generation

Initially simulate employee haircuts statistically rather than building complex NPC haircut animations.
Future shop upgrades could include chairs, mirrors, flooring, lighting, televisions, speakers, wall art, barber stations, waiting areas and storefront signage.
Monetization
Design Part 1 as a complete enjoyable game.
Potential monetization:

* Free introductory haircuts and career appointments.
* One-time full-game unlock.
* No forced advertisements during gameplay.
* No energy systems.
* No mandatory subscriptions.
* Part 2 could eventually become a paid expansion.

Do not implement purchases yet.
Release Requirements
Before releasing Part 1, prioritize:

* Reliable haircut mechanics
* Excellent touch controls
* Satisfying audio and haptics
* Fair scoring
* Eight polished haircut styles
* Meaningful career progression
* Practice and Free Cut modes
* Local saving
* Mobile performance
* Professional interface
* Physical iPhone testing

Target a stable 60 FPS where hardware permits, with a stable lower-performance option for older supported devices.
Your First Assignment
Before implementing anything:

1. Audit the existing Unity project.
2. Identify which requested features already exist.
3. Identify bugs, limitations and architectural risks.
4. Determine which features can reuse existing systems.
5. Rank improvements by gameplay value versus development effort.
6. Create a phased implementation checklist.
7. Identify any features that are unrealistic for a solo developer.
8. Recommend the best first implementation phase.

After presenting the audit, begin with the highest-value cutting-experience improvements.
Do not attempt to implement the entire roadmap in one pass.
The goal is to make Fade District the most satisfying and authentic mobile barber simulator possible within a realistic solo-development budget.
Fade District — Learn the craft. Master the fade. Own the district.

---
## Added 2026-12-27: revised strategy (`BRIEF_5_MONETIZATION.md`)
Free unlimited play, every chapter free, ads between career cuts, $6.99 once to remove them. Where the text above
disagrees, this wins. Chapters are milestones; replay comes from reusable systems, not scripted missions.

Order of work:
1. Cutting feel and realistic results.
2. More haircut styles (taper, drop, burst) and fair scoring for them.
3. Random walk-in appointments with requests, personalities, returning customers and variable tips.
4. Career money and progression: chair rent (chapter 2), expenses, milestones, daily challenges, portfolio.
5. Equipment, then shop ownership, employees and customization.
6. Performance on the phone.
7. Ads, then the Remove Ads purchase.
