# Mad Bajaj

Crazy three-wheeler stunt driving game for mobile. Formerly *Three Wheeler Stunt Driver*, rebuilt from the ground up in Unity 6 with URP and ProBuilder.

- 20 levels in 4 worlds: Sunset City, Tropic Beach, Neon City, Volcano
- Backflips, barrel rolls, loops, fire rings, boost pads, swinging hammers, sliding and collapsing floors
- Garage with 8 paint jobs and 3 upgrades, 3 stars per level, coins, checkpoints
- Indonesian and English
- AdMob: banner (menu), interstitial (between runs), rewarded (double coins, continue, free coins)

## Open the project

Unity **6000.3.13f1** with Android Build Support. Open this folder in Unity Hub, then open `Assets/_Game/Scenes/MainMenu.unity` and press Play.

| Action | Touch | Keyboard |
| --- | --- | --- |
| Steer | left / right arrows | A D / ← → |
| Gas | GAS | W / ↑ |
| Brake, or flip while in the air | BRAKE / STUNT | Space, S / ↓ |
| Barrel roll | STUNT + arrow | Space + A or D |
| Nitro | NITRO | Shift |

## Edit levels

- By hand: every road piece under `Track` is a ProBuilder mesh. Open **Tools > ProBuilder > ProBuilder Window** and edit it. If you move the route itself, also update the points on the `TrackPath` component.
- By code: change the layouts in `Assets/_Game/Editor/Levels.cs`, then run **Tools > Mad Bajaj > Rebuild All Levels**. This overwrites manual edits in the level scenes.
- Prices, rewards and lives: `Assets/_Game/Scripts/GameConfig.cs`

## Ads

- Ad unit IDs and frequency: `Assets/_Game/Scripts/AdsManager.cs`
- App ID: **Assets > Google Mobile Ads > Settings**
- The editor and Development Builds always use Google's test ads. Only non-development builds use the live ad units.
- The live IDs are Android only. For iOS, add an iOS app ID and ad units first.

## Build

- **Tools > Mad Bajaj > Build Test APK** makes `Builds/MadBajaj-test.apk` with test ads.
- Version and build number: `Version` and `VersionCode` in `ProjectSetup.cs`. Raise `VersionCode` for every upload.
- **Tools > Mad Bajaj > Build Release APK** makes a signed `Builds/MadBajaj.apk` with live ads.
- **Tools > Mad Bajaj > Build Release AAB** makes `Builds/MadBajaj.aab` with live ads. Set your keystore in Player Settings first, and never commit it. For command-line builds, set `MB_KEYSTORE`, `MB_KEYSTORE_PASS` and `MB_KEY_ALIAS` instead.
- Package name: `com.ciihuy.madbajaiy` (set in `ProjectSetup.cs`). It is permanent after the first upload.
- Google Play texts and graphics: `StoreListing/`

## Old version

The original scripts, scenes and plugins are kept in `Assets/_Legacy~`. Unity ignores that folder, so you can delete it whenever you like.

## Credits

Font: Bangers (SIL Open Font License). Demo of the original version: https://youtu.be/2ql42Cv6MtY

Support the author:
- YouTube: https://www.youtube.com/c/ThirteeNov
- Patreon: https://www.patreon.com/thirteenov
- PayPal: https://paypal.me/habibieamrullah
