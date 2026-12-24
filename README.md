# Skyrim Mod Check

A small, **read-only** Windows app that checks a Skyrim Special Edition install and says in plain English whether the mods look healthy, or what is wrong and the smallest safe fix.

No installer. No account. No command line. One big **Check my mods** button.

![Skyrim Mod Check overview showing five problems found](screenshots/overview.png)

## How to run it

1. Download **`SkyrimModCheck.exe`** from this repository (or download the whole repository as a ZIP).
2. Double-click **`SkyrimModCheck.exe`**.
3. Wait a moment. The check runs once by itself, and the result appears at the top.
4. Click **Check my mods** again any time after changing mods in Creations.
5. Click **Save report** to write a plain-text report you can send to Bear Bear.

That is all. Nothing needs to be installed. Windows 10 and 11 already include the .NET Framework that the app uses, and it needs no administrator rights and no internet connection.

> **If Windows shows "Windows protected your PC":** the app is not code-signed, so SmartScreen may warn you. Click **More info**, then **Run anyway**.

The app looks in the usual places:

- Game folder: `C:\Program Files (x86)\Steam\steamapps\common\Skyrim Special Edition`
- Plugins file: `C:\Users\<name>\AppData\Local\Skyrim Special Edition\Plugins.txt`
- Saves folder: `Documents\My Games\Skyrim Special Edition\Saves` (including OneDrive Documents)
- `ContentCatalog.txt` next to `Plugins.txt`

If Skyrim is installed somewhere else, click **Folders...**, pick the folders, and click **Save**.

![Folders dialog](screenshots/folders.png)

## What it checks

### 1. Plugins and load order

Every plugin that is turned on in `Plugins.txt` must have its file in `Data`. Every master that a plugin needs must be present, turned on, and loaded **before** the plugin that needs it. Base game files and official Creation Club files from `Skyrim.ccc` are checked too.

### 2. Creations load order

The app compares the plugin order stored inside the newest saves with the current `Plugins.txt` order. If they differ, it warns about the **"different Creations Load Order"** prompt, because clicking **Current** there can crash the game.

![Creations load order section](screenshots/load-order.png)

### 3. Saves

The newest saves are listed with their name, character, level, date, in-game location, and status. Older saves that have a problem are summarised underneath, and **Show all saves** opens the full list.

![Saves section](screenshots/saves.png)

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

![Mod files section](screenshots/mod-files.png)

## PASS and problems

When nothing is wrong, the top of the window says **Everything looks fine**.

![PASS result](screenshots/pass.png)

Otherwise the top shows **N problems found**, the smallest safe fix for each problem, and a warning if a plugin removal could hurt a save. The plain-text **Save report** contains the same information, grouped into the four sections, with folder paths and file names. It contains no passwords.

## Read-only promise

Skyrim Mod Check only **opens files for reading**. It never changes, moves, renames, or deletes a game, mod, catalogue, or save file. It never changes your load order, and it never downloads anything.

The only files it can write are:

- `%LOCALAPPDATA%\SkyrimModCheck\settings.ini` — only when you click **Save** in the Folders dialog;
- the report text file — only when you click **Save report** and choose where to save it.

The app was tested against a real 32-save Skyrim Special Edition install. Hashes of its plugins, saves, `Plugins.txt`, and `ContentCatalog.txt`, plus sizes and modification times of every top-level `Data` file, were recorded before testing and compared afterwards: they were identical.

## Limits

- It reads save headers and plugin lists, not the full game state. It cannot prove that a mod combination will never crash, and it cannot play the save for you.
- The "likely bad save" choice is a careful guess, not a certainty.
- It does not fix anything by itself. It tells you what to do in Creations.
- Windows only. It reads the folders on this PC; nothing is uploaded anywhere.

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

Optional flags: `--game <folder>`, `--plugins-txt <file>`, `--saves <folder>`, `--ignore-settings`.

Developer helpers in `tools`: `make-icon.cmd` rebuilds the app icon; `make-fixtures.js` (Node.js) creates small PASS / mismatch / masters test folders.

### Project layout

```
SkyrimModCheck.exe    Ready-to-run app (Windows x64/x86, any CPU)
build.cmd             Builds the exe with the built-in .NET Framework compiler
src\                  C# source (checker, save/plugin parsers, report, WinForms UI)
assets\               App icon
screenshots\          Images used in this README
tools\                Optional icon and test-fixture helpers
```
