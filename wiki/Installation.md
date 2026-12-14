[Italiano](Installazione) · **English**

# Installation

## Install
1. Download `CorbolZ-Setup-X.Y.Z.exe` from the [Releases](https://github.com/corbolma/CorbolZ/releases/latest) page.
2. Run it. If *Windows protected your PC* appears, see the [[FAQ]].
3. Choose the options and click **Install**:
   - **Open CorbolZ sheets (.corbolz) with a double-click**
   - **Create a desktop shortcut**
   - **Launch CorbolZ when finished**

![The installer](https://raw.githubusercontent.com/corbolma/CorbolZ/main/docs/installer.png)

CorbolZ installs **for your user only**, without administrator rights, in `%LOCALAPPDATA%\Programs\CorbolZ`, with a Start menu shortcut and an entry in *Settings → Apps*.

## First launch
1. **⋯** menu (top right) → **AI assistant...**: choose the service. With [Claude Code](https://claude.com/claude-code) installed and logged in no key is needed. See [[AI assistant|AI-assistant]].
2. Open the **Views** tab and click a view, or type a question in the **Assistant** tab and press **Ask**.

Views, sliders, notebook and calculator also work without the assistant and without Internet.

## Update
CorbolZ checks GitHub for a new version **once a day**. If there is one:
- a notice appears in the chat and the **⋯** button turns orange;
- the ⋯ menu shows **Update to CorbolZ X.Y.Z...**: CorbolZ downloads the installer, checks that its SHA-256 is the one published in the release notes and runs it. Settings and current work are kept.

Nothing is downloaded without confirmation. If the hash is missing from the notes, or differs, the installer is **not run**: the release page opens instead. From the ⋯ menu you can also **Check for updates** by hand or turn off **Check automatically (once a day)**.

You can also download and run the new installer: it recognises the installed version and updates it.

## Uninstall
*Settings → Apps → Installed apps → CorbolZ → Uninstall*.

This removes the program, shortcuts, the `.corbolz` association, settings, **unsaved work** (scenes, notebook, conversations) and the local model if CorbolZ downloaded it. **The `.corbolz` sheets and images you saved stay where they are.**

## Silent installation (for IT)
```bat
CorbolZ-Setup-X.Y.Z.exe /silent
CorbolZ-Setup-X.Y.Z.exe /silent /force      :: allows going back to an older version
"%LOCALAPPDATA%\Programs\CorbolZ\Uninstall.exe" /uninstall /silent
```
In silent mode the installer keeps the choices of a previous installation. Exit codes: `0` success, `3` a newer version is installed (without `/force`), `2` error.

## Where files are
| What | Where |
|---|---|
| Program | `%LOCALAPPDATA%\Programs\CorbolZ` |
| Settings and current work | `%APPDATA%\CorbolZ` (`settings.txt`, `autosave.corbolz`) |
| Local assistant model | `%LOCALAPPDATA%\CorbolZ\ai` |
| API keys | in `settings.txt`, encrypted with Windows DPAPI (readable only by your user on this PC) |
