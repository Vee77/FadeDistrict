# Fade District: monetization

Brief: `BRIEF_4_MONETIZATION.md`. **Nothing here is live and no limit is switched on.**
Free download, chapters 1 and 2 free, 5 career cuts a day, up to 3 rewarded ads (+2 cuts each, 11 a day at most),
one $9.99 permanent unlock, cosmetic packs later.

## Audit (2026-12-27)
| Area | What exists | What it means here |
|---|---|---|
| Career | 7 client ladder (`Career.Levels`), chapter 1 only | The free edition needs far more than 7 jobs, and repeatable walk-ins, before a 5-a-day limit makes sense |
| Pay | `Profile.PayJob`, once per job, needs 3 stars | The natural place to count a cut |
| Saves | PlayerPrefs `fd.*` | Monetization uses its own keys (`fd.m1.*`), so career saves are untouched |
| Store | Gear bought with game money, gives wider cuts and tips | Stays earn-only. Paid cosmetics must be a separate list with no stats |
| Chapters | The career design has 5 | The brief has 6 with new names. The brief wins |
| Network | None | Ads and purchases add the first online code and the first outside SDKs |

## Code (`Scripts/Monetization`)
| Piece | Job | State |
|---|---|---|
| `MonetizationConfig` | All numbers, product ids, the `Enforce` switch (off) | built |
| `IStore` / `PrefsStore` / `MemoryStore` | Saved state | built. Keychain version not built |
| `DailyAllowance` | 5 a day, ad bonus, local midnight, clock rollback, no double counting | built, tested |
| `Entitlements` | Free / Full / Deluxe / packs, cached for offline, restore, revoke | built, tested |
| `IPurchases`, `IAds` | Provider boundary | built, with mocks only (not compiled into the iPhone app) |
| `Monetization` | The one place gameplay asks: start a cut, open a chapter, count a cut, watch an ad | built, tested |
| `CosmeticInventory` | Paid looks | later, when the first pack exists |
| Screens, editor test menu | Daily limit screen, full game offer, settings restore button | later |

## Where the checks go (not wired yet)
1. `FadeApp.StartCareer`: `Monetization.CanStartCut`. If false, show the daily limit screen. Every route goes through it
   (career list, mission complete splash, results card).
2. `FadeApp.Score`, only when `Profile.PayJob` returns true: `Monetization.CountCut(jobId)`. Needs a job number in `Profile.OpenJob`.
3. Career chapter list: `Monetization.CanOpenChapter(n)`.
4. After the mission complete splash closes: interstitial if due. Never during a cut.
5. Home, career dashboard, limit screen, locked chapter, end of chapter 2, settings, store: the offer. No pop-ups.

Practice and Free Cut never ask anything.

## Choices I made, change any of them
- A cut counts only when it **pays** (3 stars or better). Failing costs nothing, so nobody is punished for learning or a crash.
- Moving the clock back never refills the day.
- An interstitial at most every 3 paid cuts, and at least 4 minutes apart.

## Concerns
**Selling**
- The paid screen may only promise what is in the app. Hiring, competitions, celebrities and more locations do not
  exist yet; Apple rejects listings that sell missing features. Do not switch on the $9.99 until chapter 3 plays.
- A permanent purchase has no upgrade price. Someone who paid $9.99 would pay $14.99 again for Deluxe. Better: sell the
  extras as a "Supporter Pack" add-on. The $9.99 cosmetic bundle has the same overlap with single packs.
- Product ids follow the bundle id: `com.fadedistrict.barber.fullgame`, `.deluxe`, `.cosmetics.royalgold` and so on.

**Apple**
- Purchases need the Paid Apps agreement plus tax and bank details, which only the account holder can do.
- Ask for the Small Business Program (15% instead of 30%).
- A Restore Purchases button is required.
- A privacy policy web page and the App Privacy answers are required. EU sales need the trader status declared.

**Ads**
- Either ask permission to track (Apple's prompt) or configure ads not to track. EU and some US states need consent too.
- AdMob or LevelPlay, both free. Choose when ads are next; LevelPlay is Unity's own, AdMob has the simpler consent kit.
- The age rating decides which ads may show.

**Exploits**
- Keychain usually survives reinstalling, but Apple does not promise it. Offline limits can always be beaten by someone determined.

**Purchases in Unity**
- Unity IAP 5 uses StoreKit 2. A forum report says one version delivered an unverified purchase as successful: check that before release.

**Art**
- The decor picture's "Boxing Legend" portrait looks like a real boxer. No real person's likeness may ship.
- Lowrider art must carry no car maker badges.

## Order of work
1. Make it fun: play-test fixes, chapter 1 story, more cuts, enough jobs.
2. Chapter 2 (rented chair).
3. Daily limit screen and offer screens, wired with `Enforce` still off.
4. Chapter 3, then real purchases in Apple's sandbox.
5. Ads and consent. 6. Cosmetics.
