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

- **Turn off Ghostshelf Keep inside Skyrim (computer-use).** When `Plugins.txt` is locked for writing (Skyrim updates it), Buffy can do the same fix with the real Skyrim Creations menu: open **Creations**, open **Load Order Archive**, point at **Ghostshelf Keep**, press **Enter** once, and confirm that the enabled count went down. If `Plugins.txt` is not locked, the file fix is still tried first, even when Skyrim is running.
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

### Computer-use in the Buffy chat

Buffy has a real input mode, behind one clear **yes**. It uses only what Windows already has: `SendInput` for mouse and keyboard, a screenshot of the Skyrim window, and the built-in Windows OCR (`Windows.Media.Ocr`, called through an embedded PowerShell 5.1 helper). There is no new download, no account, and nothing goes on the internet.

**What Buffy can click through now**

- **Harmless Skyrim input test.** With no problem selected, the idle Buffy chat has a **Test Skyrim input** button. After one yes, Buffy finds the Skyrim Special Edition window, brings it to the front, takes a screenshot, reads the screen, clicks **CREATIONS** with real mouse input, checks that the Creations screen opened (the **FEATURED** list is visible), presses **Escape**, and checks that the main menu is back. It changes no mod and touches no save.
- **Turn off Ghostshelf Keep in Load Order Archive.** This is the same result as the file fix. Buffy works one step at a time and says each step in the chat before it happens:
  1. Check that Skyrim is on the main menu (OCR looks for **CONTINUE**, **NEW**, **LOAD**, **CREATIONS**).
  2. Click **CREATIONS** and check the Creations screen.
  3. Press **T** and check **LOAD ORDER ARCHIVE**.
  4. Scroll the list and look for **Ghostshelf Keep**.
  5. Move the pointer over the row without clicking, then check that the right panel shows **Ghostshelf Keep** and the bottom bar shows **DISABLE**.
  6. Press **Enter** once, then check that **Creations Enabled** went down (for example 27 of 27 to 26 of 27) and the row is still listed.
  7. Press **Escape** to close Load Order Archive and check the Creations screen.
  8. Press **Escape** to close Creations and check the main menu.

  A click on a mod row in Load Order Archive turns that mod on or off at once, so Buffy never clicks a row here. She only moves the pointer over the row, checks the right panel and the **DISABLE** hint, then presses **Enter** once. The **T** key is never sent inside Load Order Archive because there **T = DELETE**. **Delete** is blocked for every game input.

![Harmless Skyrim input test clicked CREATIONS and checked the real Creations screen](screenshots/uitest-creations.png)

![Buffy chat after the real harmless input test passed](screenshots/chat-uitest.png)

**Manual steps are always the fallback**

Every problem has numbered steps in plain short sentences with the exact menu and button names. You can click **Show me the steps** (or type `steps`) at any time. Before the real input mode, Buffy first explains why it stopped and what she saw on screen, then shows the steps to finish by hand. This happens if Skyrim is not running, the window is not found, the screen is not what Buffy expects, Skyrim is not the front window, or the screen text does not match.

Manual steps for Load Order Archive tell you to move the pointer over the mod name, wait for the right panel to show its name, check that the bottom bar shows **DISABLE**, and press **Enter** once. They also say: do not click the row, do not press T in Load Order Archive, and never choose Delete.

![Buffy asks one yes before using the Skyrim menu](screenshots/chat-turnoff-choice.png)

![Buffy stopped on an unexpected screen, said what it saw, and showed the exact steps](screenshots/chat-turnoff-steps.png)

**How abort works**

While Buffy is using the Skyrim window, the chat header shows a red **Stop (Ctrl+Alt+X)** button. Click **Stop**, or hold **Ctrl+Alt+X** at any time. Buffy checks the Stop flag and the hotkey during every pause, during mouse movement, and while OCR is running. She stops before the next input, reports in the chat and in the log whether the input was sent, and shows the exact manual steps. The **Back**, **Back up now**, **Activity log**, and input buttons are disabled while real input is running, so two fixes cannot run at the same time.

![Abort with Ctrl+Alt+X stopped the harmless test before the click and showed the manual steps](screenshots/chat-uitest-stop.png)

**Safety rules in the real input mode**

- A screenshot is taken and checked before every click or key press; the expected text or button must be present. If the screen does not match, Buffy stops and says what she sees. She never clicks on a guess.
- The Skyrim window must be the front window before any input. If focus moves away, Buffy stops without sending input.
- Buffy never opens, overwrites, or deletes a save. She never touches a save slot unless you named it. Save files are only marked skipped in her own skipped-saves list, never changed.
- Keyboard input is limited to **Escape**, **Enter**, **T** (only on the verified Creations screen, to open Load Order Archive), **Up**, and **Down**. **Delete** is always blocked.
- Only the two Skyrim fixes above use mouse and keyboard. Missing base game or Creation files, a master that is not installed, missing or broken plugin files, partial or broken mod files, an unreadable `ContentCatalog.txt`, file cleanup, re-enabling plugins, and load-order reordering still only get exact manual steps. Every problem always has that manual path.
- Every game input action is written to the same `buffy-log.txt` with timestamp, window, screenshot path, screen text, the action (for example **Click CREATIONS at (1785,862) with SendInput**), and the result. Before-input screenshots and after-action screenshots are kept under `%LOCALAPPDATA%\SkyrimModCheck\screens\`.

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

### What computer-use did on the real PC

Tested with Skyrim Special Edition running on the real PC at 1920x1080 (main menu to Creations and back), using a sandbox copy for state files so no real save or plugin file could change.

**Harmless test passed.** Buffy found the window **Skyrim Special Edition (pid 15572) at (0,0) 1920x1080**, read the main menu with OCR (`CONTINUE | NEW | LOAD | CREATIONS | CREDITS | QUIT`), clicked **CREATIONS** at **(1785,862)** with `SendInput`, read the Creations screen (`FEATURED`, `VERIFIED CREATORS`, `PURCHASE CREDITS`), pressed **Escape**, moved the cursor to the top-left corner, and confirmed the main menu again. This is the log from that run:

```text
2026-12-24 8:22:25 PM  |  GAME UI: Harmless test: main menu
Window: Skyrim Special Edition (pid 15572) at (0,0) 1920x1080
Action: None (screen check only)
Result: OK. Skyrim main menu found (CONTINUE, NEW, LOAD, CREATIONS).

2026-12-24 8:22:26 PM  |  GAME UI: Harmless test: click Creations
Action: None (screen check only)
Result: OK. Main menu and CREATIONS button confirmed before clicking.

2026-12-24 8:22:42 PM  |  GAME UI: Harmless test: click Creations
Screen: CREATIONS | CELEBRATORY BUNDLE | By: Bethesda Game Studios | FEATURED | SHALIDOR'S SANCTUM | VERIFIED CREATORS | CATEGORY LIST | LEGACY OF ORSINIUM | LOAD ORDER | BELOW THE DARK: BLACKREACH EXPANDED | OPTIONS | A FROZEN HUNT | SIGIL OF THE FALLEN | PURCHASE CREDITS | BACK
Action: Click CREATIONS at (1785,862) with SendInput  [screen before input: ...\20261224-202226-398_test-2-before-click.png]
Result: OK. The Creations screen opened (FEATURED list is visible).

2026-12-24 8:22:44 PM  |  GAME UI: Harmless test: close Creations
Result: OK. Creations screen confirmed before pressing Escape.

2026-12-24 8:22:46 PM  |  GAME UI: Harmless test: close Creations
Action: Press Escape, then move game cursor to top-left corner with SendInput (no click)  [screen before input: ...\20261224-202243-394_test-3-before-escape.png]
Result: OK. The main menu is back. I opened Creations and closed it again without changing anything.

2026-12-24 8:22:46 PM  |  GAME UI: Harmless test: finished
Result: PASS. Window detection, screenshot reading, one mouse click, and Escape worked. No game setting or save was changed.
```

**Abort tested on the real game.** While the harmless test was on Step 2, **Ctrl+Alt+X** was held. Buffy stopped before sending the click. The log said `Click CREATIONS at (1785,862) — FAILED: You stopped me with the Ctrl+Alt+X hotkey.` The chat said **I did not click CREATIONS** and showed the manual steps (see the screenshot above). The **Stop** button sets the same flag.

**Wrong-screen guard tested on the real game.** With the Creations screen open instead of the main menu, the turn-off flow stopped at **Step 1 of 8**. It wrote `FAILED: I expected the Skyrim main menu. I saw: ... FEATURED ...`, did not press T or Enter, and showed the numbered manual steps in the chat.

**File first, then lock fallback, tested on a sandbox copy.**

- With Skyrim running and `Plugins.txt` not locked, choosing the turn-off fix edited only the sandbox `Plugins.txt` (removed `*enemymodsghostshelfkeep.esp`) and marked the sandbox autosave skipped. The log had only the `FIX:` entry, no game UI input.
- With the sandbox `Plugins.txt` opened by a read-only lock holder, the file edit was refused and Buffy asked one clear yes before using the Skyrim menu. When the game was not on the main menu, the flow stopped safely and the chat offered **I did it by hand: mark the save skipped**. That choice marked the sandbox save skipped without changing `Plugins.txt`.

**Load Order Archive checked live, read-only.** The real Load Order Archive was opened and read with OCR. The **T** key opened the archive; scrolling with the mouse wheel reached **GHOSTSHELF KEEP (FAMILY PLAYER** with **27 of 27 Creations Enabled** on screen. Moving the pointer over that row (no click) showed **GHOSTSHELF KEEP** in the right panel and **DISABLE** in the bottom bar. **Enter** was not pressed on Ghostshelf Keep in the live game, so the live mod list was not changed by Buffy. During this manual inspection one test click temporarily toggled a different mod; it was turned back on at once, the game showed **27 of 27 Creations Enabled** again, and the live `Plugins.txt` hash stayed identical. The full turn-off flow therefore shares verified window, click, scroll, hover, OCR, and count steps, but its final **Enter** on Ghostshelf Keep was not run against the live install. If any step differs, it stops before pressing Enter and gives the manual steps.

![Real Load Order Archive with Ghostshelf Keep selected by hover; right panel shows the mod and the bottom bar shows DISABLE](screenshots/load-order-archive.png)

**Live install safety.** The live `Plugins.txt` SHA-256 was `7b2d2f18d31d129ef2d3cc7c8468399f6bae3cfa0dbf9e11887bd230b2efc2c1` before and after all testing, with 27 enabled plugins including `*enemymodsghostshelfkeep.esp`. No live save file was opened, moved, or changed.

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
- **Screenshots from computer-use:** `%LOCALAPPDATA%\SkyrimModCheck\screens\`
  - A before-input and after-action screenshot for each game UI step. The matching path is written in `buffy-log.txt`.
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
- Buffy edits `Plugins.txt` only when Windows lets her open it for writing. If Skyrim is running and `Plugins.txt` is not locked, the file fix is still used first. If `Plugins.txt` is locked, Buffy explains that and offers the Skyrim menu computer-use path or the exact manual steps.
- Deleting leftover files and restoring deleted files during **Undo last fix** still need Skyrim closed. Marking a save skipped and making a backup still work while Skyrim is open.
- The game input mode runs only after your **yes** in chat. It sends mouse and keyboard input only to the verified Skyrim window, blocks Delete, never clicks a mod row in Load Order Archive, and never touches a save file.
- Every action is written to the activity log with before and after details and the backup path. Undo uses that backup.

The other files the app can write are:

- `%LOCALAPPDATA%\SkyrimModCheck\screens\*.png` — screenshots taken by the computer-use mode;
- `%LOCALAPPDATA%\SkyrimModCheck\settings.ini` — only when you click **Save** in the Folders dialog;
- the report text file — only when you click **Save report** and choose where to save it;
- the log copy — only when you click **Save log...** and choose where to save it.

## Limits

- It reads save headers and plugin lists, not the full game state. It cannot prove that a mod combination will never crash, and it cannot play the save for you.
- The "likely bad save" choice is a careful guess, not a certainty.
- Buffy fixes only the problems listed under "What Buffy can fix for real". Other problems get written steps. She does not download or reinstall anything.
- Computer-use was tested on the main menu, the Creations screen, and Load Order Archive at 1920x1080. It reads the screen with Windows OCR, so an unusual layout, a heavy overlay, or text it cannot read makes it stop and show the manual steps. It does not click on a guess.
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

Render flags used for screenshots and sandbox checks: `--render <png>`, `--render-chat <png>`, `--render-log <png>`, `--render-folders <png>`, `--scroll-to overview|plugins|order|saves|modfiles`, `--isolate`, `--show-all-saves`, `--problem <n>`, `--chat-answer <option>`, `--chat-actions a,b`, `--chat-type <text>`, `--buffy`. The overrides `--backup-dir`, `--log-file`, `--skipped-file`, `--actions-dir`, and `--ui-screens-dir` keep all Buffy output and computer-use screenshots away from the default folders.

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
