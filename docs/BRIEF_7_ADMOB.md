I have successfully registered Fade District with Google AdMob and created our first interstitial ad unit.
Platform: iOS
AdMob App ID:
ca-app-pub-1862042731240304~2217695993
Interstitial Ad Unit ID:
ca-app-pub-1862042731240304/8699343863
Integrate the official Google Mobile Ads Unity SDK into the existing Fade District project.
Requirements:

* Display an interstitial advertisement after every three completed career haircuts.
* Only display advertisements after the scoring and before-and-after results.
* Never interrupt an active haircut.
* Preload advertisements to minimize waiting.
* Continue gameplay normally if an advertisement is unavailable.
* No banner advertisements.
* No advertisements in Practice Mode.
* No daily haircut limits.
* Disable all advertisements for players who purchase the permanent $6.99 ad-removal upgrade.
* Make advertisement frequency configurable.
* Support offline gameplay.
* Implement applicable Google consent and Apple privacy requirements.
* Disable mobile advertising in WebGL builds.
* Preserve all existing gameplay mechanics and save data.

IMPORTANT: Use Google's official test advertisement IDs during development. Store the production identifiers separately and only enable them when preparing the official production release.
Official documentation:
https://developers.google.com/admob/unity/quick-start
https://developers.google.com/admob/unity/interstitial
https://developers.google.com/admob/unity/test-ads
Audit the existing project before implementing anything. Ensure the SDK is compatible with our Unity version and does not break existing builds.
Tell me what additional setup I need to complete manually in Unity, Xcode, AdMob or App Store Connect.
Do not activate live advertisements yet.
