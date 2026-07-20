# Windows Media Player — Architecture Document

## 1. Stack Summary

| Layer | Choice | Why |
|---|---|---|
| Language / Runtime | C#, .NET 8 | Modern, LTS, great tooling |
| UI Framework | WPF | XAML gives full control over minimal/modern flat styling; mature, well-documented |
| Playback Engine | **LibVLCSharp** (+ `VideoLAN.LibVLC.Windows` native package) | Official VideoLAN binding, handles almost every codec/container out of the box |
| Database | SQLite via **Microsoft.Data.Sqlite** + **Dapper** (lightweight, no heavy ORM needed) | Embedded, zero-install, fast for a local library index |
| Metadata extraction | LibVLC's own `Media.Parse()` + **TagLibSharp** as fallback for tags LibVLC misses | Avoids pulling in a second heavy media-parsing engine |
| Tray / Media keys | `Hardcodet.NotifyIcon.Wpf` + Windows `SystemMediaTransportControls` (SMTC) | SMTC is the modern, correct way to hook OS media keys and show now-playing info in the Win11 flyout |
| Architecture Pattern | MVVM (CommunityToolkit.Mvvm) | Standard for WPF, keeps player logic testable and UI dumb |

---

## 2. High-Level Architecture

```mermaid
graph TD
    subgraph UI Layer [WPF - Views]
        A1[Shell / Main Window]
        A2[Audio Library View]
        A3[Video Library View]
        A4[Now Playing / Player Bar]
        A6[Settings View]
        A7[Playlist Editor View]
        A8[Fullscreen Overlay View]
    end

    subgraph ViewModel Layer [MVVM]
        B1[LibraryViewModel]
        B2[PlayerViewModel]
        B3[SettingsViewModel]
        B4[PlaylistViewModel]
        B5[QueueViewModel]
    end

    subgraph Core Services
        C1[PlayerService - wraps LibVLC MediaPlayer]
        C2[LibraryScanService]
        C3[MetadataService]
        C4[PlaylistService]
        C5[ThemeService]
        C6[TrayService / SMTC Integration]
        C7[QueueService - Up Next / shuffle / repeat]
        C8[SearchService]
        C9[ThumbnailService]
        C10[PlaylistIOService - m3u/pls]
        C11[DragDropService]
        C12[FileAssociationService]
    end

    subgraph Data Layer
        D1[(SQLite: library.db)]
        D2[FileSystem Watcher]
    end

    subgraph Native
        E1[LibVLC Core]
    end

    A1 --> B1 & B2 & B3
    A2 --> B1
    A3 --> B1
    A4 --> B2
    A7 --> B4
    A1 --> C11 & C12
    B1 --> C2 & C3 & C4 & C8
    B2 --> C1 & C6 & C7
    B3 --> C5
    B4 --> C4 & C10
    B5 --> C7
    C1 --> E1
    C2 --> D1
    C2 --> D2
    C2 --> C9
    C4 --> D1
    C6 --> A4
```

---

## 3. Project Structure

```
MediaPlayer.sln
├── MediaPlayer.App/               # WPF UI project (entry point)
│   ├── Views/
│   │   ├── ShellWindow.xaml
│   │   ├── AudioLibraryView.xaml
│   │   ├── VideoLibraryView.xaml
│   │   ├── LibraryItemContextMenu.xaml    # right-click menu (shared control)
│   │   ├── PlayerBarView.xaml              # persistent bottom transport bar
│   │   ├── FullscreenOverlayView.xaml      # auto-hiding controls over video
│   │   ├── PlaylistEditorView.xaml         # drag-drop reorder, add/remove
│   │   ├── QueuePanelView.xaml             # "Up Next" side panel
│   │   └── SettingsView.xaml
│   ├── ViewModels/
│   │   ├── ShellViewModel.cs
│   │   ├── LibraryViewModel.cs             # incl. ViewMode + Search state
│   │   ├── PlayerViewModel.cs
│   │   ├── PlaylistViewModel.cs
│   │   ├── QueueViewModel.cs
│   │   └── SettingsViewModel.cs
│   ├── Controls/
│   │   ├── ViewModeToggle.xaml              # Default / Compact / List / Grid button
│   │   └── ThumbnailGridCell.xaml
│   ├── Themes/
│   │   ├── Light.xaml
│   │   ├── Dark.xaml
│   │   └── Generic.xaml                    # shared control templates
│   └── App.xaml / App.xaml.cs
│
├── MediaPlayer.Core/               # No WPF dependency — pure logic, testable
│   ├── Playback/
│   │   ├── PlayerService.cs           # wraps LibVLC.MediaPlayer
│   │   ├── AudioTrackManager.cs
│   │   ├── SubtitleManager.cs
│   │   └── SyncOffsetController.cs    # audio/subtitle delay correction
│   ├── Library/
│   │   ├── LibraryScanService.cs
│   │   ├── FolderWatcherService.cs
│   │   ├── MetadataService.cs
│   │   ├── ThumbnailService.cs        # LibVLC snapshot / album art extraction
│   │   └── SearchService.cs
│   ├── Playlists/
│   │   ├── PlaylistService.cs         # CRUD, reorder, add/remove items
│   │   └── PlaylistIOService.cs       # import/export .m3u / .pls
│   ├── Queue/
│   │   └── QueueService.cs            # Up Next queue, shuffle, repeat modes
│   ├── Streaming/
│   │   └── NetworkStreamService.cs    # "Open URL" playback
│   └── Models/
│       ├── VideoItem.cs
│       ├── AudioItem.cs
│       ├── Playlist.cs
│       ├── PlaylistItem.cs
│       └── WatchedFolder.cs
│
├── MediaPlayer.Data/                # SQLite access
│   ├── Database.cs                    # schema creation / migrations
│   ├── Repositories/
│   │   ├── VideoRepository.cs
│   │   ├── AudioRepository.cs
│   │   ├── PlaylistRepository.cs
│   │   └── PlaybackHistoryRepository.cs
│
└── MediaPlayer.Platform/            # Windows-specific integration
    ├── TrayService.cs                 # Hardcodet NotifyIcon
    ├── MediaKeysService.cs            # SystemMediaTransportControls
    ├── ThemeService.cs                # reads Windows theme + toggles dictionaries
    ├── DragDropService.cs             # handles files/folders dropped on window
    └── FileAssociationService.cs      # registry entries for "Open with" on install
```

---

## 4. Core Component Details

### 4.1 PlayerService (the heart of the app)
Wraps a single `LibVLC` instance and `MediaPlayer` object. Exposes a clean API so the ViewModel never touches LibVLC types directly:

- `Play(mediaPath | url)`, `Pause()`, `Stop()`, `Seek(TimeSpan)`
- `SetRate(float)` → playback speed control (LibVLC native `SetRate`)
- `GetAudioTracks()` / `SetAudioTrack(id)` → for multi-audio-stream videos
- `GetSubtitleTracks()` / `SetSubtitleTrack(id)` / `LoadExternalSubtitle(path)`
- `SetAudioDelay(ms)` and `SetSubtitleDelay(ms)` → **out-of-sync correction**, both are native LibVLC calls (`libvlc_audio_set_delay`, `libvlc_video_set_spu_delay`), so no manual A/V sync math needed
- `OpenNetworkStream(url)` → same `Media` object works for `http/https/rtsp` etc., LibVLC handles the demuxing

The WPF video surface uses LibVLCSharp.WPF's `VideoView` control, which hosts the LibVLC render surface directly — no manual D3D/HWND plumbing needed.

### 4.2 LibraryScanService
- User adds "Watched Folders" (separate lists for Audio vs Video, matching your library split).
- Initial scan walks folders, filters by extension, and calls `Media.Parse(MediaParseOptions.ParseLocal)` on each file to pull duration, codec, resolution, embedded tags.
- `FolderWatcherService` uses `FileSystemWatcher` to keep the library live-updated (add/remove/rename) without needing manual rescans.
- Metadata gaps (missing album art, artist) fall back to TagLibSharp.

### 4.3 Database Schema (SQLite)

```
VideoItems(Id, FilePath, Title, DurationMs, Resolution, Codec, ThumbnailPath, DateAdded, LastPlayed, PlayCount)
AudioItems(Id, FilePath, Title, Artist, Album, Genre, TrackNo, DurationMs, AlbumArtPath, DateAdded, LastPlayed, PlayCount)
WatchedFolders(Id, Path, MediaType [Audio|Video])
Playlists(Id, Name, MediaType, DateCreated)
PlaylistItems(Id, PlaylistId, ItemId, MediaType, SortOrder)   -- SortOrder drives drag-reorder
PlaybackHistory(Id, ItemId, MediaType, PlayedAt, StopPositionMs)
Settings(Key, Value)   -- theme choice, last volume, window state, library view mode, etc.
```

`StopPositionMs` lets you implement "resume where you left off" cheaply, which is expected in a WMP-style app.
The **Up Next queue is intentionally NOT persisted to SQLite** — it's a transient, in-memory list owned by `QueueService`, rebuilt each session from whatever you're currently playing (a library, a playlist, or a single file). Playlists, by contrast, are permanent and live in `Playlists`/`PlaylistItems`.

### 4.4 Theming
Two `ResourceDictionary` files (`Light.xaml` / `Dark.xaml`) define the same brush/key names (`WindowBackgroundBrush`, `AccentBrush`, `TextPrimaryBrush`, etc.). `ThemeService` swaps the merged dictionary at runtime and persists the choice in `Settings` table. Since you don't want auto-follow, this is a simple manual toggle in Settings.

### 4.5 Tray + Media Keys
- `Hardcodet.NotifyIcon.Wpf` gives you a tray icon with a right-click context menu (Play/Pause, Next, Show, Exit) and minimize-to-tray behavior.
- `SystemMediaTransportControls` (built into Windows Runtime, accessible from desktop apps) registers your app with the OS so keyboard media keys (Play/Pause/Next/Prev) work globally, and Windows' native media overlay (Win+shows flyout, shows on lock screen) displays your now-playing info automatically — this is more correct than raw `RegisterHotKey` for media keys specifically.

### 4.6 Subtitles & Audio Sync (your specific ask)
- Subtitle loading: `MediaPlayer.SetSpu(trackId)` for embedded tracks, `MediaPlayer.AddSlave(MediaSlaveType.Subtitle, path, true)` for external `.srt/.ass` files.
- Sync correction UI: two simple +/- steppers (millisecond granularity, e.g. ±50ms per click) bound to `SetAudioDelay` / `SetSubtitleDelay` — LibVLC applies these live during playback, no need to restart.

### 4.7 Network Streaming
`NetworkStreamService` just validates/normalizes a pasted URL and hands it to `PlayerService.Play(url)`. LibVLC's `Media` constructor treats local paths and URLs identically, so this needs almost no special-casing beyond an "Open Network Stream" dialog.

### 4.8 Playlists (extensible, drag-drop editable)
- `PlaylistViewModel` backs a dedicated **Playlist Editor View**: a reorderable list where you drag video/audio items in from the library grid, drag rows up/down to reorder, and hit a remove (×) button per row.
- Reordering just rewrites the `SortOrder` column for affected `PlaylistItems` rows via `PlaylistService.Reorder(playlistId, newOrderedIds)`.
- Drag-in from the library uses WPF's built-in drag/drop (`DragDrop.DoDragDrop` on the source item, `AllowDrop` + `Drop` handler on the playlist list) — no extra library needed.
- A playlist can mix audio and video items if you want (the `MediaType` column per playlist item supports this), or you can constrain a given playlist to one type at the ViewModel level — your call once we get there.
- **Import/export**: `PlaylistIOService` reads/writes standard `.m3u`/`.m3u8` (plain path-per-line format) and `.pls` (INI-style) so playlists are portable to/from VLC, foobar2000, etc.

### 4.9 Library View Modes
A single toggle button in the library toolbar cycles through four render modes for the same underlying item collection:

| Mode | Layout |
|---|---|
| Default | Medium thumbnail grid + title/subtitle beneath each cell |
| Compact | Small thumbnail grid, tighter spacing, less metadata shown |
| List | Single-column rows: thumbnail + title + artist/duration inline (like Explorer's "Details" view) |
| Grid | Large thumbnail-focused grid, minimal text, cover-art forward |

Implementation: `LibraryViewModel` exposes a `ViewMode` enum property; the View swaps between an `ItemsControl` with different `ItemsPanelTemplate`/`ItemTemplate` pairs (or uses a single `DataTemplateSelector`) bound to that enum. The chosen mode is persisted per-library (audio/video separately) in the `Settings` table so it's remembered between sessions.

### 4.10 Queue, Shuffle & Repeat
- `QueueService` owns the "Up Next" list — a transient play order independent of any saved playlist. Playing an item from the library or a playlist loads it (and, optionally, its siblings) into the queue.
- A **Queue panel** (toggle-able side panel) shows what's coming up next, also drag-reorderable.
- Shuffle mode randomizes queue traversal (without mutating the underlying playlist/library order); repeat has the standard **Off / Repeat One / Repeat All** three-state toggle.
- Both are simple flags on `QueueService` (`ShuffleEnabled`, `RepeatMode`) consulted by `PlayerViewModel` when `MediaPlayer.EndReached` fires.

### 4.11 Context Menu & Drag-and-Drop onto the Window
- Every library item (and playlist row) gets a right-click `ContextMenu` with: **Play**, **Play Next**, **Add to Playlist ▸** (submenu listing existing playlists + "New Playlist…"), **Show in File Explorer**, **Delete from Library**, **Properties**.
- `DragDropService` handles the reverse direction: dropping files/folders from Explorer onto the main window. Files play immediately (added to queue); folders get offered as a one-click "Add as Watched Folder?" prompt so they flow into the normal library scan pipeline.

### 4.12 File Association ("Open with" from Explorer)
- `FileAssociationService` registers the app's `.exe` against common audio/video extensions (`.mp4, .mkv, .avi, .mp3, .flac, .wav, ...`) in `HKEY_CURRENT_USER\Software\Classes` at first-run or during installer setup — no admin rights needed for per-user association.
- The app's `Main()` checks `args[]` for a passed-in file path (this is how Windows invokes it on double-click) and plays that file immediately, bypassing the library view.

### 4.13 Fullscreen Mode
- Double-click on the video surface (or an explicit button) swaps the `ShellWindow` into a borderless fullscreen state hosting just the `VideoView`.
- `FullscreenOverlayView` renders the transport bar as a semi-transparent overlay that fades out after ~2.5s of no mouse movement (a `DispatcherTimer` reset on `MouseMove`) and reappears on movement or `Esc`/click, mirroring standard fullscreen video UX.

### 4.14 Search
- `SearchService` does an in-memory/SQLite `LIKE` query across the currently active library (Audio or Video) matching title/artist/album, live-filtering the visible grid/list as you type — no separate search screen needed.

---

## 5. NuGet Packages Needed

```
LibVLCSharp
LibVLCSharp.WPF
VideoLAN.LibVLC.Windows
Microsoft.Data.Sqlite
Dapper
TagLibSharp
CommunityToolkit.Mvvm
Hardcodet.NotifyIcon.Wpf
```

(`SystemMediaTransportControls` comes from the Windows SDK contracts, referenced via `Microsoft.Windows.SDK.Contracts` or by targeting `net8.0-windows10.0.19041.0`.)

---

## 6. Suggested Build Order (phases)

1. **Playback core** — get `PlayerService` + `VideoView` playing a single hardcoded file. Prove LibVLC works end-to-end.
2. **Player bar UI** — transport controls, seek bar, volume, speed selector, audio/subtitle track pickers, sync steppers.
3. **SQLite + scanning** — watched folders, background scan, thumbnail/album-art extraction, populate Audio/Video library views.
4. **Library UI** — the four view modes (Default/Compact/List/Grid), search bar, context menu, double-click to play.
5. **Drag-and-drop + file association** — drop files/folders onto window, register "Open with" for Explorer.
6. **Playlists** — create, drag-in items, reorder, remove, import/export `.m3u`/`.pls`.
7. **Queue, shuffle, repeat** — Up Next panel wired to playback end-of-track logic.
8. **Network streaming dialog.**
9. **Fullscreen mode** with auto-hiding controls.
10. **Theming** (light/dark toggle).
11. **Tray + SMTC media key integration** — additive polish, usually last.
12. **Resume-playback / play history polish.**

---

## 7. Feature Decisions Log

Confirmed **in scope**: full library manager (SQLite), separate Audio/Video libraries, 4-mode view toggle, subtitle support + external `.srt`, playback speed, network streaming, multi-audio-track switching, audio/subtitle sync correction, light/dark theme toggle, tray icon + OS media keys, extensible drag-drop-editable playlists, `.m3u`/`.pls` import-export, right-click context menu, drag-and-drop onto window, file association, "Up Next" queue, shuffle & repeat, fullscreen with auto-hide controls, search bar, album art/thumbnail covers.

Explicitly **out of scope for now**: mini-player mode, auto-generated smart playlists (Recently Added/Most Played), seek-bar scrubbing thumbnail previews. These can be revisited later without disrupting this architecture — the data model already supports adding them (e.g. `PlaybackHistory` already gives you everything needed for a future "Most Played" smart playlist).
