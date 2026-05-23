# Compliance and Safety Policy

This project is a private browser-profile launcher and OS-level focus helper.

It may also become a gameplay automation tool or third-party game client.

## Allowed

- Launch official Flyff Universe URL in ordinary Chrome/Edge windows.
- Keep separate browser profiles per user-labeled session.
- Activate an already-bound browser window when the mouse hovers over it.
- Store local-only session labels, profile folder names, URLs, and UI settings.
- Sending keyboard input.
- Sending mouse input.
- Broadcasting one input to multiple windows.
- Forwarding input to inactive windows.
- Macros.
- Auto-heal, auto-buff, auto-follow, auto-loot, auto-attack, auto-target, or auto-move.
- Reading cookies, passwords, tokens, localStorage, sessionStorage, or page contents.
- Injecting JavaScript, CSS, DLLs, browser extensions, or preload scripts.
- Embedding Flyff Universe inside Electron, WebView2, CefSharp, or another custom browser container.
- Modifying the game page, game files, rendering, or client behavior.

## Prohibited

- Reading game memory.
- Inspecting, proxying, replaying, or modifying network traffic.

## Design rule

The app may choose which normal browser window is active.
