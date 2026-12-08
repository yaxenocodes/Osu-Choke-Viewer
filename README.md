# Osu! Choke Tracker

Type an osu! username and see which of that player's top 200 plays are chokes, how much pp each one would be worth if the choke were fixed, and what that would do to the whole profile.

A Windows desktop app. Nothing to install: download, extract, run `OsuChokeTracker.exe`.

## What it does

- Loads a player's top 200 plays with a cover image on each card.
- Finds the **chokes**: plays with misses, and plays where the combo broke on a slider with no miss.
- Shows two numbers for every play: the pp if the play were an **SS**, and the **No-choke** pp (the misses become 300s and the combo reaches the map's full combo, so the accuracy only goes up a little).
- The **Gain based on** switch chooses which of the two the big gain number, the sorting and the totals use.
- Each choke card shows what changes: for example `Misses 3 → 0 · Combo 412x → 689x`.
- A summary box at the top shows the profile pp now and what it would be if every choke were fixed, plus the average pp lost per choke and the total, split into **Aim**, **Stream** and **Balanced** maps. The map type is a rough guess made from the map's aim and speed difficulty, not an official label.
- Calculates pp with the game's own code, including the mods and the Classic mod handling for stable plays.
- Filters: minimum pp, minimum gain, maximum accuracy, only chokes, lazer plays only.
- Sorting, including **Most Gain**, and paging with a choice of plays per page.
- Each card shows the play's place in the player's top 200 and links to the beatmap page and to osu!direct, for stable or lazer.
- Remembers the last username you searched.
- A settings screen with a color wheel for the accent color. Your choice is saved between launches.

## Download

Get the latest zip from the **Releases** page, extract it anywhere, and run `OsuChokeTracker.exe`. Windows 10 or 11, 64-bit. You do not need to install .NET.

## First start: get your own osu! keys

The app talks to the official osu! API, which needs a Client ID and a Client Secret. Each user makes their own, for free:

1. On the osu! website, open **Settings** and scroll to **OAuth**.
2. Click **New OAuth Application**.
3. Give it any name, and use `http://localhost:7270/` as the callback URL.
4. Copy the **Client ID** and **Client Secret** into the app's first screen and press **Save and continue**.

The app checks the keys with osu! before it saves them, and tells you if they are wrong.

Keep your Client Secret private. Do not post it in chat or share a screenshot of it. If it ever leaks, reset it on the same osu! page.

## Using it

1. Type a username and press **Search**.
2. Tick **Show SS pp** to see the numbers. They are calculated in the background, and the first search of a player can take a while because every beatmap is downloaded once.
3. Use the filters and **Sort by** to find the plays worth retrying. **Minimum Gain** hides chokes that would add almost nothing.
4. Open a card's links to go to the map.

The **osu!direct** switch at the top chooses whether the links open stable or lazer. **Log out** returns to the keys screen.

## Where your data is stored

Everything stays on your PC, in `%APPDATA%\OsuChokeTracker\`:

- Your Client ID and Secret, encrypted with Windows, so they only work for your Windows account.
- Your settings, including the last username.
- A cache of downloaded beatmap files and cover images, so repeat searches are fast.

To remove the app, delete its folder. To remove its data too, delete `%APPDATA%\OsuChokeTracker\`.

## Questions

**Windows says "Windows protected your PC".**
The app is not code-signed, which costs money. Click **More info**, then **Run anyway**.

**The pp numbers are a little different from the game.**
They come from the same calculation code the game uses, and on the plays I checked they match to within about 0.15%. Plays that were set in stable are calculated with the Classic mod, as the game does.

**Why does the profile pp at the top not match what I would get exactly?**
The new total adds the gain of each choke to your profile pp using the game's weighting, so it is an estimate. The pp lost in the summary is the raw pp of each choke added up, which is bigger than the profile gain because lower plays count for less.

**Does it change anything on my osu! account?**
No. It only reads public data from the osu! API.

## Credits

Built with C# and Avalonia. The pp calculation uses the open-source osu! game code by ppy. This is a fan project and is not affiliated with or endorsed by osu! or ppy.