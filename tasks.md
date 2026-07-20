# Implementation Tasks — Windows Media Player (Desktop, WPF)

Source of truth: `media-player-architecture.md` (structure/services) + `design-document.md` (every visual/UX detail). This file is the execution checklist that turns those two into a shipped app. Tasks are grouped into phases matching the architecture's suggested build order, but broken down to individual, assignable, checkable units. Nothing here should require guessing a color, spacing value, string, or state — if it does, that's a gap in the design document, fix that first.

Legend: `[ ]` not started · sub-bullets are the acceptance detail for the task above them.

---

## Phase 0 — Project Setup & Foundations

### 0.1 Repo & Solution Scaffolding
- [x] Create `MediaPlayer.sln` with the 4 projects from the architecture doc: `MediaPlayer.App`, `MediaPlayer.Core`, `MediaPlayer.Data`, `MediaPlayer.Platform`
- [x] Set target framework `net8.0-windows10.0.19041.0` on all projects (required for SMTC access)
- [x] Enforce `MediaPlayer.Core` has **zero** WPF/UI references (build should fail if a `PresentationFramework` reference sneaks in)
- [x] Set up `.gitignore` (bin/obj, `.vs`, user-specific settings, local SQLite db files)
- [x] Add `.editorconfig` (C# formatting rules, nullable reference types enabled solution-wide)
- [x] Set up solution-level `Directory.Build.props` for shared version/company metadata

### 0.2 Package Installation
- [x] Install `LibVLCSharp` + `LibVLCSharp.WPF` + `VideoLAN.LibVLC.Windows` on `MediaPlayer.App`
- [x] Install `Microsoft.Data.Sqlite` + `Dapper` on `MediaPlayer.Data`
- [x] Install `TagLibSharp` on `MediaPlayer.Core`
- [x] Install `CommunityToolkit.Mvvm` on `MediaPlayer.App` (and `MediaPlayer.Core` if ViewModels reference core models with observable props)
- [x] Install `Hardcodet.NotifyIcon.Wpf` on `MediaPlayer.App`
- [x] Install `Microsoft.Windows.SDK.Contracts` (or confirm SMTC is reachable via the targeted Windows SDK version) on `MediaPlayer.Platform`
- [x] Verify LibVLC native binaries are correctly copied to output/publish directory (common failure point) — smoke test a build

### 0.3 CI/Build Baseline
- [x] Set up a build pipeline (GitHub Actions or equivalent) that restores, builds, and runs unit tests on push
- [x] Add a basic smoke-test job that launches the app headless/CI-safe (or at minimum verifies the executable produces without errors)
- [x] Set up code analysis (Roslyn analyzers / nullable warnings as errors on `Core` and `Data` at minimum)

### 0.4 Design Token Foundation (blocks all UI work)
- [x] Create `Themes/Dark.xaml` with every brush key from Design Document Section 2.1 (exact hex values, no placeholders)
- [x] Create `Themes/Light.xaml` with every brush key from Design Document Section 2.2
- [x] Verify every key name matches 1:1 between the two dictionaries (automated test: reflect over both and diff key sets)
- [x] Create `Themes/Generic.xaml` with base control style resources: spacing constants, corner-radius resources (Section 4.2), typography styles (Section 3.1) as `Style` targets for `TextBlock`
- [x] Define `Spacing.*` values as static resources (2xs/xs/sm/md/lg/xl/2xl — Section 4)
- [x] Define `Radius.*` resources (sm/md/lg/pill/none — Section 4.2)
- [x] Define `Elevation.*` shadow effects/styles for both themes (Section 6)
- [x] Import Inter font (embed as app resource, do not rely on system-installed font) with tabular-figure OpenType feature verified working in WPF text rendering
- [x] Build the base icon set as SVG-sourced resources (Section 5): convert/author every icon listed in Design Document Section 5's coverage list at 24×24 artboard, 1.5px stroke
- [x] Set up a small internal "Style Gallery" debug window (or Storybook-style XAML page) that renders every button variant/state, every typography style, every icon, both themes — this is the visual QA harness used for every component task below, build it before Phase 3 UI work starts

### 0.5 App Shell Bootstrapping
- [x] `App.xaml.cs`: DI container setup (Microsoft.Extensions.DependencyInjection), register all services/viewmodels
- [x] Handle single-instance enforcement or multi-instance decision (confirm: does double-clicking a second file open a new window or route to the existing one? — decide and implement via Mutex/named pipe if single-instance)
- [x] Global exception handler (`DispatcherUnhandledException`, `AppDomain.UnhandledException`) that logs and shows a graceful crash dialog instead of a silent exit
- [x] Basic logging infrastructure (file-based, rolling log in `%LocalAppData%`) wired in early so every subsequent service can log

---

## Phase 1 — Playback Core

### 1.1 PlayerService
- [x] Implement `PlayerService` wrapping a single `LibVLC` + `MediaPlayer` instance
- [x] `Play(path|url)`, `Pause()`, `Stop()`, `Resume()`, `Seek(TimeSpan)`
- [x] `SetRate(float)` — expose valid range (e.g., 0.5x–2x) as a constant consumed by the UI speed-selector later
- [x] `GetAudioTracks()` / `SetAudioTrack(id)`
- [x] `GetSubtitleTracks()` / `SetSubtitleTrack(id)` / `LoadExternalSubtitle(path)`
- [x] `SetAudioDelay(ms)` / `SetSubtitleDelay(ms)`
- [x] `OpenNetworkStream(url)`
- [x] Expose playback events: `PositionChanged`, `DurationChanged`, `StateChanged` (Playing/Paused/Stopped/Buffering/Ended/Error), `EndReached`
- [x] Error surface: wrap LibVLC error callbacks into a typed `PlaybackException` with enough detail to drive the design doc's error-badge state (Section 9.5)
- [x] Dispose/cleanup path verified (no LibVLC handle leaks on repeated play/stop cycles — test with a long-running loop)

### 1.2 Video Surface
- [x] Host `LibVLCSharp.WPF.VideoView` in a minimal test window, confirm hardware-accelerated render path works
- [x] Confirm resizing the host window doesn't tear/flicker the video surface
- [x] Confirm audio-only files play correctly through the same pipeline without requiring a visible video surface

### 1.3 Manual Smoke Test
- [x] Hardcode a single local file path, play it end-to-end from app launch to completion with no UI beyond a console/basic window — proves the native pipeline works before any UI is built on top of it

---

## Phase 2 — Player Bar UI

- [x] Build `PlayerBarView.xaml` per Design Document Section 9.5 (three-zone layout: Now Playing / Transport / Volume-Utility)
- [x] `PlayerViewModel`: bindable `IsPlaying`, `CurrentPosition`, `Duration`, `Volume`, `PlaybackRate`, `NowPlayingItem`, commands for Play/Pause/Next/Previous/Seek/VolumeChange
- [x] Transport controls: previous/play-pause/next buttons wired to `PlayerService`, play-pause visually swaps icon per state (Section 5 — filled play/pause)
- [x] Seek bar: custom `Slider`-based or fully custom control matching the sunk-track/accent-fill/hidden-until-hover-thumb spec (9.5); drag must update `PlayerService.Seek` live, not only on release
- [x] Timecode display (elapsed / remaining or total) using tabular-figure formatting, updates on a throttled timer (e.g., 250ms) not every LibVLC tick
- [x] Volume slider + mute toggle, persists last volume to `Settings` table (wire this once `MediaPlayer.Data` exists — stub with in-memory value until Phase 3)
- [x] Playback speed selector (dropdown/flyout) bound to `SetRate`
- [x] Audio track picker (flyout listing `GetAudioTracks()`, disabled/hidden if only one track)
- [x] Subtitle track picker + "Load external subtitle…" file-browse action
- [x] Audio/subtitle sync steppers: two +/- controls, ±50ms per click, live-bound to `SetAudioDelay`/`SetSubtitleDelay`, no playback restart required — verify live while media is playing
- [x] Empty/no-media state (9.5): placeholder thumbnail, "No media playing" text, all transport controls in Disabled state (Section 8)
- [x] Error state: warning badge on thumbnail, de-emphasized title text, triggers a toast (needs Phase 3's toast component — stub the trigger for now, wire fully once toasts exist)
- [x] Buffering state: spinner replaces play-pause icon during network-stream buffering
- [x] Compact-width responsive behavior: hide subtitle first, then shuffle/repeat icons, per the breakpoint rule in 9.5
- [x] All five interaction states (Section 8) verified on every control in the bar via the Style Gallery harness

---

## Phase 3 — Data Layer & Library Scanning

### 3.1 Database
- [ ] `Database.cs`: schema creation for all tables in architecture Section 4.3 (`VideoItems`, `AudioItems`, `WatchedFolders`, `Playlists`, `PlaylistItems`, `PlaybackHistory`, `Settings`)
- [ ] Migration strategy (even v1 needs a version table so future schema changes don't require a full reset)
- [ ] Dapper repository classes per table (or per aggregate) with basic CRUD
- [ ] Indexes: at minimum on `AudioItems.Title/Artist/Album`, `VideoItems.Title`, `PlaylistItems.PlaylistId`, `PlaybackHistory.ItemId` for the search/history queries that will run against them
- [ ] Unit tests: schema creates cleanly on a fresh temp db file; basic CRUD round-trips per table

### 3.2 LibraryScanService
- [ ] "Watched Folders" CRUD (add/remove, per-type Audio/Video, stored in `WatchedFolders`)
- [ ] Initial full scan: walk folder tree, filter by extension allowlist (confirm exact list matches Design/Architecture: `.mp4, .mkv, .avi, .mov, .mp3, .flac, .wav, .m4a, .ogg` — extend as needed)
- [ ] Call `Media.Parse(MediaParseOptions.ParseLocal)` per file, extract duration/codec/resolution/embedded tags
- [ ] Persist parsed items into `VideoItems`/`AudioItems`
- [ ] Incremental UI feedback during scan (drives the design doc's "Scanning… {n} files added" progress row — emit progress events the ViewModel can subscribe to)
- [ ] Handle scan errors per-file gracefully (corrupt file, permission denied) — log and skip, never abort the whole scan
- [ ] `FolderWatcherService`: `FileSystemWatcher` per watched folder, handle Created/Deleted/Renamed, debounce rapid-fire events (e.g., during a bulk copy), keep library in sync without a manual rescan
- [ ] Handle a watched folder becoming unreachable (removable drive unplugged, network share down) — surface via the collapsed-duplicate-toast pattern from the design doc (9.8), don't spam

### 3.3 MetadataService & Fallback
- [ ] Metadata gap-filling via TagLibSharp when LibVLC parse misses tags
- [ ] "Unknown Artist" / "Unknown Album" / filename-as-title fallback logic (Design Doc Section 3.2) — implement as a single normalization function used everywhere, not duplicated per view

### 3.4 ThumbnailService
- [ ] Video: extract a representative frame via LibVLC snapshot API, cache to disk (`%LocalAppData%\...\Thumbnails`)
- [ ] Audio: extract embedded album art via TagLibSharp, cache to disk; fallback to a folder-level `cover.jpg`/`folder.jpg` if present and no embedded art
- [ ] Missing-art path returns a signal the UI renders as the design doc's placeholder tile (9.3), never a broken image reference
- [ ] Thumbnail cache invalidation when source file changes/is replaced

### 3.5 SearchService
- [ ] `LIKE`-based query across the active library's title/artist/album
- [ ] Scoped strictly to the currently active library tab (Audio vs Video) — verified no cross-library leakage
- [ ] Debounce hookup point defined for the UI layer (150ms, per design doc 9.2) — service itself should be cheap to call repeatedly

---

## Phase 4 — Library UI

### 4.1 Shell & Navigation
- [ ] `ShellWindow.xaml`: overall layout — sidebar + content area + persistent player bar (Design Doc 4.1)
- [ ] Sidebar: primary nav, "YOUR MUSIC" group, "YOUR PLAYLISTS" group with color dots (fixed 8-color cycle, Section 2.3), "Create new playlist" affordance
- [ ] Sidebar collapse/expand (240px ↔ 72px icon rail) with label fade transition
- [ ] Sidebar playlist-group independent scroll once it exceeds ~40% of window height (9.1 edge case)
- [ ] Window min-width enforcement (720px) and the responsive content-padding breakpoints (32/24/16px at the defined widths)
- [ ] Top bar search field wired to `SearchService` with debounce and zero-results empty state

### 4.2 Library Views (Audio + Video, shared component)
- [ ] `LibraryViewModel`: holds collection, `ViewMode` enum, search state, selection state
- [ ] Build the 4 view-mode templates per Design Doc 9.3 table: Default, Compact, List, Grid — exact thumbnail sizes, column counts, text density per mode
- [ ] `ViewModeToggle` control (cycles the 4 modes), persists choice to `Settings` per-library (audio/video separately)
- [ ] Card hover state: elevation lift, centered fade-in play button, 3-dot "more" icon (9.3)
- [ ] Virtualization verified functioning correctly under all 4 templates at 10,000+ item scale (perf test, not just visual)
- [ ] Multi-select (ctrl/shift+click) → contextual bottom action bar ("N selected" + bulk actions), replacing default single-item context menu behavior
- [ ] Empty-library state (no watched folders yet) wired to the "Add Watched Folder" flow
- [ ] Incremental-scan-in-progress state wired to `LibraryScanService` progress events
- [ ] Double-click a library item → plays immediately (loads into queue per 4.10)

### 4.3 Hero / Featured Banner
- [ ] Hero card component with scrim-over-art treatment (Section 9.4), primary CTA button/play button
- [ ] Collapse behavior when no hero content is available (never render an empty placeholder banner)

### 4.4 Context Menu
- [ ] `LibraryItemContextMenu.xaml` shared control: Play, Play Next, Add to Playlist ▸ (submenu of existing playlists + "New Playlist…"), Show in File Explorer, Delete from Library, Properties
- [ ] Submenu/menu edge-flip logic near screen boundaries (9.12)
- [ ] Destructive item styling (red text + divider) for Delete
- [ ] Multi-selection right-click shows bulk-appropriate menu (Show in File Explorer disabled/hidden)
- [ ] "Properties" dialog: file path, codec, resolution/bitrate, duration, date added, play count — build as a simple modal per 9.13 spec

### 4.5 Statistics View
- [ ] Stat blocks (Likes/Tracks/Streams-style pattern per Design Doc Section 10): Overline label + H1-scaled number + icon
- [ ] Wire actual counts from the database (favorites count, total tracks, total streams/play count aggregate from `PlaybackHistory`)

---

## Phase 5 — Drag-and-Drop + File Association

- [ ] `DragDropService`: handle files/folders dropped onto the main window
- [ ] Dropped file(s) → play immediately / add to queue
- [ ] Dropped folder → "Add as Watched Folder?" prompt (design doc dialog pattern, 9.13) → flows into `LibraryScanService` on confirm
- [ ] Drag source from library cards (`DragDrop.DoDragDrop`) usable as a drop source for the Playlist Editor and Queue panel (cross-feature dependency — coordinate with Phase 6/4.10 work)
- [ ] `FileAssociationService`: register `.exe` against extension list in `HKEY_CURRENT_USER\Software\Classes` at first run (per-user, no admin)
- [ ] `Main()` arg-parsing: launched-with-file-path opens and plays that file directly, bypassing the library view
- [ ] Verify "Open with" appears correctly in Windows Explorer's context menu after first run, without requiring reinstall
- [ ] Edge case: launched with multiple file paths at once (Explorer multi-select "Open with") — decide behavior (queue all vs. play first) and implement consistently

---

## Phase 6 — Playlists

- [ ] `PlaylistService`: CRUD for playlists, add/remove items, `Reorder(playlistId, newOrderedIds)` rewriting `SortOrder`
- [ ] `PlaylistViewModel` + `PlaylistEditorView.xaml` per Design Doc 9.7
- [ ] Drag-in from library grid to add items to a playlist
- [ ] Drag-to-reorder within the playlist editor with the insertion-line drop indicator (not full-row highlight) per 9.7
- [ ] Row hover reveals drag-handle and remove (×) icon; row height/thumbnail spec matches 9.7
- [ ] Playlist type constraint decision implemented: either mixed audio/video allowed everywhere, or per-playlist `MediaType` lock with the mismatched-drop rejection state (dashed red outline + explanatory toast, 9.7 edge case)
- [ ] "New Playlist…" creation dialog (name input, per Design Doc 9.13 dialog spec) reachable both from sidebar "Create new playlist" and from the context-menu "Add to Playlist ▸" submenu
- [ ] Delete playlist flow (destructive confirmation dialog, no click-outside dismiss per 9.13)
- [ ] `PlaylistIOService`: import `.m3u`/`.m3u8` (plain path-per-line) and `.pls` (INI-style)
- [ ] Export current playlist to `.m3u`/`.pls`
- [ ] Handle import edge cases: relative vs. absolute paths in the file, missing/broken referenced files (import what resolves, report the rest — don't fail the whole import)
- [ ] Sidebar playlist entries reflect live color-dot assignment (fixed palette, creation order) and truncate long names with tooltip

---

## Phase 7 — Queue, Shuffle & Repeat

- [ ] `QueueService`: transient in-memory "Up Next" list, rebuilt per session, not persisted to SQLite
- [ ] Playing an item from library/playlist loads it (and optionally siblings) into the queue — define and implement the exact sibling-loading rule (e.g., rest of the album, rest of the visible grid, or just the single item — confirm decision, document it, implement)
- [ ] `ShuffleEnabled` flag: randomizes traversal without mutating underlying order
- [ ] `RepeatMode`: Off / Repeat One / Repeat All three-state cycle
- [ ] Wire both flags into `PlayerViewModel`'s handling of `MediaPlayer.EndReached`
- [ ] `QueuePanelView.xaml` (Design Doc 9.7): slide-in right panel, drag-reorderable rows, "Clear queue" action, permanent Selection-state highlight on the currently-playing row
- [ ] Empty-queue state ("Nothing queued")
- [ ] Player bar's queue-toggle icon opens/closes the panel with the slide+fade animation timing from Design Doc Section 7
- [ ] Repeat-one glyph badge ("1" indicator) implemented per icon spec

---

## Phase 8 — Network Streaming

- [ ] `NetworkStreamService`: validate/normalize a pasted URL (http/https/rtsp at minimum)
- [ ] "Open Network Stream" dialog (per Design Doc 9.13): URL input, validation error state (red border + inline helper text) on malformed input
- [ ] Hand valid URL to `PlayerService.Play(url)`
- [ ] Buffering UI state wired end-to-end (spinner in play-pause button per 9.5)
- [ ] Connection-failure handling (unreachable stream, timeout) surfaces via toast/error state, doesn't hang the UI indefinitely — implement a reasonable timeout

---

## Phase 9 — Fullscreen Mode

- [ ] Double-click on video surface (and an explicit fullscreen button) triggers borderless fullscreen swap
- [ ] `FullscreenOverlayView.xaml`: top-left back/title/episode metadata, bottom transport bar, per Design Doc 9.6
- [ ] Auto-hide behavior: `DispatcherTimer` reset on `MouseMove`, 2.5s idle delay, 250ms fade (Section 7)
- [ ] Overlay does NOT hide while a child popover (e.g., track picker) is open within it — verified explicitly
- [ ] Reappear on mouse movement or Esc/click
- [ ] Esc exits fullscreen entirely (not just reveals controls) — confirm and implement both behaviors distinctly (first Esc = reveal if hidden, second/held = exit; or single Esc = exit — pick one, document, implement consistently)
- [ ] Multi-monitor: fullscreen targets whichever monitor the Shell window currently occupies at trigger time
- [ ] Seek-bar scrub-preview anchor point reserved in layout (no thumbnail preview functionality — explicitly out of scope, per both docs) but doesn't leave a broken/empty visual gap
- [ ] Reduce-Motion / high-contrast accessibility settings collapse the fade timing to instant, per Design Doc Section 7 global rule

---

## Phase 10 — Theming

- [ ] `ThemeService`: swap merged `ResourceDictionary` at runtime between `Light.xaml`/`Dark.xaml`
- [ ] Persist theme choice to `Settings` table, restore on next launch
- [ ] Settings UI toggle (manual only — no auto/system-follow, per both docs)
- [ ] Theme swap cross-fade animation (150ms, Section 7) rather than a hard visual cut
- [ ] Full-app pass verifying every screen/component renders correctly in both themes via the Style Gallery harness — this is a dedicated QA pass, not just a spot-check
- [ ] High-contrast Windows mode: verify brushes fall back sanely (Design Doc Section 12) rather than becoming illegible

---

## Phase 11 — Tray + Media Keys (SMTC)

- [ ] `TrayService` via `Hardcodet.NotifyIcon.Wpf`: tray icon, right-click menu (Play/Pause, Next, Show, Exit)
- [ ] Minimize-to-tray behavior (confirm: does closing the window minimize to tray or actually exit? — decide, implement, expose as a Settings toggle if ambiguous)
- [ ] Tray tooltip shows current now-playing title/artist with the same missing-metadata fallback rules as the rest of the app
- [ ] `MediaKeysService` via `SystemMediaTransportControls`: register app so OS media keys (Play/Pause/Next/Prev) work globally
- [ ] SMTC now-playing info (title, artist, album art) populates correctly in the Win11 flyout and lock screen
- [ ] Verify SMTC state stays in sync with in-app play/pause/seek actions (bidirectional — pressing a hardware key updates the in-app UI too)
- [ ] Tray icon reflects current theme if applicable (or is theme-agnostic by design — decide and document)

---

## Phase 12 — Resume Playback & History Polish

- [ ] `PlaybackHistory` writes on play start, updates `StopPositionMs` periodically during playback and on stop/pause
- [ ] "Resume where you left off" — on reopening an item with a meaningful stored position, prompt or auto-resume (decide UX: silent resume vs. "Resume from 12:34 / Start Over" prompt — document the choice, implement it)
- [ ] `PlayCount` increments per completed/sufficiently-played session (define the completion threshold, e.g., 90% watched — document and implement)
- [ ] `LastPlayed` updates correctly across library, playlist, and queue playback paths uniformly

---

## Phase 13 — Settings Screen (full)

- [ ] `SettingsViewModel` + `SettingsView.xaml`
- [ ] Theme toggle (Phase 10)
- [ ] Watched Folders management (add/remove, separate Audio/Video lists) — the primary UI entry point for `LibraryScanService`
- [ ] Default playback volume / remembered volume behavior
- [ ] Minimize-to-tray toggle (if made configurable per Phase 11)
- [ ] File association re-registration button (in case Explorer associations get reset)
- [ ] Keyboard shortcuts reference panel (icon reserved in Design Doc Section 5)
- [ ] About/version info section
- [ ] All settings persist immediately to the `Settings` table (no separate "Save" button unless a specific setting requires app restart, in which case that's flagged inline)

---

## Phase 14 — Cross-Cutting Polish Pass

- [ ] Keyboard navigation audit: Tab order, arrow-key grid/list navigation, Enter/Space activation, across every screen (Design Doc Section 12)
- [ ] Focus-ring audit: visible only on keyboard nav, never on mouse click, on every interactive element
- [ ] `AutomationProperties.Name` audit on every icon-only button
- [ ] Toast de-duplication logic verified (repeated identical errors collapse with a counter, per 9.8)
- [ ] Empty-state audit: every list/grid/panel that can be empty has the canonical empty-state treatment (9.10), none show raw blank space
- [ ] Loading-state audit: skeleton vs. spinner vs. progress-bar used correctly per Section 9.9's rules in every location
- [ ] Truncation/tooltip audit: every single-line text field truncates properly and shows a tooltip with full text after 500ms hover
- [ ] Global "Reduce Motion" pass — confirm every animation in Section 7's table collapses to 0ms when the OS setting is on
- [ ] Performance pass: library scan of a large real-world folder (10k+ files) doesn't freeze the UI thread; scrolling large grids stays smooth; memory doesn't balloon on long play sessions
- [ ] Error-handling audit: every service call that can throw (file I/O, network, LibVLC) has a defined UI-visible failure state — no silent failures, no unhandled exceptions reaching the global handler in normal operation

---

## Phase 15 — Testing

- [ ] Unit tests: `Core` services (`PlaylistService`, `QueueService` shuffle/repeat logic, `SearchService` query building, metadata fallback normalization, playlist reorder logic)
- [ ] Unit tests: `Data` layer repositories against a temp SQLite file
- [ ] Integration test: full scan → library populated → search → play flow, on a fixed test-fixture folder of sample media files (small, license-clean test assets)
- [ ] Manual test pass: every codec/container combination the app claims to support (mp4/mkv/avi/mov, mp3/flac/wav/m4a/ogg at minimum) actually plays
- [ ] Manual test pass: external subtitle loading (`.srt`, `.ass`) and sync stepper correction
- [ ] Manual test pass: multi-audio-track file, track switching live during playback
- [ ] Manual test pass: network stream playback (http, and rtsp if a test source is available)
- [ ] Manual test pass: drag-and-drop from Explorer (files and folders) onto the window
- [ ] Manual test pass: file-association double-click launch from a cold app state
- [ ] Manual test pass: unplugging a removable drive mid-scan / while a watched folder points to it
- [ ] Manual test pass: fullscreen on a multi-monitor setup, moving the window between monitors before triggering fullscreen
- [ ] Manual test pass: theme toggle while media is actively playing in fullscreen and in the queue panel
- [ ] Manual test pass: SMTC/hardware media keys with the app minimized to tray and with the window closed-to-tray
- [ ] Accessibility pass: keyboard-only full app walkthrough (no mouse) covering play, browse, search, playlist creation, settings
- [ ] Regression pass on Windows high-contrast mode and 150%/200% DPI scaling

---

## Phase 16 — Packaging & Production Release

- [ ] Choose and configure installer technology (MSIX preferred for modern Windows distribution, or a traditional MSI/EXE installer — decide based on target audience/sideloading needs)
- [ ] App icon finalized and embedded at all required resolutions (Design Doc Section 13)
- [ ] Installer registers file associations at install time (in addition to/instead of first-run registration, per Phase 5 — reconcile both paths so they don't conflict)
- [ ] Code signing certificate acquired and applied to the executable/installer (reduces SmartScreen friction)
- [ ] Versioning scheme decided (SemVer) and wired into build output + About screen
- [ ] Release build configuration verified: no debug symbols/logging noise leaking into a release build's user-facing behavior, LibVLC native binaries correctly bundled in the installer payload
- [ ] Uninstall path tested: removes app files, offers to keep/remove user library database and cached thumbnails, cleans up registry file-association entries and tray/startup entries if any
- [ ] Auto-update mechanism decided (in-app update check vs. manual redistribution vs. store-based) — implement or explicitly defer with a documented plan
- [ ] Crash-report/telemetry opt-in decided (even minimal — do we collect anything? confirm and implement a privacy-respecting default of "off unless opted in")
- [ ] Final full regression pass on a clean Windows VM (no dev tools installed) — installer through first-run through core flows
- [ ] Release notes / changelog authored for v1.0
- [ ] Tag and cut the v1.0 release build

---

## Explicitly Deferred (confirmed out of scope for v1 — do not build, but keep data model compatible)

- [ ] Mini-player mode — reserved icon slot exists in Settings (Phase 13); reserved glass-surface spec exists in Design Doc Section 6.9; **no implementation work in v1**
- [ ] Auto-generated smart playlists (Recently Added / Most Played) — `PlaybackHistory` table already supports this later; **no implementation work in v1**
- [ ] Seek-bar scrubbing thumbnail previews — anchor point reserved in fullscreen overlay (Phase 9); **no implementation work in v1**

---

*Every checked task should be verifiable against either the architecture document (does it match the specified service/data contract?) or the design document (does it match the specified visual/interaction spec?). If a task can't be verified against one of those two files, stop and update the relevant doc before marking it done.*
