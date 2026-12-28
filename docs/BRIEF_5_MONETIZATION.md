Fade District — Revised Monetization and Development Strategy
I have decided to simplify the business model for Fade District. This strategy supersedes all previous monetization plans.
1. Free-to-Play Model
Fade District will be free to download and supported by advertisements.
All players will have access to:

* Unlimited haircuts.
* All available career chapters.
* All earnable hairstyles.
* Equipment purchases and upgrades.
* Barber school debt repayment.
* Customer relationships and reputation.
* Barbershop ownership.
* Employee hiring and management.
* Shop customization and expansion.
* Business income and expenses.
* Career events and challenges.

There will be no daily haircut limits, energy systems, waiting periods or paid chapter unlocks.
Players must still earn their career progression through gameplay.
2. Premium Upgrade — $6.99
Offer a permanent, one-time in-app purchase that removes all advertisements.

* Unlimited ad-free gameplay.
* No subscriptions.
* No recurring payments.
* No additional gameplay restrictions.
* Preserve all existing career progress.
* Support purchase restoration.
* Support offline gameplay after entitlement verification.

Use a single App Store listing rather than separate free and paid applications.
The initial target price is $6.99, but keep pricing configurable through App Store Connect and display localized store pricing.
3. Advertisement Rules
Advertisements should generate revenue without ruining the gameplay experience.

* Display interstitial advertisements after approximately every three completed career haircuts.
* Never interrupt an active haircut.
* Never interrupt the haircut scoring or before-and-after reveal.
* Never display banner advertisements.
* Keep Practice Mode ad-free.
* Do not display advertisements immediately after launching the game.
* Allow players to continue playing if an advertisement fails to load.
* Never display advertisements to premium players.

Keep advertisement frequency configurable so we can adjust it after launch.
Optional rewarded advertisements can provide small in-game cash bonuses to free players. These should never be required for career progression, and the economy must remain balanced without them.
4. Premium Purchase Screen
Create a polished advertisement removal screen consistent with the Fade District visual identity.
Headline:
YOUR CRAFT. NO INTERRUPTIONS.
Supporting text:
Focus on your fades, build your reputation and grow your barbershop empire without advertisements.
Benefits:

* Permanent ad removal.
* Uninterrupted gameplay.
* One-time purchase.
* No subscriptions.
* Support an independent game developer.

Primary button:
GO AD-FREE — $6.99
Additional options:

* Continue playing for free.
* Restore purchases.

Use matte black, antique gold, chrome and premium barber-inspired styling.
Design exclusively for landscape mobile touchscreens.
Do not repeatedly pressure players to purchase.
5. Optional Cosmetic Purchases
Leave room for future cosmetic packs, but do not prioritize them before launch.
Potential collections:

* Royal Gold Equipment.
* Transparent Ghost Clippers.
* Street Culture Capes.
* Lowrider Barbershop.
* Vintage Barbershop.
* Luxury Interior Collection.
* After Hours Neon Collection.

Paid cosmetics must be visual only and must not improve gameplay performance or earnings.
Keep attractive equipment and customization options earnable through normal gameplay.
6. Simplify Career Development
I want Fade District to be an endlessly playable barber career simulator rather than a game that depends entirely on manually scripted missions.
Prioritize reusable gameplay systems:

* Randomized customer appointments.
* Different haircut requests.
* Customer personalities and preferences.
* Returning customers.
* Variable tips based on haircut quality.
* Reputation progression.
* Equipment unlocks.
* Barber school debt.
* Chair rental.
* Shop ownership.
* Employee hiring.
* Business expenses and income.
* Random career events.
* Daily challenges.
* Haircut portfolios.
* Career milestones and achievements.

Career chapters can remain as progression milestones, but they should not require hundreds of individually scripted missions.
Build systems that create replayability without requiring me to manually produce enormous amounts of content.
7. Technical Architecture
Keep monetization separate from the haircut simulation and career systems.
Create or adapt centralized systems for:

* AdvertisementManager
* PurchaseManager
* EntitlementManager
* MonetizationConfig
* CosmeticInventory

Investigate Google AdMob or Unity LevelPlay for advertisements and Unity IAP for Apple in-app purchases.
Use a permanent non-consumable product for advertisement removal.
Suggested product identifier:
com.fadedistrict.removeads
Support purchase verification, restoration, cancellation, failed transactions, refunds and applicable privacy and consent requirements.
Do not introduce unnecessary servers, paid APIs or monthly infrastructure expenses.
8. Remove Previous Monetization Requirements
The following previously discussed features are no longer required:

* Five-cut daily limits.
* Three-cut daily limits.
* Midnight allowance resets.
* Daily haircut countdowns.
* Rewarded advertisements to unlock additional haircuts.
* Keychain-based daily allowance tracking.
* Device clock manipulation detection for haircut limits.
* Paid chapter access.
* Chapter purchase screens.
* Full-game content paywalls.
* Deluxe Edition at launch.

If any of these systems already exist, carefully remove or disable them without damaging existing saves or gameplay.
9. Launch Priorities
Prioritize the following in order:

1. Satisfying, responsive haircut mechanics.
2. Realistic haircut results.
3. Hairstyle variety.
4. Customer variety.
5. Fair and accurate scoring.
6. Career earnings and progression.
7. Equipment upgrades.
8. Shop ownership and management.
9. Replayability.
10. Mobile performance.
11. Advertisement integration.
12. Permanent advertisement removal purchase.

Avoid unnecessary feature creep.
I want to release a polished, enjoyable game as soon as reasonably possible and expand it through future updates.
10. Immediate Assignment
Audit the existing Unity project and update the development roadmap and FADE_DISTRICT_MONETIZATION.md to reflect this new strategy.
Identify any previous systems that conflict with these requirements.
Preserve all existing working haircut mechanics, assets and career progress.
Do not activate live advertisements or real purchases yet. Prepare the architecture and mock testing systems first.
Continue prioritizing an iPhone-first, landscape, touch-controlled experience with a premium visual identity.
The final business model is:
Free unlimited gameplay + advertisements between haircuts + $6.99 permanent advertisement removal + optional future cosmetic purchases.
The goal is to make a game people genuinely enjoy playing, not a game that frustrates them into spending money.
