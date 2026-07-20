# Windows Media Player

A lightweight, modern Windows Media Player built with WPF, C#, .NET 8, and LibVLC.

## Features

### Phase 0 — Setup & Foundations (Ready)
- **Modular Solution Architecture**: Scaffolded into four layers (`MediaPlayer.App` UI, `MediaPlayer.Core` logic, `MediaPlayer.Data` SQLite storage, and `MediaPlayer.Platform` Windows abstractions) plus a `MediaPlayer.Tests` project.
- **WPF Themes & Design Tokens**: 1:1 parity between Dark and Light resource dictionaries (validated via automated unit testing).
- **Embedded Typography**: Bundled Inter font supporting clean kerning and tabular figure spacing for timecodes (prevents numbers from jittering during active playback).
- **Vector Icons**: Reusable SVG-sourced vector path geometries defined natively in XAML (`Icons.xaml`).
- **Style Gallery QA Window**: Includes interactive buttons showcasing standard states (Hover, Pressed, Focus, Disabled), dynamic theme toggling, color swatches, typography hierarchy, and a visual list of loaded vector icons.
- **Single-Instance Enforcement**: Restricts application to a single active window. Launches from secondary instances route file path arguments to the primary instance using **Named Pipes** and exit immediately.
- **Rolling File Logs**: Daily rolling logs configured via Serilog writing to `%LocalAppData%\MediaPlayer\Logs\`.
- **Global Error Handling**: Centralized exception tracking on UI and AppDomain threads, displaying stylized crash notifications and logging debug output before closing.

### Phase 1 — Playback Core (Ready)
- **PlayerService Wrapper**: Created `PlayerService` wrapping LibVLC, supporting play, pause, stop, resume, seek, and playback rate adjustments.
- **Sync Correction**: Added Audio and Subtitle Delay correction (in milliseconds, translated to native microseconds), persisted in-memory to survive LibVLC track/media reset events.
- **Track & Subtitle Controls**: Supported dynamic audio/subtitle track querying and switching, along with external subtitle loading (`.srt` / `.ass`).
- **Structured Errors**: Raised `PlaybackException` carrying the recent native LibVLC error log buffer for diagnostics.
- **Verification Dashboard**: Modified `MainWindow` to house `VideoView` and a manual playback debug panel to test performance and controls.

### Phase 2 — Player Bar UI (Ready)
- **Three-Zone Layout**: Persistent bottom-docked player bar featuring Now Playing details (with thumbnail, warning badge, and title/subtitle), Transport Controls, and Volume/Utility area.
- **PlayerViewModel**: Exposes state variables, commands, and track selection collections, utilizing a 250ms `DispatcherTimer` to update seek position smoothly on the UI thread.
- **Modern Slider Control**: High-fidelity custom slider style (`SliderStyle.Modern`) with a hidden-at-rest thumb that fades in on hover/drag and an accent-colored track fill.
- **Throttled Live Seeking**: Seek bar dragging updates playback position live with zero lag, pausing position events during drag to prevent jittering.
- **Unified Track & Sync Popup**: Collapsed setting flyout showing playback speed, audio/subtitle tracks selector, external subtitle loader, and delay sync steppers (±50ms clicks).
- **Responsive Adaptive Breakpoints**: Automatically collapses shuffle/repeat buttons (width < 960px) and now-playing subtitle (width < 800px) dynamically during window resizing.
- **State QA Visualizations**: Integrated mock state triggers (Empty, Playing, Buffering, and Error states) in the Style Gallery to verify the five-state matrix.

### Phase 3 — Data Layer & Library Scanning (Ready)
- **SQLite Database Integration**: Created `Database.cs` initializing `%LocalAppData%\MediaPlayer\library.db` with schemas for `VideoItems`, `AudioItems`, `WatchedFolders`, `Playlists`, `PlaylistItems`, `PlaybackHistory`, and `Settings`.
- **Dapper Repository Layer**: Implemented CRUD repositories (`VideoRepository`, `AudioRepository`, `WatchedFolderRepository`, `PlaylistRepository`, `PlaylistItemRepository`, `PlaybackHistoryRepository`, `SettingsRepository`) mapping to core interfaces to comply with the Dependency Inversion Principle and avoid circular dependencies.
- **SQLite Schema Migration**: Configured a `SchemaVersion` versioning table to support future database schema updates without wiping the library.
- **Decoupled Search Engine**: Added `SearchService` utilizing database index-optimized SQLite `LIKE` queries, scoped strictly by active media type (Audio vs Video) to prevent leakage.
- **Metadata Tag Extraction Pipeline**: Created `LibraryScanService` utilizing a combined `LibVLC` (`Media.Parse`) and `TagLibSharp` extraction pipeline to parse track duration, codecs, video resolution, and embedded tags.
- **Metadata Normalizer Fallbacks**: Automatically maps empty titles to filenames, missing artists to `"Unknown Artist"`, and missing albums to `"Unknown Album"`.
- **Thumbnail Cache Service**: Created `ThumbnailService` caching embedded album art (via `TagLibSharp`), folder-level artwork (`cover.jpg`/`folder.jpg`), and video frames (via headless LibVLC snapshot extraction) into `%LocalAppData%\MediaPlayer\Thumbnails\`, invalidating cache entries if source files change.
- **Dynamic Folder Watcher**: Implemented `FolderWatcherService` utilizing debounced (500ms) `FileSystemWatcher` instances to sync library items dynamically in the background during directory modifications.
- **Robust Integration Testing**: Developed comprehensive `DatabaseTests.cs` executing CRUD round-trips and schema validation on a temporary SQLite database.


