# Osu! Choke Tracker (C# / Avalonia)

Last updated: 2026-12-05

## What this is

A desktop app. You enter your own osu! API credentials once, type an osu! username, and it loads that player's top 200 plays. It shows the ones with room to improve (misses, low accuracy) as a grid of cards with the map cover, and shows how much pp an SS would gain on each play and on the whole profile. Each card links to the beatmap page and to osu!direct. Built with C# and Avalonia, rebuilt from an Electron version so the two can be compared (size, startup time, looks, pp accuracy, effort).

Electron version (finished, packaged): `C:\Users\leeeb\OneDrive\Desktop\Osu project`
Electron numbers to compare against: 370 MB unzipped, 159 MB zipped, about 0.5 s startup.

## How to run it

1. Open `C:\Projects\OsuChokeTracker` in VS Code and open a terminal there (the prompt should end in `...\OsuChokeTracker>`).
2. `dotnet build`, then `dotnet run`.
3. First launch shows the credentials screen. Enter your osu! Client ID and Client Secret (osu! website: Settings, then OAuth, then New OAuth Application, callback URL `http://localhost:7270/`), then click "Save and continue".
4. After that the app opens straight on the main screen. The "Log out" button deletes the saved credentials and goes back to the credentials screen.

The credentials are typed only into the app. Never write the real values in any file or in Git.

## How to make the release build

```
dotnet publish -c Release -r win-x64 --self-contained false -o C:\Projects\publish-test
```

- Output goes outside the project so `git add .` never picks it up.
- `--self-contained false` leaves out the .NET runtime, so the PC needs .NET installed. A self-contained build would be bigger. Measure both for the Electron comparison.
- Current size: 104 MB.
- `OsuChokeTracker.csproj` has a target called `TrimPublish` that removes every `.pdb` file and `osu.Game.Resources.dll` (129 MB) from the publish output. It only affects `dotnet publish`, not `dotnet run`.
- List the biggest files in a build: `Get-ChildItem C:\Projects\publish-test -Recurse | Sort-Object Length -Descending | Select-Object -First 10 Name, @{n='MB';e={[math]::Round($_.Length/1MB,1)}}`

## What each file does

- `OsuApi.cs`: talks to osu! (get a token, turn a username into a user ID, get the top 200 plays as 2 requests).
- `Play.cs`: the classes the plays JSON is turned into (`Play`, `PlayStats`, `MapInfo`, `MapSetInfo`, `CoverInfo`). `Play` also has `GetCalcMods()` (adds CL for stable plays), `SsPp`, `SsReady` and `Gain`. `CoverInfo.Card` reads `card@2x` from the JSON.
- `PlayCard.cs`: what one card shows, as ready-made text (title, accuracy, misses, pp, SS pp, gain, profile gain, the link URLs) plus the cover image. `ShowPlays()` builds a list of these and the window draws one card for each. `Cover` raises `PropertyChanged` so the picture appears when it finishes loading.
- `ProfileMath.cs`: `WeightedTotal(List<double>)` sorts pp high to low and adds each times 0.95 to the power of its position.
- `MapFile.cs`: wraps a decoded beatmap so the game's calculator can use it.
- `PpCalculator.cs`: `CalculateSs(mapPath, mods)` returns the pp of an SS on that map with those mods.
- `MapCache.cs`: downloads a beatmap file once from osu!, saves it in `%APPDATA%\OsuChokeTracker\mapcache`, waits 600 ms after each download.
- `CoverCache.cs`: downloads a cover once, saves it as `{set id}.jpg` in `%APPDATA%\OsuChokeTracker\covercache`. Returns null if the download fails.
- `CredentialStore.cs`: saves, loads and deletes the Client ID and Secret, encrypted with Windows (DPAPI) in `%APPDATA%\OsuChokeTracker\credentials.dat`. Only readable by this Windows account.
- `AppSettings.cs` and `SettingsStore.cs`: the settings (`UseLazer`, and `AccentStart`, the accent color as hex text with default `#7c3aed`) saved as JSON in `%APPDATA%\OsuChokeTracker\settings.json`. Missing or broken file gives defaults. A valid JSON file with a bad color text is NOT handled yet (see "Not done yet").
- `App.axaml`: the theme. Dark theme, the named colors and brushes (see "Colors" below), and the `accent` button style.
- `MainWindow.axaml`: the window layout. A Grid holds three screens: `MainPanel` (search, filters, cards, paging), `CredentialsPanel` and `SettingsPanel` (a `ColorView` named `AccentPicker` with a wheel, plus Reset colors and Back buttons). The cards come from an `ItemsControl` (`CardsList`) with a `WrapPanel` and a `DataTemplate`.
- `MainWindow.axaml.cs`: click handlers, filtering, sorting, paging, building the cards, the SS calculation (`LoadSsAsync`), loading covers (`LoadCoversAsync`), saving and loading credentials and settings, logout, opening the card links.
- `ConfirmWindow.axaml` and `.axaml.cs`: the "Are you sure you want to logout?" window. Returns true or false to `LogoutButton_Click`.
- `Program.cs`, `App.axaml.cs`: Avalonia startup files from the template.

## Colors (App.axaml)

All colors are named so the settings tab can change them later. Windows use `{DynamicResource ...}`.

- Colors: `BgColor` #0f0b1a, `CardColor` #181226, `LineColor` #2a2140, `TextColor` #f3effa, `MutedColor` #a59fb8, `AccentStartColor` #7c3aed, `AccentEndColor` #c026d3, `AccentLightStartColor` #a78bfa, `AccentLightEndColor` #e879f9.
- Brushes: `BgBrush`, `CardBrush`, `LineBrush`, `TextBrush`, `MutedBrush`, `AccentBrush` (purple to magenta gradient, for buttons), `AccentTextBrush` (lighter gradient, for the gain number).
- Buttons with `Classes="accent"` get the gradient, including hover and pressed states.

## Settings screen and colors

- The Settings button (top row, next to Log out) hides `MainPanel` and shows `SettingsPanel`. Back does the reverse.
- The picker is `ColorView` from the NuGet package `Avalonia.Controls.ColorPicker` (12.2.1, same version as the other Avalonia packages). `ColorSpectrumShape="Ring"` makes the spectrum a wheel. It has a brightness slider and a hex box built in.
- The package needs its own styles. `App.axaml` has `<StyleInclude Source="avares://Avalonia.Controls.ColorPicker/Themes/Fluent2.axaml" />` under `<Fluent2Theme />`. The path `Themes/Fluent/Fluent.xaml` (from the docs) crashes the app at startup with this theme. Without the include, the picker is invisible.
- The brushes in `App.axaml` use `{DynamicResource ...Color}` for their colors. With `StaticResource` they would never update when a color changes at runtime.
- `AccentPicker_ColorChanged` writes `e.NewColor` (a real `Color`, not text) into `Application.Current.Resources["AccentStartColor"]`, stores the hex text in `_settings.AccentStart` and saves the settings file. Reset colors just sets the picker back to `#7c3aed`, which fires the same handler.
- In the constructor the order matters: load `_settings` first, THEN set `AccentPicker.Color` from `_settings.AccentStart`. Setting the picker fires `ColorChanged`, which saves. If it runs before the settings are loaded, it overwrites `settings.json` with defaults and loses the lazer switch.
- Only the accent START color is editable so far. The end of the gradient and the other colors are fixed in `App.axaml`.
- The XAML preview panel in VS Code often shows errors about `ColorView` until you run `dotnet build`. Trust the build and the real app, not the preview.

## Logo (chosen, to be used as the program icon)

- Design: a white ring on the purple to magenta gradient rounded square. The ring is open at the upper right, with the broken-off pieces flying out of the gap and getting smaller the further they go (two dashes, then two dots). It stands for a combo break. No text on it.
- It is meant to be the window icon, the taskbar icon and the exe icon in the final package. That needs a `.ico` file made from the SVG below (sizes 16, 32, 48, 256). Do this at step 7 (packaging), not before.
- Why this one: a plain open ring looks like a refresh or power icon, so the pieces flying out are what make it read as "broken". Keep the pieces shrinking outward so it does not turn into a loading spinner.
- Colors: gradient from `#7c3aed` (top left) to `#c026d3` (bottom right), the same as `AccentStartColor` and `AccentEndColor`. The ring and pieces are white.
- The SVG source (120 by 120). Save it as `logo.svg` somewhere safe:

```
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 120 120"><defs><linearGradient id="g" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#7c3aed"/><stop offset="1" stop-color="#c026d3"/></linearGradient></defs><rect width="120" height="120" rx="28" fill="url(#g)"/><path d="M86.0 66.0 A28 28 0 1 1 42.3 42.8" stroke="#fff" stroke-width="12.0" stroke-linecap="round" fill="none" opacity="1"/><path d="M52.0 29.6 A28 28 0 0 1 62.7 29.4" stroke="#fff" stroke-width="11.0" stroke-linecap="round" fill="none" opacity="1"/><path d="M80.7 27.2 A28 28 0 0 1 85.5 30.5" stroke="#fff" stroke-width="9.0" stroke-linecap="round" fill="none" opacity="0.95"/><circle cx="103.0" cy="40.0" r="4.6" fill="#fff" opacity="0.9"/><circle cx="63.7" cy="11.3" r="3.2" fill="#fff" opacity="0.8"/></svg>
```

- At small sizes (taskbar, 16 px) the stroke should be a bit thicker so the ring still reads. When making the `.ico`, make the small sizes with thicker strokes.

## Custom window bar and scroll bar

Window bar (built, works):
- `<Window>` has `WindowDecorations="BorderOnly"` AND `ExtendClientAreaToDecorationsHint="True"`. Without the second one, Windows leaves a solid grey band (about 7 px, `#2B2B2B`) above the app.
- The top strip is a `Border` with `Background="Transparent"` (so the empty strip can be clicked) and `WindowDecorationProperties.ElementRole="TitleBar"`. That role gives double-click to maximize and resizing from the edges, but NOT dragging. Dragging is `PointerPressed="TitleBar_PointerPressed"` which calls `BeginMoveDrag(e)` when the left button is down.
- The `ElementRole` on the three buttons did nothing in this app. They work through normal `Click` handlers (`MinButton_Click`, `MaxButton_Click` toggles maximize, `CloseButton_Click` calls `Close()`).
- Look: no title, no icon, no line under the strip. The panels under it use a top margin of 0 (`Margin="16,0,16,16"`) because the strip already gives the space.
- Button styles are in `App.axaml`: `Button.winbtn` (rounded square, transparent, muted icon), `:pointerover` (text color icon, `#14FFFFFF` highlight on `/template/ ContentPresenter#PART_ContentPresenter`), and `Button.winbtn.close` for the soft red hover (`#2EE5484D` background, `#FF8589` icon). The close button has `Classes="winbtn close"`.
- Possible later setting: a "dots" style for the buttons (three small circles, macOS style).

Scroll bar (done):
- The app uses `Fluent2Theme`, so the resource names come from the `Avalonia.Themes.Fluent2` package. They were found by scanning `Avalonia.Themes.Fluent2.dll` for text starting with `ScrollBar`. Names are case-sensitive and a wrong name is silently ignored, so there is no error when a name is wrong.
- In `Application.Resources`: `ScrollBarThumbBackground` (the resting color, `#3A2F55`), `ScrollBarThumbFillPointerOver` (`#7C3AED`), `ScrollBarThumbFillPressed` (`#A78BFA`), `ScrollBarTrackFillPointerOver` (dark track `#140F22`), and `ScrollBarVerticalThumbCollapsedTransform` as a `ScaleTransform` with `ScaleX="0.5"` (resting thumb is about 3 px wide, expanded is about 6 px).
- Other names that exist if needed: `ScrollBarSize`, `ScrollBarThumbThickness`, `ScrollBarThumbCornerRadius`, `ScrollBarTrackFill`, `ScrollBarThumbFillDisabled`.
- Names that do NOT exist in this theme (do nothing): `ScrollBarThumbFill`, `ScrollBarPanningThumbBackground`.
- The arrow buttons are hidden with a style in `Application.Styles`: selector `ScrollBar /template/ RepeatButton`, setter `IsVisible` = `False`.
- The scroll bar already grows on hover by itself (this is the theme's own behavior).
- Gradients (the "hot" pair): `ScrollBarThumbFillPointerOver` is a top-to-bottom `LinearGradientBrush` (`StartPoint="0%,0%" EndPoint="0%,100%"`) from `#7C3AED` to `#FF4FD8`, and `ScrollBarThumbFillPressed` goes from `#A78BFA` to `#FFB3F0`. The gradient needs a normal closing tag, not `/>`. The first version used the button colors (`#7C3AED` to `#C026D3`) and looked too tame on a thumb this thin.
- Possible experiment: `ScrollBarThumbThickness` for a wider expanded thumb (not tested).

## Things that are easy to forget

- Top 200 plays = 2 requests, offsets 0 and 100, 100 plays each. URL shape: `/api/v2/users/{id}/scores/best?legacy_only=0&include_fails=0&mode=osu&limit=100&offset=N`.
- No `x-api-version` header is sent, so play statistics use the names `count_300`, `count_100`, `count_50`, `count_miss`.
- `accuracy` comes as 0 to 1. Multiply by 100 for a percent.
- `type` of `"solo_score"` means a lazer play. Anything else is stable.
- `mods` are plain strings like `["HR"]`. Stable plays do NOT include CL, so `GetCalcMods()` adds it.
- Max accuracy filter is strict: anything at or above the cap is hidden, regardless of misses.
- A slider break costs combo but is not counted as a miss. The `perfect` field in the plays JSON should be false for any non-FC (not yet used or verified).
- Weighted total = all plays sorted high to low, each multiplied by 0.95 to the power of its position, then added up.
- Profile gain = weighted total with that one play's pp swapped for its SS pp, minus the weighted total now. It uses all 200 plays, not only the filtered ones. For a play at the top of the list it equals the play gain.
- Beatmap files download from `https://osu.ppy.sh/osu/{beatmap id}`. osu! returns 429 if requests come too fast, so wait about 600 ms between downloads and cache every map on disk.
- Only 1.5x DT is ranked, so custom-rate plays never appear in top plays.
- SS pp is calculated in the background. Normally only for the plays on the current page, when "Show SS pp" is ticked. With the sort set to Most Gain (index 3 in `SortBox`) it is calculated for ALL filtered plays, even if "Show SS pp" is off. The first time each map takes about 600 ms (download), so a first Most Gain run can take a couple of minutes. After that it is instant.
- The condition at the bottom of `ShowPlays` needs the brackets: `(showSs || needAll) && !_calculating && ...`. Without them it can start a second calculation while one is running.
- The "Search" button is still named `SubmitButton` in the code (`SubmitButton_Click`). Only its text changed.
- Card links: "Beatmap page" opens `https://osu.ppy.sh/beatmapsets/{set id}#osu/{beatmap id}` in the browser. "osu!direct" uses `osu://b/{beatmap id}`, the same link the osu! website uses for both stable and lazer. Both buttons store their link in `Tag` and share one click handler, `OpenLink_Click`.
- Which program opens an `osu://` link is decided by Windows, and on this PC that is stable. Lazer does not show up as a choice in Windows' default apps. So the "osu!direct: Lazer" switch (`LazerSwitch`) starts lazer itself: `%LOCALAPPDATA%\osulazer\current\osu!.exe` with the link as its argument. If lazer is installed somewhere else, the app shows "Could not find osu!(lazer) at ...". The switch position is saved in `settings.json` and restored at startup.
- Covers: the picture URL comes from the plays JSON (`beatmapset.covers`, field `card@2x`), not built by hand. Cards show a purple placeholder band, then the picture when the download finishes. Pictures are decoded at 560 px wide. Delete the `covercache` folder to force a re-download.
- A `[JsonPropertyName("...")]` must sit directly above the property it names. Do not put other properties between them.
- The editor can show red marks on new classes or Click names until you run `dotnet build`. Build first, then reload the window if the red stays.
- Build warnings NU1902 and NU1903 (AutoMapper, SixLabors.ImageSharp) come from the calculator package's dependencies. Low risk for this app, because it never processes untrusted files with them. Updating the package later may clear them. Warnings CA1416 on `CredentialStore.cs` only say the encryption is Windows-only, which is fine.
- The `.pdb` files in the build come inside the SkiaSharp and HarfBuzzSharp NuGet packages, so build switches like `DebugType=none` do not remove them. The `TrimPublish` target does.
- Control names in the window: `UsernameBox`, `SubmitButton`, `LogoutButton`, `LazerSwitch`, `MinPpBox`, `MaxAccBox`, `SortBox`, `OrderBox`, `PpPg`, `SsBox`, `MissesBox`, `LazerBox`, `OutputText`, `CardsList`, `PrevButton`, `PageLabel`, `NextButton`, `MainPanel`, `CredentialsPanel`, `ClientIdBox`, `ClientSecretBox`, `SaveCredsButton`, `CredsStatus`.

## The pp calculator (in the app)

- Uses the game's own code: NuGet package `ppy.osu.Game.Rulesets.Osu` (version 2026.1203.0). Experiment project: `C:\Projects\GameCalc`. Reference tool (read only): `C:\Projects\osu-tools` (PerformanceCalculator).
- For stable plays, CL is added before calculating or the pp comes out too high.
- For non-CL (lazer) plays, `LargeTickMiss = 0` and `SliderTailHit = slider count` are added to the hit statistics.
- Older calculators (rosu-pp-js, Rosu.Net) overshoot on some maps and are not CL-aware. Do not go back to them.
- `osu.Game.Resources.dll` (about 129 MB) is not needed for the calculation. It is left out of the release build by `TrimPublish`, and the SS numbers were re-checked on the published build and matched.
- Known small gap: the C# calculator gives 478.31 where the tool gives 478.97 (HR map). Only the "reading" term differs (about 0.14%). Stable play: 221.59 vs 221.61. Left as is for now. Fallback if it matters: run PerformanceCalculator as a separate program.
- The package `System.Security.Cryptography.ProtectedData` was also added (for the credential encryption).

## How to check the pp is right

Compare against the osu! client for these two plays:

- Stable SS with DT, beatmap file `4179442.osu`: API pp is 221.607. With DT only the calculator says 235.58, with DT + CL it says 221.61. The CL version is the correct one.
- HR play on beatmap 5682373 (Heartless, Cut Ver.): the client shows about 479 for an SS. The app shows 478.31 and the tool gives 478.97.

Numbers seen in the app for YaXeno's plays (same in the debug and the release build): Heartless (HR) 478.31, Heartless (NM, Uri's Extra) 380.10, Mou li kai? 380.86, Domino 345.15, Daidai Genome 430.98, Yuki no Hana 299.57. If a future change makes these differ, something is wrong (unless the plays or the calculator package changed).

## If osu! changes something

1. If pp numbers drift: update the calculator package to the newest version, rebuild, then re-check the plays above.
2. If a request fails: note which one (token, user lookup, scores, or map download) and the error message. Fix that method in `OsuApi.cs` or `MapCache.cs`.
3. If JSON fields change names: update the matching property in `Play.cs`. The `[JsonPropertyName("...")]` is the name osu! sends.
4. If the credentials stop working: click Log out, make sure the Client ID and Secret are still valid on the osu! website (Settings, OAuth), and enter them again.
5. If the card links stop working: check the link shapes in the "Things that are easy to forget" list against the osu! website's own buttons.
6. If covers stop showing: check that `beatmapset.covers` still has a `card@2x` field in the plays JSON, and whether `covercache` fills with `.jpg` files.

## Done so far

Settings screen with a color wheel for the accent color, Reset colors, the accent color saved between launches (tested, works), Connect to osu!, plays list, filters (minimum pp, maximum accuracy, only misses, lazer only), sorting with high-to-low and low-to-high, paging, live updates, the pp calculator inside the app, map download and cache, SS pp and Play gain per play, credentials screen, encrypted saving, Log out with confirmation, dark theme with named colors, gradient buttons, the card grid, beatmap page and osu!direct links on each card, the lazer switch and saving it between launches, Search button text, cover images with a disk cache, Profile gain, Most Gain sorting, build trimming (104 MB without the .NET runtime), custom window bar with working minimize, maximize and close buttons (6g), custom scroll bar with gradient on hover and drag (6h).

## Not done yet (in this order)

1. Packaging and the comparison with Electron: size with and without the .NET runtime, startup time, pp accuracy. Also make the `.ico` from the logo SVG and set it as the window icon and the exe icon.
2. Color customizing, last: one swatch row (a dropdown `ColorPicker` with the wheel) for each of the 9 colors, saving all 9 colors, Reset colors for all 9, and hardening so a bad saved color falls back to the default instead of crashing the app at startup. Maybe also a setting for the lazer location.
3. Optional, parked: use the `perfect` field to catch slider-break chokes. Log in with osu!. Fade at the bottom of the covers. Cut the build further (more unused game files, for example the `av*.dll` video files).

## Ideas for later releases (not planned yet)

Only the first one is simple. None of these are started.

- **Fixed chokes.** Each time a user is searched, save the current choke list (map, mods, misses, accuracy, pp) in a file in `%APPDATA%\OsuChokeTracker\`. Next search, compare with the saved list: the same map and mods with fewer misses, a full combo or higher pp counts as fixed. Gives a "fixed since last time" count. Only covers the top 200 plays, so a fix that does not beat a score in that list is not seen. The recent scores endpoint of the API can catch some of those, but only a limited window of plays.
- **Where the pp is being missed.** Near the top of the program, show an average of the pp lost across the chokes, and split it by map type. A first version can use the aim, speed and accuracy difficulty values the pp calculator already gives (high speed and low aim means stream or stamina, high aim and low speed means jumps). Finer labels (stream, finger control, tech) are not in the calculator and would need pattern detection on the map file, which only gives rough guesses.
- **Replay analysis.** Read the replay files and give tips on what to improve: timing habits (early or late, how steady), where a play broke, and aim offset relative to the circle centers (overaim and underaim). A replay has every cursor position and key press, so it is more reliable than reading the game's memory live. Stable and lazer store replays differently. osu!lazer seems to have an accuracy heatmap on its results screen, but this is not confirmed and the osu! API does not send it.
- **Live game data.** Needs a separate memory-reading tool and works differently for stable and lazer. Much bigger and more fragile than replay analysis, so only if the others are not enough. Check osu!'s rules and the tool's terms first.

## Never

- Never put the Client Secret in any file in this project or in a Git repository.
- Never share the Client Secret with anyone. If it is ever exposed, reset it on the osu! website (Settings, OAuth).
