using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Controller.MediaEncoding;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.DvdCaptions.Services;

/// <summary>
/// Service responsible for extracting CEA-608/708 closed captions from video files using ffmpeg.
/// </summary>
public partial class CaptionExtractionService
{
    /// <summary>
    /// Minimum SRT file size in bytes to be considered valid (not empty/no cues).
    /// </summary>
    private const int MinimumSrtFileSize = 50;

    private readonly ILogger<CaptionExtractionService> _logger;
    private readonly IMediaEncoder _mediaEncoder;

    /// <summary>
    /// Initializes a new instance of the <see cref="CaptionExtractionService"/> class.
    /// </summary>
    /// <param name="logger">Logger instance.</param>
    /// <param name="mediaEncoder">Jellyfin media encoder service.</param>
    public CaptionExtractionService(ILogger<CaptionExtractionService> logger, IMediaEncoder mediaEncoder)
    {
        _logger = logger;
        _mediaEncoder = mediaEncoder;
    }

    /// <summary>
    /// Checks whether a video file already has associated external SRT subtitle files.
    /// </summary>
    /// <param name="videoPath">Full path to the video file.</param>
    /// <returns>True if at least one SRT file exists for this video.</returns>
    public static bool HasExistingSrtFiles(string videoPath)
    {
        var directory = Path.GetDirectoryName(videoPath);
        var baseName = Path.GetFileNameWithoutExtension(videoPath);

        if (string.IsNullOrEmpty(directory))
        {
            return false;
        }

        // Match patterns like: video.srt, video.en.srt, video.eng.srt
        var srtFiles = Directory.GetFiles(directory, $"{baseName}*.srt", SearchOption.TopDirectoryOnly);
        return srtFiles.Length > 0;
    }

    /// <summary>
    /// Extracts CEA-608/708 captions from a video file to an SRT file using ffmpeg.
    /// </summary>
    /// <param name="videoPath">Full path to the video file.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if extraction produced a valid SRT file; false otherwise.</returns>
    public async Task<bool> ExtractCaptionsAsync(string videoPath, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(videoPath)
            ?? throw new InvalidOperationException($"Cannot determine directory for: {videoPath}");
        var baseName = Path.GetFileNameWithoutExtension(videoPath);
        var outputPath = Path.Combine(directory, $"{baseName}.srt");

        var ffmpegPath = _mediaEncoder.EncoderPath;

        LogExtracting(_logger, videoPath);

        var startInfo = new ProcessStartInfo
        {
            FileName = ffmpegPath,
            Arguments = $"-hide_banner -nostdin -y -i \"{videoPath}\" -filter_complex \"[0:v]subcc[s]\" -map \"[s]\" -c:s srt \"{outputPath}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        try
        {
            using var process = new Process { StartInfo = startInfo };
            process.Start();
            process.PriorityClass = ProcessPriorityClass.BelowNormal;

            var stderr = await process.StandardError.ReadToEndAsync(cancellationToken).ConfigureAwait(false);

            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);

            if (process.ExitCode != 0)
            {
                LogFfmpegFailed(_logger, videoPath, process.ExitCode, stderr);
                CleanupEmptyOutput(outputPath);
                return false;
            }

            // Validate the output file has meaningful content
            if (!ValidateSrtOutput(outputPath))
            {
                LogNoCaptionsFound(_logger, videoPath);
                CleanupEmptyOutput(outputPath);
                return false;
            }

            LogExtractionSuccess(_logger, outputPath);
            return true;
        }
        catch (OperationCanceledException)
        {
            CleanupEmptyOutput(outputPath);
            throw;
        }
        catch (Exception ex)
        {
            LogExtractionFailed(_logger, ex, videoPath);
            CleanupEmptyOutput(outputPath);
            return false;
        }
    }

    private static bool ValidateSrtOutput(string srtPath)
    {
        if (!File.Exists(srtPath))
        {
            return false;
        }

        var fileInfo = new FileInfo(srtPath);
        return fileInfo.Length >= MinimumSrtFileSize;
    }

    private void CleanupEmptyOutput(string outputPath)
    {
        try
        {
            if (File.Exists(outputPath))
            {
                File.Delete(outputPath);
            }
        }
        catch (IOException ex)
        {
            LogCleanupFailed(_logger, ex, outputPath);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Extracting CEA-608/708 captions from: {VideoPath}")]
    private static partial void LogExtracting(ILogger logger, string videoPath);

    [LoggerMessage(Level = LogLevel.Warning, Message = "FFmpeg failed for {VideoPath} with exit code {ExitCode}: {Stderr}")]
    private static partial void LogFfmpegFailed(ILogger logger, string videoPath, int exitCode, string stderr);

    [LoggerMessage(Level = LogLevel.Debug, Message = "No captions found in {VideoPath} (empty or trivial output)")]
    private static partial void LogNoCaptionsFound(ILogger logger, string videoPath);

    [LoggerMessage(Level = LogLevel.Information, Message = "Successfully extracted captions to: {OutputPath}")]
    private static partial void LogExtractionSuccess(ILogger logger, string outputPath);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to extract captions from {VideoPath}")]
    private static partial void LogExtractionFailed(ILogger logger, Exception ex, string videoPath);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Failed to clean up empty output file: {OutputPath}")]
    private static partial void LogCleanupFailed(ILogger logger, Exception ex, string outputPath);
}
