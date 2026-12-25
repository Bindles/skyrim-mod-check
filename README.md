# Skyrim Mod Check

A small Windows app that checks a Skyrim Special Edition install in plain English. It shows what is wrong and the smallest safe fix. It also has **Buffy**, a built-in chat helper that fixes many problems for real: Buffy explains the problem, asks one clear **yes**, backs up your files first, does the fix, writes a log entry, and can undo the last fix.

No installer. No account. No command line. One big **Check my mods** button.

![Skyrim Mod Check overview showing five problems and Fix with Buffy buttons](screenshots/overview.png)

## How to run it

1. Download **`SkyrimModCheck.exe`** from this repository (or download the whole repository as a ZIP).
2. Double-click **`SkyrimModCheck.exe`**.
3. Wait a moment. The check runs once by itself, and the result appears at the top.
4. Click **Check my mods** again any time after changing mods in Creations.
5. Click **Fix with Buffy** on a problem to open the chat. Read what Buffy found and what she will do. Click **Yes** (or type `yes`) only when you agree.
6. Click **Save report** to write a plain-text report you can send to Bear Bear.

That is all. Nothing needs to be installed. Windows 10 and 11 already include the .NET Framework that the app uses, and the check needs no administrator rights and no internet connection.

> **If Windows shows "Windows protected your PC":** the app is not code-signed, so SmartScreen may warn you. Click **More info**, then **Run anyway**.

The app looks in the usual places:

- Game folder: `C:\Program Files (x86)\Steam\steamapps\common\Skyrim Special Edition`
- Plugins file: `C:\Users\<name>\AppData\Local\Skyrim Special Edition\Plugins.txt`
- Saves folder: `Documents\My Games\Skyrim Special Edition\Saves` (including OneDrive Documents)
- `ContentCatalog.txt` next to `Plugins.txt`

If Skyrim is installed somewhere else, click **Folders...**, pick the folders, and click **Save**.

![Folders dialog](screenshots/folders.png)

## Buffy chat

Every problem in the results has a **Fix with Buffy** button. The **Buffy chat** button in the top bar opens Buffy with no problem selected. You can use it to undo the last fix or make a backup.

Buffy uses short, plain sentences. She explains that exact problem, lists her fix step by step, states the risk, and asks one clear question with buttons: a primary **Yes** button, sometimes one safe alternate choice, and **No, not now**. You can also type `yes`, `no`, `undo`, or `backup`.

![Buffy chat explaining the likely bad save and asking one clear yes](screenshots/chat-fix-ask.png)

### What Buffy can fix for real

Every fix below happens only after your **yes** and only after a backup is made:

- **Back up now.** Copies your whole `Saves` folder and `Plugins.txt` into a new timestamped backup folder. Buffy says where the folder went and writes a log entry. Nothing in your game is changed.
- **Fix plugin order.** Reorders the plugins in `Plugins.txt` so they match the newest good save (normal plugins and light plugins). It does not turn any mod on or off and does not change saves. This removes the "different Creations Load Order" prompt.
- **Handle a likely bad save.** By default Buffy marks that save as **SKIPPED** and tells you which good save to load instead (for example, Save 16). The save file stays on disk. If other saves still use the mod that caused the problem, Buffy keeps that mod on so your good saves keep working. Buffy also offers an optional extra choice to turn that mod off in `Plugins.txt` (its files stay in `Data`). The risk is stated: the house and stored items are lost from the game, the bad autosave will not load, and other saves may show a missing content prompt. If no other save needs the mod, turning it off is the main choice and skipping only is the alternate.
- **Re-enable a turned-off plugin.** If a save needs a plugin that is still installed in `Data` but is turned off in `Plugins.txt`, Buffy offers to turn it back on. Mod files are not moved. Buffy tells you to click **Check my mods** again and fix any load-order warning next.
- **Skip a save that needs a removed mod.** If the plugin file is gone, Buffy marks that save skipped and points you to the newest good save (Save 16 in the real install). Buffy also says which Creation to reinstall if you want that save later. Older saves that need removed mods can be skipped as one group.
- **Turn on a master or move it up.** If an enabled plugin needs a master that is turned off or loaded below it, Buffy can turn the master on and place it above the plugin in `Plugins.txt`.
- **Clean up safe leftovers, only if you ask.** Buffy can delete leftover `.bsa` files from removed mods and a zero-byte `.tmp` save file. It backs them up first. It only offers this on the exact files listed in the problem. It never deletes a `.ess` save file.
- **Undo the last fix.** In chat, click **Undo last fix** (or type `undo`) and confirm with one yes. Buffy restores `Plugins.txt` from that fix's backup, puts deleted files back, and removes skip marks that the fix added. Your save files are never deleted. You can undo one fix at a time, newest first.

Some problems need a person:

- missing base game or Creation files (use Steam **Verify integrity of game files** or Creations);
- a master that is not installed at all;
- an enabled plugin whose file is missing or damaged;
- partial or broken mod files;
- a `ContentCatalog.txt` that cannot be read.

For those, Buffy explains the problem and the safe written fix, and says plainly that she cannot do it automatically. Nothing is changed.

### What the chat did on the real test case

The real install was tested on a **sandbox copy**, never on the live saves. The copy held the real 32 `.ess` saves (plus `steam_autocloud.vdf` and the zero-byte `.tmp`), the real `Plugins.txt`, the real installed plugins, a trimmed `ContentCatalog.txt` with the same six partial entries and four leftover `.bsa` names, and small stand-in `.bsa` files with valid headers. This reproduced the same five problems as the live install.

Buffy then did this in the chat:

1. **Autosave 2 (likely bad save).** Backed up all 34 files in `Saves` and `Plugins.txt`, then marked Autosave 2 skipped and kept Ghostshelf Keep on, so Save 16 stayed **OK**. The chat said to load **Save 16 (Vaelora)**.
2. **Save 15 (removed plugin `mff_core.esp`).** Backed up again, marked Save 15 skipped, and pointed to **Save 16**.
3. **Old Save 1 (five removed plugins).** Backed up again, marked that old save skipped, and pointed to **Save 16**.
4. **Leftover files.** Backed up the four leftover `.bsa` files and deleted only those files. Then used **Undo last fix** once: Buffy restored all four files from the backup and the leftover problem came back. Then cleaned them again.
5. **Zero-byte temp save.** Backed up and removed only the `.tmp` file. Every `.ess` save was still present.

The final check on the copy said **PASS - Everything looks fine**. All 32 `.ess` save files were unchanged, and hashes of the live install's saves, `Plugins.txt`, `ContentCatalog.txt`, and leftover `Data` files were identical before and after testing. The activity log listed all seven actions (six fixes and one undo), with before and after details and backup paths.

![Buffy chat after the fix, showing the backup path, what changed, and the next step](screenshots/chat-fix-done.png)

### Where backups and the log go

Buffy keeps her own files under `%LOCALAPPDATA%\SkyrimModCheck`:

- **Backups:** `%LOCALAPPDATA%\SkyrimModCheck\Backups\<date-time>_<reason>\`
  - `Saves\` — a copy of every file in your Saves folder at that moment (including the zero-byte `.tmp` if it was present);
  - `Plugins.txt` — a copy of your plugins file;
  - `Files\` — copies of leftover files before Buffy deletes them;
  - `State\skipped-saves.txt` — a copy of the skipped list;
  - `backup-manifest.txt` — what was copied and why, in plain text.
  - The exact backup folder path is shown in the chat and in the log.
- **Activity log:** `%LOCALAPPDATA%\SkyrimModCheck\buffy-log.txt`
  - Each entry has a timestamp, what changed, before and after, the backup folder path, and whether an undo is available.
  - Open it with **Activity log** in the Buffy chat header. Click **Save log...** to save a copy anywhere you like.
- **Skipped saves list:** `%LOCALAPPDATA%\SkyrimModCheck\skipped-saves.txt`
  - This only records which saves you marked skipped. It never edits or moves a save file.
- **Undo records:** `%LOCALAPPDATA%\SkyrimModCheck\actions\`
  - Small text records Buffy uses for **Undo last fix**.

![Buffy activity log with timestamps, before and after, and backup paths](screenshots/activity-log.png)

## What the check looks at

### 1. Plugins and load order

Every plugin that is turned on in `Plugins.txt` must have its file in `Data`. Every master that a plugin needs must be present, turned on, and loaded **before** the plugin that needs it. Base game files and official Creation Club files from `Skyrim.ccc` are checked too.

### 2. Creations load order

The app compares the plugin order stored inside the newest saves with the current `Plugins.txt` order. If they differ, it warns about the **"different Creations Load Order"** prompt, because clicking **Current** there can crash the game. Saves that are skipped, likely bad, or waiting for removed mods are not used as the order target.

![Creations load order section](screenshots/load-order.png)

### 3. Saves

The newest saves are listed with their name, character, level, date, in-game location, and status. Older saves that have a problem are summarised underneath, and **Show all saves** opens the full list. Saves you marked skipped show **SKIPPED** and are left out of save problem checks.

![Saves section with Fix with Buffy buttons and the save table](screenshots/saves.png)

It flags:

- a save made in a mod location when that mod's files changed just before the save, or another sign that makes it the **likely bad save**;
- a save that needs a plugin that is no longer installed, or is turned off;
- a save made before current mods were added, or after mods were removed;
- older saves that need removed plugins;
- a save that cannot be read.

The **likely bad save** hint looks at the five newest saves. It gives weight to an autosave or quicksave made inside a mod's location while that mod's files changed shortly before the save (within 7 days), and to a save whose load order no longer matches. It is a hint, not a guarantee. There is a warning at the top if removing a plugin would hurt a save.

### 4. Mod files

The newest changed files in `Data` (and any `Mods` or `Creations` folders) are listed with their dates and sizes. The app also checks for:

- empty, partial, or broken mod files (`.tmp`, `.part`, zero-byte files, invalid plugin headers, and bad archive headers);
- leftover files from removed mods that are still sitting in `Data`.

`ContentCatalog.txt` keeps old download records. Entries with **no** files left in `Data` are normal and are ignored. Only catalogue entries that still have files in `Data` are counted as leftovers.

![Mod files section with Fix with Buffy buttons for leftovers and the temp save](screenshots/mod-files.png)

## PASS and problems

When nothing is wrong, the top of the window says **Everything looks fine**.

![PASS result](screenshots/pass.png)

Otherwise the top shows **N problems found**, the smallest safe fix for each problem, a **Fix with Buffy** button, and a warning if a plugin removal could hurt a save. The plain-text **Save report** contains the same check results, grouped into the four sections, with folder paths and file names. It contains no passwords.

## Read-only check, safe fixes

The **check** only opens files for reading. It never changes, moves, renames, or deletes a game, mod, catalogue, or save file. Running a check alone changes nothing on your PC.

File changes happen **only through Buffy chat**, after you click **Yes** (or type `yes`), and only after a backup is made:

- Buffy edits `Plugins.txt` only for the fixes listed above. Mod files are kept; a turned-off plugin is only removed from the active list.
- Buffy deletes only the leftover `.bsa` files or the zero-byte `.tmp` save listed in the problem. She never deletes a `.ess` save file.
- Buffy never edits `ContentCatalog.txt`.
- If Skyrim is open on your real install, Buffy will not edit `Plugins.txt` or `Data`. Close Skyrim first, then ask again. Marking a save skipped and making a backup still work.
- Every action is written to the activity log with before and after details and the backup path. Undo uses that backup.

The other files the app can write are:

- `%LOCALAPPDATA%\SkyrimModCheck\settings.ini` — only when you click **Save** in the Folders dialog;
- the report text file — only when you click **Save report** and choose where to save it;
- the log copy — only when you click **Save log...** and choose where to save it.

## Limits

- It reads save headers and plugin lists, not the full game state. It cannot prove that a mod combination will never crash, and it cannot play the save for you.
- The "likely bad save" choice is a careful guess, not a certainty.
- Buffy fixes only the problems listed under "What Buffy can fix for real". Other problems get written steps. She does not download or reinstall anything.
- Undo restores from the backup folder. If you edit `Plugins.txt` after a fix, Buffy will not overwrite your newer edit; she will say the file changed and change nothing.
- Windows only. It reads and writes only the folders on this PC; nothing is uploaded anywhere.

## Development

Build with the C# compiler that comes with Windows (.NET Framework 4.x). No Visual Studio or packages are needed:

```bat
build.cmd
```

This produces `SkyrimModCheck.exe` in the repository root. The UI is custom-painted WinForms with no third-party libraries.

Command line report (read-only, no window):

```bat
SkyrimModCheck.exe --report "C:\Users\me\Desktop\report.txt"
```

Optional flags for the check and report: `--game <folder>`, `--plugins-txt <file>`, `--saves <folder>`, `--ignore-settings`.

To test Buffy without touching real saves, point the app at a copied folder and redirect her state files:

```bat
SkyrimModCheck.exe --report report.txt --game D:\sandbox\game --plugins-txt D:\sandbox\Plugins.txt --saves D:\sandbox\Saves --backup-dir D:\sandbox\out\Backups --log-file D:\sandbox\out\log.txt --skipped-file D:\sandbox\out\skipped.txt --actions-dir D:\sandbox\out\actions
```

Render flags used for screenshots and sandbox checks: `--render <png>`, `--render-chat <png>`, `--render-log <png>`, `--render-folders <png>`, `--scroll-to overview|plugins|order|saves|modfiles`, `--isolate`, `--show-all-saves`, `--problem <n>`, `--chat-answer <option>`, `--chat-actions a,b`, `--chat-type <text>`, `--buffy`. The overrides `--backup-dir`, `--log-file`, `--skipped-file`, and `--actions-dir` keep all Buffy output away from the default folders.

Developer helpers in `tools`: `make-icon.cmd` rebuilds the app icon; `make-fixtures.js` (Node.js) creates small PASS / mismatch / masters test folders.

### Project layout

```
SkyrimModCheck.exe    Ready-to-run app (Windows x64/x86, any CPU)
build.cmd             Builds the exe with the built-in .NET Framework compiler
src\                  C# source (checker, save/plugin parsers, report, Buffy engine/chat, WinForms UI)
assets\               App icon
screenshots\          Images used in this README
tools\                Optional icon and test-fixture helpers
```
