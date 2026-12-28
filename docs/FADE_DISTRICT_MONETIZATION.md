# Fade District: monetization

Brief: `BRIEF_5_MONETIZATION.md`. It replaces every earlier plan (including `BRIEF_4_MONETIZATION.md`).
**Nothing is live. No real ad or purchase code is in the app.**

Free download, unlimited haircuts, every chapter free. An interstitial about every 3 paid career cuts.
One permanent **Remove Ads** purchase, $6.99, `com.fadedistrict.removeads`. Cosmetic packs maybe later, looks only.

## Audit (2026-12-27): what conflicted with the new brief
| Old thing | Where | Done |
|---|---|---|
| 5 cuts a day, midnight reset, clock rollback guard | `DailyAllowance` | removed |
| Rewarded ads for extra cuts | `Monetization.WatchForCuts` | removed. Rewarded ads may give cash later |
| Chapter and full game locks, $9.99, Deluxe | `MonetizationConfig`, `CanOpenChapter` | removed |
| Daily limit screen design | `references/daily_limit_screen.webp` | do not build |
| FREE / LOCKED badges and $9.99 art | `references/chapters_screen.webp` | keep the layout, drop the badges |
| Roadmap section "free-to-play plan" | roadmap | rewritten |

None of it was ever wired into play, so no save is affected. Old `fd.m1.*` keys were only written by tests in memory.

Not a conflict:
- **The work day** (5 paid cuts, then the end of day report) limits nothing. NEXT DAY is right there.
- **Gear sold by chapter** is game progress paid with game money, never real money.

## Code (`Scripts/Monetization`)
| Piece | Job |
|---|---|
| `MonetizationConfig` | Every number and the product id. `Ads` is off |
| `AdvertisementManager` | Counts paid career cuts this session; shows an interstitial between cuts when due |
| `PurchaseManager` | Buy and restore |
| `EntitlementManager` | What is owned, remembered for offline play; refunds |
| `CosmeticInventory` | Owned and worn looks. No packs yet, no screen, no stats |
| `IAds`, `IPurchases` + mocks | Provider boundary. Mocks are not compiled into the iPhone app |

## When an ad may show
Only when he moves on to the next career client, never on launch, during a cut, the score or the before and after.
Practice and Free Cut count nothing. Premium never sees one. If no ad is loaded, play goes on.
The count is per session, so a fresh launch never opens with an ad.

## Still to do (not now)
1. Remove Ads screen ("YOUR CRAFT. NO INTERRUPTIONS.") with restore, when the pretend shop flow is wanted on screen.
2. Real ads (AdMob or Unity LevelPlay, both free to add) and Unity IAP. Ask the owner before adding either.
3. Apple: Paid Apps agreement, tax and bank details (account holder only), Small Business Program (15%),
   privacy policy page, App Privacy answers, tracking prompt or non-tracking ads, EU trader status.
4. Check Unity IAP verifies purchases before release.

## Honest notes
- Ads need internet; offline players see none. That is accepted: offline play matters more.
- A $6.99 ad removal usually sells to a small share of players. Income depends on people coming back,
  so random appointments and more haircut styles matter more than the shop screen.
- No real person's likeness and no car maker badges in any art that ships.
