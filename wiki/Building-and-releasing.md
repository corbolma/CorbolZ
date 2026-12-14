[Italiano](Compilare-e-rilasciare) · **English**

# Building and releasing

No Visual Studio needed: the C# compiler of .NET Framework 4.x included in Windows (`csc.exe`) is used, hence **C# 5**. The interface is WinForms, the view is WPF (`Viewport3D` inside an `ElementHost`).

## Files
| File | Content |
|---|---|
| `CorbolZ.cs` | startup, settings, window, chat, parameters, files |
| `View4D.cs` | 4D view: rotations, projection, meshes, labels, images for the assistant |
| `Scene.cs` | reading and computing scenes, colours |
| `Zeta.cs` | ζ (Euler–Maclaurin), zeros and the N(T) count, primes, explicit formulas, de Bruijn–Newman |
| `Expr.cs` | formulas |
| `Presets.cs` | ready-made views |
| `Assistant.cs` | instructions for the assistant, answers, notebook steps |
| `StepView.cs` | list of steps |
| `Ai.cs`, `AiLocal.cs` | AI services; local assistant |
| `Tabs.cs` | tabs |
| `Updater.cs` | update check on GitHub |
| `Setup.cs` | the installer, which contains `CorbolZ.exe` as a resource |
| `Version.cs`, `Lang.cs` | version and language, shared by app and installer |
| `Tests.cs` | tests |
| `lang\`, `lang-check.ps1` | translations |
| `wiki\`, `docs\`, `publish-wiki.ps1` | wiki and images |

## Build and test
```bat
build.bat
build.bat cli
build-installer.bat
```
Close CorbolZ before building, otherwise the exe is locked. `build.bat cli` creates `CorbolZ-cli.exe`; run its commands from PowerShell or cmd (Git Bash rewrites arguments starting with a slash):

| Command | Effect |
|---|---|
| `CorbolZ-cli /test` | tests: known values, zeros, Davenport–Heilbronn, primes, updates, all views |
| `CorbolZ-cli /calc "formula"` | compute |
| `CorbolZ-cli /render all folder` | the views as PNG |
| `CorbolZ-cli /ask "question" [view]` | ask the assistant |

Every visible text must be written with `L.T("italiano", "english")`; then run `lang-check.ps1`. New scene labels in `Presets.cs` must also be added to `Italian` and `Labels`.

## New version
```bat
build-installer.bat patch     :: 0.1.0 -> 0.1.1
build-installer.bat minor     :: 0.1.0 -> 0.2.0
build-installer.bat 1.0.0     :: explicit version
```

## Publishing a release
```bat
git commit -am "CorbolZ 0.1.1: ..."
git tag v0.1.1
git push --follow-tags
gh release create v0.1.1 dist\CorbolZ-Setup-0.1.1.exe --title "CorbolZ 0.1.1" --notes-file notes.md
```
The notes **must** contain the hash line printed by `build-installer.bat`:
```
SHA-256: `<lowercase hash>`
```
Without it, or with a different hash, updating from the app does not run the installer.

## Publishing the wiki
The first time, enable the wiki (*Settings → Features → Wikis*) and create any page from the site. Then:
```bat
powershell -ExecutionPolicy Bypass -File publish-wiki.ps1
```
