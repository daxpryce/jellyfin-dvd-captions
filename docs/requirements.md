# DVD Captions Plugin — Requirements

## Overview

A Jellyfin plugin that automatically extracts CEA-608/708 closed captions embedded in the video stream of DVD rips and converts them to SRT subtitle files.

CEA-608/708 captions are encoded in the non-visible portion of the video signal (line 21 of the vertical blanking interval for 608, or the video user data for 708). Standard subtitle extractors do not detect them because they are not stored as a subtitle track — they are part of the video stream itself.

## Functional Requirements

### FR-1: Automatic Caption Extraction on Library Scan

After a Jellyfin library scan completes, the plugin SHALL scan all video items in the library for CEA-608/708 embedded captions. For each video file that:

- Has no existing external SRT subtitle files, AND
- Contains CEA-608/708 caption data in the video stream

The plugin SHALL extract the captions to one or more `.srt` files alongside the source video.

### FR-2: On-Demand Extraction at Playback

When a user initiates playback of a video that has no subtitle tracks available, the plugin SHALL attempt to extract CEA-608/708 captions before playback begins (or as soon as possible) so they are available for that session.

### FR-3: Do Not Overwrite Existing Subtitles

If a video file already has associated SRT files (external `.srt` files matching the video filename), the plugin SHALL NOT attempt extraction for that item.

### FR-4: Multi-Language/Channel Support

CEA-608 supports up to 4 caption channels (CC1-CC4), and CEA-708 supports up to 63 services. The plugin SHALL extract all available caption channels/services as separate SRT files, using appropriate language tagging in the filename (e.g., `video.en.srt`, `video.es.srt`) when language metadata is available.

### FR-5: FFmpeg-Based Extraction

Extraction SHALL use ffmpeg's `subcc` video filter:

```
ffmpeg -hide_banner -nostdin -y -i <input> -filter_complex "[0:v]subcc[s]" -map "[s]" -c:s srt <output>
```

The plugin SHALL obtain the ffmpeg binary path from Jellyfin's `IMediaEncoder.EncoderPath` service (injected via DI), matching the pattern used by the server's own scheduled tasks.

### FR-6: Configuration Options

The plugin SHALL provide the following user-configurable options via the Jellyfin dashboard:

- **Enable/Disable automatic extraction** (default: enabled)

### FR-7: Logging

The plugin SHALL log:
- Each file processed (info level)
- Extraction successes with output file path (info level)
- Extraction failures with ffmpeg stderr output (warning level)
- Files skipped due to existing subtitles (debug level)

## Non-Functional Requirements

### NFR-1: No Impact on Existing Subtitles

The plugin MUST NOT modify, delete, or interfere with any existing subtitle files or embedded subtitle streams.

### NFR-2: Graceful Failure

If ffmpeg fails for any reason (file not found, no captions present, corrupt stream), the plugin SHALL log the error and continue processing remaining items without crashing.

### NFR-3: Performance

Extraction is CPU-intensive. The plugin SHALL process files sequentially (one at a time) to avoid overwhelming the host system during library scans.

### NFR-4: Publishing

The plugin SHALL be publishable via GitHub Releases with a manifest compatible with Jellyfin's plugin repository format, built and released via GitHub Actions.

## Technical Notes

- CEA-608 captions exist in NTSC video (primarily North American DVD content)
- The `subcc` filter in ffmpeg extracts line-21 closed caption data from the video frames
- If no caption data is present, ffmpeg will produce an empty or near-empty SRT file — the plugin should detect and discard these (e.g., file size < threshold or zero cues)
- SRT files should be placed adjacent to the video file with matching base name
