# Design Document — Windows Media Player (Desktop, WPF)

**Status:** Standalone source of truth. Every view, control, and state in the app must map to a token defined here. Nothing gets a one-off color, font size, spacing value, radius, or animation timing that isn't listed below. If a situation arises that isn't covered, extend this document first, then build the UI — never the reverse.

Resource-dictionary keys referenced here match `Light.xaml` / `Dark.xaml` from the architecture document (Section 4.4), so a developer can copy the token name directly into XAML.

---

## 1. Design Philosophy

- **Dark-first, content-forward.** The library grid, album art, and video surface are the content; chrome (sidebar, bars, panels) recedes. Dark theme is the primary/default experience; Light is a fully-specified equal citizen, not an afterthought.
- **One accent, used sparingly.** A single warm accent (gradient-capable) marks the one active/primary thing per screen: current nav item, play button, active track, selection. It is never used for large fills or body text.
- **Flat + soft depth.** No skeuomorphism. Depth comes from subtle elevation (background layering + soft shadow/glow), not borders. Borders are a last resort, used only at 1px hairline opacity for separation when elevation alone isn't enough (e.g., input fields).
- **Glass is an accent, not a default.** Frosted/blurred glass surfaces (Section 6.9) are reserved for the floating Now-Playing/mini-transport treatment and fullscreen overlay — not for everyday panels, which stay flat/opaque for legibility and performance.
- **Predictable motion.** Animation confirms state changes (hover, press, panel open/close, fullscreen overlay fade) — it never delays the user or plays for decoration.
- **Every interactive element has 5 states.** Default, Hover, Pressed/Active, Focus, Disabled. No control ships without all five defined (Section 8).

---

## 2. Color System

### 2.1 Dark Theme (default)

| Token (Brush key) | Hex | Usage |
|---|---|---|
| `WindowBackgroundBrush` | `#121214` | Shell background, behind everything |
| `SurfaceBrush` | `#1A1A1D` | Sidebar, player bar, panel backgrounds |
| `SurfaceRaisedBrush` | `#212125` | Cards, list rows, dropdowns, dialogs |
| `SurfaceOverlayBrush` | `#2A2A2F` | Hover state of a card/row, context menus |
| `SurfaceSunkenBrush` | `#0B0B0C` | Search field, seek-bar track, input wells |
| `BorderSubtleBrush` | `#2E2E33` @ 100% | Hairline separators, input borders |
| `BorderStrongBrush` | `#3D3D44` | Focus-adjacent dividers, active card outline |
| `AccentPrimaryBrush` | `#FF5A36` | Primary accent solid (icons, active states, links) |
| `AccentGradientBrush` | Linear `#FF7A45 → #FF3B5C` (135°) | Primary CTA buttons, "Upgrade"/hero cards, active playlist swatches |
| `AccentMutedBrush` | `#FF5A36` @ 16% opacity | Accent hover/pressed backgrounds, selected-row tint |
| `LikeBrush` | `#FF4D6D` | Heart/favorite icon active state only |
| `TextPrimaryBrush` | `#F5F5F7` | Headings, primary labels, now-playing title |
| `TextSecondaryBrush` | `#A0A0A8` | Metadata (artist, duration, track count), captions |
| `TextTertiaryBrush` | `#6B6B72` | Placeholder text, timestamps, disabled labels |
| `TextOnAccentBrush` | `#FFFFFF` | Text/icons sitting on top of `AccentGradientBrush` |
| `SuccessBrush` | `#3DDC97` | Scan complete, success toasts |
| `WarningBrush` | `#F5B942` | Codec fallback, non-blocking warnings |
| `ErrorBrush` | `#FF5C5C` | Playback failure, file-not-found, destructive actions |
| `FocusRingBrush` | `#7AB8FF` | Keyboard focus outline (never the accent — must be visible on the accent itself) |
| `ScrimBrush` | `#000000` @ 55% | Modal/dialog backdrop |
| `SkeletonBrush` | `#1F1F23 → #2A2A2F` shimmer | Loading placeholders |

### 2.2 Light Theme

| Token (Brush key) | Hex | Usage |
|---|---|---|
| `WindowBackgroundBrush` | `#F7F7F9` | Shell background |
| `SurfaceBrush` | `#FFFFFF` | Sidebar, player bar, panels |
| `SurfaceRaisedBrush` | `#FFFFFF` (+ shadow) | Cards, rows, dialogs |
| `SurfaceOverlayBrush` | `#F0F0F3` | Hover state |
| `SurfaceSunkenBrush` | `#ECECF0` | Search field, seek-bar track |
| `BorderSubtleBrush` | `#E2E2E7` | Hairlines, input borders |
| `BorderStrongBrush` | `#CFCFD6` | Active outlines |
| `AccentPrimaryBrush` | `#E8471F` | (Darkened 8% from dark-theme accent for AA contrast on white) |
| `AccentGradientBrush` | Linear `#FF7A45 → #E8305A` (135°) | Same usage as dark |
| `AccentMutedBrush` | `#E8471F` @ 10% opacity | Selected-row tint |
| `LikeBrush` | `#E8305A` | Heart active |
| `TextPrimaryBrush` | `#17171A` | Headings, primary labels |
| `TextSecondaryBrush` | `#5C5C64` | Metadata |
| `TextTertiaryBrush` | `#9A9AA2` | Placeholders, disabled |
| `TextOnAccentBrush` | `#FFFFFF` | On accent surfaces |
| `SuccessBrush` | `#1F9D6C` | Success |
| `WarningBrush` | `#B8790A` | Warning (darkened for contrast) |
| `ErrorBrush` | `#D9362E` | Error |
| `FocusRingBrush` | `#0B6BCB` | Focus outline |
| `ScrimBrush` | `#000000` @ 35% | Modal backdrop |
| `SkeletonBrush` | `#ECECF0 → #F5F5F8` shimmer | Loading placeholders |

### 2.3 Color Rules (edge cases)

- **Contrast floor:** every text/icon-on-background pairing must hit **WCAG AA (4.5:1 for body text, 3:1 for large text ≥24px/18px-bold and icons)**. `TextTertiaryBrush` is exempt only for disabled/placeholder states, never for content the user must read to use the app.
- **Accent-on-accent is forbidden.** Never place `AccentPrimaryBrush` text/icons on `AccentGradientBrush` fills — always `TextOnAccentBrush`.
- **Album/thumbnail art can be any color.** Never let art influence chrome (no dynamic theme-from-art). Always render a neutral scrim (`ScrimBrush` at 20–70% depending on legibility need) behind text overlaid on art (e.g., hero banner titles, video thumbnails with title overlays).
- **Genre/playlist color dots** (seen in sidebar: Metalcore, Electro, Funk, Disco) use a **fixed 8-color palette** cycling in creation order — never user-arbitrary hex — so they stay legible in both themes:
  `#FF5A36` `#3DDC97` `#F5B942` `#8B5CF6` `#FF4D6D` `#38BDF8` `#EAB308` `#A3A3A3`
- **Never pure black/pure white** as a fill (`#000000`/`#FFFFFF`) except: `ScrimBrush`, `TextOnAccentBrush`, and the fullscreen video letterbox background (which is legitimately `#000000`).

---

## 3. Typography

**Primary typeface:** **Inter** (variable font). Fallback stack: `Inter, "Segoe UI Variable", "Segoe UI", system-ui, sans-serif`.
**Numeric/timecode typeface:** Inter with **tabular figures** (`font-variant-numeric: tabular-nums` equivalent / OpenType feature `tnum`) for all durations, timestamps, and counters, so digits don't jitter during playback.

### 3.1 Type Scale

| Style | Size / Line-height | Weight | Letter-spacing | Usage |
|---|---|---|---|---|
| Display | 32 / 40px | 700 (Bold) | -0.02em | Hero titles (e.g., video detail title) — rare, one per screen max |
| H1 | 24 / 32px | 700 | -0.01em | Section titles ("Playlist of the day", view titles) |
| H2 | 18 / 26px | 600 (SemiBold) | 0 | Card titles, dialog titles, "Statistics" |
| H3 | 15 / 22px | 600 | 0 | Row/list-item primary text, sidebar section active item |
| Body | 14 / 20px | 400 (Regular) | 0 | Default UI text, descriptions |
| Body Strong | 14 / 20px | 600 | 0 | Emphasized inline text, now-playing track title in player bar |
| Caption | 12 / 16px | 400 | 0.01em | Metadata: artist, album, track counts, "23 June 2023" |
| Caption Strong | 12 / 16px | 600 | 0.01em | Stat numbers ("247", "363"), badges |
| Overline | 11 / 14px | 600 | 0.08em, UPPERCASE | Section eyebrows ("NEW RELEASES", "STATISTICS", "YOUR MUSIC") |
| Timecode | 12 / 16px | 500 (Medium), tabular | 0 | Elapsed/remaining time, `0:00 / 4:12` |

### 3.2 Typography Rules (edge cases)

- **Truncation:** all single-line text (titles, artist names, playlist names) truncates with `…` at the container edge — never wraps unless the field is explicitly designed as multi-line (e.g., a note field). Full text is always available via native tooltip on hover after a 500ms delay.
- **Minimum readable size:** nothing below 11px anywhere in the app, including dense List view metadata.
- **Right-to-left / non-Latin text** (e.g., track 4 in the BeeMusic reference: "君の知らない物語"): the typeface stack must fall through to a CJK-capable system font (`Segoe UI` covers this on Windows). Do not force-Latinize; render as-is, left-aligned, no special-casing beyond normal Unicode support.
- **Empty/unknown metadata:** never render blank space. Missing artist → `"Unknown Artist"` in `TextTertiaryBrush`; missing album → `"Unknown Album"`; missing title → fall back to filename without extension. This is a content rule, not just a visual one, and applies everywhere metadata is shown (grid, list, player bar, tray tooltip, SMTC flyout).

---

## 4. Spacing & Layout Grid

**Base unit: 4px.** All padding, margin, and gap values are multiples of 4.

| Token | Value | Usage |
|---|---|---|
| `Spacing.2xs` | 4px | Icon-to-label gap, chip internal padding |
| `Spacing.xs` | 8px | Compact row padding, tight stacks |
| `Spacing.sm` | 12px | Default internal card padding (Compact view) |
| `Spacing.md` | 16px | Default card padding, sidebar item padding, gap between grid cells |
| `Spacing.lg` | 24px | Section gaps, page margins (side panels) |
| `Spacing.xl` | 32px | Major section separation, top-level page padding |
| `Spacing.2xl` | 48px | Hero banner internal padding |

### 4.1 Shell Layout

- **Sidebar:** fixed **240px** wide (collapsible to **72px** icon-only rail — icons remain, labels fade out over 150ms). Never resizable by drag; only the two fixed states.
- **Content area:** fluid, min width **720px** before the window itself refuses to shrink further (WPF `MinWidth` on Shell). Below 960px width, the right-hand "New Releases / Favourite Artists" rail (as in the Feed reference) collapses out of the layout entirely rather than shrinking illegibly — accessible instead via a top-bar flyout button.
- **Player bar:** fixed **72px** height, always docked to the bottom of the window, always on top of scroll content, present in every view except Fullscreen.
- **Content padding:** `Spacing.xl` (32px) on left/right/top of the main content column at ≥1280px window width; drops to `Spacing.lg` (24px) between 960–1279px; `Spacing.md` (16px) below 960px.
- **Grid gutters:** `Spacing.md` (16px) between cards in all four library view modes.

### 4.2 Corner Radius

| Token | Value | Usage |
|---|---|---|
| `Radius.sm` | 6px | Chips, small buttons, input fields, context menu items |
| `Radius.md` | 10px | Cards, dropdowns, dialogs, list rows |
| `Radius.lg` | 16px | Hero banners, large promo cards ("Check the power of Melo"-style cards) |
| `Radius.pill` | 999px | Pill buttons (nav CTA, "Upgrade" button), tags, avatar frame is a special case: always circular |
| `Radius.none` | 0px | Fullscreen video surface, sunken input wells (search bar uses `Radius.sm`, not none — see 6.4) |

---

## 5. Iconography

- **Style:** stroke-based (outline), not filled, at **1.5px stroke weight**, matching the reference icon set exactly — rounded caps and joins, consistent optical sizing, no mixed fill/stroke within the same icon.
- **One exception:** a small set of icons ship in **filled** form specifically to indicate an *active/toggled* state that must be unmistakable at a glance — Play (▶) when used as a primary CTA, Pause, Heart/Like when favorited, and the currently-selected view-mode icon. Everything else stays outline in both default and active states; active states are communicated via `AccentPrimaryBrush` color change, not a stroke→fill swap, to avoid an inconsistent icon set.
- **Sizes:** 16px (inline with Caption text), 20px (default UI — toolbar, list rows, sidebar), 24px (player bar transport controls, prominent actions), 40px (large play buttons on hero cards/thumbnails).
- **Color:** icons inherit `TextSecondaryBrush` by default, `TextPrimaryBrush` on hover, `AccentPrimaryBrush` when representing an active/selected state, `TextOnAccentBrush` when placed on an accent-filled surface.
- **Touch/click target:** every icon button has a minimum **32×32px** hit area regardless of the icon's visual size (pad transparently, never enlarge the glyph itself).
- **Coverage required from the reference set** (Section 4 in the architecture doc lists these features — every one needs an icon before build): play, pause, next, previous, fast-forward, rewind, volume, mute, settings/gear, fullscreen enter, fullscreen exit, cast/screen-share (2 variants for future-proofing, unused now), warning/error, shuffle (the loop/infinity-style glyph), repeat-all, repeat-one, resize/crop, history/rewind-circle, queue/up-next, chevron-up (collapse), lock, unlock, PIP-style rectangles (reserved, mini-player is out of scope per the architecture doc — do not build the button, but reserve the icon slot in Settings for when it ships), speed/gauge, keyboard/shortcuts. Any icon not in the reference set (e.g., search, heart, playlist, folder, trash, more/kebab, drag-handle, checkmark, close/X, add/plus, sort, grid-view, list-view, star) must be drawn in the **same stroke style** — 1.5px, rounded — sourced from a single consistent icon library (e.g., Lucide) rather than mixed sources, so nothing looks visually foreign next to the reference set.

---

## 6. Elevation, Shadow & Surface Treatment

| Level | Token | Shadow (Dark) | Shadow (Light) | Usage |
|---|---|---|---|---|
| 0 | `Elevation.flat` | none | none | Window background, sidebar, player bar (separated by 1px `BorderSubtleBrush` line instead of shadow) |
| 1 | `Elevation.raised` | `0 1px 2px rgba(0,0,0,0.4)` | `0 1px 2px rgba(17,17,20,0.06)` | Cards, list rows at rest |
| 2 | `Elevation.hover` | `0 4px 12px rgba(0,0,0,0.45)` | `0 4px 12px rgba(17,17,20,0.10)` | Cards/rows on hover, dropdown triggers |
| 3 | `Elevation.overlay` | `0 8px 24px rgba(0,0,0,0.5)` | `0 8px 24px rgba(17,17,20,0.14)` | Context menus, tooltips, dropdown panels, toasts |
| 4 | `Elevation.modal` | `0 16px 48px rgba(0,0,0,0.55)` | `0 16px 48px rgba(17,17,20,0.18)` | Dialogs, "Open Network Stream", "Add to Playlist" popovers |

### 6.9 Glass Surfaces (special case)

The frosted/glass treatment (blurred background + translucent panel + hairline border) is reserved for exactly two places:
1. The **floating mini transport card** treatment if/when a mini-player ships (currently out of scope — spec reserved here so it's consistent whenever it's built).
2. **Fullscreen video controls overlay** (Section 9.4) — semi-transparent gradient scrim, not a full blur, to keep video legible underneath.

Never use glass/blur for the sidebar, player bar, library cards, or dialogs — those stay flat per Section 1.

---

## 7. Motion & Animation

| Interaction | Duration | Easing | Notes |
|---|---|---|---|
| Hover state (color/elevation) | 120ms | ease-out | Card lift, icon color change, button background |
| Press/active feedback | 80ms | ease-in | Scale to 97% on click, snaps back on release |
| Panel open/close (Queue panel, sidebar collapse) | 220ms | cubic-bezier(0.4, 0, 0.2, 1) | Slide + fade |
| Dialog/modal in | 180ms | ease-out | Scale 0.96→1 + fade + scrim fade |
| Dialog/modal out | 120ms | ease-in | Reverse, faster than "in" |
| View-mode switch (grid↔list) | 200ms | ease-in-out | Cross-fade, not layout-jump; skeleton if re-fetching |
| Toast in/out | 200ms / 150ms | ease-out / ease-in | Slide from bottom-right + fade |
| Fullscreen controls fade | 250ms fade, **2.5s idle delay** before hiding (per architecture doc 4.13) | ease | Resets instantly on mouse move/keypress; never fades while a menu within it is open |
| Seek-bar scrub | instant (no easing) | — | Thumb must track cursor 1:1 with zero lag |
| Loading skeleton shimmer | 1.4s loop | linear | See Section 9.9 |
| Theme toggle (light↔dark) | 150ms | ease | Cross-fade all brushes; never a hard cut, never longer than 150ms |

**Global rule:** nothing animates for longer than 300ms except the fullscreen idle delay. If Windows "Reduce Motion" / high-contrast accessibility setting is on, all durations collapse to 0ms (instant) — cross-fades and slides become simple visibility swaps.

---

## 8. Component States (mandatory 5-state matrix)

Every interactive component must define all five. Below is the canonical pattern; components in Section 9 reference these by name instead of repeating them.

| State | Visual rule |
|---|---|
| **Default** | Base token colors as defined per component. |
| **Hover** | Background steps up one elevation tier (`SurfaceRaisedBrush`→`SurfaceOverlayBrush`) or, for buttons, brush lightens by ~8%. Cursor: pointer. |
| **Pressed** | Scale 97% (80ms), background darkens ~8% from hover. |
| **Focus (keyboard)** | 2px `FocusRingBrush` outline, 2px offset from the element edge, applied **only** when navigated via keyboard (`:focus-visible` equivalent — mouse clicks never show the ring). Never rely on color change alone for focus. |
| **Disabled** | Opacity 40%, no hover/press response, cursor: default (not-allowed for actionable-but-blocked items like "Delete" during active playback lock). |

Selection state (distinct from hover) — used for the currently-selected library item, active playlist in sidebar, active view-mode toggle, selected audio/subtitle track: background = `AccentMutedBrush`, left-edge or full-cell 2px `AccentPrimaryBrush` indicator bar, text = `TextPrimaryBrush` (not accent — accent is the indicator, not the text color, to preserve readability).

---

## 9. Component Specifications

### 9.1 Sidebar Navigation
- Sections: primary nav (Feed/Playlists/Statistics-equivalent), "YOUR MUSIC" group (Favourites, Listen Later, History, Podcasts), "YOUR PLAYLISTS" group (user playlists with color dot + name), "Create new playlist" affordance pinned at the bottom of that group.
- Active item: `AccentMutedBrush` pill background (Radius.sm), left 3px accent bar, icon + label both `AccentPrimaryBrush`/`TextPrimaryBrush`.
- Section headers use the **Overline** style, `TextTertiaryBrush`, `Spacing.md` top margin from the previous group.
- Row height: 40px, `Spacing.sm` horizontal padding, `Spacing.2xs` icon-label gap.
- **Edge case — long playlist name:** truncates with ellipsis at sidebar width minus icon/dot/padding; tooltip on hover.
- **Edge case — many playlists (20+):** sidebar playlist group becomes independently scrollable (its own scroll region, not the whole sidebar) once it exceeds ~40% of window height, so primary nav and "Create new playlist" stay visible/reachable at all times.

### 9.2 Top Bar / Search
- Search field: `SurfaceSunkenBrush` fill, `Radius.sm`, 40px height, magnifier icon (20px) left-inset, placeholder in `TextTertiaryBrush` ("Search by artists, songs or albums" / "Search everything" depending on library context).
- Live-filters the active library as-you-type (per `SearchService`, architecture 4.14) with a 150ms debounce; no separate search results screen.
- **Edge case — zero results:** replace grid/list with the Empty State pattern (Section 9.10), message: `"No results for “{query}”"`, with a "Clear search" text button.
- **Edge case — search across Audio vs Video library:** search is always scoped to whichever library tab is currently active; never silently searches both and merges results.

### 9.3 Library Grid — 4 View Modes
All four modes render the same `ItemsControl` bound to `ViewMode` (architecture 4.9). Card anatomy is consistent; only density/size changes.

| Mode | Thumbnail size | Text shown | Grid columns @ 1280px content width |
|---|---|---|---|
| Default | 160×160 (audio) / 160×90 16:9 (video) | Title (H3) + subtitle metadata (Caption) below | 6 |
| Compact | 96×96 / 96×54 | Title (Caption Strong) only, single line, tighter card padding (`Spacing.sm`) | 10 |
| List | 48×48 / 48×27 thumbnail inline, single row | Title + artist + duration in-row, right-aligned duration, hover row highlight | 1 (full-width rows) |
| Grid | 220×220 / 220×124, cover-art-forward | Title only, overlaid as gradient-scrim caption at bottom of art, minimal chrome | 4 |

- **Hover:** card elevates to `Elevation.hover`, a filled 40px play-button glyph fades in centered over the thumbnail (250ms), 3-dot "more" icon appears top-right of the card.
- **Play button on hover** never blocks visible title text in Grid mode's caption-overlay treatment — it centers in the image area above the scrim.
- **Edge case — missing thumbnail/album art:** render a `Radius.md` placeholder tile in `SurfaceOverlayBrush` with a centered generic music-note or film-strip glyph (24px, `TextTertiaryBrush`) — never a broken-image icon, never blank white/black.
- **Edge case — empty library (no items, no watched folders yet):** full Empty State (9.10): illustration-style glyph, `"Your library is empty"`, body copy `"Add a folder to start building your library."`, primary button `"Add Watched Folder"`.
- **Edge case — folder scan in progress:** items appear incrementally as `LibraryScanService` parses them (do not block the view until the full scan completes); a subtle top-of-list progress row reads `"Scanning… {n} files added"` with an indeterminate `AccentPrimaryBrush` progress bar, auto-dismisses on completion.
- **Edge case — extremely long library (10,000+ items):** grid/list must be virtualized (WPF `VirtualizingStackPanel`/`VirtualizingWrapPanel`); scrollbar remains a standard thin overlay scrollbar (Section 9.11), never a custom heavy one that fights virtualization performance.
- **Selection:** multi-select via ctrl/shift+click uses the Selection state from Section 8 on each card; a contextual bottom-of-window action bar appears (`"3 selected"` + Add to Playlist / Delete / Play actions) rather than opening a context menu automatically.

### 9.4 Hero / Featured Banner
- Full-bleed card, `Radius.lg`, `Elevation.raised`, background = art image with a left-to-right or bottom `ScrimBrush` gradient (60%→0%) so title/metadata stay legible over any artwork.
- Title: Display or H1 depending on banner size, `TextPrimaryBrush` (always — art is scrimmed for this reason, never re-color text per-image).
- Primary action: filled `AccentGradientBrush` pill button (Radius.pill) or a centered 56px circular play button with `TextOnAccentBrush` glyph, per context (library hero vs. video "Watch" hero).
- **Edge case — no hero content available** (e.g., empty Feed on first run): hero slot collapses entirely rather than showing an empty/placeholder banner; layout reflows the section below it upward.

### 9.5 Player Bar (persistent, bottom-docked, 72px)
Three-zone layout: **Now Playing** (left, fixed ~280px) — **Transport Controls** (center, flex) — **Volume/Utility** (right, fixed ~200px).

- **Now Playing zone:** 48×48 thumbnail (Radius.sm), title (Body Strong, `TextPrimaryBrush`, single line truncate) over subtitle (Caption, `TextSecondaryBrush`), like/heart icon (20px, `LikeBrush` when active) immediately after.
- **Transport zone:** previous / play-pause / next icons at 24px, play-pause rendered as a filled circular `AccentGradientBrush` button 36px diameter (the one visually "primary" element in the bar) with prev/next as plain 24px icon buttons flanking it. Seek bar spans full width beneath, `SurfaceSunkenBrush` track, `AccentPrimaryBrush` fill, circular thumb visible only on hover/drag (hidden at rest to reduce clutter, per the reference). Timecode (elapsed) left of the track, (remaining or total) right — always tabular figures.
- **Volume/Utility zone:** mute-toggle speaker icon + horizontal volume slider (same track styling as seek bar, shorter), shuffle icon, repeat icon (3-state: off / all / one — "one" state shows a small "1" badge on the glyph), queue-panel toggle icon.
- **State — nothing playing (app just launched, empty queue):** Now Playing zone shows a neutral placeholder thumbnail + `"No media playing"` in `TextTertiaryBrush`; transport controls render but are disabled (Section 8 disabled state); seek bar shows an empty/zero-width fill.
- **State — playback error** (unsupported codec, missing file on disk): Now Playing zone thumbnail gets a small `ErrorBrush` warning-triangle badge (bottom-right corner, 14px), title text becomes `TextSecondaryBrush` (de-emphasized, not error-colored — the badge carries the error signal, not red text everywhere), and a toast (9.8) fires once with the specific error.
- **State — buffering a network stream:** play-pause button shows an indeterminate spinner ring in `AccentPrimaryBrush` in place of the icon; seek bar shows a subtle `SkeletonBrush` shimmer if duration is unknown yet.
- **Compact window width edge case:** below ~960px, Now Playing subtitle and the shuffle/repeat icons hide first (in that order) before anything else in the bar is allowed to overlap or wrap.

### 9.6 Fullscreen Overlay (video)
- Video surface fills the entire screen at `Radius.none` on a pure `#000000` letterbox background (the one approved pure-black usage).
- Overlay controls: top-left back-chevron + title/episode metadata (as in the Arcane reference), bottom transport bar (seek + prev/play-pause/next + resize/exit-fullscreen + more/kebab), all rendered on a bottom-anchored `ScrimBrush` gradient (not full glass blur — Section 6.9), auto-hiding per Section 7 timing.
- **Scrubbing preview thumbnail:** small floating card above the seek-bar thumb while dragging, showing timecode + (if available) a frame preview — this is the one explicitly-deferred feature per the architecture doc ("out of scope for now"), so **build the seek bar to reserve the anchor point/space for it, but ship without the thumbnail preview itself.**
- **Edge case — cursor idle but a context menu/track-picker is open within the overlay:** overlay must NOT auto-hide while any child popover is open, regardless of the 2.5s timer.
- **Edge case — multi-monitor:** fullscreen always targets the monitor the Shell window currently occupies at the moment fullscreen is triggered, never defaults to primary display.

### 9.7 Queue Panel & Playlist Editor
- Slide-in panel, right-docked, 320px wide, `SurfaceBrush` background, `Elevation.overlay`, header with title (H2) + close (X, 20px) + for Queue specifically a "Clear queue" text-button.
- Rows: 56px height, drag-handle icon (20px, `TextTertiaryBrush`, appears on row-hover only) at far left, thumbnail 40×40, title/artist stack, duration right-aligned, remove (×) icon appears on row-hover far-right.
- **Drag reorder:** dragged row lifts to `Elevation.overlay` with a slight 2° rotation and 90% opacity while dragging; drop target shows a 2px `AccentPrimaryBrush` insertion line between rows (never a full-row highlight, to keep the exact drop position unambiguous).
- **Now-playing row within Queue:** gets the Selection state (Section 8) permanently while it's the active track, not just on hover/click.
- **Edge case — dragging a video item into an audio-only playlist (or vice versa) when a playlist is type-constrained:** drop target shows `ErrorBrush` dashed outline instead of the accent insertion line, drop is rejected, a toast explains why.
- **Edge case — empty queue:** Empty State (9.10) inside the panel: `"Nothing queued"`, body `"Play something to start your queue."` — no button needed, this one is purely informational.

### 9.8 Toasts / Notifications
- Bottom-right, stacked (max 3 visible, older ones queue), `SurfaceRaisedBrush`, `Elevation.overlay`, `Radius.md`, 340px wide, left-edge 3px status color bar (`SuccessBrush`/`WarningBrush`/`ErrorBrush`/`AccentPrimaryBrush` for neutral/info), 16px status icon, message (Body), optional single text-action ("Undo", "Retry"), auto-dismiss after 5s (errors: 8s, or persist until dismissed if it blocks a workflow like a failed folder scan) with a close (×) always available regardless of timer.
- **Never stack duplicate messages** — if the same error fires repeatedly (e.g., a watched folder is repeatedly unreachable), collapse to one toast with a `"×4"` counter instead of 4 toasts.

### 9.9 Loading States
- **Skeleton, not spinner**, for content that has a known shape (library grid/list rows, sidebar playlist list on first load): gray blocks in `SkeletonBrush` matching the exact geometry of the real content (thumbnail rect + two text-line bars), shimmering left-to-right per Section 7.
- **Spinner** only for indeterminate, shape-less waits (buffering, "Connecting to stream…", app boot splash): 20–24px circular indicator, `AccentPrimaryBrush`, 900ms rotation loop.
- **Progress bar** (determinate) only when a real percentage is knowable (initial library scan with a known file count): `SurfaceSunkenBrush` track, `AccentPrimaryBrush` fill, `Radius.pill`, height 4px.

### 9.10 Empty States (canonical pattern, reused everywhere per Sections 9.2/9.3/9.7)
Centered vertically and horizontally within the content region: 48px glyph or simple line-art illustration in `TextTertiaryBrush`, H2 headline, Body copy in `TextSecondaryBrush` below (max width 320px, centered), optional single primary button. Never more than one CTA in an empty state.

### 9.11 Scrollbars
- Thin (6px), overlay-style (doesn't reflow content), track invisible, thumb `BorderStrongBrush` at rest → `TextTertiaryBrush` on hover, `Radius.pill`. Appears on container hover or during active scroll, fades out 400ms after scroll/hover ends. Applies uniformly to sidebar, library grid/list, queue panel, dialogs, context menus.

### 9.12 Context Menu
- `SurfaceRaisedBrush`, `Elevation.overlay`, `Radius.md`, 4px outer padding, items 32px height, `Spacing.sm` horizontal padding, 16px leading icon slot (optional), trailing chevron for submenus (e.g., "Add to Playlist ▸").
- Destructive items ("Delete from Library") render their label in `ErrorBrush`; a 1px `BorderSubtleBrush` divider separates destructive items from the rest of the menu.
- **Edge case — submenu near screen edge:** flips to open leftward instead of rightward automatically; same rule for the menu itself near the bottom of the window (opens upward from the cursor).
- **Edge case — right-click on a multi-selection:** menu label changes from item-specific ("Play", "Show in File Explorer" — which is disabled/hidden for multi-select since it's a single-file action) to bulk-appropriate actions only.

### 9.13 Dialogs / Modals ("Open Network Stream", "Add to Playlist", Settings sub-dialogs)
- Centered, `Elevation.modal`, `Radius.md`, `ScrimBrush` backdrop covers the full window (click-outside dismisses non-destructive dialogs; destructive-confirmation dialogs like delete require explicit button choice, no click-outside dismiss).
- Header (H2 + close ×), body (Spacing.lg padding), footer with right-aligned actions: secondary (text/outline button) left of primary (filled `AccentGradientBrush` button).
- Max width 480px for simple dialogs, 640px for content-heavy ones (e.g., Playlist creation with a list). Never full-window.
- **Edge case — validation error** (e.g., malformed URL in "Open Network Stream"): input field border becomes `ErrorBrush`, inline helper text below the field in `ErrorBrush` (Caption size), primary button stays enabled but re-triggers validation on click rather than disabling (so the user always gets feedback on why it didn't work, not silence).

### 9.14 Buttons
| Variant | Fill | Text | Usage |
|---|---|---|---|
| Primary | `AccentGradientBrush` | `TextOnAccentBrush` | One per screen/dialog — the single most important action |
| Secondary | `SurfaceOverlayBrush`, `BorderSubtleBrush` 1px | `TextPrimaryBrush` | Standard actions, dialog cancels |
| Text/Ghost | transparent | `TextSecondaryBrush` → `TextPrimaryBrush` on hover | Tertiary actions, "Clear search", "See all" |
| Destructive | transparent border `ErrorBrush` 1px (outline) or filled `ErrorBrush` for high-stakes confirms | `ErrorBrush` / `TextOnAccentBrush` | Delete confirmations only |
| Icon button | transparent → `SurfaceOverlayBrush` on hover | icon color per Section 5 | Toolbar/inline actions |

All buttons: `Radius.sm` (pill-shaped only for the specific rounded CTAs matching the reference, e.g. "Upgrade", "PLAY"/"FOLLOW"), 40px height default / 32px compact / 48px large (hero CTAs), horizontal padding `Spacing.md`, follow the 5-state matrix (Section 8) exactly.

### 9.15 Toggle Switch & Checkbox (Settings)
- Toggle: 40×22px track, `SurfaceSunkenBrush` off / `AccentGradientBrush` on, thumb `TextOnAccentBrush` circle, 150ms slide.
- Checkbox: 18×18px, `Radius.sm`(4px equivalent at this scale), `BorderSubtleBrush` off, `AccentPrimaryBrush` filled + white check on. Used for multi-select lists, not for binary settings (those are toggles).

---

## 10. Statistics / Data Display

- Stat blocks (Likes/Tracks/Streams pattern): Overline label, large Caption-Strong-scaled number actually rendered at **H1 size** for the number itself (the label stays Overline), icon at 16px trailing the label.
- Any chart added later (e.g., future "Statistics" screen expansion) must use: `AccentPrimaryBrush` as the single data-series color for a single metric, and the fixed 8-color palette from Section 2.3 when multiple series are shown — never arbitrary chart-library default colors.

---

## 11. Theming Implementation Notes

- Exactly two themes: Light and Dark. No auto/system-follow (confirmed decision, architecture 4.4) — manual toggle only, in Settings, persisted to the `Settings` table (`Key = "Theme"`).
- Every brush above must exist as an identically-named key in both `Light.xaml` and `Dark.xaml` — a control template may never hardcode a hex value; it references the brush key only, so `ThemeService` swapping the merged dictionary is sufficient with zero code-behind color logic.
- `Generic.xaml` control templates must be written once and work unmodified under both dictionaries purely through brush-key resolution.

---

## 12. Accessibility Checklist (applies globally)

- All contrast ratios per Section 2.3.
- All interactive elements reachable and operable via Tab/Shift+Tab/Enter/Space/Arrow keys (grid/list navigation via arrow keys), with visible focus rings per Section 8 — never `outline: none` without a replacement.
- All icon-only buttons carry an accessible name (WPF `AutomationProperties.Name`) even though no visible label is shown.
- Respect Windows "Reduce Motion" (Section 7) and high-contrast mode (in high-contrast mode, fall back to system high-contrast brushes rather than this palette — WPF handles most of this automatically if brushes are theme-resource-based rather than hardcoded, reinforcing the rule in Section 11).
- Minimum hit target 32×32px (Section 5) for every clickable element, not just icons.

---

## 13. Asset Export Specs

| Asset | Format | Sizes needed |
|---|---|---|
| App icon | `.ico` (multi-res) | 16, 24, 32, 48, 256px |
| Tray icon | `.ico` | 16, 20, 24, 32px (Windows scales per DPI) |
| Placeholder thumbnails (music-note / film-strip glyph) | SVG (rasterized at build) | Scales to any card size per Section 9.3 |
| All UI icons | SVG source, 24×24 artboard, 1.5px stroke | Rendered at 16/20/24/40px per Section 5 |

**High-DPI rule:** every icon and raster asset must render crisply at 100%, 150%, and 200% Windows scaling — SVG source is mandatory for anything vector-representable (all icons, glyphs, illustrations); only actual photographic/album art is raster, and even that must request the highest resolution the source provides and downscale, never upscale, to fit a cell.

---

*End of document. Any new screen, dialog, or state added to the app in the future must be specified as an addendum here before implementation — this file, not any individual screenshot or mockup, is the design authority.*