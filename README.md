# Flyff Universe Session Focus Manager

A small private Windows desktop utility that launches Flyff Universe in separate normal Chrome/Edge browser profiles and optionally activates a bound session window when your mouse hovers over it.

This is a third-party Flyff client that can embed the game, inspect the page, send keys, inject scripts. But it should not read game memory, inspect packets, or access passwords/cookies/tokens.

## What it does

- Opens `https://universe.flyff.com/play` in normal Chrome or Edge windows.
- Uses one local browser profile folder per session, such as `RM`, `Elementor`, or `Shop`.
- Lets you bind a visible browser window to a session label.
- When enabled, focuses only the bound window that your mouse is hovering over.
- Stores settings locally in `%APPDATA%\FlyffFocusManager\config.json`.
- Synthetic keypresses.
- Mouse clicks.
- Key broadcasting.
- Key forwarding to inactive windows.
- Automation of healing, buffs, attacks, looting, targeting, following, or movement.
- Webview.
- JavaScript or CSS injection.

## What it does not do

- No cookie, token, password, localStorage, or sessionStorage access.
- No packet inspection.
- No game memory reading.

## Build requirements

- Windows 10 or 11.
- .NET SDK 8.0 or newer.
- Chrome or Edge installed.

## Build and run

Open PowerShell in this folder and run:

```powershell
.\build.ps1
```

The published app will be created at:

```text
.\publish\FlyffFocusManager.exe
```

You can also run from source:

```powershell
cd .\FlyffFocusManager
dotnet run
```

## Usage

1. Start the app.
2. Select `RM`, `Elementor`, or another session.
3. Click **Launch Selected**.
4. Log in normally inside the real Chrome/Edge window.
5. Select the session in the manager again.
6. Click **Bind Hovered Window in 3 sec**.
7. Move your mouse over that session's browser window until binding completes.
8. Repeat for each session.
9. Enable **focus-follows-mouse**.

When hover focus is enabled, the app activates already-bound windows.

## Notes

Windows sometimes restricts programs from forcing foreground activation. This app uses normal Win32 window activation calls only. If focus does not switch reliably, click the target browser window once, then try hovering again.

## Security model

This app launches ordinary browser windows using profile folders under:

```text
%APPDATA%\FlyffFocusManager\Profiles
```

Chrome/Edge owns login storage inside those profiles. The app does not read those folders except to create their parent directories.
