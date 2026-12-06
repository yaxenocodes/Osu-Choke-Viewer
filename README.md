# Osu! Choke Tracker

Type an osu! username and see which of that player's top 200 plays have room to improve, how much pp an SS would add to each play, and how much it would add to the whole profile.

A Windows desktop app. Nothing to install: download, extract, run.

## What it does

- Loads a player's top 200 plays with a cover image on each card.
- Shows the pp of an SS for every play, the **Play gain** (SS pp minus the current pp) and the **Profile gain** (how much the player's total pp would go up).
- Calculates pp with the game's own code, including the mods and the Classic mod handling for stable plays.
- Filters: minimum pp, maximum accuracy, only plays with misses, lazer plays only.
- Sorting, including **Most Gain**, and paging with a choice of plays per page.
- Each card links to the beatmap page and to osu!direct, for stable or lazer.
- A settings screen with a color wheel for the accent color. Your choice is saved between launches.

## Download

Get the latest zip from the **Releases** page, extract it anywhere, and run `OsuChokeTracker.exe`. Windows 10 or 11, 64-bit. You do not need to install .NET.

## First start: get your own osu! keys

The app talks to the official osu! API, which needs a Client ID and a Client Secret. Each user makes their own, for free:

1. On the osu! website, open **Settings** and scroll to **OAuth**.
2. Click **New OAuth Application**.
3. Give it any name. For the callback URL, anything works, for example `http://localhost`.
4. Copy the **Client ID** and **Client Secret** into the app's first screen.

Keep your Client Secret private. Do not post it in chat or share a screenshot of it. If it ever leaks, reset it on the same osu! page.

## Using it

1. Type a username and press **Search**.
2. Tick **Show SS pp** to see the SS numbers (they are calculated in the background, so the first time can take a moment).
3. Use the filters and **Sort by** to find the plays worth retrying.
4. Open a card's links to go to the map.

The **osu!direct** switch at the top chooses whether the links open stable or lazer.

## Where your data is stored

Everything stays on your PC, in `%APPDATA%\OsuChokeTracker\`:

- Your Client ID and Secret, encrypted with Windows, so they only work for your Windows account.
- Your settings.
- A cache of downloaded beatmap files and cover images, so repeat searches are fast.

To remove the app, delete its folder. To remove its data too, delete `%APPDATA%\OsuChokeTracker\`.

## Questions

**Windows says "Windows protected your PC".**
The app is not code-signed, which costs money. Click **More info**, then **Run anyway**.

**The pp numbers are a little different from the game.**
They come from the same calculation code the game uses, and on the plays I checked they match to within about 0.15%. Plays that were set in stable are calculated with the Classic mod, as the game does.

**Does it change anything on my osu! account?**
No. It only reads public data from the osu! API.

## Credits

Built with C# and Avalonia. The pp calculation uses the open-source osu! game code by ppy. This is a fan project and is not affiliated with or endorsed by osu! or ppy.
