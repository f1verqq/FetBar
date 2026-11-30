# StayBar 3

An always-on replacement for the Windows 11 taskbar: a full-width bar, or a floating glass dock, in real Liquid Glass that bends the light at its edges. It has 76 live widgets (each in several sizes and styles), window previews, a launcher, seven themes, a widget gallery, profiles and automations, settings in plain words with search, and a Low energy mode for older PCs and laptops on battery.

![The bar in Liquid Glass](screenshots/10-selftest-bar.png)

## Install
1. Quit lumabar or any other taskbar replacement first. Two bars stack on top of each other.
2. Download the latest **StayBar-vX.Y.zip** from [Releases](../../releases) and unzip it anywhere.
3. Right-click **install.ps1** and choose **Run with PowerShell** (or run `powershell -ExecutionPolicy Bypass -File .\install.ps1`). It copies StayBar to `%LOCALAPPDATA%\Programs\StayBar`, adds it to the Start menu and starts it. No admin rights needed.
4. The first time, a short welcome lets you pick a look and a layout (and asks whether this is an older or slow PC).

To remove it: run `uninstall.ps1` from `%LOCALAPPDATA%\Programs\StayBar`. It quits StayBar, brings the Windows taskbar back and removes the files; your settings stay unless you add `-RemoveSettings`. If anything ever goes wrong, **restore-taskbar.bat** brings the Windows taskbar back.

Windows may warn that StayBar.exe comes from an unknown publisher (it isn't code-signed yet): choose **More info > Run anyway**, or build it yourself.

## Build it yourself
Double-click **build.bat**. It creates StayBar.exe with the C# compiler that comes with Windows: nothing to install. Every push is also built on GitHub, and a version tag (`v3.1`) publishes a release with the zip.

![The first-run welcome](screenshots/26-welcome.png)

## What's on the bar
| Where | Left click | Right click | Other |
|---|---|---|---|
| Start | Start menu | Power user menu (Win+X) | |
| Search | StayBar launcher (also **Alt+Space**) | Windows Search | |
| App icon | Open / switch / minimize; more clicks cycle windows | Open a new window, Pin to the bar / Unpin, Close, and **More options** (the app's own jump list of recent items, as on the Windows taskbar; private window, window list, **name and icon**: rename, change icon, hide) | Middle click: new window. **Hover: live previews.** Drag to reorder. Drop one app onto another to make a folder. Drag off the bar to unpin. Drop files on it to open them with it |
| Now playing | Open the player; buttons: previous / play-pause / next | | Hides when nothing plays |
| Volume / Brightness | Drag the bar, or click the icon to mute | Sound / display settings | **Scroll over it** to change |
| Wi-Fi / Bluetooth pills | Turn on/off | Settings | Arrow: settings |
| Weather | 7-day forecast | Refresh / change city | |
| Any widget | What it does, or **your own click action** | **Change this widget**, Add another one, Remove from the bar, and **More options** (the widget's own items) | Drag to reorder (also between zones), or drag it off the bar to remove it. Shift+right-click shows the full menu |
| Empty space | | **Edit the bar**, **Add widgets**, **Settings**, **Hide the bar until I point at it**, More options (theme, dock or bar, profiles, search, Task Manager, restart), Quit | Shift+right-click: everything at the top level |

Keyboard: **Win+1…9** opens or switches to the 1st…9th app (Shift = new window), **Alt+Space** opens the launcher, **Win+Alt+E** edits the bar, **Win+Alt+P** switches to the next profile, **Win+Alt+1…4** picks a profile, and with auto-hide on, the **Win** key briefly shows the bar.

## Make the bar yours
- **Zones**: the bar has a left, a center and a right zone. Put widgets, the apps and **spacers** (flexible, or a fixed size) and **separators** in any of them.
- **Edit mode** (Win+Alt+E, or right-click > Edit the bar): drag anything between zones, × removes, drag a spacer's edge to resize it, hold one small widget over another to **stack** them in one tile, click a widget for its settings. Undo with Ctrl+Z or the Undo button.
- **Size and shape** (Settings > Look): full width, a percentage, a fixed width or fit to content; left, center or right with an offset; floating (a gap all around) or attached; bar height, tile gap and tile padding.
- **Floating dock**: a real rounded glass dock that hugs its tiles, with the same padding all around. Like on a Mac it ends with the Recycle Bin; show the desktop with Win+D or the optional **hot corner** (bottom-right).
- **Hiding**: never, only for fullscreen apps, **smart** (only while a window touches the bar) or auto-hide, with reveal and hide delays. Optionally **dim when idle**. Reserve screen space on or off.
- **Apps**: combine windows always, never or when the bar is full; window titles next to icons; only running apps; hide, rename or give a custom icon to any app.
- **Widget settings**: size (small / medium / large: each size has its own layout, from a compact readout to a large tile with more detail), style (rings or dials, flip, digital or analog clocks, world clocks as times or watch faces, a countdown as a calendar page...), label on/off, and a **custom click action** (open an app, file, folder or website, or run a command) for any widget. The gallery shows every size and style before you add it. Add **more copies** of widgets like world clocks, notes, countdowns, timers, scripts and launcher tiles.
- **Screens**: a bar on every screen (or just the ones you pick), each with its own layout and position.
- **Profiles**: save the whole bar as a profile (Study, Gaming, Coding and Night are ready to edit), switch from the menu or with Win+Alt+P, import and export them.
- **Automations**: "when X, do Y" rules. When: a fullscreen game, a time of day, on battery / plugged in / battery low, an app is open, a number of screens, a Wi-Fi network. Do: switch profile, show or hide a widget, auto-hide, dim, start the focus timer, no sounds. Rules undo themselves when the condition ends.

## Widgets (add them in the Widget gallery)
- **Essentials**: Start, Search, Clock, Quick settings, Keyboard language, Notifications, Show desktop.
- **Media**: Now playing, Volume, Brightness, Audio level meter, Volume mixer (per app), Microphone (mute, and a dot when the mic or camera is in use), Audio output switcher.
- **System**: CPU (with temperature), Memory, GPU, CPU+RAM bars, Disk space, Battery, Battery health, Top process, Uptime, Disk activity, Power mode, Safely remove (USB).
- **Network**: Wi-Fi & Bluetooth, Network speed, Ping & public IP (and VPN on/off), Wi-Fi signal.
- **Time & weather**: Weather, Air quality, Week strip, World clocks, Screen time, Flip clock, Digital clock, Analog clock, Time progress (day/week/month/year), Stopwatch, Timer, Alarms, Sunrise & sunset, Moon phase.
- **Productivity**: Focus timer (Pomodoro), Quick note, Clipboard history, Recycle Bin.
- **Study**: Countdown (exams!), To-do list, Next class (from a simple weekly timetable you write), Habit tracker, Calendar events (from a Google or Outlook calendar link), Word of the day, Quick translate, Unit and currency converter, Calculator.
- **Toggles**: Dark mode, Night light, Do not disturb, Game mode, Desktop icons, Screenshot, Color picker, Keep awake, Eye breaks (20-20-20), Power (lock, sleep, restart, shut down).
- **Info**: Crypto prices, Exchange rates, Stocks, Headlines (RSS).
- **Dev**: Claude Code usage today (read from its local logs, nothing is sent), GitHub activity, Latest download (drag it out of the bar).
- **Custom**: a **script widget** that runs a command or PowerShell line every few seconds and shows its output (text, a number with a meter, or an icon), and **launcher tiles** for any app, file, folder or website.

Online widgets use free sources that need no account or key: Open-Meteo (weather, air quality), CoinGecko, frankfurter.app / open.er-api.com, Yahoo Finance's public chart data (unofficial, may change), MyMemory (only when you translate), GitHub's public contribution calendar, and the feeds you choose. They only run while the widget is on the bar.

## Looks
Seven themes, each for the tiles bar and the floating dock:
- **Liquid Glass** (the default): clear, bright glass. You see the wallpaper and the windows behind the bar, blurred and saturated, and bent at the edges like the rim of a thick lens, with a bright rim on top and a faint inner glow. Over a bright wallpaper the text turns dark by itself. **Glass quality** (Settings > Look > Advanced): High draws this live; Standard uses the Windows blur with the lens look painted on (lighter on the PC); Off is solid. Automatic picks for you. While the live glass runs, the bar is left out of screenshots and screen sharing (it has to be, to see what is behind it).
- **Frosted**: dense frosted glass, calm and readable.
- **Aurora**: dark glass with a slow aurora drifting behind the tiles; gauges take its colors.
- **Matte**: solid graphite, no shine.
- **Midnight**: high contrast, black with crisp edges.
- **Light**: bright porcelain glass.
- **Ember**: warm smoked glass with an ember glow (settings that used the old Neon theme land here).

Accent: pick a color, **match your wallpaper**, or use the Windows accent; each theme tunes it (lighter on glass, darker on Light). Widgets are drawn as small instruments: rings and dials with fine ticks, mirror charts, watch faces, flip cards, the album art's own color as a halo. Tiles lift on a spring when you hover them, numbers ease to their new value, and the app icons keep their magnify-and-lift wave. The full design system is in [DESIGN.md](DESIGN.md).

![Liquid Glass over a bright, a dark and a busy backdrop](screenshots/25-liquid-glass.png)

![Every theme, tiles and dock](screenshots/11-themes.png)

## Languages
English, Español, Українська, Русский and Català. Settings > General > Language; Automatic follows the language of Windows. The translations are plain text files in `lang\` (English, a tab, the translation), built into the exe; a missing line stays English, so adding or fixing a translation is one line.

## Keyboard
Settings and the Widget gallery work without a mouse: Tab moves between controls (a ring shows where you are), Enter or Space presses, the arrow keys move a choice, a slider (Home / End / Page Up / Page Down too) or the gallery's categories, and every control has a name for screen readers.

## Settings
Right-click empty space and choose **Settings**, or run `StayBar.exe --settings`. The pages follow what you want to do: **Look** (theme, style, size, floating or at the edge, position, color), **Widgets** (what's on the bar and where), **Apps**, **Behavior** (hiding, pointing at things, shortcuts), **Profiles & automation**, **Screens** and **General** (startup, performance, backup and reset), plus a page for each widget.
- Each page shows the important options first; the finer ones sit under **Advanced**.
- **Search** at the top of the sidebar finds any option by its name or its hint, jumps to it and lights it up.
- Every change applies right away, with an **Undo** button for a few seconds. Each page can be reset on its own, and General has **Reset everything**, and saving or loading your settings to a file.
- Look and Behavior show a **live preview** of the bar. Settings from older versions keep working.

![Settings](screenshots/18-settings-dock.png)

## Performance
General > **Performance**: **Automatic** (the default), **Balanced** or **Low energy**. Automatic switches to Low energy on battery under 25 %, with Battery Saver on, on a PC with 4 or fewer processor threads or 4 GB of memory or less, and in a remote desktop session, and says why in Settings. Low energy keeps the same layout and looks, with simpler glass, no shadows or glows, quicker and fewer animations, slower updates, only the changed parts redrawn, and less memory. A small leaf in the Settings sidebar shows when it's on.

Measured on the development PC (Windows 11, 1920 x 1080 at 125 %, Liquid Glass dock). CPU is % of one core:

| | Balanced | Low energy |
|---|---|---|
| Steady work, nothing moving behind the bar (`--selftest idle`: ticks, paints, glass checks) | about 1.1 % | 0.2 % |
| Same, with a video playing behind the live glass | 3.1 % | (no live glass) |
| The real bar over 30-second windows, in normal use (`perf.log`) | 0.5 to 0.8 % | 0.15 to 0.36 % |
| Memory, working set / private | about 35-40 MB / 57 MB | about 35 MB (16 MB right after a trim) / 56 MB |
| One full paint of a full-width demo bar (`--selftest bench`) | 5.8 ms | 5.6 ms; a changed slot alone 1.5 ms |

The live glass grabs the screen behind the bar only when a one-row check sees a change (a check costs about 0.2 ms of CPU, a grab 1.6 ms, processing 1.2 ms), about 3 checks a second when nothing moves and at most 10 grabs a second while something does. Startup costs more for about a minute (the launcher indexes your apps). Memory is mostly the .NET runtime, so Low energy trims it but doesn't halve it. Measure on your own PC with `debug.perf=true` in settings.txt (a perf.log line every 30 s) and `StayBar.exe --selftest idle`.

![Balanced and Low energy](screenshots/27-low-energy.png)

## Screenshots
All rendered by `StayBar.exe --selftest` (demo data, default settings): [the bar](screenshots/10-selftest-bar.png), [Liquid Glass](screenshots/25-liquid-glass.png), [Low energy](screenshots/27-low-energy.png), [the welcome](screenshots/26-welcome.png), [sharp text everywhere](screenshots/28-crisp-text.png), [Settings search](screenshots/29-settings-search.png), [themes](screenshots/11-themes.png), [a crowded bar](screenshots/12-crowded-compact.png), [every widget](screenshots/20-widgets.png), [every size and style](screenshots/21-widget-sizes-and-styles.png), [layouts and edit mode](screenshots/22-layouts.png), [flyouts](screenshots/13-flyouts.png), [more flyouts](screenshots/23-flyouts-study.png), [the gallery](screenshots/14-gallery.png), [Settings](screenshots/15-settings-appearance.png).

## Why it never closes
- It reserves its own strip of the screen, so maximized windows stop above it (unless you turn that off).
- It stays on top, and steps aside for fullscreen games and videos.
- A watchdog restarts it within a second if it crashes.
- If Explorer brings the Windows taskbar back, StayBar hides it again.

To close it on purpose: right-click empty space > **Quit**. That brings the Windows taskbar back.
If anything goes wrong, double-click **restore-taskbar.bat**.

## Files
`%LOCALAPPDATA%\StayBar`: settings.txt, pins.txt (your pinned apps, in order), profiles\, note.txt, todo.txt, schedule.txt (your timetable), habits.txt, screentime\, error.log.

For Claude Code: see **CLAUDE.md**.
