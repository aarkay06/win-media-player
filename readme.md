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

