<h1 style="display:none">BinaryFetch Editor — Windows GUI Config and ASCII Art Editor for BinaryFetch</h1>

<p align="center">
  <img src="https://raw.githubusercontent.com/BinaryFetch-CLI/BinaryFetch-Editor/7f3b1bae8d7a9473c6376a5cf84d23f34d26cf3f8b70de7e83aaafd09bdc1467/BinaryFetch-icons/3-pencil.svg" alt="BinaryFetch Editor logo" width="160">
</p>

<p align="center"><strong>A desktop editor for BinaryFetch configuration and ASCII art.</strong><br>
Edit media, layout, colors, and art without touching JSON by hand.</p>

<p align="center">
  <img alt="Platform" src="https://img.shields.io/badge/platform-Windows%2010%201809%2B%20%7C%2011-0078D6?style=flat-square">
  <img alt="Framework" src="https://img.shields.io/badge/framework-WinUI%203-6A5CFF?style=flat-square">
  <img alt="Runtime" src="https://img.shields.io/badge/runtime-.NET%208-512BD4?style=flat-square">
  <img alt="License" src="https://img.shields.io/badge/license-MIT-2EA043?style=flat-square">
</p>

---

## Overview

**BinaryFetch Editor** is a WinUI 3 desktop application that provides a graphical interface for editing the configuration of [BinaryFetch](https://github.com/BinaryFetch-CLI), a command-line system information tool for Windows. BinaryFetch's configuration file is JSONC — JSON with comments — and is already designed to be approachable. This editor exists because hand-editing still requires knowing exact key names, remembering which color codes map to which ANSI sequences, and repeatedly running `binaryfetch` to see the result of an ASCII art change.

BinaryFetch Editor reads the same `BinaryFetch_Config.jsonc` and `BinaryArt.txt` files that BinaryFetch itself uses. It does not introduce a second configuration format, does not use a database, and does not maintain its own state. Every change is applied to the original files, preserving comments, formatting, key order, and the exact spelling of values that were not modified.

The editor targets users who want to configure BinaryFetch visually, and developers who want a reproducible, safe way to script or template BinaryFetch configurations across machines.
![Alt text](https://github.com/BinaryFetch-CLI/BinaryFetch-Editor/blob/main/BinaryFetch-icons/BinaryFetch_editor.png?raw=true)

### Quick facts

| Property | Value |
|---|---|
| Application name | BinaryFetch Editor |
| Executable | `BinaryFetch-Editor.exe` |
| Technology | C# 12, WinUI 3, Windows App SDK 1.6 |
| Runtime | Self-contained .NET 8 (no install required) |
| Architecture | x64, ARM64 |
| Minimum OS | Windows 10 version 1809 (build 17763) |
| Config file edited | `C:\Users\Public\BinaryFetch\BinaryFetch_Config.jsonc` |
| Art file edited | `C:\Users\Public\BinaryFetch\BinaryArt.txt` |
| Backup strategy | Timestamped `.bak` copy before every write |
| Network access | None |
| Telemetry | None |
| License | MIT |

### Keywords

BinaryFetch config editor, BinaryFetch GUI, BinaryFetch settings editor, Windows system information tool config, WinUI 3 desktop application, JSONC config editor with comment preservation, ASCII art editor with color codes, ANSI color prefix editor, Windows 10/11 system info customization, portable Windows utility, single-file EXE, self-contained .NET application.

---

## Table of contents

- [Why this exists](#why-this-exists)
- [Core capabilities](#core-capabilities)
- [Feature reference](#feature-reference)
  - [Media page](#media-page)
  - [Layout page](#layout-page)
  - [Colors page](#colors-page)
  - [ASCII Art page](#ascii-art-page)
  - [Saving and reloading](#saving-and-reloading)
- [Configuration reference](#configuration-reference)
- [File safety guarantees](#file-safety-guarantees)
- [ASCII art color system](#ascii-art-color-system)
- [Drag and drop, including elevated mode](#drag-and-drop-including-elevated-mode)
- [Requirements](#requirements)
- [Installation](#installation)
- [Usage walkthrough](#usage-walkthrough)
- [Backups and undo](#backups-and-undo)
- [Project structure](#project-structure)
- [Building from source](#building-from-source)
- [Running the test suite](#running-the-test-suite)
- [Packaging and distribution](#packaging-and-distribution)
- [Troubleshooting and FAQ](#troubleshooting-and-faq)
- [Accessibility and UI notes](#accessibility-and-ui-notes)
- [Contributing](#contributing)
- [License](#license)

---

## Why this exists

BinaryFetch's configuration is deliberately user-friendly. It is JSONC, it contains comments explaining each section, and module visibility is controlled by straightforward `"enabled"` switches. Despite this, editing it manually still involves friction:

- The configuration file is long, with nested blocks for every module and every art type.
- Keys such as `art/Image/image_size_percentage`, `art/Gif/speed_multiplier`, and `ascii_color_prefixes/$4` must be spelled exactly.
- ASCII art color prefixes are `$1` through `$15`. Their meaning depends on the ANSI defaults and on any overrides in the `ascii_color_prefixes` block. Understanding which prefix currently maps to which color requires reading two separate parts of the file.
- The `section_order` array controls module visibility and ordering. An entry is enabled only when it is both present, uncommented, and has its own `"enabled"` value not set to `false`. Editing this by hand is error-prone.
- Previewing an ASCII art change requires saving the file and running `binaryfetch` again.
- A single stray comma or missing brace makes the entire configuration invalid, and the error message is not always clear.

BinaryFetch Editor removes that friction while preserving the existing file format. It is not a new config format and not a migration tool. It is a visual front end for the file BinaryFetch already reads.

---

## Core capabilities

- Graphical editing of media art settings, module visibility and order, theme colors, ASCII color prefixes, and ASCII art content.
- Content-based file type detection for images, GIFs, and videos, so renamed files are still recognized correctly.
- Live colored ASCII art preview that matches BinaryFetch's own color parsing and line-reset behavior.
- Surgical writes to the JSONC file: only values that changed are rewritten, comments and formatting are preserved, and untouched values keep their original spelling.
- Automatic correction of the known `compact_resource_uskage` misspelling on save.
- Timestamped backup of both the configuration file and the ASCII art file before every write.
- Validation of the resulting JSONC before anything is written to disk, so a broken configuration is never saved.
- Drag and drop support that continues to work when the application runs with administrator privileges.
- No external dependencies at runtime, no network access, no telemetry.

---

## Feature reference

The window is organized into four tabs plus a footer with file actions. The title bar shows an indicator of which art type BinaryFetch will currently display.

### Media page

The Media page controls the `art` block of the configuration. It is the default page when the configuration exists.

**Preview stage**

The top of the page shows a preview of the currently selected art type:

- For images, a scaled preview using the configured path.
- For GIFs, a scaled preview using the configured path.
- For videos, a muted looping preview with a play/pause button and a seek bar that updates every 200 milliseconds.
- For ASCII art, the preview stage instructs the user to drop a text file or switch to the ASCII Art tab.

If no path is configured, or the file no longer exists, the preview stage shows a prompt to drop a file or use the Browse button.

**Show selector**

Four pill buttons select which art type BinaryFetch displays: Image, GIF, Video, ASCII Art. Selecting one enables that art block and disables the other three in the configuration. This mirrors the mutual exclusivity that BinaryFetch expects.

**Per-type settings**

Depending on the selected art type, the page exposes:

| Art type | Settings |
|---|---|
| Image | File path, size percentage, padding up, padding left, padding right |
| GIF | File path, size percentage, padding up, padding left, padding right, loop, viewer mode, speed multiplier, max frames |
| Video | File path, size percentage, padding up, padding left, padding right, loop, flip vertically, FPS, cell width, cell height |
| ASCII Art | Enabled switch only; content is edited on the ASCII Art tab |

The size control is a single slider with a non-linear scale. Its midpoint represents 100 percent, its minimum represents 1 percent, and its maximum represents 500 percent. The label under the slider marks 1 percent, 100 percent, and 500 percent so the user can orient themselves.

Numeric settings use sliders with adjacent numeric readouts. Values are rounded to two decimal places. The max frames setting uses a NumberBox with inline spin buttons.

**File selection**

The Browse button opens the Windows file picker with a filter covering common image, animation, video, and text formats. Dragging a file into the window performs the same action without opening the picker.

When a file is dropped or picked, the editor determines the type from the file content rather than the extension, then writes the path to the correct art block using forward slashes, enables that art type, and selects the corresponding tab. An informational message confirms the detected type and reminds the user to press Save.

A warning is shown for `.webp` files because BinaryFetch may not decode WebP content depending on the Windows codec set installed.

### Layout page

The Layout page controls the `emoji` block and the `section_order` array together with each module's `enabled` flag.

**Emoji settings**

- A switch for `emoji/enabled`.
- A dropdown for `emoji/style` with the values `auto`, `color`, and `text`.

**Module list**

Every module in `section_order` is rendered as a card containing:

- A friendly name derived from the module identifier by replacing underscores with spaces.
- A toggle switch controlling whether the module is enabled.
- An Items button that expands the module's internal switches and order lists.
- Up and down buttons that reorder the module within `section_order`.

Modules that appear in the configuration but are missing from `section_order` are appended to the list so they can be managed. Modules that appear in `section_order` but are not recognized by BinaryFetch are still shown, because the editor does not remove user entries.

A warning is shown next to `detailed_disk_storage` because enabling it can noticeably increase BinaryFetch's loading time.

If the configuration contains the misspelled identifier `compact_resource_uskage`, the editor displays a note explaining that the name will be corrected on save, and performs the correction automatically.

**Module internals**

Expanding a module reveals:

- Every boolean setting inside the module, excluding `enabled`, `show`, and field-level flags that are surfaced separately, rendered as a labeled toggle switch.
- Every order list inside the module, rendered as a reorderable list with up and down controls.

When an order list contains spacer entries (empty strings), the editor preserves them. Reordering moves only the named entries between the existing slots, so the visual spacing of the rendered output does not change.

**Module enable semantics**

BinaryFetch displays a module only when it is listed and uncommented in `section_order` and its own `enabled` value is not `false`. The editor tracks these two conditions separately. Toggling a module updates both the `section_order` entry and the module's `enabled` flag when the module has its own configuration block.

### Colors page

The Colors page edits the `colors` block and the `ascii_color_prefixes` block.

A short description at the top explains the accepted color formats:

- `#RRGGBB` hexadecimal notation.
- `R,G,B` decimal triplets.
- Raw ANSI escape sequences such as `\u001b[35m`, with `\u001b` shown as visible text.
- The literal value `RESET`.
- Named colors defined in the `colors` block, which are resolved recursively up to three levels.

Each color entry is rendered as a card with the setting name, a text box containing the current value, and a circular swatch button. Clicking the swatch opens a color picker with an Apply button. Applying writes the hexadecimal representation back into the text box.

For the `ascii_color_prefixes` block, an additional switch at the top controls `show_colors`. Turning it off disables all ASCII art coloring, matching the `ascii_color_prefixes/show_colors` flag in BinaryFetch.

The swatch updates live as the text box is edited, so an invalid value is immediately visible as an empty swatch.

### ASCII Art page

The ASCII Art page edits `BinaryArt.txt` and previews it with colors applied.

**Color insertion chips**

A horizontal strip of fifteen buttons, labeled `$1` through `$15`, inserts the corresponding color prefix at the current cursor position in the editor. Each chip is filled with the color that the prefix currently resolves to, so the user can see the active palette without leaving the page. The final chip is labeled `$15 (reset)`.

The strip scrolls horizontally when it does not fit.

**Editor**

The editor is a monospace text box using Cascadia Mono with a Consolas fallback. Automatic spell checking is disabled. Line endings are normalized internally to `\n` and written back as `\r\n` to match BinaryFetch's expectations.

**Show ASCII art button**

A single button switches BinaryFetch to display ASCII art by enabling the `Ascii_Art` art block and disabling the other three.

**Live preview**

Below the editor, a read-only rich text preview renders the current art with colors applied. The preview uses the same parsing rules as BinaryFetch: each line is scanned for `$N` sequences, each `$N` is removed from the visible text, the current color changes at that point, and the color resets at the end of every line. Unknown prefixes are removed from the text and leave the color unchanged.

A text selection can be made in the preview for copying.

### Saving and reloading

The footer contains four controls:

- **Backup on save** label, indicating that backups are enabled.
- **Open config…** — opens a file picker to choose a different `BinaryFetch_Config.jsonc`. The corresponding `BinaryArt.txt` is located in the same directory.
- **Reload** — re-reads both files from disk, discarding unsaved in-memory changes.
- **Save** — applies all pending changes.

Saving performs the following steps:

1. Re-reads the current file content from disk, in case another process modified it.
2. Applies every value in memory that differs from the value loaded at startup.
3. Applies any reordering to the `section_order` array, preserving user comments.
4. Applies any changes to order lists, preserving spacer entries.
5. Parses the resulting JSONC to validate it.
6. If the content is unchanged, writes nothing and reports that there is nothing to save.
7. Otherwise, creates a timestamped backup of the configuration file, writes the new content with the original UTF-8 BOM state, and reloads the file to refresh internal state.
8. If the ASCII art content changed, creates a timestamped backup of `BinaryArt.txt` and writes the new content.

Errors are reported in an inline info bar at the top of the window, with severity levels for informational, warning, and error messages.

---

## Configuration reference

The editor writes to the following paths within `BinaryFetch_Config.jsonc`.

### `section_order`

An array of module identifiers. Entries may be commented out. The editor rewrites the array when modules are reordered or toggled, preserving any non-entry comment lines at the top of the array.

### `colors`

A map of color names to color values. Values may be hexadecimal, decimal triplets, ANSI sequences, or `RESET`. Named colors may reference other named colors.

### `ascii_color_prefixes`

- `show_colors` — boolean, enables or disables ASCII art coloring.
- `$1` through `$15` — color values for each prefix. A value of `RESET` disables the color for that prefix.

Default mappings match the ANSI color table: `$1` red, `$2` green, `$3` yellow, `$4` blue, `$5` magenta, `$6` cyan, `$7` white, `$8` bright red, `$9` bright green, `$10` bright yellow, `$11` bright blue, `$12` bright magenta, `$13` bright cyan, `$14` bright white, `$15` reset.

### `emoji`

- `enabled` — boolean.
- `style` — one of `auto`, `color`, `text`.

### `art`

An object containing four blocks. Only one block is enabled at a time when managed through the Show selector.

| Block | Key | Type | Description |
|---|---|---|---|
| `Image` | `enabled` | boolean | Whether the image block is active |
| | `image_path` | string | Path to the image file, using forward slashes |
| | `image_size_percentage` | number | Rendered size as a percentage, 1 to 500 |
| | `padding_up`, `padding_left`, `padding_right` | number | Padding in cells, 0 to 100 |
| `Gif` | `enabled` | boolean | Whether the GIF block is active |
| | `gif_path` | string | Path to the GIF file |
| | `image_size_percentage` | number | Rendered size as a percentage |
| | `padding_up`, `padding_left`, `padding_right` | number | Padding in cells |
| | `loop` | boolean | Whether to loop playback |
| | `viewer_mode` | boolean | Whether viewer mode is enabled |
| | `speed_multiplier` | number | Playback speed, 0.1 to 10, one decimal place |
| | `max_frames` | number | Maximum number of frames to load |
| `Video` | `enabled` | boolean | Whether the video block is active |
| | `video_path` | string | Path to the video file |
| | `image_size_percentage` | number | Rendered size as a percentage |
| | `padding_up`, `padding_left`, `padding_right` | number | Padding in cells |
| | `loop` | boolean | Whether to loop playback |
| | `flip_vertical` | boolean | Whether to flip the video vertically |
| | `fps` | number | Frames per second, 1 to 120 |
| | `cell_width_px` | number | Cell width in pixels, 0 to 100 |
| | `cell_height_px` | number | Cell height in pixels, 0 to 100 |
| `Ascii_Art` | `enabled` | boolean | Whether the ASCII art block is active |

### Module blocks

Each module identifier in `section_order` may have a corresponding object in the configuration containing its own `enabled` flag, boolean display switches, and order arrays. The editor exposes these generically without hardcoding each module's structure.

### Number formatting

BinaryFetch expects whole numbers for all numeric settings except `speed_multiplier`, which is a decimal. When saving, the editor rounds whole-number settings to integers, including when the original file contained a value such as `30.0`. The `speed_multiplier` value is preserved as a decimal, and existing values that are already correct in spelling are left untouched.

---

## File safety guarantees

The editor is designed to be conservative about modifying files.

**No writes without changes**

If no setting differs from the values loaded at startup, the Save action performs no write and reports that there is nothing to save.

**Comment preservation**

The JSONC parser records the byte offsets of every value in the source text. Writes replace only the specific value range that changed. Comments between values, trailing comments, and unrelated formatting are untouched.

**Spelling preservation**

Values that were not modified are not rewritten. A setting written as `1.0` remains `1.0`, a path with escaped backslashes keeps its escaping, and an emoji string keeps its exact representation.

**Backups**

Before any write, the existing file is copied to a sibling file named `{original}.{yyyyMMdd-HHmmss-fff}.bak`. Both the configuration file and the ASCII art file receive backups.

**Validation before write**

The result of every edit is parsed by the JSONC parser before it is written. If parsing fails, the write is aborted and an error is reported. The original file on disk is unchanged.

**BOM preservation**

The editor detects whether the original configuration file began with a UTF-8 byte order mark and writes the file back with the same BOM state.

**No partial module creation**

When a module is toggled on, the editor only writes the module's `enabled` flag if a configuration block for that module already exists in the file. It does not create an entire module block from scratch, because BinaryFetch's defaults are not embedded in the editor.

---

## ASCII art color system

BinaryFetch uses a simple inline color markup in `BinaryArt.txt`. The editor implements exactly the same rules.

**Syntax**

- `$1` through `$15` select a color.
- All `$N` sequences are removed from the visible text.
- The color applies to all following characters on the same line.
- The color resets to the terminal default at the end of every line.
- Any `$N` outside the range 1 to 15 is removed and does not change the color.

**Resolution order**

For a given prefix number, the editor resolves the color in this order:

1. If `ascii_color_prefixes/show_colors` is `false`, the prefix is treated as having no color.
2. If the configuration contains `ascii_color_prefixes/$N` or `ascii_color_prefixes/N`:
   - If the value is `RESET`, the prefix has no color.
   - Otherwise, the value is resolved as a color.
3. If no configuration value exists and the prefix is in the range 1 to 15, the built-in ANSI default is used.
4. Otherwise, the prefix has no color.

**Color resolution**

A color value is resolved as follows:

1. `#RRGGBB` hexadecimal notation.
2. `R,G,B` decimal triplet.
3. An ANSI escape sequence, supporting 24-bit sequences of the form `38;2;R;G;B` and the standard 30 to 37 and 90 to 97 foreground codes.
4. A named color looked up in the `colors` block, resolved recursively up to three levels.

**Preview fidelity**

The preview on the ASCII Art page and the color chips use the same resolution function as the editor's save path, so what is previewed is what BinaryFetch will render.

---

## Drag and drop, including elevated mode

Windows normally blocks drag and drop into applications that run with administrator privileges, because the drag source and drop target are at different integrity levels. This affects users who start the editor from an elevated Visual Studio session or from an elevated terminal.

BinaryFetch Editor detects whether it is running elevated. If it is, it registers the classic `WM_DROPFILES` mechanism on the main window and on every child window handle, and permits the relevant window messages through the integrity filter. This restores drag and drop behavior for the duration of the session.

The drop handler accepts file system storage items and forwards the first dropped file to the same code path used by the Browse button. Drag-over feedback shows the caption "Use in BinaryFetch".

---

## Requirements

**To run the application**

- Windows 10 version 1809 (build 17763) or later, or Windows 11.
- 64-bit or ARM64 processor.
- BinaryFetch installed and run at least once so that its configuration directory exists.
- No .NET runtime installation is required; the executable is self-contained.

**To build the application**

- .NET SDK 8 or later.
- Internet access on the first build to restore NuGet packages.
- Optional: Visual Studio 2022 with the .NET desktop development and WinUI application development workloads.
- Optional: Inno Setup 6 or later, for building the installer.

---

## Installation

**Portable**

Download and run `BinaryFetch-Editor.exe`. The executable is a single self-contained file that unpacks to a temporary directory on first launch. No installation step is required.

**Installer**

Download and run `BinaryFetch-Editor-<version>-setup.exe`. The installer places the application in `Program Files`, creates Start menu and optional desktop shortcuts, and registers an uninstaller.

Both distribution forms are produced by the build scripts described in the Packaging section.

---

## Usage walkthrough

**First run**

1. Launch BinaryFetch Editor.
2. If the configuration file exists at the default location, the editor loads it and shows the Media page with the currently active art type selected.
3. If the configuration file does not exist, an error message explains that BinaryFetch should be run once, and offers the Open config action to choose a file manually.

**Changing the displayed art**

1. Open the Media tab.
2. Use the Show selector to choose Image, GIF, Video, or ASCII Art.
3. If the chosen type has no path, drop a file onto the window or press Browse.
4. Adjust size and padding with the sliders.
5. Press Save.

**Reordering modules**

1. Open the Layout tab.
2. Use the up and down buttons on a module card to change its position.
3. Use the toggle switch to enable or disable a module.
4. Press Save.

**Editing module internals**

1. Open the Layout tab.
2. Press the Items button on a module card.
3. Toggle individual switches or reorder individual items.
4. Press Save.

**Changing theme colors**

1. Open the Colors tab.
2. Edit the text box for a color, or press the swatch to open the color picker.
3. Apply the chosen color.
4. Press Save.

**Editing ASCII art**

1. Open the ASCII Art tab.
2. Edit the text in the monospace editor.
3. Use the `$1` through `$15` chips to insert color prefixes at the cursor.
4. Observe the live preview.
5. Press Save.

**Undoing a change**

1. Close the editor.
2. Locate the `.bak` file with the timestamp matching the save you want to undo.
3. Rename it over the original file.

---

## Backups and undo

Every save that changes a file creates a backup first. Backups use the format:

```
BinaryFetch_Config.jsonc.20250115-143022-417.bak
BinaryArt.txt.20250115-143022-418.bak
```

Backups are written next to the original file, in `C:\Users\Public\BinaryFetch\` by default.

To restore a previous state, delete or rename the current file and rename the desired backup to the original filename. The editor does not provide an in-app restore function, so backups remain simple, inspectable files.

Backups accumulate over time. They are not deleted automatically. Users who save frequently may wish to periodically clean old backup files.

---

## Project structure

```
BinaryFetch-Editor/
  App.xaml, App.xaml.cs         Application entry point and resource dictionaries
  MainWindow.cs                 Main window: title bar, tabs, pages, controls
  ElevatedDrop.cs               WM_DROPFILES drag and drop support for elevated mode
  BinaryFetch-Editor.csproj     Project file with single-file publish and icon build step
  app.manifest                  Application manifest
  icon.png, icon.ico            Application icon sources

  Core/
    Config.cs                   Configuration file model, section parsing, save logic
    Jsonc.cs                    JSONC parser with source spans and in-place editor
    Colors.cs                   Color value resolution and display escaping
    AsciiColors.cs              ASCII art color parsing and prefix resolution
    Media.cs                    File type detection and art block selection
    SizeScale.cs                Slider position to percentage conversion

BinaryFetch-Editor.Tests/
  Program.cs                    Standalone test runner covering the Core library
```

The `Core` directory contains no WinUI dependencies and is compiled directly into the test project, allowing the configuration editor, JSONC parser, color resolution, media detection, and size scale logic to be tested without a UI.

---

## Building from source

**Visual Studio**

Open `BinaryFetch-Editor.sln` in Visual Studio 2022, select the x64 platform, and press F5.

**Command line**

The `build.cmd` script performs the full build:

```
build.cmd
```

Optional arguments:

- `build.cmd norun` — build without launching the application.
- `build.cmd norun 1.2.3` — build with a specific version number applied to the executable metadata.

The script performs the following steps:

1. Verifies that a .NET SDK 8 or later is installed.
2. Runs the test project in Release configuration.
3. Clears the `dist` directory.
4. Publishes the main project in Release configuration for x64, with debug symbols disabled.
5. Launches `dist\BinaryFetch-Editor.exe` unless `norun` was specified.

The publish configuration is defined in the project file:

- Self-contained .NET runtime.
- Windows App SDK self-contained.
- Single-file executable with compression and full content extraction.
- Trimming disabled, to preserve reflection-based serialization used by the JSONC editor.
- Application icon generated from `icon.png` by an inline MSBuild task.

---

## Running the test suite

The test project is a standalone console application that references the source files in `Core` directly.

```
dotnet run --project BinaryFetch-Editor.Tests
```

The test suite checks the following behaviors:

- Saving an unmodified configuration leaves the file byte-for-byte identical.
- Section parsing correctly identifies enabled, disabled, and commented entries.
- Editing a single value changes only that value in the file.
- Reordering sections, enabling a section, and adding a new art block all persist correctly.
- Comments and unrelated sections are preserved through edits.
- Untouched values retain their original spelling.
- Color resolution handles hexadecimal, named colors, ANSI sequences, and decimal triplets.
- Media type detection works from file content even when the extension is misleading.
- Malformed configuration files are rejected with a line number in the error message.
- ASCII color parsing resets at each line end, applies built-in defaults, respects configuration overrides, and removes unknown prefixes.
- The size slider maps 0 to 1 percent, 500 to 100 percent, and 1000 to 500 percent, and round-trips correctly across the supported range.
- The misspelled module name is corrected on save.
- Module visibility respects the module's own `enabled` flag.
- Whole-number rounding is applied to all numeric settings except the GIF speed multiplier.
- Order lists preserve spacer entries during reordering.
- Module-level switches and field-level switches persist correctly.

If a real configuration file exists at `/tmp/bfsrc/user.jsonc`, the tests also exercise enabling and disabling every module in that file.

The exit code is the number of failed tests, so the script fails the build if any test fails.

---

## Packaging and distribution

The `build-setup.cmd` script produces an installer and a portable archive:

```
build-setup.cmd
```

The script prompts for a version number in the format `v.1.2.3`, validates it, then:

1. Locates Inno Setup by checking the `ISCC` environment variable, the standard installation folders, the Windows registry, and the PATH.
2. Calls `build.cmd norun` with the numeric version.
3. Runs Inno Setup with the version number passed as a preprocessor define.
4. Compresses the contents of `dist` together with the license file into a portable ZIP archive.

Output files:

- `setup-bin\BinaryFetch-Editor-<version>-setup.exe` — the installer.
- `setup-bin\BinaryFetch-Editor-<version>-portable.zip` — the portable archive.

The installer script is compatible with Inno Setup 6.0 through 6.3 and later. It uses the `x64compatible` architecture directives when the preprocessor version is 6.3 or newer, and falls back to `x64` on older versions.

---

## Troubleshooting and FAQ

**The application shows "Could not open" on startup.**

The configuration file was not found at the default path, or it contains a syntax error. Run `binaryfetch` once to generate the configuration, or use the Open config action to select an existing file. The error message includes a line number for syntax errors.

**Drag and drop does not work.**

The application is running elevated and the drop target is at a different integrity level. The editor installs a compatibility handler on startup for this case. If drag and drop still fails, try running the editor without elevation, or verify that the dropped item is a file and not a folder.

**A video preview does not appear.**

The media foundation codecs required by the video format are not installed on the system. The video is still saved to the configuration; only the in-app preview is affected.

**BinaryFetch does not display a WebP image.**

Windows may lack a WebP codec, or BinaryFetch may not decode WebP content. Convert the image to PNG or JPEG and drop it again. The editor shows a warning when a `.webp` file is dropped for this reason.

**The size value looks different after saving.**

The size slider uses a non-linear scale. The midpoint corresponds to 100 percent, and the upper half covers 100 to 500 percent. This matches BinaryFetch's own size handling, where the middle of the range is the default.

**A module was enabled but BinaryFetch still hides it.**

BinaryFetch displays a module only when it is listed and uncommented in `section_order` and its own `enabled` value is not `false`. The editor updates both when the module has its own configuration block. If the module has no configuration block in the file, only the `section_order` entry can be written, and BinaryFetch's built-in default applies.

**The spelling of a value changed after saving.**

Only numeric settings other than the GIF speed multiplier are normalized, and only when the value actually changed or contained a decimal point. Everything else is left as originally written.

**The first launch is slow.**

The executable is a single self-contained file. On first run it extracts its contents to a temporary directory. Subsequent launches are faster because the extraction is cached.

**How do I point the editor at a different configuration?**

Use the Open config action in the footer. The editor reads the chosen file and looks for `BinaryArt.txt` in the same directory.

---

## Accessibility and UI notes

- The application uses the dark theme.
- Text uses the system font; the ASCII art editor and preview use Cascadia Mono with a Consolas fallback.
- Controls expose standard UI Automation names.
- Toggle switches use the standard WinUI 3 accessibility pattern.
- The window can be resized; content is constrained to a maximum width of 640 pixels for readability.
- Scroll position is preserved when switching between tabs within the same page session.

---

## Contributing

Contributions are welcome. Please keep the following in mind:

- The `Core` library must remain free of WinUI dependencies so the test project can compile it directly.
- Any change to save behavior must preserve the guarantees described in the File safety guarantees section.
- New configuration keys should be added to the reference table and covered by tests.
- Run the test suite before submitting changes.

---

## License

MIT. See [LICENSE](LICENSE) for the full text.

BinaryFetch Editor is an independent front end for BinaryFetch. It does not include BinaryFetch itself and does not modify BinaryFetch's executable or source code.
