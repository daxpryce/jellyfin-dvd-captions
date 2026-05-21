# DVD Captions — Jellyfin Plugin

A Jellyfin plugin that automatically extracts CEA-608/708 closed captions from DVD rips and converts them to SRT subtitle files.

## What it does

Many DVDs encode closed captions in the non-visible portion of the video signal (line 21 / vertical blanking interval for CEA-608, or video user data for CEA-708). These are **not** stored as subtitle tracks — they live inside the video stream itself, which means Jellyfin and most media tools don't see them as subtitles.

This plugin detects video files with no associated SRT subtitles and extracts any embedded CEA-608/708 captions using ffmpeg's `subcc` filter, producing standard `.srt` files that Jellyfin can serve normally.

## Features

- Automatic extraction via a scheduled task (runs on server startup or manually from the dashboard)
- Skips files that already have SRT subtitles
- Uses Jellyfin's own ffmpeg instance (`IMediaEncoder`) — no separate configuration needed
- Runs ffmpeg at below-normal priority to avoid impacting playback
- Validates output and discards empty/trivial results
- Multi-target build: supports both .NET 9 and .NET 10

## Installation

> **Note:** This plugin is not yet published to the Jellyfin plugin repository. For now, build from source.

```bash
just bootstrap   # Install .NET SDKs + tools
just restore     # Restore NuGet packages
just build       # Build the plugin DLL
```

Copy the built DLL from `Jellyfin.Plugin.DvdCaptions/bin/Debug/net9.0/` (or `net10.0/`) into a `DvdCaptions` subfolder inside your Jellyfin `plugins/` directory, then restart Jellyfin.

## AI-Generated Software Notice

**This software was generated with the assistance of AI tools.** The code, documentation, and project structure were produced through an iterative human-AI collaboration.

If you would prefer a non-AI, clean-room implementation, you are welcome to use [`docs/requirements.md`](docs/requirements.md) as a complete specification. That document describes what the plugin should do in sufficient detail for a human developer to implement from scratch without referencing this codebase.

## Development

All tasks use [just](https://github.com/casey/just):

```bash
just              # List available recipes
just bootstrap    # Install .NET 9 + 10 and Roslynator CLI
just restore      # Restore packages
just build        # Build
just test         # Run tests
just fix          # Auto-fix formatting + analyzer issues
just lint         # Run analyzers with warnings-as-errors
just ci           # Full CI pipeline locally
```

## License

[MIT](LICENSE)
