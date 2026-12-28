<!-- Pasted by the owner 2026-12-27. Saved word for word. -->

Fade District — Monetization and Free-to-Play Strategy
I have decided on the monetization model for Fade District. Update the development roadmap and game architecture to support the following requirements.
1. Free Edition
Fade District will be free to download on the App Store.
Free players receive:

* Access to Chapters 1 and 2 of Career Mode.
* Five career haircuts per real-world day.
* Unlimited Practice Mode.
* Basic equipment purchases and upgrades using earned in-game money.
* Customer progression, earnings, tips, reputation and barber school debt.
* The ability to save their career progress.
* Limited advertisements.

There is NO unlimited first-day promotion.
The five-haircut daily allowance applies immediately after installation.
2. Rewarded Advertisements
When players reach their daily haircut limit, they can voluntarily watch an advertisement to unlock two additional career haircuts.
Rules:

* Each completed rewarded advertisement grants two additional cuts.
* Maximum of three rewarded advertisements per day.
* Maximum of 11 career haircuts per day for free players.
* Only grant additional cuts after confirmed advertisement completion.
* Never interrupt an active haircut with advertisements.
* Never place banner advertisements over the haircut interface.
* Occasional interstitial advertisements may appear between completed haircuts.
* Avoid excessive advertising that could damage player retention or App Store reviews.
* If an advertisement is unavailable, display a friendly message.

Make advertisement frequency and daily limits configurable for future balancing.
3. Full Game Unlock — $9.99
Offer a permanent, one-time in-app purchase that unlocks the complete game.
Benefits:

* Unlimited daily haircuts.
* Access to all six career chapters as they become available.
* Permanent removal of all advertisements.
* Barbershop ownership.
* Employee hiring and management.
* Full equipment progression.
* Business expansion.
* Advanced shop customization.
* Barber competitions.
* Celebrity customers.
* Unexpected business events.
* Multiple shop locations.

All career milestones must still be earned through gameplay. Purchasing the full game does not automatically give the player money, equipment, employees or a barbershop.
Existing career progress, money, equipment, debt payments and reputation must carry over seamlessly after purchasing the full game.
No subscription is required.
4. Career Chapter Structure
Chapter 1 — Fresh Out of School (Free)
Start with inexpensive equipment, barber school debt and employment at a rundown neighborhood barbershop.
Earn commission, tips, experience and reputation.
Chapter 2 — The Hustle (Free)
Become an independent barber, rent a chair, build a loyal clientele, upgrade equipment and save toward purchasing a barbershop.
Chapter 3 — Your Own Keys (Paid)
Purchase the first barbershop, customize its appearance, manage expenses and hire the first employee.
Chapter 4 — Building the Crew (Paid)
Expand the business, hire and train employees, purchase additional stations and improve profitability.
Chapter 5 — City Famous (Paid)
Attract premium customers, participate in competitions, unlock exclusive equipment and build a respected brand.
Chapter 6 — The Empire (Paid)
Own multiple locations, employ master barbers, manage a successful business empire and reach major financial milestones.
5. Full Game Purchase Opportunities
Display the full-game purchase option naturally in the following locations:

* Main menu.
* Career dashboard.
* Daily haircut limit screen.
* Locked career chapters.
* End of Chapter 2.
* Settings.
* Premium store.

The most important purchase opportunity should occur when the player has completed Chapter 2 and is ready to purchase their first barbershop.
Show an attractive preview of shop ownership, customization, employees and future career progression.
Do not repeatedly interrupt players with purchase prompts.
6. Daily Limit Screen
Create a polished landscape mobile interface using the established Fade District aesthetic.
Headline:
THAT'S A WRAP, BARBER.
Supporting text:
You've completed today's free career cuts. Your empire is waiting.
Display:

* Remaining daily haircuts.
* Countdown until the next daily reset.
* Remaining rewarded advertisement opportunities.
* Full-game benefits.

Primary button:
UNLOCK FULL GAME — $9.99
Secondary button:
WATCH AD — GET 2 MORE CUTS
Additional options:

* Return tomorrow.
* Continue practicing.
* Restore purchases.

Use matte black, antique gold, chrome, deep red leather and original barber-themed graphics.
All buttons must be large and touch-friendly. This is a landscape iPhone game, not a console game.
7. Optional Premium Cosmetics
Introduce optional cosmetic purchases after the core game is polished.
Example packs:

* Royal Gold Equipment Pack — $2.99.
* Ghost Transparent Clipper Collection — $1.99.
* Street Culture Cape Collection — $1.99.
* Old School Barbershop Pack — $3.99.
* Lowrider Barbershop Pack — $3.99.
* Luxury Interior Collection — $4.99.
* After Hours Neon Collection — $3.99.
* Complete Cosmetic Bundle — $9.99.

Potential Deluxe Edition — $14.99:

* Permanent full-game unlock.
* Selected exclusive cosmetic collections.
* Special supporter achievement.
* Exclusive barber cape.
* Exclusive clipper finish.

All paid cosmetics must be visual only. They must not provide superior haircut scores, increased income or unfair gameplay advantages.
Keep plenty of attractive equipment and decorations unlockable through normal gameplay.
No randomized loot boxes.
8. Daily Limit and Exploit Prevention
The daily haircut allowance must be independent of the in-game calendar.
Starting a new career, deleting a save file or advancing an in-game working day must not reset the daily allowance.
Implement reasonable offline protections against:

* Reinstalling the application to reset the allowance.
* Creating multiple career saves.
* Changing the device clock.
* Restarting the application.
* Replaying completed advertisement callbacks.

Investigate iOS Keychain storage for persistent allowance information that may survive app reinstallation.
Store:

* Last recorded date.
* Daily career cuts consumed.
* Rewarded advertisements completed.
* Additional cuts granted.
* Last known device timestamp.

Use a daily reset at local midnight with reasonable safeguards against clock manipulation.
Count a haircut when the career appointment is completed and its rewards are committed. Prevent duplicate rewards and avoid penalizing players for crashes or interrupted sessions.
Do not introduce expensive backend infrastructure solely to prevent exploits.
Understand that completely offline exploit prevention cannot be guaranteed.
9. Apple In-App Purchase Integration
Prepare the architecture for Apple StoreKit 2 through a compatible Unity purchasing integration.
Use permanent, non-consumable purchases for:

* Full-game unlock.
* Deluxe Edition.
* Cosmetic packs.

Suggested product identifiers:

* com.fadedistrict.fullgame
* com.fadedistrict.deluxe
* com.fadedistrict.cosmetics.royalgold
* com.fadedistrict.cosmetics.ghost
* com.fadedistrict.cosmetics.streetculture
* com.fadedistrict.cosmetics.oldschool
* com.fadedistrict.cosmetics.lowrider
* com.fadedistrict.cosmetics.luxury
* com.fadedistrict.cosmetics.afterhours

These are provisional identifiers. Align them with the final application bundle identifier.
Support:

* Purchase restoration.
* Verified purchase entitlements.
* Purchase cancellation.
* Failed transactions.
* Pending purchases.
* Offline access to previously verified purchases.
* Refunded or revoked purchases when entitlement information becomes available.
* Prevention of duplicate purchases.
* Localized pricing from the App Store.

Do not hardcode displayed prices in the production interface.
Use sandbox testing before enabling real purchases.
10. Advertisement Integration
Evaluate a Unity-compatible mobile advertisement provider, such as Google AdMob or Unity LevelPlay.
Create an abstraction layer so the advertisement provider can be changed without rewriting the career system.
Support:

* Rewarded advertisements.
* Interstitial advertisements.
* Advertisement availability checks.
* Successful completion callbacks.
* Failed advertisement handling.
* Advertisement frequency limits.
* Permanent advertisement removal for full-game owners.
* Applicable privacy, consent and Apple tracking requirements.

The game must remain playable offline within the free daily allowance.
Paid players must be able to play offline without advertisements.
Do not require a paid advertisement SDK or unnecessary monthly infrastructure costs.
11. Technical Architecture
Keep monetization separate from the haircut simulation.
Potential systems:

* MonetizationManager
* EntitlementManager
* DailyCutAllowanceManager
* AdvertisementManager
* PurchaseManager
* CosmeticInventory
* ChapterAccessManager
* SecureStorageService
* MonetizationConfig

Use configurable data for:

* Daily free haircut allowance.
* Rewarded advertisement rewards.
* Daily advertisement limits.
* Chapter access requirements.
* Advertisement frequency.
* Product identifiers.
* Cosmetic pack contents.

Do not scatter monetization checks throughout the gameplay code.
Create centralized methods that determine whether a player can start a career appointment, access a chapter or equip a cosmetic.
Preserve compatibility with existing career saves.
12. Development Testing
Create editor-only testing controls for:

* Simulating a free player.
* Simulating a full-game owner.
* Simulating a Deluxe Edition owner.
* Resetting daily allowances.
* Simulating rewarded advertisements.
* Simulating successful purchases.
* Simulating failed purchases.
* Testing chapter locks.
* Testing purchase restoration.
* Testing date changes.
* Testing offline gameplay.

Ensure development cheats cannot be accessed in production builds.
13. Monetization Philosophy
Fade District should feel like a premium simulator that players can try for free.
Do not implement:

* Paid in-game currency.
* Instant debt repayment purchases.
* Paid employee skill boosts.
* Paid reputation boosts.
* Pay-to-win equipment.
* Subscriptions.
* Battle passes.
* Loot boxes.
* Mandatory real-world waiting for paid players.
* Advertisements during haircuts.

The player should feel proud of earning their own success.
The primary product we are selling is the experience of progressing from a broke barber to a successful barbershop owner.
14. Immediate Assignment
Do not implement live advertisements or real purchases yet.
First:

1. Audit the existing Unity project.
2. Update the Fade District development roadmap.
3. Create FADE_DISTRICT_MONETIZATION.md inside the project.
4. Identify where career access and daily allowance checks should integrate.
5. Design the entitlement and monetization architecture.
6. Create testable mock purchase and advertisement systems when appropriate.
7. Preserve all existing haircut mechanics.
8. Identify any App Store compliance or technical concerns.
9. Keep all future development compatible with this monetization strategy.

Prioritize making the game enjoyable before activating monetization.
The business model is:
Free download + two free career chapters + five daily career cuts + optional rewarded advertisements + permanent $9.99 full-game unlock + optional premium cosmetics.
