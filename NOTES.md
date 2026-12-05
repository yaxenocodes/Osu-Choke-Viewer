# Osu! Choke Tracker (C# / Avalonia)

Last updated: 2026-12-05

## What this is

A desktop app. You enter your own osu! API credentials once, type an osu! username, and it loads that player's top 200 plays. It shows the ones with room to improve (misses, low accuracy) as a grid of cards and can show how much pp an SS would gain on each play. Each card links to the beatmap page and to osu!direct. Built with C# and Avalonia, rebuilt from an Electron version so the two can be compared (size, startup time, looks, pp accuracy, effort).

Electron version (finished, packaged): `C:\Users\leeeb\OneDrive\Desktop\Osu project`
Electron numbers to compare against: 370 MB unzipped, 159 MB zipped, about 0.5 s startup.

## How to run it

1. Open `C:\Projects\OsuChokeTracker` in VS Code and open a terminal there (the prompt should end in `...\OsuChokeTracker>`).
2. `dotnet build`, then `dotnet run`.
3. First launch shows the credentials screen. Enter your osu! Client ID and Client Secret (osu! website: Settings, then OAuth, then New OAuth Application, callback URL `http://localhost:7270/`), then click "Save and continue".
4. After that the app opens straight on the main screen. The "Log out" button deletes the saved credentials and goes back to the credentials screen.

The credentials are typed only into the app. Never write the real values in any file or in Git.

## What each file does

- `OsuApi.cs`: talks to osu! (get a token, turn a username into a user ID, get the top 200 plays as 2 requests).
- `Play.cs`: the classes the plays JSON is turned into (`Play`, `PlayStats`, `MapInfo`, `MapSetInfo`). `Play` also has `GetCalcMods()` (adds CL for stable plays), `SsPp`, `SsReady` and `Gain`.
- `PlayCard.cs`: what one card shows, as ready-made text (title, accuracy, misses, pp, SS pp, gain, the two link URLs). `ShowPlays()` builds a list of these and the window draws one card for each.
- `MapFile.cs`: wraps a decoded beatmap so the game's calculator can use it.
- `PpCalculator.cs`: `CalculateSs(mapPath, mods)` returns the pp of an SS on that map with those mods.
- `MapCache.cs`: downloads a beatmap file once from osu!, saves it in `%APPDATA%\OsuChokeTracker\mapcache`, waits 600 ms after each download.
- `CredentialStore.cs`: saves, loads and deletes the Client ID and Secret, encrypted with Windows (DPAPI) in `%APPDATA%\OsuChokeTracker\credentials.dat`. Only readable by this Windows account.
- `App.axaml`: the theme. Dark theme, the named colors and brushes (see "Colors" below), and the `accent` button style.
- `MainWindow.axaml`: the window layout. A Grid holds two screens: `MainPanel` (search, filters, cards, paging) and `CredentialsPanel`. The cards come from an `ItemsControl` (`CardsList`) with a `WrapPanel` and a `DataTemplate`.
- `MainWindow.axaml.cs`: click handlers, filtering, sorting, paging, building the cards, the SS calculation (`LoadSsAsync`), saving and loading credentials, logout, opening the card links.
- `ConfirmWindow.axaml` and `.axaml.cs`: the "Are you sure you want to logout?" window. Returns true or false to `LogoutButton_Click`.
- `Program.cs`, `App.axaml.cs`: Avalonia startup files from the template.

## Colors (App.axaml)

All colors are named so the settings tab can change them later. Windows use `{DynamicResource ...}`.

- Colors: `BgColor` #0f0b1a, `CardColor` #181226, `LineColor` #2a2140, `TextColor` #f3effa, `MutedColor` #a59fb8, `AccentStartColor` #7c3aed, `AccentEndColor` #c026d3, `AccentLightStartColor` #a78bfa, `AccentLightEndColor` #e879f9.
- Brushes: `BgBrush`, `CardBrush`, `LineBrush`, `TextBrush`, `MutedBrush`, `AccentBrush` (purple to magenta gradient, for buttons), `AccentTextBrush` (lighter gradient, for the gain number).
- Buttons with `Classes="accent"` get the gradient, including hover and pressed states.

## Things that are easy to forget

- Top 200 plays = 2 requests, offsets 0 and 100, 100 plays each. URL shape: `/api/v2/users/{id}/scores/best?legacy_only=0&include_fails=0&mode=osu&limit=100&offset=N`.
- No `x-api-version` header is sent, so play statistics use the names `count_300`, `count_100`, `count_50`, `count_miss`.
- `accuracy` comes as 0 to 1. Multiply by 100 for a percent.
- `type` of `"solo_score"` means a lazer play. Anything else is stable.
- `mods` are plain strings like `["HR"]`. Stable plays do NOT include CL, so `GetCalcMods()` adds it.
- Max accuracy filter is strict: anything at or above the cap is hidden, regardless of misses.
- A slider break costs combo but is not counted as a miss. The `perfect` field in the plays JSON should be false for any non-FC (not yet used or verified).
- Weighted total = all plays sorted high to low, each multiplied by 0.95 to the power of its position, then added up.
- Beatmap files download from `https://osu.ppy.sh/osu/{beatmap id}`. osu! returns 429 if requests come too fast, so wait about 600 ms between downloads and cache every map on disk.
- Only 1.5x DT is ranked, so custom-rate plays never appear in top plays.
- SS pp is calculated only for the plays on the current page, in the background, when "Show SS pp" is ticked. The first time each map takes about 600 ms (download); after that it is instant.
- The "Search" button is still named `SubmitButton` in the code (`SubmitButton_Click`). Only its text changed.
- Card links: "Beatmap page" opens `https://osu.ppy.sh/beatmapsets/{set id}#osu/{beatmap id}` in the browser. "osu!direct" uses `osu://b/{beatmap id}`, the same link the osu! website uses for both stable and lazer. Both buttons store their link in `Tag` and share one click handler, `OpenLink_Click`.
- Which program opens an `osu://` link is decided by Windows, and on this PC that is stable. Lazer does not show up as a choice in Windows' default apps. So the "osu!direct: Lazer" switch (`LazerSwitch`) starts lazer itself: `%LOCALAPPDATA%\osulazer\current\osu!.exe` with the link as its argument. If lazer is installed somewhere else, the app shows "Could not find osu!(lazer) at ...".
- The lazer switch is NOT saved between launches yet. Saving it is the next piece (`AppSettings.cs` and `SettingsStore.cs`, settings in `%APPDATA%\OsuChokeTracker\settings.json`).
- A `[JsonPropertyName("...")]` must sit directly above the property it names. Do not put other properties between them.
- The editor can show red marks on new classes or Click names until you run `dotnet build`. Build first, then reload the window if the red stays.
- Build warnings NU1902 and NU1903 (AutoMapper, SixLabors.ImageSharp) come from the calculator package's dependencies. Low risk for this app, because it never processes untrusted files with them. Updating the package later may clear them.
- Control names in the window: `UsernameBox`, `SubmitButton`, `LogoutButton`, `LazerSwitch`, `MinPpBox`, `MaxAccBox`, `SortBox`, `OrderBox`, `PpPg`, `SsBox`, `MissesBox`, `LazerBox`, `OutputText`, `CardsList`, `PrevButton`, `PageLabel`, `NextButton`, `MainPanel`, `CredentialsPanel`, `ClientIdBox`, `ClientSecretBox`, `SaveCredsButton`, `CredsStatus`.

## The pp calculator (in the app)

- Uses the game's own code: NuGet package `ppy.osu.Game.Rulesets.Osu` (version 2026.1203.0). Experiment project: `C:\Projects\GameCalc`. Reference tool (read only): `C:\Projects\osu-tools` (PerformanceCalculator).
- For stable plays, CL is added before calculating or the pp comes out too high.
- For non-CL (lazer) plays, `LargeTickMiss = 0` and `SliderTailHit = slider count` are added to the hit statistics.
- Older calculators (rosu-pp-js, Rosu.Net) overshoot on some maps and are not CL-aware. Do not go back to them.
- `osu.Game.Resources.dll` (about 135 MB) is not needed for the calculation. The real build must exclude it and the other unused files (still to do).
- Known small gap: the C# calculator gives 478.31 where the tool gives 478.97 (HR map). Only the "reading" term differs (about 0.14%). Stable play: 221.59 vs 221.61. Left as is for now. Fallback if it matters: run PerformanceCalculator as a separate program.
- The package `System.Security.Cryptography.ProtectedData` was also added (for the credential encryption).

## How to check the pp is right

Compare against the osu! client for these two plays:

- Stable SS with DT, beatmap file `4179442.osu`: API pp is 221.607. With DT only the calculator says 235.58, with DT + CL it says 221.61. The CL version is the correct one.
- HR play on beatmap 5682373 (Heartless, Cut Ver.): the client shows about 479 for an SS. The app shows 478.31 and the tool gives 478.97.

If a future change makes these numbers differ from the client, something is wrong.

## If osu! changes something

1. If pp numbers drift: update the calculator package to the newest version, rebuild, then re-check the two plays above.
2. If a request fails: note which one (token, user lookup, scores, or map download) and the error message. Fix that method in `OsuApi.cs` or `MapCache.cs`.
3. If JSON fields change names: update the matching property in `Play.cs`. The `[JsonPropertyName("...")]` is the name osu! sends.
4. If the credentials stop working: click Log out, make sure the Client ID and Secret are still valid on the osu! website (Settings, OAuth), and enter them again.
5. If the card links stop working: check the link shapes in the "Things that are easy to forget" list against the osu! website's own buttons.

## Done so far

Connect to osu!, plays list, filters (minimum pp, maximum accuracy, only misses, lazer only), sorting with high-to-low and low-to-high, paging, live updates, the pp calculator inside the app, map download and cache, SS pp and Play gain per play, credentials screen, encrypted saving, Log out with confirmation, dark theme with named colors, gradient buttons, the card grid, beatmap page and osu!direct links on each card, the lazer switch, Search button text.

## Not done yet (in this order)

1. Save the lazer switch between launches (`AppSettings`, `SettingsStore`).
2. Cover image on each card (download, show, cache on disk).
3. Profile gain (add up the weighted total with one play's pp swapped for its SS pp).
4. "Most Gain" sorting. The option is in the Sort by list but is not wired up yet. It needs SS calculated for all filtered plays.
5. Trimming the build size (exclude `osu.Game.Resources.dll` and other unused files).
6. Settings tab: color wheel, brightness, hex box, reset, and a setting for the lazer location.
7. Custom minimize, maximize and close buttons.
8. Custom scroll bar.
9. Packaging and the comparison with Electron.
10. Optional: use the `perfect` field to catch slider-break chokes. Log in with osu!.

## Never

- Never put the Client Secret in any file in this project or in a Git repository.
- Never share the Client Secret with anyone. If it is ever exposed, reset it on the osu! website (Settings, OAuth).
