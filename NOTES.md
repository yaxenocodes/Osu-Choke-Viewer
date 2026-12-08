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

Three ways, all published outside the project so `git add .` never picks them up:

```
dotnet publish -c Release -r win-x64 --self-contained false -o C:\Projects\publish-fd
dotnet publish -c Release -r win-x64 --self-contained true -o C:\Projects\publish-sc
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishReadyToRun=true -o C:\Projects\publish-r2r
```

- `--self-contained false` (fd) leaves out the .NET runtime, so the PC needs .NET installed. `--self-contained true` (sc) includes it. `PublishReadyToRun` (r2r) precompiles the code so the app starts faster, at the cost of a bigger folder.
- `OsuChokeTracker.csproj` has a target called `TrimPublish` that removes every `.pdb` file and `osu.Game.Resources.dll` (129 MB) from the publish output. It only affects `dotnet publish`, not `dotnet run`.
- The app icon is `logo.ico` in the project folder. `<ApplicationIcon>` in the csproj sets the exe icon, `<AvaloniaResource Include="logo.ico"/>` packs it into the app, and `Icon="/logo.ico"` on the `<Window>` tag sets the window and taskbar icon.
- List the biggest files in a build: `Get-ChildItem C:\Projects\publish-fd -Recurse | Sort-Object Length -Descending | Select-Object -First 10 Name, @{n='MB';e={[math]::Round($_.Length/1MB,1)}}`
- Zip a folder for the size comparison with `tar -a -c -f C:\Projects\x.zip -C C:\Projects\publish-fd *`. Do NOT use `Compress-Archive` for this: it skipped files and gave a wrong size.
- Measure startup (time until the window exists), run it a few times and ignore the first run:
  `$sw=[Diagnostics.Stopwatch]::StartNew(); $p=Start-Process "C:\Projects\publish-fd\OsuChokeTracker.exe" -PassThru; while($p.MainWindowHandle -eq 0){Start-Sleep -Milliseconds 10; $p.Refresh()}; $sw.Stop(); $sw.ElapsedMilliseconds; $p.CloseMainWindow() | Out-Null`

Trimming the build (Dec 7, 2026): `OsuChokeTracker.csproj` has `<SatelliteResourceLanguages>en</SatelliteResourceLanguages>` and a `DropFiles` property (file names between semicolons, starting and ending with `;`, no spaces) used by one `ResolvedFileToPublish Remove=... Condition="$(DropFiles.Contains(';%(Filename)%(Extension);'))"` line in the `TrimPublish` target. The files to drop were found by running the published exe, using every feature, and listing the files that were never loaded (`(Get-Process OsuChokeTracker).Modules`). Never delete files from the publish folder by hand (deps.json still lists them). Dropped: ImageSharp, libveldrid-spirv, SharpCompress, the av* video libraries, FFmpeg.AutoGen, realm-wrappers, bass*, SDL2 and SDL3 with their -CS wrappers, vk, Veldrid, Vortice, stbi, the sqlite files, MongoDB.Bson, TagLibSharp, MessagePack, Markdig, Commons.Music.Midi, Humanizer, HidSharpCore, OpenTabletDriver. Result: 106 MB to 75.6 MB zipped with tar. A single-file publish and a framework-dependent build were considered and not chosen (slower first start; users would need .NET 11). Before every publish, delete the old publish folder first.

## Comparison with the Electron version (measured Dec 6, 2026)

| Build | Unzipped | Zipped | Startup (warm runs) |
|---|---|---|---|
| Electron | 370 MB | 159 MB | about 0.2 s (724, 235, 200 ms) |
| C#, no .NET runtime (fd) | 105.2 MB | 40.0 MB | about 1.3 to 1.6 s |
| C#, with .NET runtime (sc) | 188.1 MB | 76.7 MB | about 1.3 s |
| C#, with runtime + ReadyToRun (r2r) | 261.4 MB | 105.6 MB | about 0.8 s |

- Startup is the time until the window exists, not until it is drawn, so Electron's real time to a usable window is probably a bit longer than its number. Even so C# is clearly slower. The startup code is light (no network, no calculator), so the time is probably Avalonia building the window: theme, Inter font, and maybe the color wheel (`ColorView`), which is created at startup even though the Settings screen is hidden. Not tested. If it is worth chasing: remove the wheel from startup and measure, then create it only when Settings is opened.
- pp accuracy, same six plays (C# fd build, identical in the r2r build and the dev build): Heartless HR 478.31 (Electron 508.20), Heartless NM 380.10 (402.97), Mou li kai? 380.86 (377.96), Domino 345.15 (368.09), Daidai Genome 430.98 (418.20), Yuki no Hana 299.57 (292.10). The osu! client shows about 479 for Heartless HR, so C# is within about 0.15% and Electron is about 6% too high. Electron is off in both directions (+6% to -3%), which fits its older calculator. Only one of the six has a reference value from the game.
- Verdict: the C# app is preferred (smaller, accurate pp, better looks). Electron still wins on startup. Time spent on each was not written down.

## Release (version 1.0.0, Dec 6, 2026)

- `<Version>1.0.0</Version>` is in `OsuChokeTracker.csproj`. Tag `v1.0.0` is pushed and a GitHub Release exists on the private repo `yaxenocodes/Osu-Choke-Viewer`.
- The zip is `C:\Projects\OsuChokeTracker-1.0.0-win-x64.zip`: the self-contained ReadyToRun build (`publish-r2r`), about 106 MB zipped. It works on any 64-bit Windows 10 or 11 PC with nothing to install (Windows 10 was not tested). Keep the zip and the `publish-*` folders outside the project folder.
- Each user needs their own osu! Client ID and Secret (osu! website, Settings, OAuth, New OAuth Application, any callback URL such as `http://localhost`). Windows shows "protected your PC" because the app is not signed: More info, then Run anyway.
- The repo is private, so only people added as collaborators can open the release page, and they can also read the code. To share without showing code: send the zip directly (Google Drive or OneDrive, the file is too big for free Discord uploads) or make a SEPARATE public repo that only holds releases and README (its "Source code" downloads then contain only the README). GitHub always adds "Source code" zip and tar.gz to every release and this cannot be switched off. Public repo for this one is not decided.
- The compiled app can be decompiled by anyone determined (it is .NET). Obfuscation only slows that down. To make the code public later: check the git history for secrets first (the whole history becomes public), and choose a license on purpose.
- A `README.md` draft was written (what it does, download, how to get osu! keys, using it, where data is stored, FAQ, credits). Check its filter list, the "within about 0.15%" claim and "Windows 10 or 11" before publishing it.
- Credits still to add: in the csproj `<Authors>`, `<Product>`, `<Copyright>`, `<Description>` (shown in the exe's Properties, Details tab); an optional "Made by" line at the bottom of the Settings screen; and a `THIRD-PARTY-NOTICES.txt` in the zip listing the open-source parts (Avalonia, the osu! pp code, the Inter font). Check each package's license page first. `osu.Game.Resources.dll` (skins and sounds) stays out of the build on purpose: its license is stricter than the code's.
- Still to do from before: reset the osu! Client Secret that was exposed earlier, and delete `C:\projects\git-old`.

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

Settings screen with a color wheel for the accent color, Reset colors, the accent color saved between launches (tested, works), Connect to osu!, plays list, filters (minimum pp, maximum accuracy, only misses, lazer only), sorting with high-to-low and low-to-high, paging, live updates, the pp calculator inside the app, map download and cache, SS pp and Play gain per play, credentials screen, encrypted saving, Log out with confirmation, dark theme with named colors, gradient buttons, the card grid, beatmap page and osu!direct links on each card, the lazer switch and saving it between launches, Search button text, cover images with a disk cache, Profile gain, Most Gain sorting, build trimming (104 MB without the .NET runtime), custom window bar with working minimize, maximize and close buttons (6g), custom scroll bar with gradient on hover and drag (6h), the app icon, release builds and the measured comparison with Electron (size, startup, pp).

Phase 8 progress (Dec 7, 2026): the place of each play in the top 200 is shown on the card (`Rank`, set from the list order after loading; stays the same when filtering or sorting; done and tested). 8a: the no-choke calculation (`CalculateNoChoke`) and the No-choke value on the card are done and match Bathbot closely; the "Gain based on" switch (two RadioButtons with a shared `seg` style in App.axaml, on the right of the filter row) is done and drives the big gain number, the profile gain and the Most Gain sort; the side-by-side If SS / No-choke boxes from the design are not done yet (the card still shows them as two stacked lines). 8e (choke rule with the `perfect` field) is done. 8g (bigger difficulty name on its own line with a length limit and tooltip) is done. 8d (remember the last username and load the plays on startup) is done and tested; Log out keeps the saved username.

## Not done yet (in this order)

The owner is taking a few days off. Pick up here. Order swapped on Dec 6, 2026: the no-choke work (Phase 8) now comes before the color customizing (Phase 9).

1. Phase 8, no-choke pp (like Bathbot's nochoke command, see the ideas section): 8a a no-choke pp on every card (misses turned into 300s, full combo) with a switch between SS and No-choke, 8b (DONE, top plays total in a box under the search row, see "Summary box" below) "Total pp if all chokes were fixed" at the top with the difference (it follows the "Gain based on" switch: on SS it shows the total if every play were an SS, on No-choke it shows the total if every choke were fixed), 8c (DONE) sort by new pp plus the misses removed and the combo change on each card. 8d remember the last username and load its plays when the app starts (see below). 8e catch slider-break chokes with the `perfect` field (see below). 8f (DONE, see "Average pp lost, split by map type" below) average pp lost near the top, split by map type. 8g the difficulty name on the cards: bigger text and a length limit (see below); this is the FIRST piece to build in Phase 8 (first priority), before 8a. 8h (DONE) check the Client ID and Client Secret when they are saved, and show an error on the credentials screen if they are wrong (last piece of Phase 8, see below). Decide first what counts as a choke (misses only, or also a broken slider with no miss). Ship it as version 1.1.0 (new tag and release).
   Waiting on the owner's research: the estimated new rank (item 4 of the no-choke plan). The osu! API only pages through the top 10,000 players, so it needs another data source.
2. Phase 9, color customizing and polish: 9a one swatch row (a dropdown `ColorPicker` with the wheel) for each of the 9 colors, 9b saving all 9 colors, 9c Reset colors for all 9, 9d hardening so a bad saved color falls back to the default instead of crashing the app at startup, 9e a fade at the bottom of the cover images on the cards, 9f cut the build further (DONE in the 1.1.0 build, see How to make the release build: language folders removed with `SatelliteResourceLanguages` and unused files removed with a `DropFiles` list in the `TrimPublish` target; 106 MB to 75.6 MB zipped), 9g faster startup (first test: remove the color wheel from startup and measure; if it is the cause, create the wheel only when Settings is opened; measure with the startup command in the release build section). Maybe also a setting for the lazer location. Ship it as version 1.2.0 (new tag and release).
3. Phase 10, map type switch (aim or stream): a control in the filter row to show only aim maps, only stream maps, or all, using the same map groups as 8f (what the map leans on, from the aim and speed difficulty the calculator gives). 10a use a 3-button switch instead of a dropdown: three buttons side by side, All | Aim | Stream (Balanced maps only show under All), built from RadioButtons in one GroupName with the same "seg" style (the :checked look) as the "Gain based on" switch, so one style in App.axaml serves both; it is a filter (shows only that type), not a sort, which is the recommended reading of "sort between", so confirm; 10b make the 8f grouping a reusable function so both the summary and this control use the same rule and the same boundaries, 10c add the control and make it work with the other filters and with paging, 10d decide whether the 8f summary and the 8b total follow it (suggested: yes, they follow all filters). Needs 8f first. Ship it as version 1.3.0 (new tag and release).
4. Phase 11, replay analysis (placed here for now, it may be pushed back further): 11a a button "Analyze a replay" where the user picks one `.osr` file, 11b read the replay file (cursor positions and key presses, LZMA-compressed; check whether the osu! code already in the project has a reader), 11c match each key press to the map's hit objects using the cached map file, with the mod changes applied (Hard Rock flip, Double Time timing; sliders and spinners are the fiddly part), 11d work out the stats (how early or late each hit was, average timing error, unstable rate, distance from the circle center, over- or underaim direction, where in the map the errors cluster), 11e show them on a new screen, with modest tips that only state what the data shows. Later, if it works: find replays automatically (stable keeps `.osr` files in its folder, lazer keeps replays inside its database, which is harder to read) and connect the analysis to the cards and the choke list. Downloading replays from osu! would need the parked "Log in with osu!".
5. Release housekeeping (see the Release section): an installer made with Inno Setup (chosen Dec 7, 2026 as the way to fix the crowded folder: one Setup.exe that lets the user pick the install folder, makes Desktop and Start Menu shortcuts and an uninstaller; the first version of 1.1.0 ships as the zip with a line in the README saying to run `OsuChokeTracker.exe`; expect an unsigned-installer SmartScreen warning; settings in AppData stay after uninstall unless the uninstaller offers to remove them), credits in the csproj, `THIRD-PARTY-NOTICES.txt`, the README, deciding on a public releases-only repo, resetting the exposed osu! secret.
6. Optional, parked: log in with osu!, a "dots" style for the window buttons, a MaxAccBox minimum of 80.

## Ideas for later releases (not planned yet)

Only the first of the four below is simple. None of these are started.

- **No-choke pp per play (Phase 8, wanted, comes first).** Bathbot's `/nochoke` command is the model. Its numbers on YaXeno (Dec 6, 2026): total pp 5145.56 to 6761.75 (+1616.19) with an estimated new rank, sorted by the new pp, 5 plays per page. Each entry shows the play's current position in the top list, old pp to new pp (and the SS pp after a slash), accuracy before and after, combo before and after, "Removed N misses" and how long ago. Example: Heartless [Indifference] 253.84 to 406.11pp (SS is 571.24), accuracy 93.92 to 95.15, combo 343 to 932x/932x, 10 misses removed. So no-choke is NOT SS: the misses become 300s (accuracy goes up a little) and the combo becomes the map's full combo. The app's Play gain compares against a perfect SS, which is a bigger number. Plan: (1) feed the pp calculator the hit counts with misses turned into 300s and the full combo, and show it on each card, with a switch between SS and No-choke; (2) a line at the top "Total pp if all chokes were fixed: X (+Y)" using `ProfileMath.WeightedTotal`; (3) sort by new pp and show the misses removed and the combo change on the card; (4) optional: the estimated new rank, which needs rank data from the osu! API. Open question: the owner said Bathbot shows plays the app does not. Not explained yet. Check whether Heartless [Indifference], Shoujo Satori [Extra] and Yume no Tsubomi [Promise] show in the app for YaXeno, and with which filters.

- **Fixed chokes.** Each time a user is searched, save the current choke list (map, mods, misses, accuracy, pp) in a file in `%APPDATA%\OsuChokeTracker\`. Next search, compare with the saved list: the same map and mods with fewer misses, a full combo or higher pp counts as fixed. Gives a "fixed since last time" count. Only covers the top 200 plays, so a fix that does not beat a score in that list is not seen. The recent scores endpoint of the API can catch some of those, but only a limited window of plays.
- **Where the pp is being missed (now Phase 8, piece 8f, see the section below).** Near the top of the program, show an average of the pp lost across the chokes, and split it by map type. A first version can use the aim, speed and accuracy difficulty values the pp calculator already gives (high speed and low aim means stream or stamina, high aim and low speed means jumps). Finer labels (stream, finger control, tech) are not in the calculator and would need pattern detection on the map file, which only gives rough guesses.
- **Replay analysis (now Phase 11, see the list above).** Read the replay files and give tips on what to improve: timing habits (early or late, how steady), where a play broke, and aim offset relative to the circle centers (overaim and underaim). A replay has every cursor position and key press, so it is more reliable than reading the game's memory live. Stable and lazer store replays differently. osu!lazer seems to have an accuracy heatmap on its results screen, but this is not confirmed and the osu! API does not send it.
- **Live game data.** Needs a separate memory-reading tool and works differently for stable and lazer. Much bigger and more fragile than replay analysis, so only if the others are not enough. Check osu!'s rules and the tool's terms first.

## Phase 8 card design (decided Dec 6, 2026, not built yet)

- Every card shows BOTH values side by side in the "If SS" area: two small boxes, "If SS" (SS pp) and "No-choke" (no-choke pp). Each box has the small muted label on top and the value in 15 px semibold below (same sizes as the other card stats). Boxes are plain display, not clickable.
- One switch in the filter row, labelled "Gain based on", with two choices: "SS pp" and "No-choke pp". It sits at the right end of the row with "Show SS pp", "Only Misses" and "Lazer Only". The chosen choice has the accent gradient, the other is muted on a dark rounded track.
- The switch decides which box is highlighted (purple outline `#7c3aed`, the other has the quiet border `#3a2f55`), which number the big gain text shows (SS gain or no-choke gain, in the existing 24 px bold accent text) and the small label under it ("Gain if SS" or "Gain if no-choke"). Gain is always the new pp minus the current pp.
- Boxes: background `#1d1630`, corner radius 8, padding 5 by 10. They sit in a two-column grid with 8 px between them, inside the existing "If SS" block.
- Example (from Bathbot's numbers for Heartless [Indifference], 10 misses): current 253.84, SS 571.24 (gain +317.40), no-choke 406.11 (gain +152.27).
- Open decisions: (1) rename the "Show SS pp" checkbox, for example "Show pp gain", since the card now shows no-choke too; (2) whether the same switch also decides what Most Gain sorts by and what the "Total pp if all chokes were fixed" line at the top adds up (suggested: yes). The profile gain line under the gain text is not designed yet for no-choke.
- Rough shape of the code (for when it is built): `PlayCard` gets `NoChokeText` and the gain fields for both modes, `MainWindow.axaml` gets the switch in the filter row and the two boxes in the card template, and a bool field in `MainWindow.axaml.cs` remembers the chosen mode so `ShowPlays` fills the card from the right numbers.

## Remember the last username (Phase 8, piece 8d, DONE)

- Goal: after the first search the user never has to type their name again. On the next launch the box is filled and the plays load by themselves. It is a small piece and can be done first, as a warm-up before 8a.
- A top-plays list is public data, so no osu! login is needed. A real "Log in with osu!" stays parked: as far as known, osu!'s login needs the Client Secret to finish, so shipping one secret inside the app is unsafe, and the alternative is a small server that holds it.
- Shape: `AppSettings.cs` gets a `LastUsername` string (default empty), saved in `settings.json` like `UseLazer` and `AccentStart`. `SubmitButton_Click` saves it after a search that worked (not after a failed one). On startup the constructor fills `UsernameBox` and, only if credentials were found, starts the search after the window is open (the `Opened` event, not the constructor, because the search is async).
- Decisions: whether Log out also clears the saved username (suggested: no, only the API keys); what happens when the saved name no longer exists (show the normal error message and leave the box filled).

## Catch slider-break chokes (Phase 8, piece 8e, built and tested Dec 7, 2026)

- Problem: a play can lose its combo on a slider (a break) with zero counted misses, so a filter that only looks at misses never shows it. The API's `perfect` field says whether the play was a full combo. A play with no misses and `perfect` false is a slider-break choke.
- New rule for "choke": misses above 0, OR `perfect` is false. This is the rule the Phase 8 "Decide first what counts as a choke" step needs, so make this decision before 8a and use it in 8a to 8c.
- For these plays the no-choke pp (8a) keeps the same hit counts (there are no misses to turn into 300s) and only the combo becomes the map's full combo. The accuracy stays the same, so the gain is usually smaller than for a miss choke. Check lazer plays: their extra slider counts (large tick misses, slider tail hits) need the same adjustments the SS calculation already makes.
- The "Only Misses" checkbox only knows about misses. Decide whether it becomes "Only chokes" (misses or a broken combo) or whether a second checkbox is added. The card's "Misses" stat shows 0 for these plays, so the card may need a hint such as "Combo broken" so the play does not look strange.
- Decided: the list hides plays that are already full combos, so only chokes show (misses above 0, or `perfect` false). Open choice: always on, or a checkbox next to "Only Misses" so it can be turned off (an FC that is not an SS still has SS pp gain). If it is always on, "Only Misses" becomes the narrower filter (misses only) or is replaced by "Only chokes".
- Result of the check (Dec 7, 2026): the top-plays request does NOT send `is_perfect_combo` or `legacy_perfect` (both missing for all 101 zero-miss plays). It sends `perfect` (81 true, 20 false among the zero-miss plays). `Play.cs` reads all three as `bool?`, and `IsChoke` is: misses above 0, or any of the three equal to false (a missing value is not a choke). The list filter ("Only chokes", starts ticked) uses `IsChoke`.
- Known side effect: on stable, a missed slider end keeps the combo going but does not add 1 to it, so `perfect` is false with 0 misses and the play shows as a choke although it is nearly a full combo. Plan: after 8a, add a small "minimum gain" filter that hides plays whose no-choke gain is tiny; keep the rule as is for 1.1.0. A map-max-combo comparison with a tolerance was rejected (needs every map downloaded, and the tolerance is a guess). The card should also say "Combo broken" when misses is 0 (not built yet).
- To check it: find a play of YaXeno with 0 misses and `perfect` false, and compare the app with what the osu! website shows for that score.

## Difficulty name on the cards (Phase 8, piece 8g, DONE)

- Make the difficulty name on each card bigger, and limit how long it can be so a very long name does not push the card layout around.
- The card is 280 wide, so the limit is about the width, not a number of letters: use one line with `TextTrimming="CharacterEllipsis"` and `MaxLines` or a fixed `MaxWidth`, so a long name ends in "..." instead of wrapping. Show the full name in a tooltip (`ToolTip.Tip`) so nothing is lost.
- In the card DataTemplate in MainWindow.axaml, the difficulty name is the Subtitle line. Raise its FontSize (it is smaller than the Title now) and check that Title, Subtitle and the pp rows still line up with the new size.
- To check it: find a play with a very long difficulty name and look at the card before and after.

## Check the credentials when saving (Phase 8, piece 8h, last piece of Phase 8, not built yet)

- Goal: if the Client ID or Client Secret is wrong, show the error on the credentials screen and stay there, instead of moving on to the main screen with keys that do not work.
- Shape, all in MainWindow.axaml.cs, in `SaveCredsButton_Click`: make it `async void`; keep the empty-box check; show "Checking..." in `CredsStatus`; in a try/catch call `new OsuApi().GetTokenAsync(id, secret)` (it already throws "Osu! rejected the Client ID or Secret" for a wrong pair); in the catch show `ex.Message` in `CredsStatus` and return; only after the try/catch set `_clientId` and `_clientSecret`, call `CredentialStore.Save`, and switch the panels; on success clear the status text.
- Check: a wrong pair keeps the credentials screen with the message and saves nothing; a correct pair still saves and moves on. A network failure may show a technical message; make it friendlier if so. Type the secret only into the app, never into chat or a file.

## Average pp lost, split by map type (Phase 8, piece 8f, DONE Dec 7, 2026)

- A summary near the top of the results, next to the "Total pp if all chokes were fixed" line (8b). It shows how much pp the chokes cost on average and where it is lost.
- "pp lost" for a play is its no-choke pp minus its current pp (the no-choke gain from 8a, not the SS gain). Build this after 8a, since it needs the no-choke pp of every choked play. Use the same choke rule as 8e.
- First version, with data the pp calculator already gives (aim, speed and accuracy difficulty values for the map): sort each choked play into a group by what the map leans on. High speed and low aim means stream or stamina maps, high aim and low speed means jump or aim maps, and when the two are close it is a balanced map. For each group show how many chokes there are, the average pp lost per choke, and the total pp lost. Also one overall line: the average and total pp lost across all chokes.
- The group boundaries (how much bigger speed must be than aim to count as a stream map) are a rule of thumb. Pick them by looking at real plays and write them down here.
- Finer labels (stream, finger control, tech) are not in the calculator and would need pattern detection on the map file, which only gives rough guesses. Leave them for later and show the groups as a guess, not a fact.
- Open decisions: whether the filters change the summary (suggested: yes, it follows the filters like the list does), and whether the summary follows the "Gain based on" switch (suggested: no, pp lost is always the no-choke figure).

## Never

- Never put the Client Secret in any file in this project or in a Git repository.
- Never share the Client Secret with anyone. If it is ever exposed, reset it on the osu! website (Settings, OAuth).

## Summary box (8b)
- A bordered box (`SummaryPanel`) sits under the search row and above the filters. It holds the total line (`TotalText`) and will also hold the 8f "pp lost by map type" lines later. It shows when "Show SS pp" is ticked.
- The total is the weighted sum of the top plays only (the API gives 200). It leaves out the osu! bonus pp and the plays below 200, so it is lower than the profile pp. The gain in brackets is still correct.
- DONE: the line now reads the profile pp from the user data (`UserInfo` class with `Id` and `Pp`, `OsuApi.GetUserAsync`) and shows "Profile pp X -> Y if all chokes were fixed (+gain)", where Y = profile pp + (new total - old total).
- The "Gain based on" switch keeps its choice in `_useNc` (set in `CheckChanged` from the radio that fired), because a RadioButton fires its changed event twice and the first one can read the old state. Unchecked radio events are ignored.
- Decoded covers are kept in `_coverBitmaps` (by set ID) so a rebuild does not read and decode them again.
- Known (for 1.2.0): switching with "All" (about 160 plays) still lags a little because every card is rebuilt. Fix: update the numbers on the existing cards instead of rebuilding them (the card properties would announce their changes, like `Cover` does).

## Misses and combo line (8c)
- Each choke card shows a line like "Misses 3 -> 0 · Combo 412x -> 689x" under the profile gain. It only shows when the play is calculated and is a choke.
- The map's max combo comes out of the no-choke calculation: `CalculateNoChoke` returns an `NcResult` (`Pp`, `MaxCombo`), and `LoadSsAsync` stores it in `Play.MapMaxCombo`.
- "Most Gain" sorting already follows the Gain based on switch, so no separate sort was needed.

## Minimum gain filter and credentials check (done)
- A "Minimum Gain" box in the filter row hides plays whose gain (No-choke or SS, following the switch) is below the number. Plays that are not calculated yet stay in the list until they are. It is meant to hide slider-end-only chokes.
- Saving the Client ID and Secret now asks osu! for a token first (`SaveCredsButton_Click`); if osu! rejects them, the error shows on the credentials screen and nothing is saved.
- Phase 8 for 1.1.0 is finished except 8f (average pp lost by map type), which moves to 1.2.0 unless there is time.

## How 8f was built (Dec 7, 2026)
- `CalculateNoChoke` also returns the map's aim and speed difficulty in `NcResult` (`Aim`, `Speed`); `LoadSsAsync` stores them in `Play.AimDiff` and `Play.SpeedDiff`.
- `Play.StyleRatio` = speed / aim. `Play.GetMapType()`: Stream when the ratio is 0.8 or more, Aim when it is below 0.7, Balanced in between. The cut-offs were picked from 10 of the owner's plays (ratios 0.45 to 1.20, with a gap between 0.72 and 0.89) and the owner's judgment of the maps; it is a rough guess, not a fact. Aim difficulty is usually larger than speed, so Aim is the biggest group.
- `MainWindow.axaml.cs` has `LostLine(label, list)` (count, average pp lost, total pp lost). `ShowPlays()` builds the summary from the filtered chokes that are calculated, so it follows the filters and always uses the no-choke gain. `LostText` sits under `TotalText` in `SummaryPanel`.
- Ticking "Show SS pp" now calculates every filtered play (not only the shown page), so the summary and the profile total are complete; the first search takes longer because every map is downloaded once.
- Check against Bathbot (Dec 6): its total was 5145.56 to 6761.75 (+1616.19); the app showed 5146 to 6768 (+1623). Within about 0.4 percent.
- The card's mods line still shows the ratio next to the type (for example "Stream 0.97"); it was added for tuning. Decide whether to keep the number or show only the type word.
- "Total pp lost" in the summary is the sum of the raw pp of each choke; the profile gain is smaller because of the 0.95 weighting. Consider a label that says so.
