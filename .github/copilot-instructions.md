# Copilot Instructions

## Project Overview

This is a Jellyfin plugin that automatically extracts CEA-608/708 closed captions embedded in the video stream of DVD rips and converts them to SRT subtitle files. These captions are "burnt into" the non-visible portion of the video signal and are not exposed as standard subtitle tracks.

The extraction uses ffmpeg's `subcc` filter:
```
ffmpeg -hide_banner -nostdin -y -i "$file" -filter_complex "[0:v]subcc[s]" -map "[s]" -c:s srt "$output"
```

## Build & Run

All tasks use [`just`](https://github.com/casey/just) as the task runner. .NET 9 and .NET 10 are both required (multi-target build). Install via the [dotnet-install script](https://dot.net/v1/dotnet-install.sh):

```bash
just              # List all available recipes
just restore      # Restore NuGet packages
just build        # Build the plugin
just test         # Run all tests
just test-one TestName  # Run a single test by name
just fix          # Auto-fix formatting + Roslynator analyzer issues
just format       # Auto-fix formatting only
just format-check # Check formatting (CI uses this)
just lint         # Run analyzers with warnings-as-errors
just ci           # Full CI pipeline locally
```

The compiled DLL goes into a subfolder within Jellyfin's `plugins/` directory.

## Architecture

- **C# / .NET 9.0** — Jellyfin plugin using `Jellyfin.Model` and `Jellyfin.Controller` packages
- The plugin hooks into Jellyfin's media pipeline to detect when a video file is played that has no associated SRT subtitles but contains CEA-608/708 embedded captions
- Extraction is performed via ffmpeg subprocess calls using the `subcc` video filter
- If SRT files already exist for a media item, the plugin does not touch them

Key Jellyfin interfaces likely used:
- `ILibraryPostScanTask` or `IScheduledTask` — for batch extraction
- `IHostedService` — for on-demand extraction at playback time
- `IPluginServiceRegistrator` — for DI registration
- `BasePlugin<PluginConfiguration>` — main plugin entry point

## Conventions

- **Requirements-driven development**: All features and behavior MUST be documented in `docs/requirements.md` before or alongside implementation. This file is the canonical specification and should be kept continuously updated as the project evolves.
- **Package references** in the `.csproj` must use `<ExcludeAssets>runtime</ExcludeAssets>` to prevent Jellyfin runtime conflicts.
- **Roslynator** is used for static analysis and auto-fixing. Run `just fix` to auto-fix both formatting and analyzer diagnostics.
- Plugin GUID and metadata are defined in the root `Plugin.cs` class.
- The plugin is published via GitHub Actions for community use.

## Key Design Decisions

- Only extract when no SRT already exists for the media item
- Support multiple caption languages/streams (CEA-608 can carry multiple channels)
- The extraction uses `IMediaEncoder.EncoderPath` for the ffmpeg path (never self-configured)
- Spawned ffmpeg processes are set to `BelowNormal` priority to avoid impacting playback
- The requirements doc (`docs/requirements.md`) serves dual purpose: AI prompt specification AND human-readable implementation guide
