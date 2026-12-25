# BinaryFetch Editor (C# + WinUI 3)

## For users
Just run `BinaryFetch-Editor.exe` (64-bit Windows 10 1809+ or 11). No .NET or other install is needed.
They still need BinaryFetch itself, run once so its config exists.

## For developers
Open `BinaryFetch-Editor.sln` in Visual Studio 2022 (".NET desktop development" and
"WinUI application development" workloads), choose **x64**, press **F5**.

## Build without Visual Studio
Needs the .NET SDK 8 or newer. The first build also needs internet for NuGet packages.

- `build.cmd` runs the tests, makes `dist\BinaryFetch-Editor.exe` and starts it.
- `build-setup.cmd` asks for a version (`v.1.2.3`) and makes the installer and portable zip
  in `setup-bin\`. It needs Inno Setup 6 or newer. For an unusual install location,
  set the `ISCC` environment variable to the full path of `ISCC.exe`.

The first start is slower because the EXE unpacks itself to a temp folder.

## Use
- Drop an image, GIF, video or .txt art anywhere in the window.
- Media / Layout / Colors / ASCII Art tabs edit the settings.
- The size slider is 100% in the middle and 500% at the end.
- **Save** writes the changes. A timestamped `.bak` copy is made first.
- To undo, delete the config and rename a `.bak` file back.

## What gets edited
Only `section_order`, `colors`, `ascii_color_prefixes`, `emoji`, `art`, and `BinaryArt.txt`.
Reordering sections rewrites the `section_order` list; your own comment lines there
move to the top of the list.

Drag and drop also works when the app runs as administrator.

## Icon
Replace `BinaryFetch-Editor/icon.png` with your own 256x256 PNG and rebuild.

## Tests
`dotnet run --project BinaryFetch-Editor.Tests` checks the config editor.

## License
MIT. See [LICENSE](LICENSE).
