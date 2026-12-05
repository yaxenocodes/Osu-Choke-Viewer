# Osu! Choke Tracker (C# / Avalonia)

Last updated: 2026-12-04

## What this is

A desktop app. You type an osu! username and it loads that player's top 200 plays, lists the ones with room to improve (misses, low accuracy), and is meant to show how much pp an SS would gain (Play gain and Profile gain). Built with C# and Avalonia, rebuilt from an Electron version so the two can be compared (size, startup time, looks, pp accuracy, effort).

Electron version (finished, packaged): `C:\Users\leeeb\OneDrive\Desktop\Osu project`
Electron numbers to compare against: 370 MB unzipped, 159 MB zipped, about 0.5 s startup.

## How to run it

1. Open `C:\Projects\OsuChokeTracker` in VS Code and open a terminal there (the prompt should end in `...\OsuChokeTracker>`).
2. Set the credentials for that terminal window only:
   - `$env:OSU_CLIENT_ID = "..."`
   - `$env:OSU_CLIENT_SECRET = "..."`
3. `dotnet build`, then `dotnet run`.

This changes once the credentials screen exists. Never write the real values in any file.

## What each file does

- `OsuApi.cs`: talks to osu! (get a token, turn a username into a user ID, get the top 200 plays as 2 requests).
- `Play.cs`: the classes the plays JSON is turned into (`Play`, `PlayStats`, `MapInfo`, `MapSetInfo`).
- `MainWindow.axaml`: the window layout (DockPanel: top section with filters, paging row at the bottom, scrolling results area in the middle).
- `MainWindow.axaml.cs`: the Submit button's click handler (reads the boxes, calls the API, filters, sorts, shows the plays).
- `Program.cs`, `App.axaml`, `App.axaml.cs`: Avalonia startup files from the template.

## Things that are easy to forget

- Top 200 plays = 2 requests, offsets 0 and 100, 100 plays each. URL shape: `/api/v2/users/{id}/scores/best?legacy_only=0&include_fails=0&mode=osu&limit=100&offset=N`.
- No `x-api-version` header is sent, so play statistics use the names `count_300`, `count_100`, `count_50`, `count_miss`.
- `accuracy` comes as 0 to 1. Multiply by 100 for a percent.
- `type` of `"solo_score"` means a lazer play. Anything else is stable.
- `mods` are plain strings like `["HR"]`. Stable plays do NOT include CL.
- Max accuracy filter is strict: anything at or above the cap is hidden, regardless of misses.
- A slider break costs combo but is not counted as a miss. The `perfect` field in the plays JSON should be false for any non-FC (not yet used or verified).
- Weighted total = all plays sorted high to low, each multiplied by 0.95 to the power of its position, then added up.
- Beatmap files download from `https://osu.ppy.sh/osu/{beatmap id}`. osu! returns 429 if requests come too fast, so wait about 600 ms between downloads and cache every map on disk.
- Only 1.5x DT is ranked, so custom-rate plays never appear in top plays.
- Control names in the window: `UsernameBox`, `SubmitButton`, `MinPpBox`, `MaxAccBox`, `SortBox`, `PpPg`, `SsBox`, `MissesBox`, `LazerBox`, `OutputText`, `PrevButton`, `PageLabel`, `NextButton`.

## The pp calculator (planned, proven in experiments, not in the app yet)

- Use the game's own code: NuGet package `ppy.osu.Game.Rulesets.Osu` (version 2026.1203.0 in the experiment). Experiment project: `C:\Projects\GameCalc`. Reference tool (read only): `C:\Projects\osu-tools` (PerformanceCalculator).
- For stable plays, add the CL mod before calculating or the pp comes out too high.
- For non-CL (lazer) plays, add `LargeTickMiss = 0` and `SliderTailHit = slider count` to the hit statistics.
- Older calculators (rosu-pp-js, Rosu.Net) overshoot on some maps and are not CL-aware. Do not go back to them.
- `osu.Game.Resources.dll` (about 135 MB) is not needed for the calculation. Trimmed, the calculator is about 24 MB. The real build must exclude it and the other unused files.
- Known small gap: the C# experiment gives 478.31 where the tool gives 478.97 (HR map). Only the "reading" term differs (about 0.14%). Stable play: 221.59 vs 221.61. Accepted for now. Fallback if it matters: run PerformanceCalculator as a separate program.

## How to check the pp is right

Compare against the osu! client for these two plays:

- Stable SS with DT, beatmap file `4179442.osu`: API pp is 221.607. With DT only the calculator says 235.58, with DT + CL it says 221.61. The CL version is the correct one.
- HR play on beatmap 5682373: the client shows about 479 for an SS. The tool gives 478.97.

If a future change makes these numbers differ from the client, something is wrong.

## If osu! changes something

1. If pp numbers drift: update the calculator package to the newest version, rebuild, then re-check the two plays above.
2. If a request fails: note which one (token, user lookup, scores, or map download) and the error message. Fix that method in `OsuApi.cs`.
3. If JSON fields change names: update the matching property in `Play.cs`. The `[JsonPropertyName("...")]` is the name osu! sends.

## Not done yet

Sorting (in progress), paging, the calculator inside the app (SS projection, Play gain, Profile gain, Most Gain sorting), the credentials screen with Windows encryption, the styled card grid with cover images and links (beatmap page and osu!direct), the settings tab (color wheel, brightness, hex box, saved settings), custom title bar buttons and scroll bar, packaging and the comparison with Electron.

## Never

- Never put the Client Secret in any file in this project or in a Git repository.
