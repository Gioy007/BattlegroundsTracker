# Technology stack for a personal Hearthstone Battlegrounds tracker on Windows (log tailing + in-game overlay) — state as of December 2026

Context: the developer's machine runs Windows 11 with the .NET 10 SDK and Node.js 24. Python is not installed. Research date: 2026-12-15. No code was downloaded or run. GitHub repo metadata was read through the public GitHub REST API, and source files were read as web pages.

---

## 1. Overlay technique on Windows for Hearthstone (Unity, windowed / borderless): click-through topmost windows, tracking the game window, DPI, exclusive fullscreen. How HDT (WPF) and Firestone (Overwolf) do it

### Takeaway
The proven approach is HDT's. It uses a separate borderless, transparent, topmost WPF window. That window gets WS_EX_TRANSPARENT (click-through) and WS_EX_NOACTIVATE in SourceInitialized. WS_EX_TRANSPARENT is removed only while the mouse is over registered interactive elements. The window is positioned over the game's *client* rect (GetClientRect + ClientToScreen, divided by the DPI scale) and kept in sync by a SetWinEventHook(EVENT_OBJECT_LOCATIONCHANGE) on the Hearthstone window. A topmost overlay window only works when the game runs in windowed or borderless ("windowed fullscreen") mode. Overwolf instead injects into the game's rendering. Overwolf's Hearthstone game-events support is now marked deprecated.

### Cited Findings
**HDT overlay implementation.** Read from a fork that still has the source, jbzdarkid/Hearthstone-Deck-Tracker, last pushed 2026-11-24. The upstream source is no longer public (see section 2).
- HDT finds the game window with `FindWindow`/`FindWindowEx` using class name `"UnityWndClass"` and a list of window titles (`"Hearthstone"` plus 3 localized titles). An optional `UseAnyUnityWindow` mode enumerates `Process.GetProcesses()` and matches each `MainWindowHandle`'s class name against `UnityWndClass` — [User32.cs (fork)](https://github.com/jbzdarkid/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/Utility/User32.cs)
- `GetHearthstoneRect(dpiScaling)` calls `GetClientRect` and then `ClientToScreen` on the corners, so it uses the client area and not `GetWindowRect`. `GetWindowRect` is declared but not used for this. With `dpiScaling == true` the result is divided by `Helper.DpiScalingX/Y` — [User32.cs (fork)](https://github.com/jbzdarkid/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/Utility/User32.cs)
- Constants are `WsExTransparent = 0x20` and `WsExToolWindow = 0x80`. Generic helpers `SetWindowExStyle(hwnd, style)` and `RemoveWindowExStyle(hwnd, style)` OR in or mask out styles via GetWindowLong/SetWindowLong. `IsHearthstoneInForeground() => GetForegroundWindow() == GetHearthstoneWindow()`. There is no explicit exclusive-fullscreen detection: only Maximized, Minimized or Normal is read from the style bits — [User32.cs (fork)](https://github.com/jbzdarkid/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/Utility/User32.cs)
- In `Window_SourceInitialized_1` the overlay sets `WsExNoActivate | WsExTransparent`. `SetClickthrough(bool)` adds or removes `WsExTransparent`. Interactive regions use a registration model (`OnRegisterHitTestVisible` → `_clickableElements`, `OnRegisterHoverVisible` → `_hoverableElements`), driven by `StartInteractivityUpdates()` and `StartRightClickPolling()`. A low-level mouse hook path also exists (`UnHookMouse()`) — [OverlayWindow.xaml.cs (fork)](https://github.com/jbzdarkid/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/Windows/OverlayWindow.xaml.cs)
- `HookGameWindow()` registers a WinEvent hook for `EVENT_OBJECT_LOCATIONCHANGE` (0x800B) on the game's thread/process and calls `UpdatePosition()` when the game window moves or resizes. It is only hooked when `GetHearthstoneWindow() != IntPtr.Zero` — [OverlayWindow.xaml.cs (fork)](https://github.com/jbzdarkid/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/Windows/OverlayWindow.xaml.cs)
- `UpdatePosition()` returns early when the game is minimized. Otherwise it reads `User32.GetHearthstoneRect(true)`, ignores a zero-height rect, applies it with `SetRect(top,left,width,height)`, and then recomputes scaling. Scaling is relative to a 1080p baseline (`scaling = Height / 1080`, clamped to 0.8–1.3). All element positions are percentages of overlay Width/Height (`Canvas.SetTop/SetLeft`) — [OverlayWindow.Update.cs (fork)](https://github.com/jbzdarkid/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/Windows/OverlayWindow.Update.cs)
- Topmost is enforced by `SetTopmost()`, which runs on `Deactivated`. It retries up to 20 times with `Task.Delay(250)`, each time toggling `Topmost=false; Topmost=true`, until `User32.IsTopmost(hwnd) && User32.IsAbove(hwnd, hsWindow)` — [OverlayWindow.Update.cs (fork)](https://github.com/jbzdarkid/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/Windows/OverlayWindow.Update.cs)
- Visibility: when the game is minimized the overlay sets Opacity to 0 instead of moving offscreen. The code comment says DWM "stops producing frames for offscreen windows, which would freeze OBS capture". Mouse-over detection runs only while Hearthstone is in the foreground. Updates are event-driven ("runs after every log batch"), not on a fixed timer — [OverlayWindow.Update.cs (fork)](https://github.com/jbzdarkid/Hearthstone-Deck-Tracker/blob/master/Hearthstone%20Deck%20Tracker/Windows/OverlayWindow.Update.cs)

**Win32 semantics (Microsoft docs).**
- WS_EX_LAYERED (0x00080000) makes the window a layered window. Since Windows 8 it is supported for both top-level and child windows. WS_EX_TOOLWINDOW (0x80) "does not appear in the taskbar or in the dialog that appears when the user presses ALT+TAB". WS_EX_NOACTIVATE (0x08000000) means the window "does not become the foreground window when the user clicks it". WS_EX_TOPMOST must be added or removed via SetWindowPos. The official text for WS_EX_TRANSPARENT (0x20) only describes the *painting-order* semantics — [Microsoft Learn: Extended Window Styles](https://learn.microsoft.com/en-us/windows/win32/winmsg/extended-window-styles)
- Raymond Chen explains that "transparent" has two meanings (hit-testing vs painting order), that WS_EX_TRANSPARENT "doesn't get you what the name might promise", and that "a layered window may work better" — [The Old New Thing](https://devblogs.microsoft.com/oldnewthing/20121217-00/?p=5823)
- Microsoft's UI Reactor docs list the overlay recipe WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW with SetLayeredWindowAttributes, and warn that a click-through window cannot receive normal pointer input (via search-result summary) — [microsoft-ui-reactor windowing-advanced](https://microsoft.github.io/microsoft-ui-reactor/latest/windowing-advanced/)

**Exclusive fullscreen.**
- Third-party troubleshooting guides say the tracker overlay "cannot display over a strict Fullscreen application" and advise switching Hearthstone to "Windowed" or "Windowed Fullscreen". This is a low-quality, SEO-style source. The official HearthSim help article returned 404 when fetched — [recharge.com HDT guide 2026](https://www.recharge.com/blog/en-ca/ca/what-is-hearthstone-deck-tracker-complete-2026-guide); [HearthSim help article (404 at fetch time)](https://help.hearthsim.net/en/articles/2748042-why-can-t-i-see-the-deck-overlay-when-playing-hearthstone)

**Overwolf / Firestone.**
- Overwolf's ow-electron registers games for overlay *injection* with `registerGames({gameIds})`. "Apps that run with admin privileges can't inject into non-admin running games". Overlay on Mac/Linux is still in development — [ow-electron FAQ](https://dev.overwolf.com/ow-electron/getting-started/onboarding-resources/ow-electron-faq)
- Overwolf's Hearthstone Game Events (GEP) page now says "Support for this game has been deprecated. This page is being kept for historical documentation purposes". No date is given. It used to provide info such as collection, scene_state, decks, match (including Battlegrounds rating, match_type GT_BATTLEGROUNDS) and events match_start/match_end/match_outcome — [Overwolf: Hearthstone GEP (deprecated)](https://dev.overwolf.com/ow-native/live-game-data-gep/supported-games/deprecated/hearthstone)
- Firestone is "an app you run on Overwolf alongside Hearthstone". The repo is TypeScript in an Nx monorepo (`apps/`, `libs/`, `overwolf/`, `overwolf-plugins/`) and also contains `electron-builder.yml` and `electron-prep.md`. It was last pushed 2026-11-16 — [Zero-to-Heroes/firestone](https://github.com/Zero-to-Heroes/firestone); [GitHub API metadata](https://api.github.com/repos/Zero-to-Heroes/firestone)

### Inferences
- For a personal tracker, copying HDT's design is the lowest-risk path: a separate topmost window, NOACTIVATE + TRANSPARENT by default, a hit-test toggle for the few interactive widgets, client-rect sync via a WinEvent hook, and opacity-based hiding. It is plain Win32 and works the same from WPF, Avalonia, WinUI 3, Electron or Tauri, because every one of them exposes the HWND.
- Use the client rect (not GetWindowRect) and divide by the per-monitor DPI scale of the monitor the game is on. HDT only divides by a single DpiScaling factor. On Windows 11 with mixed-DPI monitors you should declare PerMonitorV2 awareness in the app manifest and recompute on WM_DPICHANGED (inference; not verified in the HDT source).
- The repeated Topmost toggle loop in HDT shows that Unity/the game can push itself above "topmost" overlays when it takes focus. Plan a similar "re-assert topmost on deactivate" routine.
- Firestone's `overwolf/` + `electron-builder.yml` layout suggests a dual target (Overwolf native and ow-electron). This is an inference from the repo structure only.

### Gaps
- No primary Microsoft or Blizzard source states that a topmost DWM window is never shown over Hearthstone's exclusive fullscreen. Whether Hearthstone's current "Fullscreen" option is truly exclusive or borderless on Windows 11 (DX11/DX12 flip-model "fullscreen optimizations") was not verified.
- The parts of HDT's `OverlayWindow.xaml` (AllowsTransparency/WindowStyle=None/Topmost) and the `Helper.DpiScalingX` implementation were not visible in the fetched pages.
- Overwolf's injection mechanism and its behaviour in exclusive fullscreen are not documented in the pages read.

---

## 2. Stack A — C# / .NET (WPF, WinUI 3, Avalonia): reuse of HearthDb, HDT plugin ecosystem, BobsBuddy

### Takeaway
.NET remains the most natural fit. The reference tracker (HDT) is WPF, HearthDb is C# and MIT-licensed and actively maintained, the .NET 10 SDK is already installed, and WPF is the only .NET UI stack where transparent click-through overlays are a well-trodden path. Major December 2026 change: HDT's GitHub repo no longer contains source code (only a `docs` branch with an "All Rights Reserved" README since 2026-12-01). Advice to "read or reuse HDT's code" is now outdated, except via older forks. BobsBuddy is a closed component bundled with HDT, not a reusable library.

### Cited Findings
- **HDT source withdrawn from GitHub.** As of December 2026 the repo `HearthSim/Hearthstone-Deck-Tracker` has `default_branch: "docs"`, `language: null`, size about 3 MB, and pull requests disabled. The only branch listed is `docs`, and its latest commit is "docs: add README.md" (2026-12-01). The README ends with "Copyright © HearthSim. All Rights Reserved." — [GitHub API repo metadata](https://api.github.com/repos/HearthSim/Hearthstone-Deck-Tracker); [README on docs branch](https://raw.githubusercontent.com/HearthSim/Hearthstone-Deck-Tracker/docs/README.md). A web search found no public announcement of this change, and third-party aggregators still describe HDT as open source (stale) — [SourceForge overview](https://sourceforge.net/app/hearthstone-deck-tracker/)
- HSTracker (the macOS tracker) shows the same pattern: `default_branch: "docs"`, `language: null` — [GitHub API](https://api.github.com/repos/HearthSim/HSTracker)
- More than 1,100 forks still contain the full pre-removal source. Example: `jbzdarkid/Hearthstone-Deck-Tracker` was pushed 2026-11-24 and has `Hearthstone Deck Tracker/Windows/OverlayWindow.*.cs`, `Utility/User32.cs` and `HearthWatcher/LogReader/LogFileWatcher.cs` — [fork on GitHub](https://github.com/jbzdarkid/Hearthstone-Deck-Tracker)
- HDT's README states its requirements: "Windows 10 or higher", ".NET Framework 4.7 or higher". HDT is still a .NET Framework WPF app, not modern .NET — [HDT README](https://raw.githubusercontent.com/HearthSim/Hearthstone-Deck-Tracker/docs/README.md). Repo topics include `wpf`, `overlay`, `c-sharp` — [GitHub API](https://api.github.com/repos/HearthSim/Hearthstone-Deck-Tracker)
- **HearthDb** ("a .NET Hearthstone database") is public, MIT, C#, and was last pushed 2026-12-10, so it is actively updated for new card data — [GitHub API HearthDb](https://api.github.com/repos/HearthSim/HearthDb); [repo](https://github.com/HearthSim/HearthDb). The `HearthDb` package on nuget.org is *not* official: owner "chucklu", single version 17.4.1.51510 from 2020, unlisted, netstandard2.0. Consume HearthDb from source (git submodule/project reference) or vendored DLL, not from NuGet — [NuGet HearthDb](https://www.nuget.org/packages/HearthDb)
- **BobsBuddy** is a Battlegrounds combat simulator "included with Hearthstone Deck Tracker" that simulates many random combat outcomes and shows win/tie/loss odds. No license or standalone distribution was found — [HSReplay: Introducing Bob's Buddy](https://articles.hsreplay.net/2020/04/24/introducing-bobs-buddy/). Inside HDT it is integrated through `BobsBuddy/BobsBuddyInvoker.cs` and related files, which wrap an external library — [jsDelivr file listing of HDT](https://data.jsdelivr.com/v1/packages/gh/HearthSim/Hearthstone-Deck-Tracker@master?structure=flat)
- Open-source alternative BG simulators exist on GitHub (e.g. `yossielimelech/BGSimulator`, `twanvl/hearthstone-battlegrounds-simulator`). Their maintenance status was not checked — [BGSimulator](https://github.com/yossielimelech/BGSimulator); [twanvl simulator](https://github.com/twanvl/hearthstone-battlegrounds-simulator)
- **WinUI 3.** WinUIEx's `TransparentTintBackdrop` makes a WinUI 3 window "completely transparent" via `Window.SystemBackdrop` — [WinUIEx docs](https://dotmorten.github.io/WinUIEx/api/WinUIEx.TransparentTintBackdrop.html). The WinUI 3 Gallery 2.9 (Windows App SDK 2.0 era, 30 Apr 2026) adds a sample for transparent windows where the window background is fully transparent and `SystemBackdropElement` draws material only where needed — [Windows Dev Blog, WinUI 3 Gallery 2.9](https://devblogs.microsoft.com/ifdef-windows/announcing-winui-3-gallery-2-9/). Microsoft Q&A threads on a WinUI 3 "semi transparent + click-through" window show no first-party click-through API — [MS Q&A](https://learn.microsoft.com/en-us/answers/questions/1418063/(winui3)-semi-transparent-window-click-through-win)
- **Avalonia.** `TransparencyLevelHint="Transparent"` plus `Topmost="True"` gives a transparent chromeless window. Windows has the broadest transparency support — [Avalonia discussion #11911](https://github.com/AvaloniaUI/Avalonia/discussions/11911); [Avalonia Windows guide](https://docs.avaloniaui.net/docs/platform-specific-guides/windows). True click-through still needs P/Invoke `SetWindowLongPtr(..., WS_EX_TRANSPARENT)` on the native handle (community gist) — [gist lolp1](https://gist.github.com/lolp1/176517455e68eacd70368f0d27fa6a61)

### Inferences
- **WPF on .NET 10 (net10.0-windows)** is the most direct choice. You can transplant HDT's proven pattern: `AllowsTransparency=True`, `WindowStyle=None`, `Topmost`, and the ex-style toggling shown above. The app stays a plain modern .NET app and needs no runtime install when published self-contained. WPF is mature but in maintenance mode. That is fine for a personal tool.
- **WinUI 3** gives a modern look but transparency only arrived recently and through backdrops, click-through needs Win32 interop anyway, and packaging (Windows App SDK runtime) adds friction. It is a worse fit than WPF for an overlay.
- **Avalonia** is a reasonable alternative if cross-platform is ever wanted (HSTracker territory). On Windows it needs the same P/Invoke as WPF and has fewer overlay examples.
- **HDT plugin route.** Writing an HDT plugin instead of a standalone app would give free access to HDT's game state, BobsBuddy and overlay. But HDT runs on .NET Framework 4.7.x, so a plugin must target .NET Framework rather than .NET 10. With the source now withdrawn, plugin authors depend on HDT's binary API with no source reference. That route is less attractive than in previous years.
- HDT's code in forks remains valuable as a *reference*. Its licence terms at the time of forking should be checked before copying code (see Gaps).

### Gaps
- No official statement was found on why HearthSim removed the source or whether HDT plugins remain supported. The licence that applied to the pre-removal code (historically believed to be MIT) was not verified. The fork's LICENSE file was not read.
- BobsBuddy licensing and whether it can be referenced outside HDT are unknown.
- No source was found for HearthDb's current distribution method (NuGet vs source only) beyond the unofficial NuGet package.

---

## 3. Stack B — TypeScript: Electron, Tauri (TS front end), Overwolf / ow-electron

### Takeaway
Electron can make a transparent, always-on-top, click-through overlay (`transparent:true` + `setIgnoreMouseEvents(true,{forward:true})` with hover toggling). Electron's own docs say "You cannot click through the transparent area", so per-pixel click-through needs the toggle pattern. Electron is current (v45 line in Nov 2026) and bundles Node 24. Overwolf/ow-electron gives true in-game injection, but needs app-proposal whitelisting and monetization for public apps, and its Hearthstone game-events provider is deprecated. For a personal app, plain Electron or Tauri plus your own log parser is simpler.

### Cited Findings
- Electron click-through: "you can call the `win.setIgnoreMouseEvents(ignore)` API". "On Windows and macOS, an optional parameter can be used to forward mouse move messages to the web page". The documented pattern toggles ignore on `mouseenter`/`mouseleave` over interactive elements via IPC — [Electron: Custom Window Interactions](https://www.electronjs.org/docs/latest/tutorial/custom-window-interactions)
- Electron transparent-window limitations: "You cannot click through the transparent area." "Transparent windows are not resizable." "The window will not be transparent when DevTools is opened." On Windows, transparent windows cannot be maximized via the system menu or a title-bar double-click — [Electron: Custom Window Styles](https://www.electronjs.org/docs/latest/tutorial/custom-window-styles)
- The long-standing issue #1335 discusses pixel click-through for game overlays, which may only work with GPU compositing disabled — [electron/electron#1335](https://www.github.com/electron/electron/issues/1335). A secondary note claims that disabling GPU acceleration preserved pixel click-through only until about Electron 38 / Chromium 139 (single unverified source) — [Peek click-through research](https://tangled.org/burrito.space/peek/blob/main/notes/click-through-research.md). The npm package `electron-transparency-mouse-fix` is deprecated — [npm](https://www.npmjs.com/package/electron-transparency-mouse-fix)
- Electron versions: the release tracker lists v45.3.3 as latest stable (14 Nov 2026, Chromium 156, Node 24.22.3) — [releases.electronjs.org](https://releases.electronjs.org/). endoflife.date shows 44.12.2 / 43.9.2 patches dated 8 Dec 2026, and says a new major is released every 8 weeks — [endoflife.date/electron](https://endoflife.date/electron). Electron's December 2026 "quiet period" post says planned stable releases stop after 1 Dec, while security fixes continue — [Electron blog dec-quiet-period-26](https://electronjs.org/blog/dec-quiet-period-26). The sources slightly disagree on the "latest" line (45 vs 44 patches); both are supported.
- **Tauri v2** (TS/JS front end, Rust core): `setIgnoreCursorEvents(boolean)` exists in the JS window API and needs permission `core:window:allow-set-ignore-cursor-events`, which is not in `core:window:default`. Config supports `transparent`, `alwaysOnTop`, `skipTaskbar` and `focusable`. On Windows, `noRedirectionBitmap` helps avoid a white flash on transparent windows (search-result summary of official reference pages) — [Tauri v2 JS window API](https://v2.tauri.app/reference/javascript/api/namespacewindow/); [Tauri v2 config](https://v2.tauri.app/reference/config/); [Tauri core permissions](https://v2.tauri.app/reference/acl/core-permissions/)
- Tauri issues show the same "click-through vs still detect hover" problem as Electron: #9250 asks to detect mouse enter/leave on a click-through window, and #11461 asks to keep click-through while reading cursor position — [tauri#9250](https://github.com/tauri-apps/tauri/issues/9250); [tauri#11461](https://github.com/tauri-apps/tauri/issues/11461). The community plugin `tauri-plugin-polygon` toggles ignore-cursor based on registered polygon regions — [tauri-plugin-polygon](https://docs.rs/crate/tauri-plugin-polygon/0.1.2/source/README.md)
- Memory: a Tauri issue found that Tauri on Windows (Edge WebView2) "had similar memory usage with Electron", since both are Chromium-based. The issue is older, and popular blog claims of large savings are mostly macOS/Linux numbers — [tauri#5889](https://github.com/tauri-apps/tauri/issues/5889); [Hopp benchmark (macOS)](https://dev.to/gethopp/tauri-vs-electron-performance-bundle-size-and-the-real-trade-offs-1el4)
- **Overwolf (native and ow-electron).** "Using Overwolf's APIs require your app idea to be whitelisted" through the app-idea submission process. QA review unlocks release and store listing. Apps need at least one window. "Overwolf doesn't approve apps without Overwolf monetization" (ads and/or Tebex subscriptions) — [Overwolf: Release your app](https://dev.overwolf.com/ow-native/getting-started/release-your-app)
- Overwolf classifies apps as Public or Private. Private apps are for small-scale personal use: no Overwolf QA, only "Test Channels" in the Developer Console, no Slack access, community support only. This comes from a search-result excerpt of Overwolf dev docs; the proposal page returned 404 when fetched — [Overwolf app creation process (search excerpt)](https://dev.overwolf.com/ow-native/getting-started/app-creation-process)
- ow-electron is "a fork of the Electron.js project, complete with built-in integration with several of Overwolf's services". "You can run your app locally in dev mode to test it". "You are able to share your app with anyone you like as well as host the app in any location you prefer". You must provide your own code-signing certificate — [ow-electron FAQ](https://dev.overwolf.com/ow-electron/getting-started/onboarding-resources/ow-electron-faq)
- Overwolf's Hearthstone GEP is deprecated (see section 1) — [Overwolf Hearthstone GEP](https://dev.overwolf.com/ow-native/live-game-data-gep/supported-games/deprecated/hearthstone)
- Node.js Hearthstone log parsers exist on npm (`hearthstone-parser`, "real-time parsing of Hearthstone game log files"; `hearthstone-log-parser`; `hearthstone-log-reader`). Their last-publish dates and maintenance were not checked — [hearthstone-parser](https://www.npmjs.com/package/hearthstone-parser); [hearthstone-log-parser](https://www.npmjs.com/package/hearthstone-log-parser); [hearthstone-log-reader](https://npmjs.org/package/hearthstone-log-reader)

### Inferences
- Electron is viable and fast to iterate on (HTML/CSS UI, Node 24 `fs` for tailing). Costs: about 100+ MB footprint, the hover-toggle workaround for click-through, and per-pixel click-through not being reliable. The overlay must be designed as "fully click-through except small interactive panels", which is what HDT does anyway.
- Overwolf is not worth it for a personal BG tracker. It requires whitelisting and monetization to be approved, private apps get no QA and only test channels, and the Hearthstone GEP is deprecated, so you would still parse logs yourself. Its only real advantage, injection that works in exclusive fullscreen, is moot if Hearthstone runs borderless.
- Tauri with a TS UI is attractive on paper. On Windows, memory gains over Electron are modest because both use Chromium-based rendering, and any native work (WinEvent hooks, ex-styles) means writing Rust.

### Gaps
- No authoritative 2026 Windows-11 memory benchmark (Electron vs Tauri vs WPF) was found. Figures cited online are mostly macOS.
- Overwolf's exact private-app rules (user limits, whether an unlisted personal app can use overlay APIs without monetization) could not be read from a primary page (404).
- Whether Firestone currently ships on ow-electron, Overwolf native, or both was not confirmed.

---

## 4. Stack C — Python (python-hslog, PyQt/PySide overlays): good for prototyping?

### Takeaway
HearthSim's Python libraries (python-hslog, python-hearthstone) are MIT and still maintained in 2026, and they are the most complete open-source Power.log parser. hslog is built for batch/packet-tree parsing, not documented for live incremental tailing. Python is not installed on the dev machine. It is useful for offline analysis and prototyping of parsing logic, but a weak choice for the final overlay app.

### Cited Findings
- python-hslog is "a powerful Hearthstone Power.log deserializer". It parses line by line with regexes, groups multi-line data into packets, and nests BLOCK_START/BLOCK_END into a "Packet Tree". `PacketTree.export()` produces a `Game` entity via `EntityTreeExporter` (uses `hearthstone.entities`). `FriendlyPlayerExporter` exports the friendly player's view. MIT licensed. The README does not mention live or incremental parsing — [HearthSim/python-hslog](https://github.com/HearthSim/python-hslog)
- python-hslog was last pushed 2026-08-15 (MIT). python-hearthstone (enums/entities, used by hslog) was last pushed 2026-12-07 (MIT, about 279 stars) — [GitHub API python-hslog](https://api.github.com/repos/HearthSim/python-hslog); [GitHub API python-hearthstone](https://api.github.com/repos/HearthSim/python-hearthstone)
- Overlay toolkits in Python: no specific primary source was gathered on PyQt/PySide click-through overlays in this research. The generic Win32 ex-style recipe applies (WS_EX_LAYERED|WS_EX_TRANSPARENT|WS_EX_TOOLWINDOW) — [Microsoft Learn: Extended Window Styles](https://learn.microsoft.com/en-us/windows/win32/winmsg/extended-window-styles)

### Inferences
- Python's real value here is python-hslog as an *executable specification*: replaying saved Power.log files to validate a parser written in C# or TS. That needs a Python install, which the machine lacks.
- For the final tool, Python adds packaging pain (PyInstaller/Nuitka plus Qt) and does not reuse HearthDb or the .NET or Node toolchain already present. It is not recommended as the main stack.

### Gaps
- No 2026 source was found on PySide6/PyQt6 click-through overlays over Unity games or their packaging footprint.
- Whether python-hslog can be fed incrementally (e.g. calling `read_line` on a tailing stream) was not confirmed from the README.

---

## 5. Stack D — Rust (Tauri, egui overlays) and existing Rust Hearthstone parsers

### Takeaway
No Rust crate for Hearthstone's Power.log was found. A Rust tracker means writing the parser from scratch, using hslog or HDT as a reference. A closely analogous Rust project exists for MTG Arena (`manasight-parser` + a Tauri v2 overlay), which proves the architecture (Rust log tailer → event bus → Tauri transparent overlay). Rust/Tauri is technically sound but has the highest effort for this use case.

### Cited Findings
- A search for a Rust Hearthstone Power.log crate found none. The only Rust card-game log parser surfaced was `manasight-parser`, which parses MTG Arena's Player.log, tails a live log through an async event bus, and can compile to WebAssembly (search-result summary) — [manasight-parser on docs.rs](https://docs.rs/crate/manasight-parser/0.6.0)
- The same author wrote "Why I chose Tauri v2 for a desktop overlay in 2026". Per the search summary it reports transparent windows rendering opaque in production macOS builds and needing `tauri-nspanel` for overlays over fullscreen apps on macOS. The page returned 404 when fetched directly, so treat this as unverified — [dev.to/manasightgg](https://dev.to/manasightgg/why-i-chose-tauri-v2-for-a-desktop-overlay-in-2026-597h)
- A Windows Tauri overlay write-up notes that a click-through window does not receive OS drag-enter events, and mentions bug #13761 (`dragDropEnabled` only works when set in `tauri.conf.json`) — [tech-for-dev article](https://tech-for-dev.vercel.app/articles/3925113)
- Tauri v2 has the needed window primitives (`setIgnoreCursorEvents`, `transparent`, `alwaysOnTop`, `skipTaskbar`, `focusable`) behind ACL permissions — [Tauri v2 JS window API](https://v2.tauri.app/reference/javascript/api/namespacewindow/); [Tauri core permissions](https://v2.tauri.app/reference/acl/core-permissions/)
- egui overlays: no primary source was gathered in this research.

### Inferences
- Rust only makes sense if the developer wants to learn Rust. Neither the Rust toolchain nor existing Hearthstone libraries are present, and the card database (HearthDb or HearthstoneJSON) would need custom loading.

### Gaps
- egui/eframe transparent click-through overlay maturity on Windows was not researched.
- GitHub (not crates.io) may host unpublished Rust Hearthstone parsers. A targeted GitHub search was not performed.

---

## 6. Efficient log tailing on Windows: shared file access, truncation/rotation, per-session log directory, polling vs FileSystemWatcher

### Takeaway
Do what HDT's `LogFileWatcher` does: a background thread that *polls* (sleep loop) a `FileStream` opened with `FileShare.ReadWrite`, tracks a byte offset, only consumes complete CRLF-terminated lines, and re-scans `Logs\` for the newest per-session subdirectory every few seconds. Do not rely on FileSystemWatcher for appends from another process, because Windows does not update size or last-write metadata on flush. Hearthstone needs `log.config` in `%LOCALAPPDATA%\Blizzard\Hearthstone\` to enable Power.log and the other logs.

### Cited Findings
- HDT opens the log with `new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)` (no FileShare.Delete). It does **not** use FileSystemWatcher. It polls in a loop with `Thread.Sleep(LogWatcher.UpdateDelay)` — [LogFileWatcher.cs (fork)](https://github.com/jbzdarkid/Hearthstone-Deck-Tracker/blob/master/HearthWatcher/LogReader/LogFileWatcher.cs)
- New data is detected by `if(fs.Length == _offset)` → sleep. There is no shrink or truncation check: a comment says Hearthstone only appends and, on restart, moves the file and creates a new empty one — [LogFileWatcher.cs (fork)](https://github.com/jbzdarkid/Hearthstone-Deck-Tracker/blob/master/HearthWatcher/LogReader/LogFileWatcher.cs)
- Per-session directory: `GetActualLogDir()` re-scans subdirectories at most every 5 s and picks the newest by `CreationTime` (`OrderByDescending(x => x.CreationTime).First()`). A directory counts as *active* if trying to move it throws `IOException` (because the game holds it), and inactive directories are remembered and skipped — [LogFileWatcher.cs (fork)](https://github.com/jbzdarkid/Hearthstone-Deck-Tracker/blob/master/HearthWatcher/LogReader/LogFileWatcher.cs)
- Partial lines: HDT splits only on `\r\n`. If no terminator is found, it breaks without advancing `_offset` and retries on the next poll. It advances the offset by `Encoding.UTF8.GetByteCount(line + Environment.NewLine)`. For `"D "` lines it peeks the next char to avoid cutting multi-line entries — [LogFileWatcher.cs (fork)](https://github.com/jbzdarkid/Hearthstone-Deck-Tracker/blob/master/HearthWatcher/LogReader/LogFileWatcher.cs)
- Starting offset: `FindInitialOffset()` scans backwards in 4096-byte blocks for the first line older than a caller-supplied `startingPoint`. `FindEntryPoint` scans backwards for caller-supplied marker strings (e.g. game start) to resume mid-session. The reader thread is `IsBackground = true` and feeds a `ConcurrentQueue<LogLine>` capped at `MAX_LOG_LINE_BUFFER = 100_000` (back-pressure) — [LogFileWatcher.cs (fork)](https://github.com/jbzdarkid/Hearthstone-Deck-Tracker/blob/master/HearthWatcher/LogReader/LogFileWatcher.cs)
- Hearthstone creates a new directory per session inside `Logs\`, containing several .log files. `log.config` lives at `USER\AppData\Local\Blizzard\Hearthstone\log.config` on Windows, and Hearthstone must be restarted after creating it. Conflicting trackers can overwrite it — [triodo.gitbook.io guide](https://triodo.gitbook.io). Session folder names follow the form `Hearthstone_YYYY_MM_DD_HH_MM_SS` — [Firestone FAQ (Logs/Hearthstone_XXX/Decks.log)](https://github.com/Zero-to-Heroes/firestone/wiki/FAQ---Troubleshooting); [Blizzard forum](https://eu.forums.blizzard.com/en/hearthstone/t/game-crashes-at-launch/3161)
- FileSystemWatcher pitfall (Microsoft engineer blog): a writer that only calls `Flush` does not cause Windows to update file metadata, so watchers filtering on `Size`/`LastWrite` get no events. Behaviour changed with Windows Vista and later. The workaround is closing the file, which the game will not do — [MS archive blog: FileSystemWatcher does not fire with NotifyFilters.Size](https://learn.microsoft.com/en-us/archive/blogs/alejacma/filesystemwatcher-class-does-not-fire-change-events-when-notifyfilters-size-is-used). A community answer reports that polling file size on a timer gave better results than FileSystemWatcher for a continuously appended file — [CodeProject Q&A](https://static.codeproject.com/Questions/5298360/answer)
- Antivirus and other software can generate extra FileSystemWatcher events — [Microsoft Learn: FileSystemWatcher.Changed](https://learn.microsoft.com/dotnet/api/system.io.filesystemwatcher.changed)

### Inferences
- Recommended design for any stack:
  1. Ensure `log.config` enables `Power` (and optionally `LoadingScreen`, `Zone`, `Decks`).
  2. Poll the `Logs\` root every 1–5 s for the newest `Hearthstone_*` directory.
  3. Per file, poll `fs.Length` every ~100 ms and read new bytes from the saved offset, opened with `FileShare.ReadWrite | FileShare.Delete`.
  4. Keep an incomplete-line buffer.
  5. If `Length < offset`, treat it as truncation or a new file and reset to 0. HDT does not need this, but it is cheap insurance.
  6. On start-up, scan backwards to the last game-start marker.
- FileSystemWatcher can still be used *only* on the `Logs\` directory to notice new session subfolders faster (directory creation events are reliable), alongside polling.
- In Node.js the equivalent is `fs.open` + `fs.read` at an offset in a `setInterval`. `fs.watch`/`fs.watchFile` suffer from the same metadata issue on Windows (inference; not verified with a source).

### Gaps
- The exact value of HDT's `LogWatcher.UpdateDelay` was not visible.
- No primary Blizzard documentation of the log directory format or log.config keys was found. The sources are community guides and tracker FAQs.

---

## 7. Packaging, distribution and auto-update per stack

### Takeaway
For .NET, Velopack is the current go-to: an installer plus delta auto-updates, `vpk` CLI, C# and Rust ready, with a JS/npm binding. Electron has electron-builder (used by Firestone) and Tauri has its own bundler and updater plugin. For a strictly personal tool, a self-contained `dotnet publish` folder or a portable exe is enough. ow-electron requires your own code-signing certificate for distribution.

### Cited Findings
- Velopack is an installation and auto-update framework for cross-platform apps. Latest NuGet release is 1.2.161 (29 Sep 2026). 1.2.158 is deprecated for critical bugs. Its docs list C# and Rust as "ready". The Rust core is compiled into a small binary that exposes core functions as a CLI for other languages. Release creation is multi-threaded with delta packages. Install the CLI with `dotnet tool update -g vpk` — [NuGet Velopack](https://www.nuget.org/packages/velopack); [docs.velopack.io](https://docs.velopack.io/); [velopack crate](https://docs.rs/crate/velopack/latest); [npm velopack](https://npmjs.com/package/velopack)
- Firestone's repo contains `electron-builder.yml`, which suggests electron-builder for its Electron build — [Zero-to-Heroes/firestone](https://github.com/Zero-to-Heroes/firestone)
- ow-electron apps can be hosted anywhere, but you must provide your own code-signing certificate from a trusted CA. For Overwolf Electron store submissions, code signing is required from the first release onward (the first QA build may be unsigned and is signed by Overwolf for QA only) (search excerpt) — [ow-electron FAQ](https://dev.overwolf.com/ow-electron/getting-started/onboarding-resources/ow-electron-faq); [Overwolf: How to test your app](https://dev.overwolf.com/ow-electron/guides/test-your-app/how-to-test-your-app)
- HDT itself is distributed as an installer from hsreplay.net, not via GitHub releases, as of the README — [HDT README](https://raw.githubusercontent.com/HearthSim/Hearthstone-Deck-Tracker/docs/README.md)

### Inferences
- Personal use: `dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true` is enough, and Velopack can be added later for auto-update. MSIX adds signing and sandbox friction with no benefit here. Electron: electron-builder (NSIS/portable). Tauri: built-in bundler (MSI/NSIS) plus updater plugin.
- SmartScreen warnings for unsigned binaries are irrelevant for self-built personal tools.

### Gaps
- Velopack's official Electron integration status (vs. electron-builder's autoUpdater) was not verified on docs.velopack.io.
- The Tauri v2 updater/bundler docs and the MSIX / Windows App SDK packaging requirements for WinUI 3 in 2026 were not read in this session.

---

## 8. Guides, blog posts and open-source examples per stack

### Takeaway
The richest learning material is still HDT's C#/WPF code, now only in forks, plus HearthSim's MIT libraries (HearthDb, python-hslog, python-hearthstone) and Firestone's TypeScript monorepo. Outside Hearthstone, the MTG Arena "manasight" project (Rust parser + Tauri v2 overlay, 2026) is the closest modern analogue for a Rust/Tauri approach.

### Cited Findings
- C#/WPF reference: the HDT overlay (`Windows/OverlayWindow.*.cs`), Win32 helpers (`Utility/User32.cs`) and log tailer (`HearthWatcher/LogReader/LogFileWatcher.cs`, `LogWatcher.cs`, `LogReader/LogWatcherManager.cs`), as listed in the jsDelivr snapshot of HDT master — [jsDelivr flat listing](https://data.jsdelivr.com/v1/packages/gh/HearthSim/Hearthstone-Deck-Tracker@master?structure=flat); readable in forks such as [jbzdarkid/Hearthstone-Deck-Tracker](https://github.com/jbzdarkid/Hearthstone-Deck-Tracker)
- HearthSim MIT libraries: [HearthDb](https://github.com/HearthSim/HearthDb), [python-hslog](https://github.com/HearthSim/python-hslog), [python-hearthstone](https://api.github.com/repos/HearthSim/python-hearthstone)
- TypeScript/Overwolf reference: [Zero-to-Heroes/firestone](https://github.com/Zero-to-Heroes/firestone) (no LICENSE file visible on the repo page)
- Electron overlay how-to: [Electron custom-window-interactions](https://www.electronjs.org/docs/latest/tutorial/custom-window-interactions); a click-through toggling example — [GeeksforGeeks: Click-Through Window in ElectronJS](https://www.geeksforgeeks.org/?p=463116)
- Generic .NET game overlay library: GameOverlay.Net exposes an `OverlayWindow` class — [GameOverlay.Net API docs](https://michel-pi.github.io/GameOverlay.Net/api/GameOverlay.Windows.OverlayWindow.html)
- Rust/Tauri analogue (MTG Arena): [manasight-parser](https://docs.rs/crate/manasight-parser/0.6.0); [Why I chose Tauri v2 for a desktop overlay in 2026](https://dev.to/manasightgg/why-i-chose-tauri-v2-for-a-desktop-overlay-in-2026-597h) (404 when fetched; content known only from search summary)

### Inferences
- Overall recommendation signal from the evidence: **C# / .NET 10 + WPF** (overlay via HDT-style Win32 interop, HearthDb from source, custom polling log tailer modeled on HDT's LogFileWatcher, Velopack optional). It aligns with the installed SDK, the most complete reference code, and the most mature transparent-overlay path on Windows.
- **Electron + TypeScript** is the runner-up if a web UI is strongly preferred. **Tauri/Rust** suits someone who wants to learn Rust. **Python** is useful only to validate parsing with hslog, and it needs an install. **Overwolf** is not justified for personal use.

### Gaps
- No step-by-step 2025–2026 blog tutorial titled "build a Hearthstone tracker" was found for any stack.
- The licences of Firestone and of HDT's pre-removal code were not confirmed, so reuse of their code (as opposed to studying it) needs a licence check.
